using System.Collections.Generic;
using UnityEngine;
using Game.Runtime.Gameplay;

namespace Game.Runtime.EnviromentSystem
{
    public class DockController : MonoBehaviour
    {
        [SerializeField] private Transform[] dockTiles;

        readonly List<GridType> colorByIndex = new List<GridType>();
        readonly List<bool> occupied = new List<bool>();

        void Awake()
        {
            colorByIndex.Clear();
            occupied.Clear();
            if (dockTiles == null) dockTiles = new Transform[0];
            for (int i = 0; i < dockTiles.Length; i++)
            {
                colorByIndex.Add(GridType.Empty);
                occupied.Add(false);
            }
        }

        public int Capacity => dockTiles != null ? dockTiles.Length : 0;

        public bool TryReserveSpot(GridType color, out int index, out Vector3 worldPos)
        {
            index = -1; worldPos = Vector3.zero;
            if (dockTiles == null || dockTiles.Length == 0) return false;

            for (int i = 0; i < dockTiles.Length; i++)
            {
                if (!occupied[i])
                {
                    occupied[i] = true;
                    colorByIndex[i] = color;
                    index = i;
                    worldPos = dockTiles[i].position;
                    return true;
                }
            }
            return false;
        }

        public void FreeSpot(int index)
        {
            if (index < 0 || dockTiles == null || index >= dockTiles.Length) return;
            occupied[index] = false;
            colorByIndex[index] = GridType.Empty;
        }

        public bool IsFull()
        {
            if (dockTiles == null || dockTiles.Length == 0) return false;
            for (int i = 0; i < dockTiles.Length; i++)
                if (!occupied[i]) return false;
            return true;
        }

        public IEnumerable<int> OccupiedIndicesWithColor(GridType color)
        {
            if (dockTiles == null) yield break;
            for (int i = 0; i < dockTiles.Length; i++)
                if (occupied[i] && colorByIndex[i] == color) yield return i;
        }

        public Vector3 GetWorldPos(int index) =>
            dockTiles != null && index >= 0 && index < dockTiles.Length ? dockTiles[index].position : Vector3.zero;
    }
}
