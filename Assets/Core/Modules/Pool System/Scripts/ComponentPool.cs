using UnityEngine;
using UniRx.Toolkit;

namespace Core.Pool
{
    public class ComponentPool<T> : ObjectPool<T> where T : Component
    {
        private readonly T prefab;
        private readonly Transform hierarchyParent;

        public ComponentPool(T prefab, Transform hierarchyParent = null)
        {
            this.prefab = prefab;
            this.hierarchyParent = hierarchyParent;
        }

        protected override T CreateInstance()
        {
            var instance = Object.Instantiate(prefab);
            if (hierarchyParent != null)
                instance.transform.SetParent(hierarchyParent);
            return instance;
        }

        protected override void OnBeforeRent(T instance)
        {
            instance.gameObject.SetActive(true);
            
            if (instance is IPoolable poolable)
            {
                poolable.OnSpawned();
            }
        }

        protected override void OnBeforeReturn(T instance)
        {
            instance.gameObject.SetActive(false);
            
            if (hierarchyParent != null)
                instance.transform.SetParent(hierarchyParent);
                
            if (instance is IPoolable poolable)
            {
                poolable.OnDespawned();
            }
        }

        protected override void OnClear(T instance)
        {
            Object.Destroy(instance.gameObject);
        }
    }
}