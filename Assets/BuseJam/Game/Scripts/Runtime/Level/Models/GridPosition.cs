using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime.Level
{
    [System.Serializable]
    public struct GridPosition 
    {
        [SerializeField] int x;
        public int X => x;

        [SerializeField] int y;
        public int Y => y;
        
        public GridPosition(int x, int y) : this()
        {
            this.x = x;
            this.y = y;
        }

        public GridPosition(GridPosition gridPosition) : this()
        {
            this.x = gridPosition.X;
            this.y = gridPosition.Y;
        }
    }
}
