using System;
using System.Collections.Generic;
using UnityEngine;

namespace Core.Runtime.Utilities
{
    public static class Pathfinder
    {
        private static readonly Vector2Int[] Neigh = {
            new Vector2Int( 1, 0), new Vector2Int(-1, 0),
            new Vector2Int( 0, 1), new Vector2Int( 0,-1),
        };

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
            var came = new Dictionary<Vector2Int, Vector2Int>();
            var visited = new bool[width, height];

            q.Enqueue(start);
            visited[start.x, start.y] = true;

            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                explored.Add(cur);

                if (cur == goal)
                {
                    path = Reconstruct(came, start, goal);
                    return true;
                }

                for (int i = 0; i < Neigh.Length; i++)
                {
                    var nxt = cur + Neigh[i];
                    if (!InBounds(nxt, width, height)) continue;
                    if (visited[nxt.x, nxt.y]) continue;
                    if (!walkable(nxt) && nxt != goal) continue;

                    visited[nxt.x, nxt.y] = true;
                    came[nxt] = cur;
                    q.Enqueue(nxt);
                }
            }

            return false;
        }

        private static bool InBounds(Vector2Int c, int w, int h) =>
            c.x >= 0 && c.y >= 0 && c.x < w && c.y < h;

        private static List<Vector2Int> Reconstruct(
            Dictionary<Vector2Int, Vector2Int> came,
            Vector2Int start, Vector2Int goal)
        {
            var list = new List<Vector2Int>();
            var cur = goal;
            list.Add(cur);
            while (cur != start)
            {
                cur = came[cur];
                list.Add(cur);
            }
            list.Reverse();
            return list;
        }
    }
}
