// Game/Runtime/Level/TileController.cs
using System;
using System.Collections.Generic;
using Core.Extensions;
using Core.Pool;
using Core.Runtime.ColorAtlas;
using Game.Runtime.Actor;
using Game.Runtime.EnviromentSystem;
using Game.Runtime.Gameplay;
using Sirenix.OdinInspector;
using UnityEngine;
using CharacterController = Game.Runtime.Actor.CharacterController;

namespace Game.Runtime.Level
{
    public class TileController : MonoBehaviour
    {
        [Header("Data Sources")]
        [SerializeField] private LevelDatabase levelDatabase;
        [SerializeField] private TileData tileData;

        [Header("Debug Grid Settings")]
        [SerializeField] private int debugMapWidth = 8;
        [SerializeField] private int debugMapHeight = 8;

        [Header("Spawn Heights")]
        [SerializeField] private float characterHeight = 0.2f;

        [Header("Character Color")]
        [SerializeField] private bool randomizeCharacterTone = false;

        private readonly HashSet<GridType> validCharacterTypes = new HashSet<GridType>
        {
            GridType.Red, GridType.Green, GridType.Pink, GridType.Blue, GridType.Yellow, GridType.Teal, GridType.Purple
        };

        private ComponentPool<Transform> groundTilePool;
        private ComponentPool<Transform> cornerPool;

        private readonly Dictionary<GridType, GridObject> gridObjectLookup = new Dictionary<GridType, GridObject>();

        private GridType[,] gridMap;
        private int mapWidth;
        private int mapHeight;

        private readonly List<Transform> spawnedGroundTiles = new List<Transform>();
        private readonly List<GameObject> spawnedObjects = new List<GameObject>();
        private readonly List<Transform> spawnedCorners = new List<Transform>();
        private readonly Dictionary<Vector2Int, Transform> groundByCell = new Dictionary<Vector2Int, Transform>();

        private readonly Dictionary<Vector2Int, CharacterController> occupantByCell = new Dictionary<Vector2Int, CharacterController>();

        private bool initialized;

        public int MapWidth => mapWidth;
        public int MapHeight => mapHeight;
        public GridType[,] Map => gridMap;

        #region Editor Buttons
        [Button("Generate Full Level"), PropertyOrder(-1)]
        private void GenerateFullLevel()
        {
            EnsureInitialized();
            GenerateFullMap(debugMapWidth, debugMapHeight);
        }

        [Button("Generate Random Level (Empty+Colors)"), PropertyOrder(-1)]
        private void GenerateRandomLevel()
        {
            EnsureInitialized();
            GenerateRandomMap(debugMapWidth, debugMapHeight, 0.30f, true);
        }

        [Button("Generate All Random (Empty+Tile+Colors)"), PropertyOrder(-1)]
        private void GenerateAllRandomLevel()
        {
            EnsureInitialized();
            GenerateAllRandomMap(debugMapWidth, debugMapHeight);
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

            initialized = false;
            gridMap = null;
        }
        #endregion

        private void EnsureInitialized()
        {
            if (initialized) return;
            if (tileData == null || levelDatabase == null) return;

            InitializePools();
            SetupLookup();
            initialized = true;
        }

        private void InitializePools()
        {
            if (tileData?.TilePrefab != null)
                groundTilePool = new ComponentPool<Transform>(tileData.TilePrefab.transform, transform);

            if (tileData?.CornerPrefab != null)
                cornerPool = new ComponentPool<Transform>(tileData.CornerPrefab.transform, transform);

            if (levelDatabase?.PlaceableObjects == null) return;
            foreach (var g in levelDatabase.PlaceableObjects)
                g?.InitPool(transform);
        }

        private void SetupLookup()
        {
            gridObjectLookup.Clear();
            if (levelDatabase?.PlaceableObjects == null) return;

            foreach (var g in levelDatabase.PlaceableObjects)
                if (g != null && !gridObjectLookup.ContainsKey(g.GridType))
                    gridObjectLookup[g.GridType] = g;
        }

        public GridType[,] BuildGridFromLevelData(LevelData data, out int w, out int h)
        {
            w = Mathf.Max(1, data.Width);
            h = Mathf.Max(1, data.Height);

            var map = new GridType[w, h];
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    map[x, y] = GridType.Empty;

            var infos = data.GeneratorInformation;
            for (int i = 0; i < infos.Length; i++)
            {
                int x = infos[i].GridPosition.X;
                int y = infos[i].GridPosition.Y;
                if ((uint)x < w && (uint)y < h) 
                    map[x, y] = infos[i].GridType;
            }
            return map;
        }

