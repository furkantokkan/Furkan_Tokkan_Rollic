using UniRx;

namespace Game.Runtime.Level
{
    public struct LevelLoadedEvent
    {
        public LevelData Data;
        public LevelLoadedEvent(LevelData data) { Data = data; }
    }
}