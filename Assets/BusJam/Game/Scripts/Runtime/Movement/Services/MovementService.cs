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
        EnvironmentController environment;
        BusService busService;

        readonly Dictionary<CharacterController, Coroutine> runningCoroutines = new();
        readonly Dictionary<CharacterController, MoveJob> jobs = new();
        readonly HashSet<CharacterController> assignedPassengers = new();

        readonly Dictionary<int, CharacterController> dockedByIndex = new();
        readonly Dictionary<int, Quaternion> dockRotByIndex = new();

        readonly CompositeDisposable cd = new CompositeDisposable();

        void Awake()
        {
            ResolveServices();

            MessageBroker.Default.Receive<CharacterClickedEvent>()
                .Subscribe(e => OnCharacterClicked(e.Character))
                .AddTo(cd);

            MessageBroker.Default.Receive<BusArrivedEvent>()
                .Subscribe(e => OnBusArrived(e.BusType))
                .AddTo(cd);

            MessageBroker.Default.Receive<BusFilledEvent>()
                .Subscribe(_ => OnBusFilledOrDeparted())
                .AddTo(cd);

            MessageBroker.Default.Receive<BusDepartedEvent>()
                .Subscribe(_ => OnBusFilledOrDeparted())
                .AddTo(cd);

            MessageBroker.Default.Receive<NextLevelEvent>()
                .Subscribe(_ => HardReset())
                .AddTo(cd);

            MessageBroker.Default.Receive<RestartLevelEvent>()
                .Subscribe(_ => HardReset())
                .AddTo(cd);

            MessageBroker.Default.Receive<LevelLoadedEvent>()
                .Subscribe(_ =>
                {
                    ResolveServices();
                    HardReset();
                })
                .AddTo(cd);
        }

        void OnDisable()
        {
            HardReset();
            cd.Clear();
        }

        void ResolveServices()
        {
            var sl = ServiceLocator.Instance;
            if (sl != null)
            {
                tileService = sl.GetService<TileService>(gameObject);
                environment = sl.GetService<EnvironmentController>(gameObject);
                busService = sl.GetService<BusService>(gameObject);
            }
        }

        void HardReset()
        {
            foreach (var kv in runningCoroutines)
                if (kv.Value != null) StopCoroutine(kv.Value);
            runningCoroutines.Clear();

            foreach (var kv in jobs)
            {
                var ch = kv.Key;
                if (ch != null)
                {
                    ch.IsMoving = false;
                    ch.PlayIdle();
                }
            }
            jobs.Clear();
            assignedPassengers.Clear();
            dockedByIndex.Clear();
            dockRotByIndex.Clear();

            if (environment != null && environment.Dock != null)
                environment.Dock.ResetAll();
        }

        bool IsClickable(CharacterController character)
        {
            if (character == null || character.IsMoving) return false;
            if (jobs.TryGetValue(character, out var job) && job.Target == MoveTarget.Dock) return false;
            return true;
        }

        bool CanReserveSeatForCurrentBus(CharacterController character)
        {
            var bus = busService != null ? busService.CurrentCollectBus : null;
            if (bus == null) return false;
            if (character.ColorType != bus.BusType.ToGridType()) return false;
            if (assignedPassengers.Contains(character)) return false;

            var seatsToFill = bus.Capacity - bus.Filled - assignedPassengers.Count;
            return seatsToFill > 0;
        }

        void OnCharacterClicked(CharacterController character)
        {
            if (character == null) return;
            if (tileService == null || tileService.Map == null) { ResolveServices(); if (tileService == null || tileService.Map == null) return; }
            if (environment == null || environment.Dock == null) { ResolveServices(); if (environment == null || environment.Dock == null) return; }

            if (!IsClickable(character)) return;
            if (!CanReachFrontRow(character.CurrentCell)) return;

            if (CanReserveSeatForCurrentBus(character))
            {
                assignedPassengers.Add(character);
                var door = busService.CurrentCollectBus.DoorWorld;
                StartMoveTo(character, MoveTarget.Bus, -1, door);
                return;
            }

            if (environment.Dock.TryReserveSpot(character.ColorType, out var dockIndex, out var dockWorld, out var dockRot))
            {
                dockRotByIndex[dockIndex] = dockRot;
                StartMoveTo(character, MoveTarget.Dock, dockIndex, dockWorld);
            }
        }

        void OnBusArrived(BusType busType)
        {
            if (busService == null || environment == null || environment.Dock == null) { ResolveServices(); if (busService == null || environment == null || environment.Dock == null) return; }
            var bus = busService.CurrentCollectBus;
            if (bus == null) return;

            var want = busType.ToGridType();
            var seatsToFill = bus.Capacity - bus.Filled - assignedPassengers.Count;
            if (seatsToFill <= 0) return;

            var indices = new List<int>(environment.Dock.OccupiedIndicesWithColor(want));
            foreach (var dockIndex in indices)
            {
                if (seatsToFill <= 0) break;

                CharacterController chosen = null;
                dockedByIndex.TryGetValue(dockIndex, out chosen);
                if (chosen == null)
                {
                    foreach (var kv in jobs)
                    {
                        var job = kv.Value;
                        if (job.Target == MoveTarget.Dock && job.IsDocked && job.DockIndex == dockIndex)
                        { chosen = kv.Key; break; }
                    }
                }
                if (chosen == null) continue;

                if (!assignedPassengers.Contains(chosen))
                {
                    assignedPassengers.Add(chosen);
                    seatsToFill--;
                }

                dockedByIndex.Remove(dockIndex);
                dockRotByIndex.Remove(dockIndex);
                environment.Dock.FreeSpot(dockIndex);
                StartMoveTo(chosen, MoveTarget.Bus, -1, bus.DoorWorld);
            }
        }

        void OnBusFilledOrDeparted()
        {
            if (assignedPassengers.Count == 0) return;
            var leftovers = new List<CharacterController>(assignedPassengers);
            assignedPassengers.Clear();

            foreach (var character in leftovers)
            {
                if (character == null) continue;
                if (character.transform.GetComponentInParent<BusController>() != null) continue;

                if (environment != null && environment.Dock != null &&
                    environment.Dock.TryReserveSpot(character.ColorType, out var idx, out var world, out var rot))
                {
                    dockRotByIndex[idx] = rot;
                    StartMoveTo(character, MoveTarget.Dock, idx, world);
                }
            }
        }

        void StartMoveTo(CharacterController character, MoveTarget target, int dockIndex, Vector3 world)
        {
            if (character == null) return;

            if (runningCoroutines.TryGetValue(character, out var co)) { if (co != null) StopCoroutine(co); runningCoroutines.Remove(character); }

            if (!jobs.TryGetValue(character, out var job)) jobs[character] = job = new MoveJob();
            job.Target = target;
            job.DockIndex = dockIndex;
            job.IsDocked = false;

            var c = StartCoroutine(MoveRoutine(character, job, world));
            runningCoroutines[character] = c;
        }

        int GetFrontRowY()
        {
            if (tileService == null || tileService.Map == null) return -1;
            if (tileService.FrontRowY >= 0) return tileService.FrontRowY;

            int front = -1;
            for (int y = 0; y < tileService.MapHeight; y++)
            {
                for (int x = 0; x < tileService.MapWidth; x++)
                    if (tileService.IsTile(new Vector2Int(x, y))) { front = y; break; }
            }
            return front;
        }

        bool CanReachFrontRow(Vector2Int start)
        {
            if (tileService == null || tileService.Map == null) return false;
            int frontY = GetFrontRowY(); if (frontY < 0) return false;

            bool Walkable(Vector2Int c) =>
                tileService.InBounds(c) &&
                tileService.IsTile(c) &&
                (!tileService.IsCellOccupied(c) || c == start);

            return Pathfinder.HasPath(
                start,
                c => c.y == frontY && Walkable(c),
                Pathfinder.Neighbors4,
                Walkable
            );
        }

        bool TryBuildPathToFrontRow(Vector2Int start, out List<Vector2Int> path)
        {
            path = null;
            if (tileService == null || tileService.Map == null) return false;
            int frontY = GetFrontRowY(); if (frontY < 0) return false;

            bool Walkable(Vector2Int c) =>
                tileService.InBounds(c) &&
                tileService.IsTile(c) &&
                (!tileService.IsCellOccupied(c) || c == start);

            return Pathfinder.TryBFS(
                start,
                c => c.y == frontY && Walkable(c),
                Pathfinder.Neighbors4,
                Walkable,
                out path
            );
        }

        IEnumerator MoveRoutine(CharacterController character, MoveJob job, Vector3 worldTarget)
        {
            if (character == null) yield break;

            character.IsMoving = true;
            character.PlayRun();

            if (tileService == null || tileService.Map == null) { Abort(character); yield break; }

            var start = character.CurrentCell;

            if (!TryBuildPathToFrontRow(start, out var path)) { Abort(character); yield break; }

            if (path != null && path.Count > 1)
            {
                for (int i = 1; i < path.Count; i++)
                {
                    if (tileService == null || tileService.Map == null) { Abort(character); yield break; }

                    var from = (i == 1) ? start : path[i - 1];
                    var to = path[i];

                    var a = tileService.CellToWorldCenter(from);
                    var b = tileService.CellToWorldCenter(to);

                    if (tileService.InBounds(from) && tileService.InBounds(to))
                    {
                        tileService.MoveOccupant(from, to);
                        character.CurrentCell = to;
                    }

                    float t = 0f;
                    while (t < 1f)
                    {
                        t += Time.deltaTime * moveSpeed;
                        var pos = Vector3.Lerp(a, b, t);
                        character.transform.position = pos;

                        var dir = (b - a);
                        dir.y = 0f;
                        if (dir.sqrMagnitude > 0.0001f)
                        {
                            var targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                            character.transform.rotation = Quaternion.Slerp(character.transform.rotation, targetRot, Time.deltaTime * lookTurnSpeed);
                        }

                        yield return null;
                    }
                }
            }

            if (tileService == null || tileService.Map == null) { Abort(character); yield break; }
            tileService.SetOccupant(character.CurrentCell, null);

            var posEnd = worldTarget;
            var epsSq = dockSnapDistance * dockSnapDistance;

            while (true)
            {
                var cur = character.transform.position;
                var step = moveSpeed * Time.deltaTime;
                var next = Vector3.MoveTowards(cur, posEnd, step);
                character.transform.position = next;

                var vel = next - cur; vel.y = 0f;
                if (vel.sqrMagnitude > 0.0001f)
                {
                    var targetRot = Quaternion.LookRotation(vel.normalized, Vector3.up);
                    character.transform.rotation = Quaternion.Slerp(character.transform.rotation, targetRot, Time.deltaTime * lookTurnSpeed);
                }

                var bus = busService != null ? busService.CurrentCollectBus : null;
                if (job.Target == MoveTarget.Dock && bus != null)
                {
                    if (character.ColorType == bus.BusType.ToGridType())
                    {
                        var seatsToFill = bus.Capacity - bus.Filled - assignedPassengers.Count;
                        if (seatsToFill > 0 && !assignedPassengers.Contains(character))
                        {
                            if (job.DockIndex >= 0 && environment != null && environment.Dock != null)
                            {
                                dockedByIndex.Remove(job.DockIndex);
                                dockRotByIndex.Remove(job.DockIndex);
                                environment.Dock.FreeSpot(job.DockIndex);
                                job.DockIndex = -1;
                            }

                            assignedPassengers.Add(character);
                            job.Target = MoveTarget.Bus;

                            posEnd = bus.DoorWorld;
                        }
                    }
                }

                if (job.Target == MoveTarget.Dock)
                {
                    var a = next; a.y = 0f;
                    var b = posEnd; b.y = 0f;
                    if ((a - b).sqrMagnitude <= epsSq)
                    {
                        SnapToDock(character, job, posEnd);
                        yield break;
                    }
                }

                if (next == posEnd) break;
                yield return null;
            }

            if (job.Target == MoveTarget.Dock)
            {
                SnapToDock(character, job, posEnd);
                yield break;
            }

            var boarded = false;
            if (job.Target == MoveTarget.Bus && busService != null)
            {
                boarded = busService.TryBoard(character);
                if (boarded) assignedPassengers.Remove(character);
            }

            if (!boarded)
            {
                if (job.Target == MoveTarget.Dock)
                {
                    job.IsDocked = true;
                    character.PlayIdle();
                }
                else
                {
                    if (environment != null && environment.Dock != null &&
                        environment.Dock.TryReserveSpot(character.ColorType, out var idx, out var world, out var rot))
                    {
                        dockRotByIndex[idx] = rot;
                        StartMoveTo(character, MoveTarget.Dock, idx, world);
                        runningCoroutines.Remove(character);
                        yield break;
                    }
                    character.PlayIdle();
                    jobs.Remove(character);
                }
            }
            else
            {
                jobs.Remove(character);
            }

            runningCoroutines.Remove(character);
            character.IsMoving = false;
        }

        void SnapToDock(CharacterController character, MoveJob job, Vector3 posEnd)
        {
            posEnd.y = character.transform.position.y;
            var rot = Quaternion.Euler(0f, 0f, 0f);
            if (job.DockIndex >= 0 && dockRotByIndex.TryGetValue(job.DockIndex, out var r)) rot = r;

            character.transform.SetPositionAndRotation(posEnd, rot);
            job.IsDocked = true;
            character.IsMoving = false;
            character.PlayIdle();

            if (job.DockIndex >= 0)
                dockedByIndex[job.DockIndex] = character;

            runningCoroutines.Remove(character);
        }

        void Abort(CharacterController c)
        {
            if (c == null) return;
            c.IsMoving = false;
            c.PlayIdle();
            jobs.Remove(c);
            runningCoroutines.Remove(c);
        }
    }
}
