using System.Collections.Generic;
using UnityEngine;
using Core.Pool;
using Sirenix.OdinInspector;

namespace Game.Runtime.Level
{
    public class TileController : MonoBehaviour
    {
        [Header("Data Sources")]
        [SerializeField] private LevelDatabase levelDatabase;
        [SerializeField] private TileData tileData;

        [Header("Grid Settings")]
        [SerializeField] private Grid grid;
        [SerializeField] private int mapWidth = 10;
        [SerializeField] private int mapHeight = 10;

        [Header("Spawn Heights")]
        [SerializeField] private float characterHeight = 0.2f;

        private readonly HashSet<GridType> validCharacterTypes = new HashSet<GridType>
        { GridType.Red, GridType.Green, GridType.Pink, GridType.Blue, GridType.Yellow, GridType.Teal, GridType.Purple };

        private ComponentPool<Transform> groundTilePool;
        private ComponentPool<Transform> cornerPool;

        private readonly Dictionary<GridType, GridObject> gridObjectLookup = new Dictionary<GridType, GridObject>();

        private GridType[,] gridMap;
        private readonly List<Transform> spawnedGroundTiles = new List<Transform>();
        private readonly List<GameObject> spawnedObjects = new List<GameObject>();
        private readonly List<Transform> spawnedCorners = new List<Transform>();
        private readonly Dictionary<Vector2Int, Transform> groundByCell = new Dictionary<Vector2Int, Transform>();

        [Button("Generate Full Level"), PropertyOrder(-1)]
        private void GenerateFullLevel()
        {
            InitializeSystem();
            GenerateFullMap(mapWidth, mapHeight);
        }

        [Button("Generate Random Level (Empty+Colors)"), PropertyOrder(-1)]
        private void GenerateRandomLevel()
        {
            InitializeSystem();
            GenerateRandomMap(mapWidth, mapHeight, 0.30f, true);
        }

        [Button("Generate All Random (Empty+Tile+Colors)"), PropertyOrder(-1)]
        private void GenerateAllRandomLevel()
        {
            InitializeSystem();
            GenerateAllRandomMap(mapWidth, mapHeight);
        }

        [Button("Clear All"), PropertyOrder(-1)]
        private void ClearAll()
        {
            ClearExisting();
            groundTilePool?.Dispose();
            cornerPool?.Dispose();

            if (levelDatabase?.PlaceableObjects != null)
                foreach (var g in levelDatabase.PlaceableObjects)
                    g.DisposePool();

            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            InitializePools();
            gridMap = null;
        }

        private void Awake()
        {
            if (grid == null) grid = GetComponent<Grid>();
        }

        private void InitializeSystem()
        {
            if (tileData == null || levelDatabase == null) return;
            InitializePools();
            SetupLookup();
        }

        private void InitializePools()
        {
            if (tileData?.TilePrefab != null)
                groundTilePool = new ComponentPool<Transform>(tileData.TilePrefab.transform, transform);

            if (tileData?.CornerPrefab != null)
                cornerPool = new ComponentPool<Transform>(tileData.CornerPrefab.transform, transform);

            if (levelDatabase?.PlaceableObjects != null)
                foreach (var g in levelDatabase.PlaceableObjects)
                    g.InitPool(transform);
        }

        private void SetupLookup()
        {
            gridObjectLookup.Clear();
            if (levelDatabase?.PlaceableObjects == null) return;

            foreach (var g in levelDatabase.PlaceableObjects)
                if (!gridObjectLookup.ContainsKey(g.GridType))
                    gridObjectLookup[g.GridType] = g;
        }

