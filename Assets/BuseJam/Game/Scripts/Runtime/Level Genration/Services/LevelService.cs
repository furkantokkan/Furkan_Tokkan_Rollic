using Core.Runtime.Utilities;
using Core.ServiceLocator;
using Game.Runtime.EnviromentSystem;
using Game.Runtime.Gameplay;
using System.Collections.Generic;
using UniRx;
using UnityEngine;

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
        private EnvironmentController env;

#if UNITY_EDITOR
        public LevelData DebugLevelData
        {
            get => debugLevelData;
            set => debugLevelData = value;
        }

        public bool AutoLoadDebugOnStart
        {
            get => autoLoadDebugOnStart;
            set => autoLoadDebugOnStart = value;
        }
#endif

        void Awake()
        {
            SpawnEnvironment();
        }

        void Start()
        {
#if UNITY_EDITOR
            if (autoLoadDebugOnStart && debugLevelData != null)
                LoadFromLevelData(debugLevelData);
#endif
        }
        void SpawnEnvironment()
        {
            if (environmentSkinsDatabase == null ||
                environmentSkinsDatabase.environmentSkins == null ||
                environmentSkinsDatabase.environmentSkins.Count == 0) return;

            int environmentIndex = EnvironmentSkinsDatabase.DEFAULT_ENVIROMENT_INDEX;
            var skin = environmentSkinsDatabase.environmentSkins[environmentIndex];
            if (skin == null || skin.EnvironmentPrefab == null) return;

            var go = Instantiate(skin.EnvironmentPrefab, Vector3.zero, Quaternion.identity);
            env = go.GetComponent<EnvironmentController>();

            var sl = ServiceLocator.Instance;
            if (sl != null && env != null)
                sl.RegisterSceneService(typeof(EnvironmentController), env, env.gameObject.scene);
        }
        public void LoadFromLevelData(LevelData data)
        {
            if (data == null) return;

            ResolveTileController();
            if (tileController == null) return;

            var grid = tileController.BuildGridFromLevelData(data);
            tileController.GenerateTileMap(grid);

            MessageBroker.Default.Publish(new LevelLoadedEvent(data));
        }

        public void LoadLevelFromDatabaseIndex(int index)
        {
            if (database == null) return;
            var data = database.GetLevel(index);
            LoadFromLevelData(data);
        }
        void ResolveTileController()
        {
            if (ServiceLocator.Instance != null)
            {
                var sl = ServiceLocator.Instance.GetService<TileController>(gameObject);
                if (sl != null) { tileController = sl; return; }
            }
            var found = FindObjectOfType<TileController>(true);
            if (found != null) tileController = found;
        }
    }
}
