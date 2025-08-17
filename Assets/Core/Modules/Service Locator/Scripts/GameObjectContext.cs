using UnityEngine;

namespace Core.ServiceLocator
{
    public class GameObjectContext : ServiceContext
    {
        private void Awake()
        {
            ServiceLocator.Instance.InitializeGameObjectContext(this);
            RegisterServices(this);
        }
    }
}