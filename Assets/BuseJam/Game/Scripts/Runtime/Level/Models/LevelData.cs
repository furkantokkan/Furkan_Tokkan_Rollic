using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime.Level
{
    [CreateAssetMenu(fileName = "Level Data", menuName = "Game/Level/Level Data")]
    public class LevelData : ScriptableObject
    {
        [SerializeField] private LevelGeneratorInformation[] generatorInformation;
    }
}

