using Game.Runtime.Gameplay;

namespace Game.Runtime.Bus
{
    public struct BusDepartedEvent
    {
        public BusType BusType;
        public BusDepartedEvent(BusType t) { BusType = t; }
    }
}
