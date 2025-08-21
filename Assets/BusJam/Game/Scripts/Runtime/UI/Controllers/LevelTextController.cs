using UnityEngine;
using Core.ServiceLocator;
using Game.Runtime.Level;
using TMPro;
using UniRx;

namespace Game.Runtime.UI
{
    public class LevelTextController : MonoBehaviour
    {
        [SerializeField] TextMeshProUGUI levelText;
        LevelService levelService;
        readonly CompositeDisposable cd = new CompositeDisposable();

        void OnEnable()
        {
            Resolve();
            cd.Clear();
            MessageBroker.Default.Receive<LevelLoadedEvent>()
                .Subscribe(_ => Refresh())
                .AddTo(cd);
            Refresh();
        }

        void OnDisable() => cd.Clear();

        void Resolve()
        {
            var sl = ServiceLocator.Instance;
            if (sl != null) levelService = sl.GetService<LevelService>(gameObject);
            if (levelService == null) levelService = FindObjectOfType<LevelService>(true);
        }

        void Refresh()
        {
            if (levelService == null) Resolve();
            if (levelService == null || levelText == null) return;
            levelText.text = $"Level {levelService.CurrentLevelIndex + 1}";
        }
    }
}