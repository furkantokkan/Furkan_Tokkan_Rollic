using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Core.Pool;

namespace Core.PoolService
{
    public class PoolService : MonoBehaviour, IPoolService
    {
        // Pool storage
        private readonly Dictionary<string, object> _syncPools = new Dictionary<string, object>();
        private readonly Dictionary<string, object> _asyncPools = new Dictionary<string, object>();
        
        // Statistics tracking
        private readonly Dictionary<string, int> _activeCount = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _totalSpawned = new Dictionary<string, int>();
        private readonly Dictionary<string, List<IPoolable>> _activeObjects = new Dictionary<string, List<IPoolable>>();
        
        // Despawn tracking - store pool reference with each object
        private readonly Dictionary<IPoolable, string> _objectToPoolKey = new Dictionary<IPoolable, string>();

        [Header("Pool Service Settings")]
        [SerializeField] private bool enableLogging = true;
        [SerializeField] private bool enableStatistics = true;

        #region Pool Registration

        public void RegisterPool<T>(string poolKey, IPool<T> pool) where T : IPoolable
        {
            if (_syncPools.ContainsKey(poolKey))
            {
                LogWarning($"Pool '{poolKey}' already registered. Overwriting.");
            }

            _syncPools[poolKey] = pool;
            InitializePoolStats(poolKey);
            
            Log($"Sync Pool '{poolKey}' registered");
        }

        public void RegisterAsyncPool<T>(string poolKey, IPoolAsync<T> pool) where T : IPoolable
        {
            if (_asyncPools.ContainsKey(poolKey))
            {
                LogWarning($"Async Pool '{poolKey}' already registered. Overwriting.");
            }

            _asyncPools[poolKey] = pool;
            InitializePoolStats(poolKey);
            
            Log($"Async Pool '{poolKey}' registered");
        }

        public bool IsPoolRegistered(string poolKey)
        {
            return _syncPools.ContainsKey(poolKey) || _asyncPools.ContainsKey(poolKey);
        }

        #endregion

        #region Pool Operations

        public T Spawn<T>(string poolKey) where T : class, IPoolable
        {
            if (!_syncPools.TryGetValue(poolKey, out var poolObj))
            {
                LogError($"Sync Pool '{poolKey}' not found!");
                return null;
            }

            if (!(poolObj is IPool<T> pool))
            {
                LogError($"Pool '{poolKey}' is not of type IPool<{typeof(T).Name}>");
                return null;
            }

            var obj = pool.Spawn();
            if (obj != null)
            {
                TrackSpawnedObject(poolKey, obj);
                Log($"Spawned {typeof(T).Name} from pool '{poolKey}'");
            }

            return obj;
        }

        public void Despawn<T>(string poolKey, T obj) where T : class, IPoolable
        {
            if (obj == null) return;

            if (!_syncPools.TryGetValue(poolKey, out var poolObj))
            {
                LogError($"Pool '{poolKey}' not found for despawning!");
                return;
            }

            if (poolObj is IPool<T> pool)
            {
                UntrackSpawnedObject(poolKey, obj);
                
                // Use the object's own despawn callback (set by the pool)
                var monoBehaviour = obj as MonoBehaviour;
                if (monoBehaviour != null)
                {
                    monoBehaviour.gameObject.SetActive(false);
                }
                
                // The pool's despawn method will handle the rest via the callback
                // that was set when the object was spawned
                if (obj is IPoolable poolable)
                {
                    poolable.OnDespawned();
                }
                
                Log($"Despawned {typeof(T).Name} to pool '{poolKey}'");
            }
        }

        #endregion

        #region Pool Management

        public void InitializeAllPools()
        {
            // Initialize sync pools
            foreach (var poolPair in _syncPools)
            {
                InitializePool(poolPair.Key);
            }

            // Initialize async pools
            foreach (var poolPair in _asyncPools)
            {
                InitializePool(poolPair.Key);
            }

            Log($"Initialized {_syncPools.Count + _asyncPools.Count} pools");
        }

