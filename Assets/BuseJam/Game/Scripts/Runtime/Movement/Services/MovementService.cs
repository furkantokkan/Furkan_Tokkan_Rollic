using System.Collections;
using System.Collections.Generic;
using Core.ServiceLocator;
using Core.Runtime.Utilities;
using UniRx;
using UnityEngine;
using Game.Runtime.Level;
using Game.Runtime.Gameplay;
using Game.Runtime.Bus;
using Game.Runtime.EnviromentSystem;
using CharacterController = Game.Runtime.Actor.CharacterController;

namespace Game.Runtime.Movement
{
    public class MovementService : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 3.0f;

        TileController tile;
        EnvironmentController env;

        readonly Dictionary<CharacterController, Coroutine> running = new Dictionary<CharacterController, Coroutine>();
        readonly Dictionary<CharacterController, int> dockIndexByChar = new Dictionary<CharacterController, int>();

        bool busPresent;
        BusType busColor;

        void Awake()
        {
            var sl = ServiceLocator.Instance;

            tile = sl.GetService<TileController>(gameObject);
            env = sl.GetService<EnvironmentController>(gameObject);

            MessageBroker.Default.Receive<BusArrivedEvent>()
                .Subscribe(OnBusArrived)
                .AddTo(this);

            MessageBroker.Default.Receive<BusDepartedEvent>()
                .Subscribe(_ => busPresent = false)
                .AddTo(this);

            Observable.EveryUpdate()
                .Subscribe(_ => TickDocking())
                .AddTo(this);
        }

        void OnBusArrived(BusArrivedEvent e)
        {
            if (tile == null || env == null) return;

            busPresent = true;
            busColor = e.BusType;

            var targetWorld = tile.CellToWorldCenter(e.BoardingCell);
            var wantedGridColor = MapBusToGrid(busColor);

            var toSend = new List<CharacterController>();

            foreach (var idx in env.Dock.OccupiedIndicesWithColor(wantedGridColor))
            {
                if (toSend.Count >= 3) break;
                var world = env.Dock.GetWorldPos(idx);
                var nearest = FindNearestCharacterAtWorld(world, wantedGridColor);
                if (nearest != null && !toSend.Contains(nearest))
                {
                    toSend.Add(nearest);
                    if (dockIndexByChar.TryGetValue(nearest, out var di) && di == idx)
                    {
                        env.Dock.FreeSpot(idx);
                        dockIndexByChar.Remove(nearest);
                    }
                }
            }

            if (toSend.Count < 3)
            {
                foreach (var kv in EnumerateAllCharacters())
                {
                    if (toSend.Count >= 3) break;
                    var cc = kv.Value;
                    if (cc.ColorType == wantedGridColor && CanMoveNow(cc))
                        toSend.Add(cc);
                }
            }

            foreach (var cc in toSend)
                MoveToWorld(cc, targetWorld);
        }

        void TickDocking()
        {
            if (tile == null || env == null || env.Dock == null) return;
            if (busPresent) return;
            if (env.Dock.IsFull()) return;

            var frontMovables = new List<CharacterController>();
            foreach (var kv in EnumerateAllCharacters())
            {
                var cc = kv.Value;
                if (!cc.IsMoving && CanMoveNow(cc))
                    frontMovables.Add(cc);
            }

            for (int i = 0; i < frontMovables.Count; i++)
            {
                if (env.Dock.IsFull()) break;
                var cc = frontMovables[i];
                if (dockIndexByChar.ContainsKey(cc)) continue;

                if (env.Dock.TryReserveSpot(cc.ColorType, out var index, out var world))
                {
                    dockIndexByChar[cc] = index;
                    MoveToWorld(cc, world);
                }
            }
        }

        public bool CanMoveNow(CharacterController cc)
        {
            var c = cc.CurrentCell;
            if (c.y == 0) return true;
            for (int y = c.y - 1; y >= 0; y--)
            {
                var test = new Vector2Int(c.x, y);
                if (!tile.IsTile(test)) return false;
                if (tile.IsCellOccupied(test)) return false;
            }
            return true;
        }

