using Core.Extensions;
using Core.Runtime.Utilities;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Core.Initialize
{
    [DefaultExecutionOrder(-999)]
    public class Initializer : MonoSingleton<Initializer>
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