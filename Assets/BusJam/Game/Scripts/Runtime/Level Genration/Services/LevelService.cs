using Core.Runtime.Utilities;
using Core.ServiceLocator;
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

        private TileService tileService;
        private EnvironmentController env;

        private int currentLevelIndex = -1;
        public int CurrentLevelIndex => currentLevelIndex;

        private readonly CompositeDisposable uiDisposables = new CompositeDisposable();

#if UNITY_EDITOR
        public LevelData DebugLevelData { get => debugLevelData; set => debugLevelData = value; }
        public bool AutoLoadDebugOnStart { get => autoLoadDebugOnStart; set => autoLoadDebugOnStart = value; }
#endif

        private void Awake()
        {
            tileService = ServiceLocator.Instance ?.GetService<TileService>(gameObject);
            if (tileService && database && tileData)
                tileService.Initialize(database, tileData);


            SpawnEnvironment();
        }

        private void OnEnable()
        {
            uiDisposables.Clear();

            MessageBroker.Default.Receive<NextLevelEvent>()
                .Subscribe(_ =>
                {
                    if (database == null || database.Levels == null || database.Levels.Length == 0) return;
                    var count = database.Levels.Length;
                    var next = (CurrentLevelIndex + 1) % count;
                    LoadLevelFromDatabaseIndex(next);
                })
                .AddTo(uiDisposables);

            MessageBroker.Default.Receive<RestartLevelEvent>()
                .Subscribe(_ =>
                {
                    if (database == null || database.Levels == null || database.Levels.Length == 0) return;
                    var idx = Mathf.Clamp(CurrentLevelIndex, 0, database.Levels.Length - 1);
                    LoadLevelFromDatabaseIndex(idx);
                })
                .AddTo(uiDisposables);
        }

        private void OnDisable() => uiDisposables.Clear();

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
            ServiceLocator.Instance?.RegisterSceneService(typeof(EnvironmentController), env, env.gameObject.scene);
        }

        public void LoadFromLevelData(LevelData data)
        {
            if (!data || !tileService) return;

            if (!tileService.IsInitialized && database && tileData)
                tileService.Initialize(database, tileData);

            if (database != null)
            {
                int idx = database.GetIndex(data);
                if (idx >= 0) currentLevelIndex = idx;
            }

            var grid = tileService.BuildGridFromLevelData(data);
            tileService.GenerateTileMap(grid);

            MessageBroker.Default.Publish(new LevelLoadedEvent(data));
        }

        public void LoadLevelFromDatabaseIndex(int index)
        {
            if (!database || database.Levels == null || database.Levels.Length == 0) return;

            var count = database.Levels.Length;
            var wrapped = ((index % count) + count) % count;

            currentLevelIndex = wrapped;
            var data = database.GetLevel(wrapped);
            LoadFromLevelData(data);
        }
    }
}
