using System;
using System.Collections.Generic;
using UnityEngine;
using Core.Pool;
using Sirenix.OdinInspector;
using Game.Runtime.EnviromentSystem;
using Game.Runtime.Gameplay;
using CharacterController = Game.Runtime.Actor.CharacterController;

namespace Game.Runtime.Level
{
    public class TileService : MonoBehaviour
    {
        [Header("Spawn Heights")]
        [SerializeField] private float characterHeight = 0.2f;

        [SerializeField] private bool centerOnTransform = true;

        private LevelDatabase levelDatabase;
        private TileData tileData;

        public bool IsInitialized => initialized;

        readonly HashSet<GridType> validCharacterTypes = new()
        {
            GridType.Red, GridType.Green, GridType.Pink, GridType.Blue,
            GridType.Yellow, GridType.Teal, GridType.Purple
        };

        ComponentPool<Transform> groundTilePool;
        ComponentPool<Transform> cornerPool;

        readonly Dictionary<GridType, GridObject> gridObjectLookup = new();
        GridType[,] gridMap;
        int mapWidth;
        int mapHeight;

        readonly List<Transform> spawnedGroundTiles = new();
        readonly List<GameObject> spawnedObjects = new();
        readonly List<Transform> spawnedCorners = new();

        readonly Dictionary<Vector2Int, Transform> groundByCell = new();
        readonly Dictionary<Vector2Int, CharacterController> occupantByCell = new();

        bool initialized;
        int frontRowY = -1;
        Vector3 gridOriginLocal = Vector3.zero;

        public int MapWidth => mapWidth;
        public int MapHeight => mapHeight;
        public GridType[,] Map => gridMap;
        public int FrontRowY => frontRowY;

        public void Initialize(LevelDatabase db, TileData data)
        {
            levelDatabase = db;
            tileData = data;
            EnsureInitialized();
        }

        public void ClearAll()
        {
            for (int i = 0; i < spawnedGroundTiles.Count; i++) if (spawnedGroundTiles[i]) Destroy(spawnedGroundTiles[i].gameObject);
            for (int i = 0; i < spawnedCorners.Count; i++) if (spawnedCorners[i]) Destroy(spawnedCorners[i].gameObject);
            for (int i = 0; i < spawnedObjects.Count; i++) if (spawnedObjects[i]) Destroy(spawnedObjects[i]);
            spawnedGroundTiles.Clear();
            spawnedCorners.Clear();
            spawnedObjects.Clear();
            groundByCell.Clear();
            occupantByCell.Clear();
            gridMap = null;
            mapWidth = 0;
            mapHeight = 0;
            frontRowY = -1;
            gridOriginLocal = Vector3.zero;
        }

        void EnsureInitialized()
        {
            if (initialized) return;
            if (tileData == null || levelDatabase == null) return;
            InitializePools();
            SetupLookup();
            initialized = true;
        }

        void InitializePools()
        {
            if (tileData?.TilePrefab != null)
                groundTilePool = new ComponentPool<Transform>(tileData.TilePrefab.transform, transform);
            if (tileData?.CornerPrefab != null)
                cornerPool = new ComponentPool<Transform>(tileData.CornerPrefab.transform, transform);

            if (levelDatabase?.PlaceableObjects != null)
                foreach (var g in levelDatabase.PlaceableObjects)
                    g.InitPool(transform);
        }

        void SetupLookup()
        {
            gridObjectLookup.Clear();
            if (levelDatabase?.PlaceableObjects == null) return;
            foreach (var g in levelDatabase.PlaceableObjects)
                if (!gridObjectLookup.ContainsKey(g.GridType))
                    gridObjectLookup[g.GridType] = g;
        }

