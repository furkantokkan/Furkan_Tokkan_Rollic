using System.Collections.Generic;
using UnityEngine;

namespace Core.Pool
{
    public class AssetFromBundlePool<TPoolable> : BasePool<TPoolable>, IAssetFromBundlePool<TPoolable> 
        where TPoolable : MonoBehaviour, IPoolable
    {
        private readonly string _assetBundlePath;
        private readonly string _assetName;
        private readonly Transform _parent;

        public string AssetName => _assetName;

        public AssetFromBundlePool(PoolData poolData, string assetBundlePath, string assetName, Transform parent = null) : base(poolData)
        {
            _assetBundlePath = assetBundlePath;
            _assetName = assetName;
            _parent = parent;
        }

        protected override List<TPoolable> CreatePoolableInstances(int instancesAmount)
        {
            var poolables = new List<TPoolable>();
            
            // Direct Unity AssetBundle API
            var bundle = AssetBundle.LoadFromFile(_assetBundlePath);
            if (bundle == null)
            {
                Debug.LogError($"AssetBundle not found at path: {_assetBundlePath}");
                return poolables;
            }

            var asset = bundle.LoadAsset<GameObject>(_assetName);
            if (asset == null)
            {
                Debug.LogError($"Asset '{_assetName}' not found in bundle");
                bundle.Unload(false);
                return poolables;
            }

            for (int i = 0; i < instancesAmount; i++)
            {
                var poolableGameObject = Object.Instantiate(asset, _parent);
                poolableGameObject.SetActive(false);
                var poolableComponent = poolableGameObject.GetComponent<TPoolable>();
                if (poolableComponent != null)
                {
                    poolableComponent.OnCreated();
                    poolables.Add(poolableComponent);
                }
            }

            bundle.Unload(false);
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