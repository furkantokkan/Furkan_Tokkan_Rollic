using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime.Movement
{
    public class MoveJob
    {
        public MoveTarget Target;
        public int DockIndex = -1;
        public bool IsDocked;
    }

}
