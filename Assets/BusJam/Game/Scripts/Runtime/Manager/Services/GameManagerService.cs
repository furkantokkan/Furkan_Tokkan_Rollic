using Core.Runtime.Utilities;
using Core.ServiceLocator;
using Game.Runtime.Bus; 
using Game.Runtime.Gameplay;
using Game.Runtime.Inputs;
using Game.Runtime.Level;
using Game.Runtime.Save;
using System;
using Game.Runtime.EnviromentSystem;
using UniRx;
using UnityEngine;

namespace Game.Runtime.Managers
{
    public class GameManagerService : MonoBehaviour
    {
        private bool isRunning;
        private bool startedOnce;
        private readonly CompositeDisposable disposables = new CompositeDisposable();

        private float elapsed;
        private float timeLimitSec = 100f;

        public bool IsRunning => isRunning;
        public float Elapsed => elapsed;
        public float TimeLimit => timeLimitSec;
        public float Remaining => Mathf.Max(0f, timeLimitSec - elapsed);

        private LevelService levelService;

        void ResolveLevelService()
        {
            if (levelService != null) return;
            var sl = ServiceLocator.Instance;
            if (sl != null) levelService = sl.GetService<LevelService>(gameObject);
            if (levelService == null) levelService = FindObjectOfType<LevelService>(true);
        }

        private void OnEnable()
        {
            disposables.Clear();
            ResolveLevelService();

            MessageBroker.Default.Receive<UserTapEvent>()
                .Where(_ => !isRunning && !startedOnce)
                .Subscribe(_ => StartGame())
                .AddTo(disposables);

            MessageBroker.Default.Receive<BusFilledEvent>()
                .Where(_ => isRunning)
                .Delay(TimeSpan.FromSeconds(2))
                .Where(_ => isRunning)
                .Subscribe(_ => MessageBroker.Default.Publish(new WinEvent()))
                .AddTo(disposables);

            MessageBroker.Default.Receive<DockFullEvent>()
                .Where(_ => isRunning)
                .Delay(TimeSpan.FromSeconds(2))
                .Where(_ => isRunning)
                .Subscribe(_ => MessageBroker.Default.Publish(new LoseEvent()))
                .AddTo(disposables);

            MessageBroker.Default.Receive<LoseEvent>()
                .Subscribe(_ => LoseGame()).AddTo(disposables);

            MessageBroker.Default.Receive<WinEvent>()
                .Subscribe(_ => WinGame()).AddTo(disposables);

            MessageBroker.Default.Receive<LevelLoadedEvent>()
                .Subscribe(e =>
                {
                    isRunning = false;
                    startedOnce = false;

                    timeLimitSec = e.Data != null ? Mathf.Max(0f, e.Data.TimeLimit) : 0f;

                    if (SaveManager.IsLoaded.Value)
                    {
                        var prog = SaveManager.GetSave<LevelProgressSave>("progress");
                        ResolveLevelService();
                        if (prog != null && levelService != null &&
                            prog.hasInProgress && prog.lastLevelIndex == levelService.CurrentLevelIndex)
                        {
                            elapsed = Mathf.Clamp(prog.elapsedSeconds, 0f, timeLimitSec > 0 ? timeLimitSec : float.MaxValue);
                        }
                        else elapsed = 0f;
                    }
                    else elapsed = 0f;
                })
                .AddTo(disposables);

            Observable.EveryUpdate()
                .Where(_ => isRunning)
                .Subscribe(_ =>
                {
                    elapsed += Time.deltaTime;
                    if (timeLimitSec > 0f && elapsed >= timeLimitSec)
                        MessageBroker.Default.Publish(new LoseEvent());
                })
                .AddTo(disposables);

            Observable.Interval(TimeSpan.FromSeconds(0.5))
                .Where(_ => isRunning && SaveManager.IsLoaded.Value)
                .Subscribe(_ =>
                {
                    var prog = SaveManager.GetSave<LevelProgressSave>("progress");
                    if (prog == null) return;

                    ResolveLevelService();
                    if (levelService != null)
                    {
                        prog.lastLevelIndex = levelService.CurrentLevelIndex;
                        prog.hasInProgress = true;
                        prog.elapsedSeconds = elapsed;

                        if (levelService.TryGetCurrentMap(out var map))
                            prog.SaveGrid(levelService.CurrentLevelIndex, map);

                        SaveManager.MarkDirty();
                    }
                })
                .AddTo(disposables);
        }

        private void OnDisable() => disposables.Clear();

        public void StartGame()
        {
            if (isRunning) return;
            isRunning = true;
            startedOnce = true;
            MessageBroker.Default.Publish(new StartEvent());
        }

        public void WinGame()
        {
            if (!isRunning) return;
            isRunning = false;

            if (SaveManager.IsLoaded.Value)
            {
                var prog = SaveManager.GetSave<LevelProgressSave>("progress");
                ResolveLevelService();
                if (prog != null && levelService != null)
                {
                    prog.ClearInProgress();
                    prog.lastLevelIndex = Mathf.Max(0, levelService.CurrentLevelIndex + 1);
                    SaveManager.MarkDirty();
                }
            }
        }

        public void LoseGame()
        {
            if (!isRunning) return;
            isRunning = false;

            if (SaveManager.IsLoaded.Value)
            {
                var prog = SaveManager.GetSave<LevelProgressSave>("progress");
                ResolveLevelService();
                if (prog != null && levelService != null)
                {
                    prog.lastLevelIndex = levelService.CurrentLevelIndex;
                    SaveManager.MarkDirty();
                }
            }
        }
    }
}
