using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core.Runtime.ServiceLocator
{
    [DefaultExecutionOrder(-1505)]
    public class ServiceLocator : MonoBehaviour
    {
        private static ServiceLocator _instance;

        private ProjectContext projectContext;
        private Dictionary<Scene, SceneContext> sceneContexts = new Dictionary<Scene, SceneContext>();
        private Dictionary<GameObject, GameObjectContext> gameObjectContexts = new Dictionary<GameObject, GameObjectContext>();

        public static ServiceLocator Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new GameObject("Service Locator", typeof(ServiceLocator)).GetComponent<ServiceLocator>();
                }

                return _instance;
            }

            private set
            {
                _instance = value;
            }
        }

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void InitializeProjectContext(ProjectContext context)
        {
            if (projectContext == null)
            {
                projectContext = context;
                DontDestroyOnLoad(context.gameObject);
            }
            else
            {
                Destroy(context);
                Debug.LogWarning($"Multiple project contexts found! The project context on GameObject {context.gameObject} was destroyed");
            }
        }

        public void InitializeSceneContext(SceneContext context)
        {
            if (!sceneContexts.ContainsKey(context.gameObject.scene))
            {
                sceneContexts[context.gameObject.scene] = context;
            }
            else
            {
                Destroy(context);
                Debug.LogWarning($"Multiple scene contexts found! The scene context on GameObject {context.gameObject} was destroyed");
            }
        }

        public void InitializeGameObjectContext(GameObjectContext context)
        {
            if (!gameObjectContexts.ContainsKey(context.gameObject))
            {
                gameObjectContexts[context.gameObject] = context;
            }
            else
            {
                Destroy(context);
                Debug.LogWarning($"Multiple GameObject contexts on one object found! The context on GameObject {context.gameObject} was destroyed");
            }
        }

        public void RegisterServiceToContext(Type type, object serviceInstance, ServiceContext serviceContext)
        {
            serviceContext.services[type] = serviceInstance;
        }

        public void RegisterServiceToContext<T>(T serviceInstance, ServiceContext serviceContext)
        {
            serviceContext.services[typeof(T)] = serviceInstance;
        }

        public void RegisterProjectService(Type type, object serviceInstance)
        {
            if (projectContext == null)
            {
                GameObject newProjectContextObj = new GameObject("Project context", typeof(ProjectContext));
                projectContext = newProjectContextObj.GetComponent<ProjectContext>();
            }

            RegisterServiceToContext(type, serviceInstance, projectContext);
        }

        public void RegisterSceneService(Type type, object serviceInstance, Scene scene)
        {
            if (sceneContexts.TryGetValue(scene, out SceneContext matchingContext))
            {
                RegisterServiceToContext(type, serviceInstance, matchingContext);
            }
            else
            {
                if (SceneManager.GetActiveScene() == scene)
                {
                    matchingContext = new GameObject("Scene context", typeof(SceneContext)).GetComponent<SceneContext>();
                    RegisterServiceToContext(type, serviceInstance, matchingContext);
                }
                else
                {
                    Debug.LogWarning($"Couldn't register the scene service, because there is no scene context in the {scene.name} scene");
                }
            }
        }

        public void RegisterGameObjectService(Type type, object serviceInstance, GameObject obj)
        {
            if (!gameObjectContexts.TryGetValue(obj, out GameObjectContext matchingContext))
            {
                matchingContext = obj.AddComponent<GameObjectContext>();
            }

            RegisterServiceToContext(type, serviceInstance, matchingContext);
        }

        public T GetServiceFromContext<T>(ServiceContext serviceContext)
        {
            if (serviceContext == null)
            {
                Debug.LogWarning("Service context wasn't assigned when getting a service!");
                return default;
            }
            serviceContext.services.TryGetValue(typeof(T), out object serviceObject);

            return (T)serviceObject;
        }

        public bool TryGetServiceFromContext<T>(ServiceContext serviceContext, out T service)
        {
            service = GetServiceFromContext<T>(serviceContext);

            return service != null;
        }

        public T GetService<T>(GameObject callerObject)
        {
            T resultObject = default;

            if (TryGetGameObjectContext(callerObject, out GameObjectContext gameObjectContext) &&
                TryGetServiceFromContext(gameObjectContext, out resultObject))
            {
                return resultObject;
            }

            if (sceneContexts.TryGetValue(callerObject.scene, out SceneContext sceneContext) &&
                TryGetServiceFromContext(sceneContext, out resultObject))
            {
                return resultObject;
            }

            if (TryGetServiceFromContext(projectContext, out resultObject))
            {
                return resultObject;
            }

            return default;
        }

        public bool TryGetService<T>(GameObject callerObject, out T service)
        {
            service = GetService<T>(callerObject);
            return service != null;
        }

        private bool TryGetGameObjectContext(GameObject callerObject, out GameObjectContext gameObjectContext)
        {
            if (gameObjectContexts.TryGetValue(callerObject, out gameObjectContext))
            {
                return true;
            }

            Transform currentParent = callerObject.transform.parent;

            while (currentParent != null)
            {
                if (gameObjectContexts.TryGetValue(currentParent.gameObject, out gameObjectContext))
                {
                    return true;
                }
                currentParent = currentParent.parent;
            }

            return false;
        }
    }
}