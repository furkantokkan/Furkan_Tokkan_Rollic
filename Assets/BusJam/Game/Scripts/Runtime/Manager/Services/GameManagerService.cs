using Game.Runtime.Bus; // BusFilledEvent
using Game.Runtime.Gameplay;
using Game.Runtime.Inputs;
using System;
using Game.Runtime.EnviromentSystem;
using Game.Runtime.Level;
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

        private void OnEnable()
        {
            disposables.Clear();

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

            // Son durumlar
            MessageBroker.Default.Receive<LoseEvent>()
                .Subscribe(_ => LoseGame()).AddTo(disposables);

            MessageBroker.Default.Receive<WinEvent>()
                .Subscribe(_ => WinGame()).AddTo(disposables);

            MessageBroker.Default.Receive<LevelLoadedEvent>()
                .Subscribe(e =>
                {
                    isRunning = false;
                    startedOnce = false;
                    elapsed = 0f;
                    if (e.Data != null) timeLimitSec = Mathf.Max(0f, e.Data.TimeLimit);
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
        }

        private void OnDisable() => disposables.Clear();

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
