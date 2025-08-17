using UnityEngine;

namespace Core.ServiceLocator
{
    public class GameInstaller : MonoBehaviour
    {
        [SerializeField] private ServiceContext serviceContext;

        // private void Awake()
        // {
        //     ServiceLocator serviceLocator = ServiceLocator.Instance;
        //         
        //     IDebuggerService debuggerService = new DevelopmentDebugger();
        //     serviceLocator.RegisterServiceToContext(typeof(IDebuggerService), debuggerService, serviceContext);
        // }
    }
}