using System.Collections.Generic;
using UnityEngine;

namespace Core.Pool
{
    public class ResourcePool<TPoolable> : BasePool<TPoolable> 
        where TPoolable : MonoBehaviour, IPoolable
    {
        private readonly string _assetPath;
        private readonly Transform _parent;

        public ResourcePool(PoolData poolData, string assetPath, Transform parent = null) : base(poolData)
        {
            _assetPath = assetPath;
            _parent = parent;
        }

        protected override List<TPoolable> CreatePoolableInstances(int instancesAmount)
        {
            var poolables = new List<TPoolable>();
            
            // Pure Unity Resources API - no external services
            var asset = Resources.Load<TPoolable>(_assetPath);
            if (asset == null)
            {
                Debug.LogError($"Resource not found at path: {_assetPath}");
                return poolables;
            }

            for (int i = 0; i < instancesAmount; i++)
            {
                // Pure Unity instantiation - no Zenject
                var poolableGameObject = Object.Instantiate(asset.gameObject, _parent);
                poolableGameObject.SetActive(false);
                var poolableComponent = poolableGameObject.GetComponent<TPoolable>();
                poolableComponent.OnCreated();
                poolables.Add(poolableComponent);
            }

            return poolables;
        }

        protected override void Despawn(TPoolable obj)
        {
            if (obj == null) return;

            obj.gameObject.SetActive(false);
            if (_parent != null)
                obj.transform.SetParent(_parent);
            base.Despawn(obj);
        }
    }
}