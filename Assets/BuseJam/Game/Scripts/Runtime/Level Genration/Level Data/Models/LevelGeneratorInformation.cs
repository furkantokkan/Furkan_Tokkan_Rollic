using System.Collections;
using System.Collections.Generic;
using Game.Runtime.Gameplay;
using UnityEngine;

namespace Game.Runtime.Level
{
    [System.Serializable]
    public class LevelGeneratorInformation
    {
        [SerializeField] private GridType gridType;
        
        public GridType GridType => gridType;   
        
        [SerializeField] private GridPosition gridPosition;
        
        public GridPosition GridPosition => gridPosition;
        
        [SerializeField] private CharacterStatusType characterStatusType;
        
        public CharacterStatusType CharacterStatusType => characterStatusType;

        public LevelGeneratorInformation(GridType gridType, GridPosition gridPosition,
            CharacterStatusType characterStatusType)
        {
            this.gridType = gridType;
            this.gridPosition = gridPosition;
            this.characterStatusType = characterStatusType;
        }
    }
}
