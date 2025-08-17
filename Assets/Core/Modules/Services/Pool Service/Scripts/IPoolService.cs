using Core.Pool;

namespace Core.PoolService
{
    public interface IPoolService
    {
        // Pool Registration
        void RegisterPool<T>(string poolKey, IPool<T> pool) where T : IPoolable;
        void RegisterAsyncPool<T>(string poolKey, IPoolAsync<T> pool) where T : IPoolable;
        bool IsPoolRegistered(string poolKey);
        
        // Pool Operations
        T Spawn<T>(string poolKey) where T : class, IPoolable;
        void Despawn<T>(string poolKey, T obj) where T : class, IPoolable;
        
        // Pool Management
        void InitializeAllPools();
        void InitializePool(string poolKey);
        
        // Pool Statistics
        int GetActiveCount(string poolKey);
        int GetTotalSpawned(string poolKey);
        string[] GetRegisteredPools();
        
        // Pool Control
        void ClearPool(string poolKey);
        void ClearAllPools();
        void PrewarmPool(string poolKey, int count);
    }
}