        public GridType[,] BuildGridFromLevelData(LevelData data)
        {
            int w = Mathf.Max(1, data.Width);
            int h = Mathf.Max(1, data.Height);
            var map = new GridType[w, h];
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    map[x, y] = GridType.Empty;

            var infos = data.GeneratorInformation;
            for (int i = 0; i < infos.Length; i++)
            {
                int x = infos[i].GridPosition.X;
                int y = infos[i].GridPosition.Y;
                if (x >= 0 && y >= 0 && x < w && y < h)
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

            var cs = tileData != null ? tileData.CellSize : Vector3.one;
            gridOriginLocal = centerOnTransform
                ? new Vector3(-(mapWidth - 1) * cs.x * 0.5f, 0f, -(mapHeight - 1) * cs.z * 0.5f)
                : Vector3.zero;

            for (int x = 0; x < mapWidth; x++)
            {
                for (int y = 0; y < mapHeight; y++)
                {
                    var t = gridMap[x, y];
                    var localPos = GetLocalPosition(x, y);

                    if (t == GridType.Tile)
                    {
                        var tileT = SpawnGroundTileLocal(localPos);
                        groundByCell[new Vector2Int(x, y)] = tileT;
                    }
                    else if (validCharacterTypes.Contains(t))
                    {
                        var tileT = SpawnGroundTileLocal(localPos);
                        groundByCell[new Vector2Int(x, y)] = tileT;
                        SpawnCharacterLocal(t, new Vector2Int(x, y), localPos + Vector3.up * characterHeight);
                    }
                }
            }

            GeneratePerimeter();
            RecomputeFrontRow();
        }

        void GeneratePerimeter()
        {
            if (cornerPool == null) return;

            for (int x = 0; x < mapWidth; x++)
            {
                for (int y = 0; y < mapHeight; y++)
                {
                    if (!IsOccupied(x, y)) continue;
                    if (!groundByCell.TryGetValue(new Vector2Int(x, y), out var parent)) continue;

                    TrySpawnSide(x, y, -1, 0, parent);
                    TrySpawnSide(x, y, +1, 0, parent);
                    TrySpawnSide(x, y, 0, +1, parent);
                    TrySpawnSide(x, y, 0, -1, parent);
                }
            }
        }

        static void SetWorldScale(Transform t, Vector3 worldScale)
        {
            var ps = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.localScale = new Vector3(
                ps.x != 0f ? worldScale.x / ps.x : worldScale.x,
                ps.y != 0f ? worldScale.y / ps.y : worldScale.y,
                ps.z != 0f ? worldScale.z / ps.z : worldScale.z
            );
        }

        void TrySpawnSide(int x, int y, int dx, int dy, Transform parent)
        {
            int nx = x + dx;
            int ny = y + dy;
            bool neighborEmpty = !IsValidGridPosition(nx, ny) || gridMap[nx, ny] == GridType.Empty;
            if (!neighborEmpty) return;

            var t = cornerPool.Rent();
            if (t == null) return;

            t.SetParent(parent, false);
            SetWorldScale(t, tileData.CornerWorldScale);

            Vector3 n = new(dx, 0f, dy);
            Vector3 tangent = new(-dy, 0f, dx);

            t.localPosition = new Vector3(n.x * tileData.CornerOffsetUnit, tileData.CornerYOffset, n.z * tileData.CornerOffsetUnit);
            float yaw = Mathf.Atan2(tangent.x, tangent.z) * Mathf.Rad2Deg;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            t.gameObject.SetActive(true);
            spawnedCorners.Add(t);
        }

        void ClearExisting()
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
            occupantByCell.Clear();
            frontRowY = -1;
            gridOriginLocal = Vector3.zero;
        }

        void ReturnObjectToPool(GameObject obj)
        {
            if (levelDatabase?.PlaceableObjects == null) return;
            foreach (var g in levelDatabase.PlaceableObjects)
                g.Despawn(obj);
        }

        Vector3 GetLocalPosition(int x, int y)
        {
            var cs = tileData != null ? tileData.CellSize : Vector3.one;
            return gridOriginLocal + new Vector3(x * cs.x, 0f, y * cs.z);
        }

        bool IsValidGridPosition(int x, int y) => x >= 0 && x < mapWidth && y >= 0 && y < mapHeight;

        bool IsOccupied(int x, int y)
        {
            if (!IsValidGridPosition(x, y)) return false;
            var t = gridMap[x, y];
            return t == GridType.Tile || validCharacterTypes.Contains(t);
        }

        Transform SpawnGroundTileLocal(Vector3 localPosition)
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

        void SpawnCharacterLocal(GridType gridType, Vector2Int cell, Vector3 localPosition)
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

        void OnDestroy()
        {
            ClearExisting();
            groundTilePool?.Dispose();
            cornerPool?.Dispose();
            if (levelDatabase?.PlaceableObjects != null)
                foreach (var g in levelDatabase.PlaceableObjects)
                    g.DisposePool();
        }

        void RecomputeFrontRow()
        {
            frontRowY = -1;
            if (gridMap == null) return;

            for (int y = 0; y < mapHeight; y++)
            {
                bool any = false;
                for (int x = 0; x < mapWidth; x++)
                {
                    var t = gridMap[x, y];
                    if (t == GridType.Tile || validCharacterTypes.Contains(t)) { any = true; break; }
                }
                if (any) frontRowY = y;
            }
        }

        public bool InBounds(Vector2Int c) => c.x >= 0 && c.x < mapWidth && c.y >= 0 && c.y < mapHeight;
        public bool IsTile(Vector2Int c) => InBounds(c) && (gridMap[c.x, c.y] == GridType.Tile || validCharacterTypes.Contains(gridMap[c.x, c.y]));
        public bool IsCellOccupied(Vector2Int c) => occupantByCell.ContainsKey(c);
        public void SetOccupant(Vector2Int c, CharacterController cc) { if (cc == null) { occupantByCell.Remove(c); return; } occupantByCell[c] = cc; }
        public void MoveOccupant(Vector2Int from, Vector2Int to) { if (!occupantByCell.TryGetValue(from, out var cc)) return; occupantByCell.Remove(from); occupantByCell[to] = cc; }

        //public Vector2Int WorldToCell(Vector3 worldPos)
        //{
        //    var lp = transform.InverseTransformPoint(worldPos) - gridOriginLocal;
        //    float sx = tileData != null ? tileData.CellSize.x : 1f;
        //    float sz = tileData != null ? tileData.CellSize.z : 1f;
        //    int x = Mathf.RoundToInt(lp.x / sx);
        //    int y = Mathf.RoundToInt(lp.z / sz);
        //    return new Vector2Int(x, y);
        //}

        public Vector3 CellToWorldCenter(Vector2Int cell) => transform.TransformPoint(GetLocalPosition(cell.x, cell.y));
        public Vector2 CellSizeXZ => new(tileData != null ? tileData.CellSize.x : 1f, tileData != null ? tileData.CellSize.z : 1f);
        //public bool IsWalkable(Vector2Int c, Vector2Int start) => InBounds(c) && IsTile(c) && (!IsCellOccupied(c) || c == start);
    }
}