        public void InitializePool(string poolKey)
        {
            if (_syncPools.TryGetValue(poolKey, out var syncPool))
            {
                // Use reflection to call InitPool on the correct pool type
                var initMethod = syncPool.GetType().GetMethod("InitPool");
                initMethod?.Invoke(syncPool, null);
                Log($"Initialized sync pool '{poolKey}'");
            }

            if (_asyncPools.TryGetValue(poolKey, out var asyncPool))
            {
                // Use reflection to call InitPool on the correct async pool type
                var initMethod = asyncPool.GetType().GetMethod("InitPool");
                if (initMethod != null)
                {
                    var task = initMethod.Invoke(asyncPool, new object[] { default(System.Threading.CancellationToken) });
                    Log($"Initialized async pool '{poolKey}'");
                }
            }
        }

        #endregion

        #region Statistics

        public int GetActiveCount(string poolKey)
        {
            return _activeCount.TryGetValue(poolKey, out int count) ? count : 0;
        }

        public int GetTotalSpawned(string poolKey)
        {
            return _totalSpawned.TryGetValue(poolKey, out int count) ? count : 0;
        }

        public string[] GetRegisteredPools()
        {
            var allPools = _syncPools.Keys.Concat(_asyncPools.Keys).Distinct();
            return allPools.ToArray();
        }

        #endregion

        #region Pool Control

        public void ClearPool(string poolKey)
        {
            if (_activeObjects.TryGetValue(poolKey, out var activeList))
            {
                // Despawn all active objects in this pool
                var objectsToReturn = activeList.ToList(); // Copy to avoid modification during iteration
                foreach (var obj in objectsToReturn)
                {
                    // Get the correct type and call despawn
                    var objType = obj.GetType();
                    var despawnMethod = typeof(PoolService).GetMethod(nameof(Despawn)).MakeGenericMethod(objType);
                    despawnMethod.Invoke(this, new object[] { poolKey, obj });
                }
            }

            ResetPoolStats(poolKey);
            Log($"Cleared pool '{poolKey}'");
        }

        public void ClearAllPools()
        {
            var allPoolKeys = GetRegisteredPools();
            foreach (var poolKey in allPoolKeys)
            {
                ClearPool(poolKey);
            }

            Log("Cleared all pools");
        }

        public void PrewarmPool(string poolKey, int count)
        {
            // This is a simplified prewarm - actual implementation depends on the pool type
            Log($"Prewarming pool '{poolKey}' with {count} objects");
            
            if (_syncPools.TryGetValue(poolKey, out var poolObj))
            {
                // For now, just initialize the pool
                InitializePool(poolKey);
            }
        }

        #endregion

        #region Internal Helpers

        private void InitializePoolStats(string poolKey)
        {
            if (enableStatistics)
            {
                _activeCount[poolKey] = 0;
                _totalSpawned[poolKey] = 0;
                _activeObjects[poolKey] = new List<IPoolable>();
            }
        }

        private void ResetPoolStats(string poolKey)
        {
            if (enableStatistics)
            {
                _activeCount[poolKey] = 0;
                _totalSpawned[poolKey] = 0;
                _activeObjects[poolKey].Clear();
            }
        }

        private void TrackSpawnedObject(string poolKey, IPoolable obj)
        {
            if (!enableStatistics) return;

            _activeCount[poolKey]++;
            _totalSpawned[poolKey]++;
            _activeObjects[poolKey].Add(obj);
            _objectToPoolKey[obj] = poolKey;
        }

        private void UntrackSpawnedObject(string poolKey, IPoolable obj)
        {
            if (!enableStatistics) return;

            if (_activeCount.ContainsKey(poolKey))
            {
                _activeCount[poolKey] = Mathf.Max(0, _activeCount[poolKey] - 1);
            }

            if (_activeObjects.TryGetValue(poolKey, out var activeList))
            {
                activeList.Remove(obj);
            }

            _objectToPoolKey.Remove(obj);
        }

        private void Log(string message)
        {
            if (enableLogging)
            {
                Debug.Log($"[PoolService] {message}");
            }
        }

        private void LogWarning(string message)
        {
            if (enableLogging)
            {
                Debug.LogWarning($"[PoolService] {message}");
            }
        }

        private void LogError(string message)
        {
            Debug.LogError($"[PoolService] {message}");
        }

        #endregion

        #region Unity Lifecycle

        private void OnDestroy()
        {
            ClearAllPools();
            _objectToPoolKey.Clear();
        }

        #endregion
    }
}