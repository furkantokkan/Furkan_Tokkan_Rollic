using System;
using Game.Runtime.Bus;
using Game.Runtime.EnviromentSystem;
using Game.Runtime.Gameplay;
using Game.Runtime.Inputs;
using Game.Runtime.Level;
using UniRx;
using UnityEngine;

namespace Game.Runtime.Managers
{
    public class GameManagerService : MonoBehaviour
    {
        bool isRunning;
        bool startedOnce;

        float elapsed;
        float timeLimitSec = 100f;

        readonly CompositeDisposable disposables = new CompositeDisposable();

        public bool IsRunning => isRunning;
        public float Elapsed => elapsed;
        public float TimeLimit => timeLimitSec;
        public float Remaining => Mathf.Max(0f, timeLimitSec - elapsed);

        void OnEnable()
        {
            disposables.Clear();

            MessageBroker.Default.Receive<UserTapEvent>()
                .Where(_ => !isRunning && !startedOnce)
                .Subscribe(_ => StartGame())
                .AddTo(disposables);

            MessageBroker.Default.Receive<BusFilledEvent>()
                .Where(_ => isRunning)
                .SelectMany(_ => Observable.Timer(TimeSpan.FromSeconds(2)))
                .TakeUntil(MessageBroker.Default.Receive<LevelLoadedEvent>())
                .Where(_ => isRunning)
                .Take(1)
                .Subscribe(_ => MessageBroker.Default.Publish(new WinEvent()))
                .AddTo(disposables);

            MessageBroker.Default.Receive<DockFullEvent>()
                .Where(_ => isRunning)
                .SelectMany(_ => Observable.Timer(TimeSpan.FromSeconds(2)))
                .TakeUntil(MessageBroker.Default.Receive<LevelLoadedEvent>())
                .Where(_ => isRunning)
                .Take(1)
                .Subscribe(_ => MessageBroker.Default.Publish(new LoseEvent()))
                .AddTo(disposables);

            MessageBroker.Default.Receive<LoseEvent>()
                .Subscribe(_ => LoseGame())
                .AddTo(disposables);

            MessageBroker.Default.Receive<WinEvent>()
                .Subscribe(_ => WinGame())
                .AddTo(disposables);

            MessageBroker.Default.Receive<LevelLoadedEvent>()
                .Subscribe(e =>
                {
                    isRunning = false;
                    startedOnce = false;
                    elapsed = 0f;
                    timeLimitSec = e.Data != null ? Mathf.Max(0f, e.Data.TimeLimit) : 0f;
                })
                .AddTo(disposables);

            Observable.EveryUpdate()
                .Where(_ => isRunning && timeLimitSec > 0f)
                .Subscribe(_ =>
                {
                    elapsed += Time.deltaTime;
                    if (elapsed >= timeLimitSec)
                    {
                        elapsed = timeLimitSec;
                        isRunning = false;
                        MessageBroker.Default.Publish(new LoseEvent());
                    }
                })
                .AddTo(disposables);
        }

        void OnDisable() => disposables.Clear();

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
