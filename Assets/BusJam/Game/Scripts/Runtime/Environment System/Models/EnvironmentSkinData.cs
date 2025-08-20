using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime.EnviromentSystem
{
    [CreateAssetMenu(fileName = "Environment Skin Data", menuName = "Game/Environment System/Environment Skin Data")]
    public class EnvironmentSkinData : ScriptableObject
    {
        [SerializeField] GameObject environmentPrefab;
        public GameObject EnvironmentPrefab => environmentPrefab;

        [SerializeField] TileData tileData;
        public TileData TileData => tileData;
    }
}
