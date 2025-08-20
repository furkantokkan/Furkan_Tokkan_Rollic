using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime.Actor
{
    public struct CharacterClickedEvent
    {
        public CharacterController Character;
        public CharacterClickedEvent(CharacterController c) { Character = c; }
    }
}
