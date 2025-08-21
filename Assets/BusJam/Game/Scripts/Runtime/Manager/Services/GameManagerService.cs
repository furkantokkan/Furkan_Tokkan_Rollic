using Core.Runtime.Utilities;
using Core.ServiceLocator;
using Game.Runtime.Bus;
using Game.Runtime.EnviromentSystem;
using Game.Runtime.Gameplay;
using Game.Runtime.Inputs;
using Game.Runtime.Level;
using Game.Runtime.Save;
using System;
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

        private void OnEnable()
        {
            disposables.Clear();
            ResolveLevelService();

            MessageBroker.Default.Receive<LevelLoadedEvent>()
                .Subscribe(e =>
                {
                    isRunning = false;
                    startedOnce = false;
                    elapsed = 0f;
                    timeLimitSec = (e.Data != null && e.Data.TimeLimit > 0f) ? e.Data.TimeLimit : 0f;
                })
                .AddTo(disposables);

            MessageBroker.Default.Receive<UserTapEvent>()
                .Where(_ => !isRunning && !startedOnce)
                .Subscribe(_ => StartGame())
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

            MessageBroker.Default.Receive<BusFinishEvent>()
                .Where(_ => isRunning)
                .Delay(System.TimeSpan.FromSeconds(2))
                .Where(_ => isRunning)
                .Subscribe(_ => MessageBroker.Default.Publish(new WinEvent()))
                .AddTo(disposables);

            MessageBroker.Default.Receive<DockFullEvent>()
                .Where(_ => isRunning)
                .Delay(System.TimeSpan.FromSeconds(2))
                .Where(_ => isRunning)
                .Subscribe(_ => MessageBroker.Default.Publish(new LoseEvent()))
                .AddTo(disposables);

            MessageBroker.Default.Receive<LoseEvent>()
                .Subscribe(_ => LoseGame()).AddTo(disposables);

            MessageBroker.Default.Receive<WinEvent>()
                .Subscribe(_ => WinGame()).AddTo(disposables);
        }


        private void OnDisable() => disposables.Clear();

        void ResolveLevelService()
        {
            if (levelService != null) return;
            var sl = ServiceLocator.Instance;
            if (sl != null) levelService = sl.GetService<LevelService>(gameObject);
            if (levelService == null) levelService = FindObjectOfType<LevelService>(true);
        }

        public void StartGame()
        {
            if (isRunning) return;
            isRunning = true;
            startedOnce = true;
            elapsed = 0f;
            MessageBroker.Default.Publish(new StartEvent());
        }

        public void WinGame()
        {
            if (!isRunning) return;
            isRunning = false;
        }

        public void LoseGame()
        {
            if (!isRunning) return;
            isRunning = false;
        }
    }
}
