using System.Collections;
using System.Collections.Generic;
using Core.ServiceLocator;
using Core.Runtime.Utilities;
using UniRx;
using UnityEngine;
using Game.Runtime.Level;
using Game.Runtime.EnviromentSystem;
using Game.Runtime.Bus;
using Game.Runtime.Gameplay;
using Game.Runtime.Actor;
using Game.Runtime.Extensions;
using CharacterController = Game.Runtime.Actor.CharacterController;

namespace Game.Runtime.Movement
{
    public class MovementService : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 3f;

        TileController tile;
        EnvironmentController env;
        BusService bus;

        readonly Dictionary<CharacterController, Coroutine> running = new Dictionary<CharacterController, Coroutine>();
        readonly Dictionary<CharacterController, MoveJob> jobs = new Dictionary<CharacterController, MoveJob>();

        void Awake()
        {
            var sl = ServiceLocator.Instance;
            tile = sl.GetService<TileController>(gameObject);
            env = sl.GetService<EnvironmentController>(gameObject);
            bus = sl.GetService<BusService>(gameObject);

            MessageBroker.Default.Receive<CharacterClickedEvent>()
                .Subscribe(e => OnCharacterClicked(e.Character))
                .AddTo(this);

            MessageBroker.Default.Receive<BusArrivedEvent>()
                .Subscribe(e => OnBusArrived(e.BusType))
                .AddTo(this);
        }

        bool IsClickable(CharacterController cc)
        {
            if (cc == null || cc.IsMoving) return false;
            if (jobs.TryGetValue(cc, out var j) && j.Target == MoveTarget.Dock && j.IsDocked) return false;
            return true;
        }

        void OnCharacterClicked(CharacterController cc)
        {
            if (cc == null) return;

            if (tile == null || env == null || env.Dock == null)
            {
                DebugManager.Log("[Movement] Servis/Env/Dock eksik", DebugManager.MessageType.Warning, cc);
                return;
            }

            if (!IsClickable(cc)) return;

            if (!CanMoveNow(cc))
            {
                DebugManager.Log("[Movement] Önü kapalı, hareket edemez", DebugManager.MessageType.Log, cc);
                return;
            }

            var collecting = bus != null ? bus.CurrentCollectBus : null;
            var canBoardNow = collecting != null &&
                              collecting.RemainingCapacity > 0 &&
                              cc.ColorType == collecting.BusType.ToGridType();

            if (canBoardNow)
            {
                ReserveReleaseIfAny(cc);
                StartMoveTo(cc, MoveTarget.Bus, -1, collecting.DoorWorld);
                return;
            }

            if (env.Dock.TryReserveSpot(cc.ColorType, out var idx, out var world))
            {
                StartMoveTo(cc, MoveTarget.Dock, idx, world);
                return;
            }

            DebugManager.Log("[Movement] Dock dolu, slot bulunamadı", DebugManager.MessageType.Log, cc);
        }

        void OnBusArrived(BusType busType)
        {
            if (bus == null || env == null || env.Dock == null) return;
            var collecting = bus.CurrentCollectBus;
            if (collecting == null) return;

            var want = busType.ToGridType();
            var cap = collecting.RemainingCapacity;
            if (cap <= 0) return;

            var boardedWillGo = 0;

            // 1) Dock’ta bekleyenlerden (index sırası ile)
            foreach (var idx in env.Dock.OccupiedIndicesWithColor(want))
            {
                if (boardedWillGo >= cap) break;

                CharacterController chosen = null;
                foreach (var kv in jobs)
                {
                    var j = kv.Value;
                    if (j.Target == MoveTarget.Dock && j.IsDocked && j.DockIndex == idx)
                    {
                        chosen = kv.Key; break;
                    }
                }
                if (chosen == null) continue;

                env.Dock.FreeSpot(idx);
                var door = collecting.DoorWorld;
                StartMoveTo(chosen, MoveTarget.Bus, -1, door);
                boardedWillGo++;
            }

            if (boardedWillGo >= cap) return;

            // 2) Dock’a gidiyor olanlardan (henüz docklamamış) – aynı renk
            foreach (var kv in jobs)
            {
                if (boardedWillGo >= cap) break;

                var cc = kv.Key;
                var j = kv.Value;
                if (j.Target != MoveTarget.Dock || j.IsDocked) continue;
                if (cc.ColorType != want) continue;

                if (j.DockIndex >= 0) env.Dock.FreeSpot(j.DockIndex);
                StartMoveTo(cc, MoveTarget.Bus, -1, collecting.DoorWorld);
                boardedWillGo++;
            }
        }

