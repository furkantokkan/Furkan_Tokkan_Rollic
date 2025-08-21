using System;
using System.Collections.Generic;
using Core.Runtime.Utilities;
using Game.Runtime.Gameplay;

namespace Game.Runtime.Save
{
    [Serializable]
    public class LevelProgressSave : ISaveObject
    {
        public int lastLevelIndex = 0;

        public bool hasInProgress = false;

        public float elapsedSeconds = 0f;

        [Serializable]
        public struct Cell { public int x, y, t; }          
        [Serializable]
        public class GridSnapshot
        {
            public int w, h;
            public List<Cell> cells = new List<Cell>();
        }

        public Dictionary<int, GridSnapshot> grids = new Dictionary<int, GridSnapshot>();

        public void OnBeforeSave() { }
        public void OnAfterLoad() { }

        public void SaveGrid(int levelIndex, GridType[,] grid)
        {
            if (grid == null) return;
            int w = grid.GetLength(0), h = grid.GetLength(1);
            var snap = new GridSnapshot { w = w, h = h, cells = new List<Cell>(w * h) };

            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    var t = grid[x, y];
                    if (t == GridType.Empty) continue; // sadece dolularý yaz
                    snap.cells.Add(new Cell { x = x, y = y, t = (int)t });
                }

            grids[levelIndex] = snap;
        }

        public bool TryLoadGrid(int levelIndex, out GridType[,] map)
        {
            map = null;
            if (!grids.TryGetValue(levelIndex, out var snap)) return false;

            map = new GridType[snap.w, snap.h];
            // default already Empty
            foreach (var c in snap.cells)
            {
                if (c.x >= 0 && c.x < snap.w && c.y >= 0 && c.y < snap.h)
                    map[c.x, c.y] = (GridType)c.t;
            }
            return true;
        }

        public void ClearGrid(int levelIndex) => grids.Remove(levelIndex);
        public void ClearInProgress()
        {
            hasInProgress = false;
            elapsedSeconds = 0f;
        }
    }
}
