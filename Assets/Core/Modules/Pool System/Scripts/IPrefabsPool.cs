namespace Core.Pool
{
    public interface IPrefabsPool<T> : IPool<T> where T : IPoolable
    {
    }
}