using System;
using UniRx;
using UnityEngine;
using TMPro;
using Core.ServiceLocator;
using Game.Runtime.Managers;
using Game.Runtime.Gameplay;

public class TimeTextController : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI timeLabel;
    [SerializeField, Range(1f, 20f)] private float refreshRate = 5f;

    private GameManagerService gm;
    private readonly CompositeDisposable disposables = new CompositeDisposable();

    private void Awake()
    {
        if (timeLabel == null) timeLabel = GetComponent<TextMeshProUGUI>();
        Resolve();
    }

    private void OnEnable()
    {
        disposables.Clear();

        Observable.Interval(TimeSpan.FromSeconds(1f / Mathf.Max(1f, refreshRate)))
            .ObserveOnMainThread()
            .Subscribe(_ => Refresh())
            .AddTo(disposables);

        MessageBroker.Default.Receive<StartEvent>().Select(_ => Unit.Default)
            .Merge(MessageBroker.Default.Receive<WinEvent>().Select(_ => Unit.Default))
            .Merge(MessageBroker.Default.Receive<LoseEvent>().Select(_ => Unit.Default))
            .ObserveOnMainThread()
            .Subscribe(_ => Refresh(true))
            .AddTo(disposables);
    }

    private void OnDisable() => disposables.Clear();

    private void Resolve()
    {
        var sl = ServiceLocator.Instance;
        if (sl != null) gm = sl.GetService<GameManagerService>(gameObject);
    }

    private void Refresh(bool forceResolve = false)
    {
        if (forceResolve || gm == null) Resolve();
        if (gm == null || timeLabel == null) return;
        timeLabel.text = $"{Format(gm.Elapsed)} / {Format(gm.Remaining)}";
    }

    private static string Format(float seconds)
    {
        var s = Mathf.Max(0, Mathf.RoundToInt(seconds));
        return $"{s / 60:00}:{s % 60:00}";
    }
}