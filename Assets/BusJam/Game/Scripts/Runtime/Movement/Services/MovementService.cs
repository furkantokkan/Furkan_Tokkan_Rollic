using System.Collections;
using System.Collections.Generic;
using Core.ServiceLocator;
using Core.Runtime.Utilities;
using Game.Runtime.Actor;
using Game.Runtime.Bus;
using Game.Runtime.Extensions;
using Game.Runtime.Gameplay;
using Game.Runtime.Level;
using UniRx;
using UnityEngine;
using CharacterController = Game.Runtime.Actor.CharacterController;

namespace Game.Runtime.Movement
{
    public class MovementService : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 3f;
        [SerializeField] float dockSnapDistance = 0.25f;
        [SerializeField] float lookTurnSpeed = 10f;

        TileService tileService;
        EnvironmentController env;
        BusService bus;

        readonly Dictionary<CharacterController, Coroutine> running = new();
        readonly Dictionary<CharacterController, MoveJob> jobs = new();
        readonly HashSet<CharacterController> reservedForBus = new();
        readonly HashSet<CharacterController> outlinedCharacters = new();
        readonly HashSet<CharacterController> outlineBuffer = new();
        readonly HashSet<CharacterController> persistentOutlinedCharacters = new();

        readonly Dictionary<int, CharacterController> dockedByIndex = new();
        readonly Dictionary<int, Quaternion> dockRotByIndex = new();

        readonly CompositeDisposable cd = new CompositeDisposable();

        void Awake()
        {
            ResolveServices();
            SubscribeInputAndBus();
            SubscribeResets();
            SubscribeOutlineRefresh();
        }

        void OnDisable()
        {
            HardReset();
            cd.Clear();
        }

        void ResolveServices()
        {
            var sl = ServiceLocator.Instance;
            if (sl == null) return;
            tileService = sl.GetService<TileService>(gameObject);
            env = sl.GetService<EnvironmentController>(gameObject);
            bus = sl.GetService<BusService>(gameObject);
        }

        void SubscribeInputAndBus()
        {
            MessageBroker.Default.Receive<CharacterClickedEvent>().Subscribe(e => OnClicked(e.Character)).AddTo(cd);
            MessageBroker.Default.Receive<BusArrivedEvent>().Subscribe(e => OnBusArrived(e.BusType)).AddTo(cd);
            MessageBroker.Default.Receive<BusFilledEvent>().Subscribe(_ => OnBusFilledOrDeparted()).AddTo(cd);
            MessageBroker.Default.Receive<BusDepartedEvent>().Subscribe(_ => OnBusFilledOrDeparted()).AddTo(cd);
        }

        void SubscribeResets()
        {
            Observable.Merge(
                MessageBroker.Default.Receive<RestartLevelEvent>().AsUnitObservable(),
                MessageBroker.Default.Receive<NextLevelEvent>().AsUnitObservable(),
                MessageBroker.Default.Receive<LevelLoadedEvent>().Do(_ => ResolveServices()).AsUnitObservable()
            ).Subscribe(_ => HardReset()).AddTo(cd);
        }

        void SubscribeOutlineRefresh()
        {
            Observable.EveryUpdate()
                .Subscribe(_ => RefreshClickableOutlines())
                .AddTo(cd);
        }

        void HardReset()
        {
            foreach (var kv in running) if (kv.Value != null) StopCoroutine(kv.Value);
            running.Clear();
            foreach (var kv in jobs) SafeIdle(kv.Key);
            jobs.Clear();
            reservedForBus.Clear();
            dockedByIndex.Clear();
            dockRotByIndex.Clear();
            ClearAllOutlines();
            if (env?.Dock != null) env.Dock.ResetAll();
        }

        static void SafeIdle(CharacterController ch)
        {
            if (ch == null) return;
            ch.IsMoving = false;
            ch.PlayIdle();
        }

        bool IsClickable(CharacterController ch)
        {
            if (ch == null || ch.IsMoving) return false;
            return !(jobs.TryGetValue(ch, out var j) && j.Target == MoveTarget.Dock);
        }