        public void GenerateTileMap(GridType[,] map)
        {
            ClearExisting();

            gridMap = map;
            mapWidth = map.GetLength(0);
            mapHeight = map.GetLength(1);

            for (int x = 0; x < mapWidth; x++)
            {
                for (int z = 0; z < mapHeight; z++)
                {
                    var t = gridMap[x, z];
                    var pos = GetWorldPosition(x, z);

                    if (t == GridType.Tile)
                    {
                        var tileT = SpawnGroundTile(pos);
                        groundByCell[new Vector2Int(x, z)] = tileT;
                    }
                    else if (validCharacterTypes.Contains(t))
                    {
                        var tileT = SpawnGroundTile(pos);
                        groundByCell[new Vector2Int(x, z)] = tileT;
                        SpawnCharacter(t, pos);
                    }
                }
            }

            GeneratePerimeter();
        }

        private void GeneratePerimeter()
        {
            if (cornerPool == null) return;

            for (int x = 0; x < mapWidth; x++)
            for (int z = 0; z < mapHeight; z++)
            {
                if (!IsOccupied(x, z)) continue;
                if (!groundByCell.TryGetValue(new Vector2Int(x, z), out var parent)) continue;

                TrySpawnSide(x, z, -1, 0, parent);
                TrySpawnSide(x, z,  1, 0, parent);
                TrySpawnSide(x, z,  0, 1, parent);
                TrySpawnSide(x, z,  0,-1, parent);
            }
        }

        private static void SetWorldScale(Transform t, Vector3 worldScale)
        {
            var ps = t.parent != null ? t.parent.lossyScale : Vector3.one;
            float sx = ps.x != 0f ? worldScale.x / ps.x : worldScale.x;
            float sy = ps.y != 0f ? worldScale.y / ps.y : worldScale.y;
            float sz = ps.z != 0f ? worldScale.z / ps.z : worldScale.z;
            t.localScale = new Vector3(sx, sy, sz);
        }

        private void TrySpawnSide(int x, int z, int dx, int dz, Transform parent)
        {
            int nx = x + dx;
            int nz = z + dz;
            bool neighborEmpty = !IsValidGridPosition(nx, nz) || gridMap[nx, nz] == GridType.Empty;
            if (!neighborEmpty) return;

            var t = cornerPool.Rent();
            if (t == null) return;

            t.SetParent(parent, false);
            SetWorldScale(t, tileData.CornerWorldScale);

            Vector3 n = new Vector3(dx, 0f, dz);
            Vector3 tangent = new Vector3(-dz, 0f, dx);

            t.localPosition = new Vector3(n.x * tileData.CornerOffsetUnit,
                                          tileData.CornerYOffset,
                                          n.z * tileData.CornerOffsetUnit);

            float yaw = Mathf.Atan2(tangent.x, tangent.z) * Mathf.Rad2Deg;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);

            t.gameObject.SetActive(true);
            spawnedCorners.Add(t);
        }

        private void ClearExisting()
        {
            for (int i = spawnedCorners.Count - 1; i >= 0; i--)
            {
                var c = spawnedCorners[i];
                if (c != null) { c.gameObject.SetActive(true); cornerPool?.Return(c); }
                spawnedCorners.RemoveAt(i);
            }

            for (int i = spawnedGroundTiles.Count - 1; i >= 0; i--)
            {
                var t = spawnedGroundTiles[i];
                if (t != null) { t.gameObject.SetActive(true); groundTilePool?.Return(t); }
                spawnedGroundTiles.RemoveAt(i);
            }

            for (int i = spawnedObjects.Count - 1; i >= 0; i--)
            {
                var o = spawnedObjects[i];
                if (o != null) { o.SetActive(true); ReturnObjectToPool(o); }
                spawnedObjects.RemoveAt(i);
            }

            groundByCell.Clear();
        }

        private void ReturnObjectToPool(GameObject obj)
        {
            if (levelDatabase?.PlaceableObjects == null) return;
            foreach (var g in levelDatabase.PlaceableObjects)
                g.Despawn(obj);
        }

        private Vector3 GetWorldPosition(int x, int z)
        {
            var cs = tileData != null ? tileData.CellSize : Vector3.one;
            return new Vector3(x * cs.x, 0f, z * cs.z);
        }

