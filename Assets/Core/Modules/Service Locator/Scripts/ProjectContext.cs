using UnityEngine;

namespace Core.ServiceLocator
{
    [DefaultExecutionOrder(-1504)]
    public class ProjectContext : ServiceContext
    {
        private void Awake()
        {
            ServiceLocator.Instance.InitializeProjectContext(this);
            RegisterServices(this);
        }
    }
}