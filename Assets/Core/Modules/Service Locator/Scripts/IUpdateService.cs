namespace Core.ServiceLocator
{
    public interface IUpdateService
    {
        void RegisterUpdatable(IUpdatable observer);
        void UnregisterUpdatable(IUpdatable observer);
        void RegisterFixedUpdatable(IFixedUpdatable observer);
        void UnregisterFixedUpdatable(IFixedUpdatable observer);
        void RegisterLateUpdatable(ILateUpdatable observer);
        void UnregisterLateUpdatable(ILateUpdatable observer);
        int GetUpdateableCount();
        int GetFixedUpdateableCount();
        int GetLateUpdateableCount();
    }
    
    public interface IUpdatable
    {
        void ManagedUpdate();
    }
    
    public interface IFixedUpdatable
    {
        void ManagedFixedUpdate();
    }
    
    public interface ILateUpdatable
    {
        void ManagedLateUpdate();
    }
}