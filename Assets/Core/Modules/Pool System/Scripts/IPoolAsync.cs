using System.Threading;
using System.Threading.Tasks;

namespace Core.Pool
{
    public interface IPoolAsync<T> where T : IPoolable
    {
        Task InitPool(CancellationToken cancellationToken = default);
        Task<T> Spawn(CancellationToken cancellationToken = default);
    }
}