        public void GenerateTileMap(GridType[,] map)
        {
            EnsureInitialized();
            if (!initialized || map == null) return;

            ClearExisting();

            gridMap = map;
            mapWidth = map.GetLength(0);
            mapHeight = map.GetLength(1);

            for (int x = 0; x < mapWidth; x++)
            {
                for (int y = 0; y < mapHeight; y++)
                {
                    var t = gridMap[x, y];
                    var localPos = GetLocalPosition(x, y);

                    if (t == GridType.Tile || validCharacterTypes.Contains(t))
                    {
                        var tileT = SpawnGroundTileLocal(localPos);
                        if (tileT != null) groundByCell[new Vector2Int(x, y)] = tileT;
                    }

                    if (validCharacterTypes.Contains(t))
                        SpawnCharacterLocal(t, new Vector2Int(x, y), localPos + Vector3.up * characterHeight);
                }
            }

            GeneratePerimeter();
        }

        private void GeneratePerimeter()
        {
            if (cornerPool == null) return;

            for (int x = 0; x < mapWidth; x++)
                for (int y = 0; y < mapHeight; y++)
                {
                    if (!IsOccupied(x, y)) continue;
                    if (!groundByCell.TryGetValue(new Vector2Int(x, y), out var parent)) continue;

                    TrySpawnSide(x, y, -1, 0, parent);
                    TrySpawnSide(x, y, 1, 0, parent);
                    TrySpawnSide(x, y, 0, 1, parent);
                    TrySpawnSide(x, y, 0, -1, parent);
                }
        }

        private static void SetWorldScale(Transform t, Vector3 worldScale)
        {
            var ps = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.localScale = new Vector3(
                ps.x != 0f ? worldScale.x / ps.x : worldScale.x,
                ps.y != 0f ? worldScale.y / ps.y : worldScale.y,
                ps.z != 0f ? worldScale.z / ps.z : worldScale.z
            );
        }

        private void TrySpawnSide(int x, int y, int dx, int dy, Transform parent)
        {
            int nx = x + dx, ny = y + dy;
            bool neighborEmpty = !IsValidGridPosition(nx, ny) || gridMap[nx, ny] == GridType.Empty;
            if (!neighborEmpty) return;

            var t = cornerPool.Rent();
            if (t == null) return;

            t.SetParent(parent, false);
            SetWorldScale(t, tileData.CornerWorldScale);

            Vector3 n = new Vector3(dx, 0f, dy);
            Vector3 tangent = new Vector3(-dy, 0f, dx);

            t.localPosition = new Vector3(n.x * tileData.CornerOffsetUnit, tileData.CornerYOffset, n.z * tileData.CornerOffsetUnit);
            t.localRotation = Quaternion.Euler(0f, Mathf.Atan2(tangent.x, tangent.z) * Mathf.Rad2Deg, 0f);

            t.gameObject.SetActive(true);
            spawnedCorners.Add(t);
        }

        private void ClearExisting()
        {
            ReturnAndClearList(spawnedCorners, c =>
            {
                if (c != null) { c.gameObject.SetActive(true); cornerPool?.Return(c); }
            });

            ReturnAndClearList(spawnedGroundTiles, t =>
            {
                if (t != null) { t.gameObject.SetActive(true); groundTilePool?.Return(t); }
            });

            ReturnAndClearList(spawnedObjects, o =>
            {
                if (o != null) { o.SetActive(true); ReturnObjectToPool(o); }
            });

            groundByCell.Clear();
            occupantByCell.Clear();
        }