        bool CanBeClicked(CharacterController ch)
        {
            if (ch == null || tileService?.Map == null || env?.Dock == null) return false;
            if (!IsClickable(ch)) return false;
            if (!CanReachFrontRow(ch.CurrentCell)) return false;
            if (CanReserveSeat(ch)) return true;
            return env.Dock.HasAvailableSpot();
        }

        int FrontRowY()
        {
            if (tileService?.Map == null) return -1;
            if (tileService.FrontRowY >= 0) return tileService.FrontRowY;
            int front = -1;
            for (int y = 0; y < tileService.MapHeight; y++)
                for (int x = 0; x < tileService.MapWidth; x++)
                    if (tileService.IsTile(new Vector2Int(x, y))) { front = y; break; }
            return front;
        }

        bool Walkable(Vector2Int c, Vector2Int start) =>
            tileService.InBounds(c) &&
            tileService.IsTile(c) &&
            (!tileService.IsCellOccupied(c) || c == start);

        bool CanReachFrontRow(Vector2Int start)
        {
            int fy = FrontRowY(); if (fy < 0) return false;
            return Pathfinder.HasPath(start, c => c.y == fy && Walkable(c, start), Pathfinder.Neighbors4, c => Walkable(c, start));
        }

        bool TryPathToFrontRow(Vector2Int start, out List<Vector2Int> path)
        {
            path = null;
            int fy = FrontRowY(); if (fy < 0) return false;
            return Pathfinder.TryBFS(start, c => c.y == fy && Walkable(c, start), Pathfinder.Neighbors4, c => Walkable(c, start), out path);
        }

        int SeatsToFill()
        {
            var b = bus?.CurrentCollectBus;
            if (b == null) return 0;
            return b.Capacity - b.Filled - reservedForBus.Count;
        }

        bool CanReserveSeat(CharacterController ch)
        {
            var b = bus?.CurrentCollectBus;
            if (b == null) return false;
            if (ch.ColorType != b.BusType.ToGridType()) return false;
            if (reservedForBus.Contains(ch)) return false;
            return SeatsToFill() > 0;
        }

        void StartMove(CharacterController ch, MoveTarget target, int dockIndex, Vector3 world)
        {
            if (ch == null) return;
            persistentOutlinedCharacters.Add(ch);
            ch.SetOutline(true);
            if (running.TryGetValue(ch, out var co) && co != null) StopCoroutine(co);
            running.Remove(ch);
            if (!jobs.TryGetValue(ch, out var job)) jobs[ch] = job = new MoveJob();
            job.Target = target;
            job.DockIndex = dockIndex;
            job.IsDocked = false;
            running[ch] = StartCoroutine(MoveRoutine(ch, job, world));
        }

        CharacterController FindDockedAt(int dockIndex)
        {
            if (dockedByIndex.TryGetValue(dockIndex, out var ch) && ch != null) return ch;
            foreach (var kv in jobs)
            {
                var j = kv.Value;
                if (j.Target == MoveTarget.Dock && j.IsDocked && j.DockIndex == dockIndex) return kv.Key;
            }
            return null;
        }

        void FreeDockIndex(int dockIndex)
        {
            dockedByIndex.Remove(dockIndex);
            dockRotByIndex.Remove(dockIndex);
            env?.Dock?.FreeSpot(dockIndex);
        }

        void OnClicked(CharacterController ch)
        {
            if (ch == null || tileService?.Map == null || env?.Dock == null) { ResolveServices(); if (tileService?.Map == null || env?.Dock == null) return; }
            if (!CanBeClicked(ch)) return;

            if (CanReserveSeat(ch))
            {
                reservedForBus.Add(ch);
                StartMove(ch, MoveTarget.Bus, -1, bus.CurrentCollectBus.DoorWorld);
                return;
            }

            if (env.Dock.TryReserveSpot(ch.ColorType, out var idx, out var world, out var rot))
            {
                dockRotByIndex[idx] = rot;
                StartMove(ch, MoveTarget.Dock, idx, world);
            }
        }

