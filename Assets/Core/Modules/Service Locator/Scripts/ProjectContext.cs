using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Core.Runtime.ServiceLocator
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