        private static void ReturnAndClearList<T>(List<T> list, Action<T> returnAction)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                returnAction?.Invoke(list[i]);
                list.RemoveAt(i);
            }
        }

        private void ReturnObjectToPool(GameObject obj)
        {
            if (levelDatabase?.PlaceableObjects == null) return;
            foreach (var g in levelDatabase.PlaceableObjects)
                g.Despawn(obj);
        }

        private Vector3 GetLocalPosition(int x, int y)
        {
            var cs = tileData != null ? tileData.CellSize : Vector3.one;
            return new Vector3(x * cs.x, 0f, y * cs.z);
        }

        private bool IsValidGridPosition(int x, int y) => (uint)x < mapWidth && (uint)y < mapHeight;

        private bool IsOccupied(int x, int y)
        {
            if (!IsValidGridPosition(x, y)) return false;
            var t = gridMap[x, y];
            return t == GridType.Tile || validCharacterTypes.Contains(t);
        }

        private Transform SpawnGroundTileLocal(Vector3 localPosition)
        {
            if (groundTilePool == null) return null;
            var t = groundTilePool.Rent();
            if (t == null) return null;

            t.SetParent(transform, false);
            t.localPosition = localPosition;
            t.localRotation = Quaternion.identity;
            t.gameObject.SetActive(true);

            spawnedGroundTiles.Add(t);
            return t;
        }

        private void SpawnCharacterLocal(GridType gridType, Vector2Int cell, Vector3 localPosition)
        {
            if (!gridObjectLookup.TryGetValue(gridType, out var gridObject)) return;

            var obj = gridObject.Spawn();
            if (obj == null) return;

            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = localPosition;
            obj.transform.localRotation = Quaternion.identity;
            obj.SetActive(true);

            var cc = obj.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.CurrentCell = cell;
                cc.InitializeColor(gridType);
                cc.PlayIdle();
                occupantByCell[cell] = cc;
            }

            spawnedObjects.Add(obj);
        }

        public void GenerateFullMap(int width, int height)
        {
            var map = new GridType[width, height];
            var types = GetAvailableTypes();
            if (types.Count == 0) return;

            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    map[x, y] = types[(x + y) % types.Count];

            GenerateTileMap(map);
        }

        public void GenerateRandomMap(int width, int height, float density, bool doShuffle)
        {
            var map = new GridType[width, height];
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    map[x, y] = GridType.Empty;

            var types = GetAvailableTypes();
            if (types.Count == 0) { GenerateTileMap(map); return; }

            int total = width * height;
            int count = Mathf.RoundToInt(Mathf.Clamp01(density) * total);

            var positions = new List<Vector2Int>(total);
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    positions.Add(new Vector2Int(x, y));

            if (doShuffle) positions.Shuffle(); // Core.Extensions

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
                for (int y = 0; y < height; y++)
                {
                    int choice = rng.Next(0, 3);
                    if (choice == 0) map[x, y] = GridType.Empty;
                    else if (choice == 1) map[x, y] = GridType.Tile;
                    else map[x, y] = types.Count > 0 ? types[rng.Next(types.Count)] : GridType.Empty;
                }

            GenerateTileMap(map);
        }

        private List<GridType> GetAvailableTypes()
        {
            var list = new List<GridType>();
            if (levelDatabase?.PlaceableObjects == null) return list;

            foreach (var g in levelDatabase.PlaceableObjects)
                if (g != null && validCharacterTypes.Contains(g.GridType))
                    list.Add(g.GridType);

            return list;
        }

        public Vector2Int WorldToCell(Vector3 worldPos)
        {
            var lp = transform.InverseTransformPoint(worldPos);
            float sx = tileData != null ? tileData.CellSize.x : 1f;
            float sz = tileData != null ? tileData.CellSize.z : 1f;
            int x = Mathf.RoundToInt(lp.x / sx);
            int y = Mathf.RoundToInt(lp.z / sz);
            return new Vector2Int(x, y);
        }

        public Vector3 CellToWorldCenter(Vector2Int cell)
        {
            return transform.TransformPoint(GetLocalPosition(cell.x, cell.y));
        }

        public Vector2 CellSizeXZ => new Vector2(
            tileData != null ? tileData.CellSize.x : 1f,
            tileData != null ? tileData.CellSize.z : 1f
        );

        public bool InBounds(Vector2Int c) => (uint)c.x < (uint)mapWidth && (uint)c.y < (uint)mapHeight;

        public bool IsTile(Vector2Int c) => InBounds(c) && (gridMap[c.x, c.y] == GridType.Tile || validCharacterTypes.Contains(gridMap[c.x, c.y]));

        public bool IsCellOccupied(Vector2Int c) => occupantByCell.ContainsKey(c);

        public CharacterController GetOccupant(Vector2Int c) => occupantByCell.TryGetValue(c, out var cc) ? cc : null;

        public void SetOccupant(Vector2Int c, CharacterController cc)
        {
            if (cc == null) { occupantByCell.Remove(c); return; }
            occupantByCell[c] = cc;
        }

        public void MoveOccupant(Vector2Int from, Vector2Int to)
        {
            if (!occupantByCell.TryGetValue(from, out var cc)) return;
            occupantByCell.Remove(from);
            occupantByCell[to] = cc;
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
