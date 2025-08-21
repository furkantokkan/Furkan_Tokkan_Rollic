using Core.ServiceLocator;
using Game.Runtime.EnviromentSystem;
using Game.Runtime.Gameplay;
using Sirenix.OdinInspector;
using UniRx;
using UnityEngine;

namespace Game.Runtime.Level
{
    public sealed class LevelService : MonoBehaviour
    {
        private const string PREFS_CURRENT_LEVEL = "level.current_index";
        private const int DEFAULT_LEVEL_INDEX = 0;

        [Header("References")]
        [SerializeField] private LevelDatabase database;
        [SerializeField] private TileData tileData;
        [SerializeField] private EnvironmentSkinsDatabase environmentSkinsDatabase;

        [Header("Debug")]
        [SerializeField] private LevelData debugLevelData;
        [SerializeField] private bool autoLoadDebugOnStart = false;

        private TileService tileService;
        private EnvironmentController env;

        private readonly CompositeDisposable disposables = new CompositeDisposable();

        private int currentLevelIndex = -1;
        public int CurrentLevelIndex => currentLevelIndex;

#if UNITY_EDITOR
        public LevelData DebugLevelData { get => debugLevelData; set => debugLevelData = value; }
        public bool AutoLoadDebugOnStart { get => autoLoadDebugOnStart; set => autoLoadDebugOnStart = value; }
#endif

        private void Awake()
        {
            ResolveTileService();
            if (tileService && database && tileData)
                tileService.Initialize(database, tileData);
            SpawnEnvironment();
        }

        private void Start()
        {
#if UNITY_EDITOR
            if (autoLoadDebugOnStart && debugLevelData != null)
            {
                LoadFromLevelData(debugLevelData);
                return;
            }
#endif
            int saved = PlayerPrefs.GetInt(PREFS_CURRENT_LEVEL, DEFAULT_LEVEL_INDEX);
            LoadLevelFromDatabaseIndex(saved);
        }

        private void OnEnable()
        {
            MessageBroker.Default.Receive<NextLevelEvent>()
                .Subscribe(_ =>
                {
                    if (database == null || database.Levels == null || database.Levels.Length == 0) return;
                    var next = CurrentLevelIndex + 1;
                    if (next >= database.Levels.Length) next = 0;
                    ClearBoard();
                    LoadLevelFromDatabaseIndex(next);
                })
                .AddTo(disposables);

            MessageBroker.Default.Receive<RestartLevelEvent>()
                .Subscribe(_ =>
                {
                    if (database == null || database.Levels == null || database.Levels.Length == 0) return;
                    var idx = Mathf.Clamp(CurrentLevelIndex, 0, database.Levels.Length - 1);
                    ClearBoard();
                    LoadLevelFromDatabaseIndex(idx);
                })
                .AddTo(disposables);
        }

        private void OnDisable()
        {
            disposables.Clear();
        }

        private void OnDestroy()
        {
            disposables.Dispose();
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause) PlayerPrefs.Save();
        }

        private void OnApplicationQuit()
        {
            PlayerPrefs.Save();
        }


#if UNITY_EDITOR
        [Button("Next Level", ButtonSizes.Large), GUIColor(0.3f, 0.8f, 1f)]
        public void Debug_NextLevel()
        {
            if (database == null || database.Levels == null || database.Levels.Length == 0) return;
            var next = CurrentLevelIndex + 1;
            if (next >= database.Levels.Length) next = 0;
            LoadLevelFromDatabaseIndex(next);
        }

        [Button("Reset Save", ButtonSizes.Large), GUIColor(1f, 0.4f, 0.4f)]
        public void Debug_ResetSave()
        {
            PlayerPrefs.SetInt(PREFS_CURRENT_LEVEL, DEFAULT_LEVEL_INDEX);
            PlayerPrefs.Save();
            LoadLevelFromDatabaseIndex(DEFAULT_LEVEL_INDEX);
        }
#endif


        private void ResolveTileService()
        {
            if (tileService != null) return;
            var sl = ServiceLocator.Instance;
            if (sl != null) tileService = sl.GetService<TileService>(gameObject);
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
            ServiceLocator.Instance.RegisterSceneService(typeof(EnvironmentController), env, gameObject.scene);
        }

        private void ClearBoard()
        {
            ResolveTileService();
            if (tileService != null) tileService.ClearAll();
        }

        public void LoadFromLevelData(LevelData data)
        {
            if (!data) return;
            ResolveTileService();
            if (!tileService) return;

            if (!tileService.IsInitialized && database && tileData)
                tileService.Initialize(database, tileData);

            if (database != null)
            {
                int idx = database.GetIndex(data);
                if (idx >= 0)
                {
                    currentLevelIndex = idx;
#if UNITY_EDITOR
                    if (data != debugLevelData)
                        SaveCurrentLevelIndex();
#else
                    SaveCurrentLevelIndex();
#endif
                }
            }

            ClearBoard();
            GridType[,] map = tileService.BuildGridFromLevelData(data);
            tileService.GenerateTileMap(map);
            MessageBroker.Default.Publish(new LevelLoadedEvent(data));
        }

        public void LoadLevelFromDatabaseIndex(int index)
        {
            if (!database) return;
            var data = database.GetLevel(index);
            currentLevelIndex = index;
            SaveCurrentLevelIndex();
            LoadFromLevelData(data);
        }

        private void SaveCurrentLevelIndex()
        {
            if (currentLevelIndex < 0) return;
            PlayerPrefs.SetInt(PREFS_CURRENT_LEVEL, currentLevelIndex);
            PlayerPrefs.Save();
        }
    }
}
