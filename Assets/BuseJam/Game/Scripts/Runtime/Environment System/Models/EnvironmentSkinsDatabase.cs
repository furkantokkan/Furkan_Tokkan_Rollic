using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime.EnviromentSystem
{
    [CreateAssetMenu(fileName = "Environment Skin Database", menuName = "Game/Environment System/Environment Skin Database")]
    public class EnvironmentSkinsDatabase : ScriptableObject
    {
        public const int DEFAULT_ENVIROMENT_INDEX = 0;

        public List<EnvironmentSkinData> environmentSkins = new List<EnvironmentSkinData>();
    }
}
