using Core.Runtime.Utilities;
using Game.Runtime.EnviromentSystem;
using Game.Runtime.Gameplay;
using Game.Runtime.Save;
using UniRx;
using UnityEngine;

namespace Game.Runtime.Level
{
    public sealed class LevelService : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private LevelDatabase database;
        [SerializeField] private TileData tileData;
        [SerializeField] private EnvironmentSkinsDatabase environmentSkinsDatabase;

        [Header("Debug")]
        [SerializeField] private LevelData debugLevelData;
        [SerializeField] private bool autoLoadDebugOnStart = false;

        private TileService tileController;
        private EnvironmentController env;

        private int currentLevelIndex = -1;
        public int CurrentLevelIndex => currentLevelIndex;

#if UNITY_EDITOR
        public LevelData DebugLevelData { get => debugLevelData; set => debugLevelData = value; }
        public bool AutoLoadDebugOnStart { get => autoLoadDebugOnStart; set => autoLoadDebugOnStart = value; }
#endif

        private void Awake()
        {
            tileController = GetComponentInChildren<TileService>();
            if (tileController && database && tileData)
                tileController.Initialize(database, tileData);

            SpawnEnvironment();
        }

        private void Start()
        {
#if UNITY_EDITOR
            if (autoLoadDebugOnStart && debugLevelData != null)
                LoadFromLevelData(debugLevelData);
#endif
        }

        private void SpawnEnvironment()
        {
            if (environmentSkinsDatabase == null ||
                environmentSkinsDatabase.environmentSkins == null ||
                environmentSkinsDatabase.environmentSkins.Count == 0)
                return;

            int environmentIndex = EnvironmentSkinsDatabase.DEFAULT_ENVIROMENT_INDEX;
            var skin = environmentSkinsDatabase.environmentSkins[environmentIndex];
            if (skin == null || skin.EnvironmentPrefab == null) return;

            var go = Instantiate(skin.EnvironmentPrefab, Vector3.zero, Quaternion.identity);
            env = go.GetComponent<EnvironmentController>();
        }

        public void LoadFromLevelData(LevelData data)
        {
            if (!data || !tileController) return;

            if (!tileController.IsInitialized && database && tileData)
                tileController.Initialize(database, tileData);

            if (database != null)
            {
                int idx = database.GetIndex(data);
                if (idx >= 0) currentLevelIndex = idx;
            }

            GridType[,] map = tileController.BuildGridFromLevelData(data);

            if (SaveManager.IsLoaded.Value && data != debugLevelData)
            {
                var prog = SaveManager.GetSave<LevelProgressSave>("progress");
                if (prog != null && prog.hasInProgress && prog.lastLevelIndex == currentLevelIndex)
                {
                    if (prog.TryLoadGrid(currentLevelIndex, out var saved))
                        map = saved;
                }
            }

            tileController.GenerateTileMap(map);

            MessageBroker.Default.Publish(new LevelLoadedEvent(data));
        }

        public void LoadLevelFromDatabaseIndex(int index)
        {
            if (!database) return;
            var data = database.GetLevel(index);
            currentLevelIndex = index;
            LoadFromLevelData(data);
        }

        public bool TryGetCurrentMap(out GridType[,] copy)
        {
            copy = null;
            if (tileController == null || tileController.Map == null) return false;

            var src = tileController.Map;
            int w = src.GetLength(0), h = src.GetLength(1);
            copy = new GridType[w, h];
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    copy[x, y] = src[x, y];
            return true;
        }
    }
}
