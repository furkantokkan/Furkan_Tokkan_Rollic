using Core.ServiceLocator;
using Game.Runtime.EnviromentSystem;
using Game.Runtime.Gameplay;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Runtime.Level
{
    public class LevelService : MonoBehaviour
    {
        [Header("Production")]
        [SerializeField] private LevelDatabase database;
        [SerializeField] private EnvironmentSkinsDatabase environmentSkinsDatabase;

        [Header("Debug")]
        [SerializeField] private LevelData debugLevelData;
        [SerializeField] private bool autoLoadDebugOnStart = false;

        private TileController tileController;

        private GridType[,] grid;
        private int width;
        private int height;

        private List<Vector2Int> lastPath;
        private HashSet<Vector2Int> lastExplored;

        private EnvironmentController environmentController;

        public GridType[,] CurrentGrid => grid;
        public int Width => width;
        public int Height => height;

        void Start()
        {
            SpawnEnvironmentAtZero();

            if (autoLoadDebugOnStart && debugLevelData != null)
                LoadFromLevelData(debugLevelData);
        }

#if UNITY_EDITOR
        [Button("Load Active Level")]
        void LoadActiveLevel()
        {
            if (database == null || database.Levels == null || database.Levels.Length == 0) return;
            LoadFromLevelData(database.Levels[0]);
        }

        [Button("Load Debug Level")]
        void LoadDebugLevel()
        {
            if (debugLevelData == null) return;
            LoadFromLevelData(debugLevelData);
        }

        [Button("Clear Debug Level")]
        void ClearRenderedLevel()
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

        public Vector2Int WorldToCell(Vector3 worldPos) =>
            tileController != null ? tileController.WorldToCell(worldPos) : Vector2Int.zero;

        public Vector3 CellToWorldCenter(Vector2Int cell) =>
            tileController != null ? tileController.CellToWorldCenter(cell) : Vector3.zero;

        public Vector2 CellSizeXZ => tileController != null ? tileController.CellSizeXZ : Vector2.one;

        void ResolveTileController()
        {
            tileController = ServiceLocator.Instance.GetService<TileController>(gameObject);
        }

        void SpawnEnvironmentAtZero()
        {
            if (environmentController != null) return;
            if (environmentSkinsDatabase == null ||
                environmentSkinsDatabase.environmentSkins == null ||
                environmentSkinsDatabase.environmentSkins.Count == 0) return;

            var skin = environmentSkinsDatabase.environmentSkins[0];
            if (skin == null || skin.EnvironmentPrefab == null) return;

            var go = Instantiate(skin.EnvironmentPrefab, Vector3.zero, Quaternion.identity);
            environmentController = go.GetComponent<EnvironmentController>();

            if (environmentController != null)
            {
                ServiceLocator.Instance.RegisterSceneService(
                    typeof(EnvironmentController),
                    environmentController,
                    SceneManager.GetActiveScene());
            }
        }
    }
}
