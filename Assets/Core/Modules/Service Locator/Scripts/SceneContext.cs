using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Core.Runtime.ServiceLocator
{
    [DefaultExecutionOrder(-1503)]
    public class SceneContext : ServiceContext
    {
        private void Awake()
        {
            ServiceLocator.Instance.InitializeSceneContext(this);
            RegisterServices(this);
        }
    }
}