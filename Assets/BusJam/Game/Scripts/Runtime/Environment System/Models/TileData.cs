using UnityEngine;

namespace Game.Runtime.EnviromentSystem
{
    [CreateAssetMenu(fileName = "TileData", menuName = "Game/Environment System/Tile Data")]
    public class TileData : ScriptableObject
    {
        [Header("Prefabs")]
        [SerializeField] private GameObject tilePrefab;
        [SerializeField] private GameObject cornerPrefab;

        [Header("Grid")]
        [SerializeField] private Vector3 cellSize = new Vector3(0.92756f, 0.92756f, 0.92756f);

        [Header("Corner")]
        [SerializeField] private float cornerOffsetUnit = 1f;
        [SerializeField] private float cornerYOffset = 0.5f;
        [SerializeField] private Vector3 cornerWorldScale = new Vector3(0.0293572731f, 0.107875228f, 0.463779986f);

        public GameObject TilePrefab => tilePrefab;
        public GameObject CornerPrefab => cornerPrefab;
        public Vector3 CellSize => cellSize;
        public float CornerOffsetUnit => cornerOffsetUnit;
        public float CornerYOffset => cornerYOffset;
        public Vector3 CornerWorldScale => cornerWorldScale;
    }
}