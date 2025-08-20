using Game.Runtime.Gameplay;
using UnityEngine;

namespace Game.Runtime.Bus
{
    public struct BusArrivedEvent
    {
        public BusType BusType;
        public Vector2Int BoardingCell;
        public BusArrivedEvent(BusType t, Vector2Int cell) { BusType = t; BoardingCell = cell; }
    }
}
