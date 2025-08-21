using Core.Runtime.Utilities;
using Game.Runtime.EnviromentSystem;
using Game.Runtime.Gameplay;
using System.Collections.Generic;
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

        private TileController tileController;
        private EnvironmentController env;

#if UNITY_EDITOR
        public LevelData DebugLevelData { get => debugLevelData; set => debugLevelData = value; }
        public bool AutoLoadDebugOnStart { get => autoLoadDebugOnStart; set => autoLoadDebugOnStart = value; }
#endif

        private void Awake()
        {
            tileController = GetComponentInChildren<TileController>(); 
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

            var grid = tileController.BuildGridFromLevelData(data);
            tileController.GenerateTileMap(grid);

            MessageBroker.Default.Publish(new LevelLoadedEvent(data));
        }

        public void LoadLevelFromDatabaseIndex(int index)
        {
            if (!database) return;
            var data = database.GetLevel(index);
            LoadFromLevelData(data);
        }
    }
}