        public void MoveToCell(CharacterController cc, Vector2Int goal)
        {
            if (running.TryGetValue(cc, out var co))
            {
                StopCoroutine(co);
                running.Remove(cc);
            }
            var path = FindPath(cc.CurrentCell, goal);
            if (path == null || path.Count == 0) return;

            running[cc] = StartCoroutine(FollowPath(cc, path));
        }

        public void MoveToWorld(CharacterController cc, Vector3 world)
        {
            if (running.TryGetValue(cc, out var co))
            {
                StopCoroutine(co);
                running.Remove(cc);
            }
            running[cc] = StartCoroutine(FollowWorld(cc, world));
        }

        List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal)
        {
            bool Walkable(Vector2Int c) => tile.InBounds(c) && tile.IsTile(c) && !tile.IsCellOccupied(c);
            if (!Walkable(goal)) return null;

            HashSet<Vector2Int> explored;
            List<Vector2Int> path;
            var ok = Pathfinder.BFS(start, goal, tile.MapWidth, tile.MapHeight, Walkable, out path, out explored);
            return ok ? path : null;
        }

        IEnumerator FollowPath(CharacterController cc, List<Vector2Int> path)
        {
            cc.IsMoving = true;
            cc.PlayRun();

            for (int i = 1; i < path.Count; i++)
            {
                var from = i == 1 ? cc.CurrentCell : path[i - 1];
                var to = path[i];

                var a = tile.CellToWorldCenter(from);
                var b = tile.CellToWorldCenter(to);
                tile.MoveOccupant(from, to);
                cc.CurrentCell = to;

                float t = 0;
                while (t < 1f)
                {
                    t += Time.deltaTime * moveSpeed;
                    cc.transform.position = Vector3.Lerp(a, b, t);
                    yield return null;
                }
            }

            cc.IsMoving = false;
            cc.PlayIdle();
            running.Remove(cc);
        }

        IEnumerator FollowWorld(CharacterController cc, Vector3 world)
        {
            cc.IsMoving = true;
            cc.PlayRun();

            var start = cc.transform.position;
            float dist = Vector3.Distance(start, world);
            float t = 0f;
            float dur = Mathf.Max(0.01f, dist / moveSpeed);

            tile.SetOccupant(cc.CurrentCell, null);

            while (t < dur)
            {
                t += Time.deltaTime;
                cc.transform.position = Vector3.Lerp(start, world, t / dur);
                yield return null;
            }

            cc.IsMoving = false;
            cc.PlaySit();
            running.Remove(cc);
        }

        CharacterController FindNearestCharacterAtWorld(Vector3 world, GridType color)
        {
            CharacterController best = null;
            float bestD = float.MaxValue;
            foreach (var kv in EnumerateAllCharacters())
            {
                var cc = kv.Value;
                if (cc.ColorType != color) continue;
                float d = Vector3.Distance(cc.transform.position, world);
                if (d < bestD) { bestD = d; best = cc; }
            }
            return best;
        }

        IEnumerable<KeyValuePair<Vector2Int, CharacterController>> EnumerateAllCharacters()
        {
            for (int x = 0; x < tile.MapWidth; x++)
                for (int y = 0; y < tile.MapHeight; y++)
                {
                    var c = new Vector2Int(x, y);
                    var occ = tile.GetOccupant(c);
                    if (occ != null) yield return new KeyValuePair<Vector2Int, CharacterController>(c, occ);
                }
        }

        GridType MapBusToGrid(BusType t)
        {
            switch (t)
            {
                case BusType.Blue: return GridType.Blue;
                case BusType.Green: return GridType.Green;
                case BusType.Pink: return GridType.Pink;
                case BusType.Purple: return GridType.Purple;
                case BusType.Red: return GridType.Red;
                case BusType.Teal: return GridType.Teal;
                case BusType.Yellow: return GridType.Yellow;
                default: return GridType.Blue;
            }
        }
    }
}
