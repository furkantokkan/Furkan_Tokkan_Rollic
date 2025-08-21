using UnityEngine;
using Core.ServiceLocator;
using Game.Runtime.Level;
using TMPro;

namespace Game.Runtime.UI
{
    public class LevelTextController : MonoBehaviour
    {
        [SerializeField] TextMeshProUGUI levelText;
        LevelService levelService;

        void Awake() { Resolve(); }
        void OnEnable() { Resolve(); }

        void Update()
        {
            if (levelService == null) { Resolve(); return; }
            if (levelText) levelText.text = $"Level {levelService.CurrentLevelIndex + 1}";
        }

        void Resolve()
        {
            var sl = ServiceLocator.Instance;
            if (sl != null) levelService = sl.GetService<LevelService>(gameObject);
        }
    }
}
