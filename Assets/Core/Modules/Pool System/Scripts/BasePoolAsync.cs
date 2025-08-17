using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Core.Pool
{
    public abstract class BasePoolAsync<TPoolable> : IPoolAsync<TPoolable> where TPoolable : IPoolable
    {
        private readonly int _increaseStepAmount;
        private Queue<TPoolable> _pool;
        private readonly int _initialAmount;

        protected BasePoolAsync(PoolData poolData)
        {
            _increaseStepAmount = poolData.IncreaseStepAmount;
            _initialAmount = poolData.InitialAmount;
        }

        public virtual async Task InitPool(CancellationToken cancellationToken = default)
        {
            _pool = new Queue<TPoolable>();
            await AddInstancesToQueue(_initialAmount, cancellationToken);
        }

        private async Task AddInstancesToQueue(int instancesAmount, CancellationToken cancellationToken)
        {
            var poolableInstances = await CreatePoolableInstances(instancesAmount, cancellationToken);
            foreach (var poolable in poolableInstances)
            {
                _pool.Enqueue(poolable);
            }
        }
        
        protected abstract Task<List<TPoolable>> CreatePoolableInstances(int instancesAmount, CancellationToken cancellationToken);
        
        public async Task<TPoolable> Spawn(CancellationToken cancellationToken = default)
        {
            TPoolable obj;

            if (_pool.Count <= 0)
            {
                await AddInstancesToQueue(_increaseStepAmount, cancellationToken);
            }
            
            obj = _pool.Dequeue();
            obj.Despawn = () => Despawn(obj);
            obj.OnSpawned();

            return obj;
        }

        protected virtual void Despawn(TPoolable obj)
        {
            obj.OnDespawned();
            _pool.Enqueue(obj);
        }
    }
}