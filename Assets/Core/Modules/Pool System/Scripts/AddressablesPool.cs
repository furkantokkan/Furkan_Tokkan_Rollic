using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Core.Pool
{
    public class AddressablePool<TPoolable> : BasePoolAsync<TPoolable> 
        where TPoolable : MonoBehaviour, IPoolable
    {
        private readonly string _assetAddress;
        private readonly Transform _parent;

        public AddressablePool(PoolData poolData, string assetAddress, Transform parent = null) : base(poolData)
        {
            _assetAddress = assetAddress;
            _parent = parent;
        }

        protected override async Task<List<TPoolable>> CreatePoolableInstances(int instancesAmount, CancellationToken cancellationToken)
        {
            var poolables = new List<TPoolable>();
            
#if ADDRESSABLES_AVAILABLE
            // Pure Unity Addressables API - no external services
            var handle = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<TPoolable>(_assetAddress);
            var asset = await handle.Task;
            
            if (asset == null)
            {
                Debug.LogError($"Addressable asset not found: {_assetAddress}");
                return poolables;
            }

            for (int i = 0; i < instancesAmount; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                
                // Pure Unity instantiation - no Zenject
                var poolableGameObject = Object.Instantiate(asset.gameObject, _parent);
                poolableGameObject.SetActive(false);
                var poolableComponent = poolableGameObject.GetComponent<TPoolable>();
                poolableComponent.OnCreated();
                poolables.Add(poolableComponent);
            }
#else
            Debug.LogWarning("Addressables not available. Use PrefabPool instead.");
            await Task.Delay(1, cancellationToken);
#endif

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