        private bool IsValidGridPosition(int x, int z)
        {
            return x >= 0 && x < mapWidth && z >= 0 && z < mapHeight;
        }

        private bool IsOccupied(int x, int z)
        {
            if (!IsValidGridPosition(x, z)) return false;
            var t = gridMap[x, z];
            return t == GridType.Tile || validCharacterTypes.Contains(t);
        }

        private Transform SpawnGroundTile(Vector3 position)
        {
            if (groundTilePool == null) return null;
            var t = groundTilePool.Rent();
            if (t == null) return null;

            t.SetParent(transform, false);
            t.position = position;
            t.rotation = Quaternion.identity;
            t.gameObject.SetActive(true);

            spawnedGroundTiles.Add(t);
            return t;
        }

        private void SpawnCharacter(GridType gridType, Vector3 position)
        {
            if (!gridObjectLookup.TryGetValue(gridType, out var gridObject)) return;

            var obj = gridObject.Spawn();
            if (obj == null) return;

            obj.transform.SetParent(transform, false);
            obj.transform.position = position + Vector3.up * characterHeight;
            obj.transform.rotation = Quaternion.identity;
            obj.SetActive(true);

            spawnedObjects.Add(obj);
        }

        public void GenerateFullMap(int width, int height)
        {
            var map = new GridType[width, height];
            var types = GetAvailableTypes();
            if (types.Count == 0) return;

            for (int x = 0; x < width; x++)
                for (int z = 0; z < height; z++)
                    map[x, z] = types[(x + z) % types.Count];

            GenerateTileMap(map);
        }

        public void GenerateRandomMap(int width, int height, float density, bool doShuffle)
        {
            var map = new GridType[width, height];

            for (int x = 0; x < width; x++)
                for (int z = 0; z < height; z++)
                    map[x, z] = GridType.Empty;

            var types = GetAvailableTypes();
            if (types.Count == 0) { GenerateTileMap(map); return; }

            int total = width * height;
            int count = Mathf.RoundToInt(Mathf.Clamp01(density) * total);

            var positions = new List<Vector2Int>(total);
            for (int x = 0; x < width; x++)
                for (int z = 0; z < height; z++)
                    positions.Add(new Vector2Int(x, z));

            if (doShuffle) ShuffleList(positions);

            for (int i = 0; i < count && i < positions.Count; i++)
            {
                var p = positions[i];
                map[p.x, p.y] = types[i % types.Count];
            }

            GenerateTileMap(map);
        }

        public void GenerateAllRandomMap(int width, int height)
        {
            var map = new GridType[width, height];
            var types = GetAvailableTypes();
            var rng = new System.Random();

            for (int x = 0; x < width; x++)
            for (int z = 0; z < height; z++)
            {
                int choice = rng.Next(0, 3);
                if (choice == 0) map[x, z] = GridType.Empty;
                else if (choice == 1) map[x, z] = GridType.Tile;
                else map[x, z] = types.Count > 0 ? types[rng.Next(types.Count)] : GridType.Empty;
            }

            GenerateTileMap(map);
        }

        private List<GridType> GetAvailableTypes()
        {
            var list = new List<GridType>();
            if (levelDatabase?.PlaceableObjects != null)
                foreach (var g in levelDatabase.PlaceableObjects)
                    if (validCharacterTypes.Contains(g.GridType))
                        list.Add(g.GridType);
            return list;
        }

        public void ShuffleList<T>(List<T> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                T tmp = list[i];
                int r = Random.Range(i, list.Count);
                list[i] = list[r];
                list[r] = tmp;
            }
        }

        private void OnDestroy()
        {
            ClearExisting();
            groundTilePool?.Dispose();
            cornerPool?.Dispose();

            if (levelDatabase?.PlaceableObjects != null)
                foreach (var g in levelDatabase.PlaceableObjects)
                    g.DisposePool();
        }
    }
}