        void StartMoveTo(CharacterController cc, MoveTarget target, int dockIndex, Vector3 world)
        {
            if (running.TryGetValue(cc, out var co)) { StopCoroutine(co); running.Remove(cc); }

            if (!jobs.TryGetValue(cc, out var job)) jobs[cc] = job = new MoveJob();
            job.Target = target;
            job.DockIndex = dockIndex;
            job.IsDocked = false;

            running[cc] = StartCoroutine(MoveRoutine(cc, job, world));
        }

        Vector2Int GetFrontCellForColumn(int x)
        {
            for (int y = tile.MapHeight - 1; y >= 0; y--)
            {
                var c = new Vector2Int(x, y);
                if (tile.IsTile(c)) return c;
            }
            return new Vector2Int(x, 0);
        }

        bool CanMoveNow(CharacterController cc)
        {
            var c = cc.CurrentCell;
            for (int y = c.y + 1; y < tile.MapHeight; y++)
            {
                var test = new Vector2Int(c.x, y);
                if (!tile.IsTile(test)) return false;        // boşluk = engel
                if (tile.IsCellOccupied(test)) return false; // karakter varsa engel
            }
            return true;
        }

        IEnumerator MoveRoutine(CharacterController cc, MoveJob job, Vector3 worldTarget)
        {
            cc.IsMoving = true;
            cc.PlayRun();

            // Faz A: Grid üstünde ön sıraya kadar BFS
            var front = GetFrontCellForColumn(cc.CurrentCell.x);
            var start = cc.CurrentCell;

            List<Vector2Int> path = null;
            if (start != front)
            {
                bool Walkable(Vector2Int c) =>
                    tile.InBounds(c) && tile.IsTile(c) && (!tile.IsCellOccupied(c) || c == start);

                HashSet<Vector2Int> explored;
                Pathfinder.BFS(start, front, tile.MapWidth, tile.MapHeight, Walkable, out path, out explored);
            }

            if (path != null && path.Count > 1)
            {
                for (int i = 1; i < path.Count; i++)
                {
                    var from = (i == 1) ? start : path[i - 1];
                    var to = path[i];

                    var a = tile.CellToWorldCenter(from);
                    var b = tile.CellToWorldCenter(to);

                    tile.MoveOccupant(from, to);
                    cc.CurrentCell = to;

                    float t = 0f;
                    while (t < 1f)
                    {
                        t += Time.deltaTime * moveSpeed;
                        cc.transform.position = Vector3.Lerp(a, b, t);
                        yield return null;
                    }
                }
            }

            // Grid’i terk ediyoruz
            tile.SetOccupant(cc.CurrentCell, null);

            // Faz B: Ön sıradan world hedefine
            var posStart = cc.transform.position;
            var posEnd = worldTarget;
            float duration = Mathf.Max(0.01f, Vector3.Distance(posStart, posEnd) / moveSpeed);
            float el = 0f;

            while (el < duration)
            {
                el += Time.deltaTime;
                cc.transform.position = Vector3.Lerp(posStart, posEnd, el / duration);

                // Yolda iken, dock hedefliyorsa ve doğru bus geldiyse retarget
                var collecting = bus != null ? bus.CurrentCollectBus : null;
                if (job.Target == MoveTarget.Dock &&
                    collecting != null &&
                    collecting.RemainingCapacity > 0 &&
                    cc.ColorType == collecting.BusType.ToGridType())
                {
                    if (job.DockIndex >= 0 && env != null && env.Dock != null)
                    {
                        env.Dock.FreeSpot(job.DockIndex);
                        job.DockIndex = -1;
                    }
                    job.Target = MoveTarget.Bus;

                    posStart = cc.transform.position;
                    posEnd = collecting.DoorWorld;
                    duration = Mathf.Max(0.01f, Vector3.Distance(posStart, posEnd) / moveSpeed);
                    el = 0f;
                }

                yield return null;
            }

            var boarded = false;
            if (job.Target == MoveTarget.Bus && bus != null)
                boarded = bus.TryBoard(cc);

            if (!boarded)
            {
                if (job.Target == MoveTarget.Dock)
                {
                    job.IsDocked = true;
                    cc.PlayIdle(); // dock’ta bekler
                }
                else
                {
                    cc.PlayIdle();
                    jobs.Remove(cc);
                }
            }
            else
            {
                jobs.Remove(cc);
            }

            running.Remove(cc);
            cc.IsMoving = false;
        }

        void ReserveReleaseIfAny(CharacterController cc)
        {
            if (jobs.TryGetValue(cc, out var job) && job.DockIndex >= 0 && env != null && env.Dock != null)
            {
                env.Dock.FreeSpot(job.DockIndex);
                job.DockIndex = -1;
            }
        }
    }
}
