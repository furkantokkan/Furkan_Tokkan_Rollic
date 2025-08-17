using System;

namespace Core.Pool
{
    public interface IPoolable
    {
        void OnCreated();
        Action Despawn { set; }
        void OnSpawned();
        void OnDespawned();
    }
}