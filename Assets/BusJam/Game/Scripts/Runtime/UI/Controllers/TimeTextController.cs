using Core.ServiceLocator;
using Game.Runtime.Gameplay;      
using Game.Runtime.Managers;      
using System;
using Game.Runtime.Level;
using TMPro;
using UniRx;
using UnityEngine;

namespace Game.Runtime.UI
{
    public class TimeTextController : MonoBehaviour
    {
        [SerializeField] private TMP_Text timeText;
        [Range(0.1f, 1f)]
        [SerializeField] private float refreshRate = 0.25f;

        private GameManagerService gm;
        private readonly CompositeDisposable cd = new CompositeDisposable();

        void OnEnable()
        {
            Resolve();
            cd.Clear();

            Observable.Interval(TimeSpan.FromSeconds(refreshRate))
                .ObserveOnMainThread()
                .Subscribe(_ => Refresh())
                .AddTo(cd);

            Observable.Merge(
                    MessageBroker.Default.Receive<LevelLoadedEvent>().AsUnitObservable(),
                    MessageBroker.Default.Receive<StartEvent>().AsUnitObservable(),
                    MessageBroker.Default.Receive<WinEvent>().AsUnitObservable(),
                    MessageBroker.Default.Receive<LoseEvent>().AsUnitObservable()
                )
                .ObserveOnMainThread()
                .Subscribe(_ => Refresh(true))
                .AddTo(cd);
        }

        void OnDisable() => cd.Clear();

        private void Resolve()
        {
            if (gm != null) return;
            var sl = ServiceLocator.Instance;
            if (sl != null) gm = sl.GetService<GameManagerService>(gameObject);
        }

        private void Refresh(bool force = false)
        {
            if (gm == null) Resolve();
            if (gm == null || timeText == null) return;

            var left = Format(gm.Elapsed);
            var right = gm.TimeLimit > 0 ? Format(gm.TimeLimit) : "∞";
            timeText.text = $"{left} / {right}";
        }

        private static string Format(float seconds)
        {
            var s = Mathf.Max(0, Mathf.RoundToInt(seconds));
            var m = s / 60;
            var r = s % 60;
            return $"{m:00}:{r:00}";
        }
    }
}
