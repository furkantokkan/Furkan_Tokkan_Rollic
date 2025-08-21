using System;
using System.Collections.Generic;
using UnityEngine;

namespace Core.Runtime.Utilities
{
    public static class Pathfinder
    {
        private static readonly Vector2Int[] Neigh =
        {
            new Vector2Int( 1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int( 0, 1),
            new Vector2Int( 0,-1),
        };

        public static IEnumerable<Vector2Int> Neighbors4(Vector2Int c)
        {
            yield return c + new Vector2Int(1, 0);
            yield return c + new Vector2Int(-1, 0);
            yield return c + new Vector2Int(0, 1);
            yield return c + new Vector2Int(0, -1);
        }

        public static bool HasPath(
            Vector2Int start,
            Func<Vector2Int, bool> isGoal,
            Func<Vector2Int, IEnumerable<Vector2Int>> neighbors,
            Func<Vector2Int, bool> walkable)
        {
            return TryBFS(start, isGoal, neighbors, walkable, out _);
        }

        public static bool TryBFS(
            Vector2Int start,
            Func<Vector2Int, bool> isGoal,
            Func<Vector2Int, IEnumerable<Vector2Int>> neighbors,
            Func<Vector2Int, bool> walkable,
            out List<Vector2Int> path)
        {
            path = null;
            var q = new Queue<Vector2Int>();
            var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            var visited = new HashSet<Vector2Int>();

            q.Enqueue(start);
            visited.Add(start);

            while (q.Count > 0)
            {
                var cur = q.Dequeue();

                if (isGoal(cur))
                {
                    path = Reconstruct(cameFrom, start, cur);
                    return true;
                }

                foreach (var nxt in neighbors(cur))
                {
                    if (visited.Contains(nxt)) continue;
                    if (!walkable(nxt) && !isGoal(nxt)) continue;

                    visited.Add(nxt);
                    cameFrom[nxt] = cur;
                    q.Enqueue(nxt);
                }
            }

            return false;
        }

        public static bool BFS(
            Vector2Int start,
            Vector2Int goal,
            int width,
            int height,
            Func<Vector2Int, bool> walkable,
            out List<Vector2Int> path,
            out HashSet<Vector2Int> explored)
        {
            path = null;
            explored = new HashSet<Vector2Int>();

            if (!InBounds(start, width, height) || !InBounds(goal, width, height))
                return false;

            var q = new Queue<Vector2Int>();
            var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            var visited = new bool[width, height];

            q.Enqueue(start);
            visited[start.x, start.y] = true;

            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                explored.Add(cur);

                if (cur == goal)
                {
                    path = Reconstruct(cameFrom, start, goal);
                    return true;
                }

                for (int i = 0; i < Neigh.Length; i++)
                {
                    var nxt = cur + Neigh[i];
                    if (!InBounds(nxt, width, height)) continue;
                    if (visited[nxt.x, nxt.y]) continue;
                    if (!walkable(nxt) && nxt != goal) continue;

                    visited[nxt.x, nxt.y] = true;
                    cameFrom[nxt] = cur;
                    q.Enqueue(nxt);
                }
            }

            return false;
        }

        public static bool BFS(
            Vector2Int start,
            IEnumerable<Vector2Int> goals,
            int width,
            int height,
            Func<Vector2Int, bool> walkable,
            out List<Vector2Int> path,
            out HashSet<Vector2Int> explored,
            out Vector2Int reachedGoal)
        {
            path = null;
            explored = new HashSet<Vector2Int>();
            reachedGoal = default;

            var goalSet = new HashSet<Vector2Int>(goals ?? Array.Empty<Vector2Int>());
            if (!InBounds(start, width, height) || goalSet.Count == 0)
                return false;

            var q = new Queue<Vector2Int>();
            var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            var visited = new bool[width, height];

            q.Enqueue(start);
            visited[start.x, start.y] = true;

            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                explored.Add(cur);

                if (goalSet.Contains(cur))
                {
                    reachedGoal = cur;
                    path = Reconstruct(cameFrom, start, cur);
                    return true;
                }

                for (int i = 0; i < Neigh.Length; i++)
                {
                    var nxt = cur + Neigh[i];
                    if (!InBounds(nxt, width, height)) continue;
                    if (visited[nxt.x, nxt.y]) continue;
                    if (!walkable(nxt) && !goalSet.Contains(nxt)) continue;

                    visited[nxt.x, nxt.y] = true;
                    cameFrom[nxt] = cur;
                    q.Enqueue(nxt);
                }
            }

            return false;
        }

        public static bool BFSPredicate(
            Vector2Int start,
            int width,
            int height,
            Func<Vector2Int, bool> walkable,
            Func<Vector2Int, bool> isGoal,
            out List<Vector2Int> path,
            out HashSet<Vector2Int> explored)
        {
            path = null;
            explored = new HashSet<Vector2Int>();
            if (!InBounds(start, width, height)) return false;

            var q = new Queue<Vector2Int>();
            var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            var visited = new bool[width, height];

            q.Enqueue(start);
            visited[start.x, start.y] = true;

            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                explored.Add(cur);

                if (isGoal(cur))
                {
                    path = Reconstruct(cameFrom, start, cur);
                    return true;
                }

                for (int i = 0; i < Neigh.Length; i++)
                {
                    var nxt = cur + Neigh[i];
                    if (!InBounds(nxt, width, height)) continue;
                    if (visited[nxt.x, nxt.y]) continue;
                    if (!walkable(nxt) && !isGoal(nxt)) continue;

                    visited[nxt.x, nxt.y] = true;
                    cameFrom[nxt] = cur;
                    q.Enqueue(nxt);
                }
            }

            return false;
        }

        static bool InBounds(Vector2Int c, int w, int h) =>
            c.x >= 0 && c.y >= 0 && c.x < w && c.y < h;

        static List<Vector2Int> Reconstruct(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int start, Vector2Int goal)
        {
            var list = new List<Vector2Int>();
            var cur = goal;
            list.Add(cur);
            while (cur != start)
            {
                cur = cameFrom[cur];
                list.Add(cur);
            }
            list.Reverse();
            return list;
        }
    }
}
