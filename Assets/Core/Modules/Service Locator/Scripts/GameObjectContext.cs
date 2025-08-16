using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Core.Runtime.ServiceLocator
{
    [DefaultExecutionOrder(-1502)]
    public class GameObjectContext : ServiceContext
    {
        private void Awake()
        {
            ServiceLocator.Instance.InitializeGameObjectContext(this);
            RegisterServices(this);
        }
    }
}