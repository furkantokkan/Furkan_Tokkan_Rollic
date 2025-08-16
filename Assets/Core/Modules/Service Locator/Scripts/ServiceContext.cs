using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Core.Runtime.ServiceLocator
{
    public abstract class ServiceContext : MonoBehaviour
    {
        public Dictionary<Type, object> services = new Dictionary<Type, object>();
        public List<Component> servicesToRegister = new List<Component>();

        protected void RegisterServices(ServiceContext context)
        {
            ServiceLocator serviceLocator = ServiceLocator.Instance;

            foreach (Component service in servicesToRegister)
            {
                Type serviceType = service.GetType();
                Type serviceInterface = serviceType.GetInterfaces()[0];

                if (serviceInterface != null)
                {
                    serviceLocator.RegisterServiceToContext(serviceInterface, service, context);
                }
                else
                {
                    serviceLocator.RegisterServiceToContext(serviceType, service, context);
                }
            }
        }
    }
}