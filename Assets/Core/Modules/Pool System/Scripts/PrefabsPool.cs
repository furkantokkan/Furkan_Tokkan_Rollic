using System.Collections.Generic;
using UnityEngine;

namespace Core.Pool
{
    public class PrefabsPool<TPoolable> : BasePool<TPoolable>, IPrefabsPool<TPoolable> 
        where TPoolable : MonoBehaviour, IPoolable
    {
        private readonly TPoolable _prefab;
        private readonly Transform _parent;

        public PrefabsPool(PoolData poolData, TPoolable prefab, Transform parent = null) : base(poolData)
        {
            _prefab = prefab;
            _parent = parent;
        }

        protected override List<TPoolable> CreatePoolableInstances(int instancesAmount)
        {
            var poolables = new List<TPoolable>();

            for (int i = 0; i < instancesAmount; i++)
            {
                var poolableGameObject = Object.Instantiate(_prefab.gameObject, _parent);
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