using System.Collections.Generic;
using UnityEngine;
using Core;
using Core.Runtime.Utilities;
using Core.ServiceLocator;
using Sirenix.OdinInspector;

namespace Game.Runtime.Level
{
    public class LevelService : MonoBehaviour, ILevelService
    {
        [Header("Production")] [SerializeField]
        private LevelDatabase database;

        [Header("Debug")] [SerializeField] private LevelData debugLevelData;
        [SerializeField] private bool autoLoadDebugOnStart = false;

        private TileController tileController;

        private GridType[,] grid;
        private int width;
        private int height;

        private List<Vector2Int> lastPath;
        private HashSet<Vector2Int> lastExplored;

        public GridType[,] CurrentGrid => grid;
        public int Width => width;
        public int Height => height;

        private void Awake()
        {
            ResolveTileController();
        }

        private void Start()
        {
            if (autoLoadDebugOnStart && debugLevelData != null)
                LoadFromLevelData(debugLevelData);
        }

#if UNITY_EDITOR
        [Button("Load Active Level")]
        private void LoadActiveLevel()
        {
            if (database == null || database.Levels == null || database.Levels.Length == 0) return;
            LoadFromLevelData(database.Levels[0]);
        }

        [Button("Load Debug Level")]
        private void LoadDebugLevel()
        {
            if (debugLevelData == null) return;
            LoadFromLevelData(debugLevelData);
        }

        [Button("Clear Debug Level")]
        private void ClearRenderedLevel()
        {
            grid = null;
            width = 0;
            height = 0;
            lastPath = null;
            lastExplored = null;

            ResolveTileController();
            if (tileController != null)
                tileController.GenerateTileMap(new GridType[0, 0]);
        }
#endif
        public void LoadFromLevelData(LevelData data)
        {
            if (data == null) return;

            ResolveTileController();
            if (tileController == null) return;

            grid = tileController.BuildGridFromLevelData(data, out width, out height);
            tileController.GenerateTileMap(grid);
        }

        public void LoadLevelFromDatabaseIndex(int index)
        {
            if (database == null) return;
            var data = database.GetLevel(index);
            LoadFromLevelData(data);
        }

        public bool TryGetPathOnTiles(Vector2Int start, Vector2Int goal, out List<Vector2Int> path)
        {
            bool Walkable(Vector2Int c) => grid[c.x, c.y] == GridType.Tile;
            var ok = Pathfinder.BFS(start, goal, width, height, Walkable, out path, out lastExplored);
            lastPath = ok ? path : null;
            return ok;
        }

        public bool IsCharacterClickable(Vector2Int characterCell, Vector2Int goalCell)
        {
            if (!InBounds(characterCell) || !InBounds(goalCell)) return false;
            if (grid[goalCell.x, goalCell.y] != GridType.Tile) return false;
            List<Vector2Int> p;
            return TryGetPathOnTiles(characterCell, goalCell, out p);
        }

        public Vector2Int WorldToCell(Vector3 worldPos) =>
            tileController != null ? tileController.WorldToCell(worldPos) : Vector2Int.zero;

        public Vector3 CellToWorldCenter(Vector2Int cell) =>
            tileController != null ? tileController.CellToWorldCenter(cell) : Vector3.zero;

        public Vector2 CellSizeXZ => tileController != null ? tileController.CellSizeXZ : Vector2.one;

        private bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < width && c.y < height;

        private void ResolveTileController()
        {
            if (ServiceLocator.Instance != null)
            {
                var svc = ServiceLocator.Instance.GetService<TileController>(gameObject);
                if (svc != null)
                {
                    tileController = svc;
                    return;
                }
            }

            var found = FindObjectOfType<TileController>(true);
            if (found != null)
                tileController = found;
        }
    }
}