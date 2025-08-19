using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime.Level
{
    public interface ILevelService
    {
        GridType[,] CurrentGrid { get; }
        int Width { get; }
        int Height { get; }

        void LoadFromLevelData(LevelData data);
        void LoadLevelFromDatabaseIndex(int index);

        bool TryGetPathOnTiles(Vector2Int start, Vector2Int goal, out List<Vector2Int> path);
        bool IsCharacterClickable(Vector2Int characterCell, Vector2Int goalCell);

        Vector2Int WorldToCell(Vector3 worldPos);
        Vector3 CellToWorldCenter(Vector2Int cell);

        Vector2 CellSizeXZ { get; }
    }
}