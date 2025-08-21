using System;
using UniRx;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Core.ServiceLocator;
using Game.Runtime.Managers;
using Game.Runtime.Gameplay;
using Game.Runtime.Level;

namespace Game.Runtime.UI
{
    public class GameResultPopup : MonoBehaviour
    {
        [SerializeField] GameObject winPanel;
        [SerializeField] GameObject losePanel;
        [SerializeField] Button nextLevelButton;
        [SerializeField] Button restartButton;
        [SerializeField] TextMeshProUGUI[] timeLabels;

        readonly CompositeDisposable disposables = new CompositeDisposable();
        GameManagerService gameManager;

        void Awake()
        {
            HideAll();
            if (nextLevelButton) nextLevelButton.onClick.AddListener(OnNextClicked);
            if (restartButton) restartButton.onClick.AddListener(OnRestartClicked);
            Resolve();
        }

        void OnEnable()
        {
            disposables.Clear();
            MessageBroker.Default.Receive<WinEvent>()
                .ObserveOnMainThread()
                .Subscribe(_ => ShowWin())
                .AddTo(disposables);

            MessageBroker.Default.Receive<LoseEvent>()
                .ObserveOnMainThread()
                .Subscribe(_ => ShowLose())
                .AddTo(disposables);

            MessageBroker.Default.Receive<LevelLoadedEvent>()
                .ObserveOnMainThread()
                .Subscribe(_ => HideAll())
                .AddTo(disposables);
        }

        void OnDisable() => disposables.Clear();

        void Resolve()
        {
            var sl = ServiceLocator.Instance;
            if (sl != null) gameManager = sl.GetService<GameManagerService>(gameObject);
        }

        void ShowWin()
        {
            UpdateTimeLabel();
            if (losePanel) losePanel.SetActive(false);
            if (winPanel) winPanel.SetActive(true);
        }

        void ShowLose()
        {
            UpdateTimeLabel();
            if (winPanel) winPanel.SetActive(false);
            if (losePanel) losePanel.SetActive(true);
        }

        void HideAll()
        {
            if (winPanel) winPanel.SetActive(false);
            if (losePanel) losePanel.SetActive(false);
        }

        void OnNextClicked()
        {
            MessageBroker.Default.Publish(new NextLevelEvent());
        }

        void OnRestartClicked()
        {
            MessageBroker.Default.Publish(new RestartLevelEvent());
        }

        void UpdateTimeLabel()
        {
            if (gameManager == null) Resolve();
            if (timeLabels == null || gameManager == null) return;
            for (int i = 0; i < timeLabels.Length; i++)
            {
                timeLabels[i].text = $"{Format(gameManager.Elapsed)} / {Format(gameManager.Remaining)}";
            }
        }

        static string Format(float seconds)
        {
            var s = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return $"{s / 60:00}:{s % 60:00}";
        }
    }
}
