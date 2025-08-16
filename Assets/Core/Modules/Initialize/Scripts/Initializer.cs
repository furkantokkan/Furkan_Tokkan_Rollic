using Core.Extensions;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Core.Initialize
{
    [DefaultExecutionOrder(-999)]
    public class Initializer : MonoBehaviour
    {
        [SerializeField] EventSystem eventSystem;

        private void Awake()
        {
#if MODULE_INPUT_SYSTEM
            eventSystem.gameObject.GetOrSetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            eventSystem.gameObject.GetOrSetComponent<StandaloneInputModule>();
#endif
        }
    }
}