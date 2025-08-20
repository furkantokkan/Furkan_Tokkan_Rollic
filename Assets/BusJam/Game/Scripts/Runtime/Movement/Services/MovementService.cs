using System.Collections;
using System.Collections.Generic;
using Core.Runtime.Utilities;
using Core.ServiceLocator;
using Game.Runtime.Actor;
using Game.Runtime.Bus;
using Game.Runtime.EnviromentSystem;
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

        TileController tileController;
        EnvironmentController environment;
        BusService busService;

        readonly Dictionary<CharacterController, Coroutine> runningCoroutines = new Dictionary<CharacterController, Coroutine>();
        readonly Dictionary<CharacterController, MoveJob> jobs = new Dictionary<CharacterController, MoveJob>();
        readonly HashSet<CharacterController> assignedPassengers = new HashSet<CharacterController>();

        void Awake()
        {
            var sl = ServiceLocator.Instance;
            tileController = sl.GetService<TileController>(gameObject);
            environment = sl.GetService<EnvironmentController>(gameObject);
            busService = sl.GetService<BusService>(gameObject);

            MessageBroker.Default.Receive<CharacterClickedEvent>()
                .Subscribe(e => OnCharacterClicked(e.Character))
                .AddTo(this);

            MessageBroker.Default.Receive<BusArrivedEvent>()
                .Subscribe(e => OnBusArrived(e.BusType))
                .AddTo(this);

            MessageBroker.Default.Receive<BusFilledEvent>()
                .Subscribe(_ => OnBusFilledOrDeparted())
                .AddTo(this);

            MessageBroker.Default.Receive<BusDepartedEvent>()
                .Subscribe(_ => OnBusFilledOrDeparted())
                .AddTo(this);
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
            if (tileController == null) return;

            if (environment == null || environment.Dock == null)
            {
                environment = ServiceLocator.Instance.GetService<EnvironmentController>(gameObject);
                if (environment == null || environment.Dock == null) return;
            }

            if (!IsClickable(character)) return;

            if (!CanLeaveColumn(character))
            {
                DebugManager.Log("[Movement] Blocked in column", DebugManager.MessageType.Log, character);
                return;
            }

            if (CanReserveSeatForCurrentBus(character))
            {
                assignedPassengers.Add(character);
                var door = busService.CurrentCollectBus.DoorWorld;
                StartMoveTo(character, MoveTarget.Bus, -1, door);
                return;
            }

            if (environment.Dock.TryReserveSpot(character.ColorType, out var dockIndex, out var dockWorld))
            {
                StartMoveTo(character, MoveTarget.Dock, dockIndex, dockWorld);
            }
        }

        void OnBusArrived(BusType busType)
        {
            if (busService == null || environment == null || environment.Dock == null) return;
            var bus = busService.CurrentCollectBus;
            if (bus == null) return;

            var want = busType.ToGridType();
            var seatsToFill = bus.Capacity - bus.Filled - assignedPassengers.Count;
            if (seatsToFill <= 0) return;

            foreach (var dockIndex in environment.Dock.OccupiedIndicesWithColor(want))
            {
                if (seatsToFill <= 0) break;

                CharacterController chosen = null;
                foreach (var kv in jobs)
                {
                    var job = kv.Value;
                    if (job.Target == MoveTarget.Dock && job.IsDocked && job.DockIndex == dockIndex)
                    { chosen = kv.Key; break; }
                }
                if (chosen == null) continue;

                if (!assignedPassengers.Contains(chosen))
                {
                    assignedPassengers.Add(chosen);
                    seatsToFill--;
                }

                environment.Dock.FreeSpot(dockIndex);
                StartMoveTo(chosen, MoveTarget.Bus, -1, bus.DoorWorld);
            }
        }

        void OnBusFilledOrDeparted()
        {
            if (assignedPassengers.Count == 0) return;
            var bus = busService != null ? busService.CurrentCollectBus : null;

            var leftovers = new List<CharacterController>(assignedPassengers);
            assignedPassengers.Clear();

            foreach (var character in leftovers)
            {
                if (character == null) continue;
                if (character.transform.GetComponentInParent<BusController>() != null) continue;

                if (environment != null && environment.Dock != null &&
                    environment.Dock.TryReserveSpot(character.ColorType, out var idx, out var world))
                {
                    StartMoveTo(character, MoveTarget.Dock, idx, world);
                }
            }
        }

        void StartMoveTo(CharacterController character, MoveTarget target, int dockIndex, Vector3 world)
        {
            if (runningCoroutines.TryGetValue(character, out var co)) { StopCoroutine(co); runningCoroutines.Remove(character); }

            if (!jobs.TryGetValue(character, out var job)) jobs[character] = job = new MoveJob();
            job.Target = target;
            job.DockIndex = dockIndex;
            job.IsDocked = false;

            runningCoroutines[character] = StartCoroutine(MoveRoutine(character, job, world));
        }

        Vector2Int GetFrontCellForColumn(int x)
        {
            for (int y = tileController.MapHeight - 1; y >= 0; y--)
            {
                var c = new Vector2Int(x, y);
                if (tileController.IsTile(c)) return c;
            }
            return new Vector2Int(x, 0);
        }

        bool CanLeaveColumn(CharacterController character)
        {
            var c = character.CurrentCell;
            var front = GetFrontCellForColumn(c.x);
            if (c.y >= front.y) return true;

            for (int y = c.y + 1; y <= front.y; y++)
            {
                var test = new Vector2Int(c.x, y);
                if (!tileController.IsTile(test)) return false;
                if (tileController.IsCellOccupied(test)) return false;
            }
            return true;
        }

        IEnumerator MoveRoutine(CharacterController character, MoveJob job, Vector3 worldTarget)
        {
            character.IsMoving = true;
            character.PlayRun();

            var front = GetFrontCellForColumn(character.CurrentCell.x);
            var start = character.CurrentCell;

            List<Vector2Int> path = null;
            if (start != front)
            {
                bool Walkable(Vector2Int c) =>
                    tileController.InBounds(c) && tileController.IsTile(c) && (!tileController.IsCellOccupied(c) || c == start);

                HashSet<Vector2Int> explored;
                Pathfinder.BFS(start, front, tileController.MapWidth, tileController.MapHeight, Walkable, out path, out explored);
            }

            if (path != null && path.Count > 1)
            {
                for (int i = 1; i < path.Count; i++)
                {
                    var from = (i == 1) ? start : path[i - 1];
                    var to = path[i];

                    var a = tileController.CellToWorldCenter(from);
                    var b = tileController.CellToWorldCenter(to);

                    tileController.MoveOccupant(from, to);
                    character.CurrentCell = to;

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

            tileController.SetOccupant(character.CurrentCell, null);

            var posStart = character.transform.position;
            var posEnd = worldTarget;
            float duration = Mathf.Max(0.01f, Vector3.Distance(posStart, posEnd) / moveSpeed);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var newPos = Vector3.Lerp(posStart, posEnd, t);
                character.transform.position = newPos;

                var vel = (posEnd - posStart);
                vel.y = 0f;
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
                                environment.Dock.FreeSpot(job.DockIndex);
                                job.DockIndex = -1;
                            }

                            assignedPassengers.Add(character);
                            job.Target = MoveTarget.Bus;

                            posStart = character.transform.position;
                            posEnd = bus.DoorWorld;
                            duration = Mathf.Max(0.01f, Vector3.Distance(posStart, posEnd) / moveSpeed);
                            elapsed = 0f;
                        }
                    }
                }

                if (job.Target == MoveTarget.Dock)
                {
                    var remaining = Vector3.Distance(character.transform.position, posEnd);
                    if (remaining <= dockSnapDistance)
                    {
                        character.transform.position = posEnd;
                        character.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                        job.IsDocked = true;
                        character.IsMoving = false;
                        character.PlayIdle();
                        runningCoroutines.Remove(character);
                        yield break;
                    }
                }

                yield return null;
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
                        environment.Dock.TryReserveSpot(character.ColorType, out var idx, out var world))
                    {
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
    }
}