        void OnBusArrived(BusType t)
        {
            if (bus == null || env?.Dock == null) { ResolveServices(); if (bus == null || env?.Dock == null) return; }
            var b = bus.CurrentCollectBus; if (b == null) return;

            int seats = SeatsToFill();
            if (seats <= 0) return;

            foreach (var dockIndex in new List<int>(env.Dock.OccupiedIndicesWithColor(t.ToGridType())))
            {
                if (seats <= 0) break;
                var chosen = FindDockedAt(dockIndex);
                if (chosen == null) continue;

                if (!reservedForBus.Contains(chosen))
                {
                    reservedForBus.Add(chosen);
                    seats--;
                }

                FreeDockIndex(dockIndex);
                StartMove(chosen, MoveTarget.Bus, -1, b.DoorWorld);
            }
        }

        void OnBusFilledOrDeparted()
        {
            if (reservedForBus.Count == 0) return;
            var leftovers = new List<CharacterController>(reservedForBus);
            reservedForBus.Clear();

            foreach (var ch in leftovers)
            {
                if (ch == null) continue;
                if (ch.transform.GetComponentInParent<BusController>() != null) continue;

                if (env?.Dock != null && env.Dock.TryReserveSpot(ch.ColorType, out var idx, out var world, out var rot))
                {
                    dockRotByIndex[idx] = rot;
                    StartMove(ch, MoveTarget.Dock, idx, world);
                }
            }
        }

        IEnumerator MoveRoutine(CharacterController ch, MoveJob job, Vector3 worldTarget)
        {
            if (ch == null || tileService?.Map == null) yield break;

            ch.IsMoving = true;
            ch.PlayRun();

            var start = ch.CurrentCell;
            if (!TryPathToFrontRow(start, out var path)) { Abort(ch); yield break; }
            if (path != null && path.Count > 1) yield return MoveAlongPath(ch, path, start);

            if (tileService?.Map == null) { Abort(ch); yield break; }
            tileService.SetOccupant(ch.CurrentCell, null);

            var dockRot = Quaternion.identity;
            if (job.Target == MoveTarget.Dock && job.DockIndex >= 0 && dockRotByIndex.TryGetValue(job.DockIndex, out var r)) dockRot = r;

            yield return MoveToTarget(ch, job, worldTarget, dockRot);
            if (job.Target == MoveTarget.Dock && job.IsDocked) yield break;

            var boarded = (job.Target == MoveTarget.Bus && bus != null) && bus.TryBoard(ch);
            if (boarded) reservedForBus.Remove(ch);
            else
            {
                if (env?.Dock != null && env.Dock.TryReserveSpot(ch.ColorType, out var idx, out var world, out var rot2))
                {
                    dockRotByIndex[idx] = rot2;
                    StartMove(ch, MoveTarget.Dock, idx, world);
                    running.Remove(ch);
                    yield break;
                }
                persistentOutlinedCharacters.Remove(ch);
                ch.SetOutline(false);
                ch.PlayIdle();
                jobs.Remove(ch);
            }

            running.Remove(ch);
            ch.IsMoving = false;
        }

