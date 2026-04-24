using System.Collections.Generic;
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

        public T RentWorld(Vector3 position, Quaternion rotation, Transform parent = null)
        {
            var instance = Rent();
            var instanceTransform = instance.transform;

            if (parent != null)
                instanceTransform.SetParent(parent);

            instanceTransform.SetPositionAndRotation(position, rotation);
            return instance;
        }

        public T RentLocal(Transform parent, Vector3 localPosition, Quaternion localRotation)
        {
            var instance = Rent();
            var instanceTransform = instance.transform;

            if (parent != null)
                instanceTransform.SetParent(parent, false);

            instanceTransform.localPosition = localPosition;
            instanceTransform.localRotation = localRotation;
            return instance;
        }

        public T RentLocal(Transform parent, Vector3 localPosition)
        {
            return RentLocal(parent, localPosition, Quaternion.identity);
        }

        public void ReturnAll(IList<T> instances)
        {
            if (instances == null) return;

            for (int i = instances.Count - 1; i >= 0; i--)
            {
                var instance = instances[i];
                if (instance != null)
                    Return(instance);

                instances.RemoveAt(i);
            }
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
