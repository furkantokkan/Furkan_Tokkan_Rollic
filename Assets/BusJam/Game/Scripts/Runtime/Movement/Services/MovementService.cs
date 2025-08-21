using System.Collections;
using System.Collections.Generic;
using Core.ServiceLocator;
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

        TileService _tileService;
        EnvironmentController environment;
        BusService busService;

        readonly Dictionary<CharacterController, Coroutine> runningCoroutines = new();
        readonly Dictionary<CharacterController, MoveJob> jobs = new();
        readonly HashSet<CharacterController> assignedPassengers = new();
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
                _tileService = sl.GetService<TileService>(gameObject);
                environment = sl.GetService<EnvironmentController>(gameObject);
                busService = sl.GetService<BusService>(gameObject);
            }
            if (_tileService == null) _tileService = FindObjectOfType<TileService>(true);
            if (environment == null) environment = FindObjectOfType<EnvironmentController>(true);
            if (busService == null) busService = FindObjectOfType<BusService>(true);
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
            if (_tileService == null || _tileService.Map == null) { ResolveServices(); if (_tileService == null || _tileService.Map == null) return; }

            if (environment == null || environment.Dock == null)
            {
                ResolveServices();
                if (environment == null || environment.Dock == null) return;
            }

            if (!IsClickable(character)) return;
            if (!HasPathToFrontRow(character.CurrentCell)) return;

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
            if (busService == null || environment == null || environment.Dock == null) { ResolveServices(); if (busService == null || environment == null || environment.Dock == null) return; }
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
            if (_tileService == null || _tileService.Map == null) return -1;
            if (_tileService.FrontRowY >= 0) return _tileService.FrontRowY;

            int front = -1;
            for (int y = 0; y < _tileService.MapHeight; y++)
            {
                for (int x = 0; x < _tileService.MapWidth; x++)
                {
                    if (_tileService.IsTile(new Vector2Int(x, y))) { front = y; break; }
                }
            }
            return front;
        }

        bool HasPathToFrontRow(Vector2Int start)
        {
            return TryFindPathToFrontRow(start, out _);
        }

        bool TryFindPathToFrontRow(Vector2Int start, out List<Vector2Int> path)
        {
            path = null;
            if (_tileService == null || _tileService.Map == null) return false;
            int frontY = GetFrontRowY();
            if (frontY < 0) return false;

            var q = new Queue<Vector2Int>();
            var prev = new Dictionary<Vector2Int, Vector2Int>();
            var visited = new HashSet<Vector2Int>();

            bool Walkable(Vector2Int c) =>
                _tileService.InBounds(c) &&
                _tileService.IsTile(c) &&
                (!_tileService.IsCellOccupied(c) || c == start);

            q.Enqueue(start);
            visited.Add(start);

            Vector2Int? target = null;

            while (q.Count > 0)
            {
                var cur = q.Dequeue();

                if (cur.y == frontY && Walkable(cur))
                {
                    target = cur;
                    break;
                }

                var nb = new[]
                {
                    new Vector2Int(cur.x+1, cur.y),
                    new Vector2Int(cur.x-1, cur.y),
                    new Vector2Int(cur.x,   cur.y+1),
                    new Vector2Int(cur.x,   cur.y-1),
                };

                foreach (var n in nb)
                {
                    if (!Walkable(n) || visited.Contains(n)) continue;
                    visited.Add(n);
                    prev[n] = cur;
                    q.Enqueue(n);
                }
            }

            if (!target.HasValue) return false;

            var list = new List<Vector2Int>();
            var t = target.Value;
            list.Add(t);
            while (prev.TryGetValue(t, out var p))
            {
                list.Add(p);
                t = p;
            }
            list.Reverse();
            path = list;
            return path.Count > 0;
        }

        IEnumerator MoveRoutine(CharacterController character, MoveJob job, Vector3 worldTarget)
        {
            if (character == null) yield break;

            character.IsMoving = true;
            character.PlayRun();

            if (_tileService == null || _tileService.Map == null) { Abort(character); yield break; }

            var start = character.CurrentCell;

            List<Vector2Int> path = null;
            if (!TryFindPathToFrontRow(start, out path)) { Abort(character); yield break; }

            if (path != null && path.Count > 1)
            {
                for (int i = 1; i < path.Count; i++)
                {
                    if (_tileService == null || _tileService.Map == null) { Abort(character); yield break; }

                    var from = (i == 1) ? start : path[i - 1];
                    var to = path[i];

                    var a = _tileService.CellToWorldCenter(from);
                    var b = _tileService.CellToWorldCenter(to);

                    if (_tileService.InBounds(from) && _tileService.InBounds(to))
                    {
                        _tileService.MoveOccupant(from, to);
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

            if (_tileService == null || _tileService.Map == null) { Abort(character); yield break; }
            _tileService.SetOccupant(character.CurrentCell, null);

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