        IEnumerator MoveAlongPath(CharacterController ch, List<Vector2Int> path, Vector2Int start)
        {
            for (int i = 1; i < path.Count; i++)
            {
                if (tileService?.Map == null) yield break;

                var from = (i == 1) ? start : path[i - 1];
                var to = path[i];

                var a = tileService.CellToWorldCenter(from);
                var b = tileService.CellToWorldCenter(to);

                if (tileService.InBounds(from) && tileService.InBounds(to))
                {
                    tileService.MoveOccupant(from, to);
                    ch.CurrentCell = to;
                }

                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime * moveSpeed;
                    var pos = Vector3.Lerp(a, b, t);
                    ApplyMove(ch, pos, b - a);
                    yield return null;
                }
            }
        }

        IEnumerator MoveToTarget(CharacterController ch, MoveJob job, Vector3 worldTarget, Quaternion dockRot)
        {
            var goal = worldTarget;
            var epsSq = dockSnapDistance * dockSnapDistance;

            while (true)
            {
                var cur = ch.transform.position;
                var step = moveSpeed * Time.deltaTime;
                var next = Vector3.MoveTowards(cur, goal, step);
                ApplyMove(ch, next, next - cur);

                var b = bus?.CurrentCollectBus;
                if (job.Target == MoveTarget.Dock && b != null && ch.ColorType == b.BusType.ToGridType())
                {
                    if (SeatsToFill() > 0 && !reservedForBus.Contains(ch))
                    {
                        if (job.DockIndex >= 0) { FreeDockIndex(job.DockIndex); job.DockIndex = -1; }
                        reservedForBus.Add(ch);
                        job.Target = MoveTarget.Bus;
                        goal = b.DoorWorld;
                    }
                }

                if (job.Target == MoveTarget.Dock)
                {
                    var aa = next; aa.y = 0f;
                    var bb = goal; bb.y = 0f;
                    if ((aa - bb).sqrMagnitude <= epsSq)
                    {
                        SnapToDock(ch, job, goal, dockRot);
                        yield break;
                    }
                }

                if (next == goal) break;
                yield return null;
            }

            if (job.Target == MoveTarget.Dock) SnapToDock(ch, job, goal, dockRot);
        }

        static void ApplyMove(CharacterController ch, Vector3 pos, Vector3 vel)
        {
            ch.transform.position = pos;
            vel.y = 0f;
            if (vel.sqrMagnitude > 0.0001f)
            {
                var look = Quaternion.LookRotation(vel.normalized, Vector3.up);
                ch.transform.rotation = Quaternion.Slerp(ch.transform.rotation, look, Time.deltaTime * 10f);
            }
        }

        void SnapToDock(CharacterController ch, MoveJob job, Vector3 posEnd, Quaternion rot)
        {
            posEnd.y = ch.transform.position.y;
            ch.transform.SetPositionAndRotation(posEnd, rot);
            job.IsDocked = true;
            ch.IsMoving = false;
            persistentOutlinedCharacters.Add(ch);
            ch.SetOutline(true);
            ch.PlayIdle();
            if (job.DockIndex >= 0) dockedByIndex[job.DockIndex] = ch;
            running.Remove(ch);
        }

        void Abort(CharacterController ch)
        {
            SafeIdle(ch);
            persistentOutlinedCharacters.Remove(ch);
            if (ch != null) ch.SetOutline(false);
            jobs.Remove(ch);
            running.Remove(ch);
        }

        void RefreshClickableOutlines()
        {
            outlineBuffer.Clear();
            if (tileService?.Map == null)
            {
                ClearClickableOutlines();
                return;
            }

            foreach (var ch in tileService.Occupants)
            {
                if (ch == null) continue;

                bool shouldOutline = CanBeClicked(ch);
                if (!shouldOutline) continue;

                ch.SetOutline(true);
                outlineBuffer.Add(ch);
            }

            foreach (var ch in persistentOutlinedCharacters)
            {
                if (ch == null) continue;
                ch.SetOutline(true);
                outlineBuffer.Add(ch);
            }

            foreach (var ch in outlinedCharacters)
            {
                if (ch == null) continue;
                if (outlineBuffer.Contains(ch)) continue;
                ch.SetOutline(false);
            }

            outlinedCharacters.Clear();
            foreach (var ch in outlineBuffer)
                outlinedCharacters.Add(ch);
        }

        void ClearClickableOutlines()
        {
            foreach (var ch in outlinedCharacters)
            {
                if (ch == null) continue;
                ch.SetOutline(false);
            }

            outlinedCharacters.Clear();
            outlineBuffer.Clear();
        }

        void ClearAllOutlines()
        {
            ClearClickableOutlines();

            foreach (var ch in persistentOutlinedCharacters)
            {
                if (ch == null) continue;
                ch.SetOutline(false);
            }

            persistentOutlinedCharacters.Clear();
        }
    }
}
