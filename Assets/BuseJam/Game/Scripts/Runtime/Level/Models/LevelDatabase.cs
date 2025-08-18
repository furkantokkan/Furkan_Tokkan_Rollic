using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime.Level
{
    [CreateAssetMenu(fileName = "Level Database", menuName = "Game/Level/Level Database")]
    public class LevelDatabase : ScriptableObject
    {
        [SerializeField] LevelData[] levels;
        public LevelData[] Levels => levels;

        [SerializeField] private GridObject[] placeableObjects;
        
        public GridObject[] PlaceableObjects => placeableObjects;
        
    }
}
