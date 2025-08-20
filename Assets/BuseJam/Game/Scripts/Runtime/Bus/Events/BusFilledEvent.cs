namespace Game.Runtime.Bus
{
    public struct BusFilledEvent
    {
        public BusController Bus;
        public BusFilledEvent(BusController b) { Bus = b; }
    }
}
