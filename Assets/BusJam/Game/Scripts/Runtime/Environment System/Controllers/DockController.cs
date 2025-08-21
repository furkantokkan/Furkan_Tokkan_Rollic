using System.Collections.Generic;
using UnityEngine;
using Game.Runtime.Gameplay;
using Core.Runtime.Utilities;
using UniRx;

namespace Game.Runtime.EnviromentSystem
{
    public class DockController : MonoBehaviour
    {
        [SerializeField] Transform[] dockTiles;

        readonly List<Transform> slots = new List<Transform>();
        readonly List<bool> occupied = new List<bool>();
        readonly List<GridType> colors = new List<GridType>();

        void Awake()
        {
            if (dockTiles == null) dockTiles = new Transform[0];
            slots.Clear();
            slots.AddRange(dockTiles);
            slots.Sort((a, b) => a.position.x.CompareTo(b.position.x));
            occupied.Clear();
            colors.Clear();
            for (int i = 0; i < slots.Count; i++)
            {
                occupied.Add(false);
                colors.Add(GridType.Empty);
            }
        }

        public bool TryReserveSpot(GridType color, out int index, out Vector3 world)
        {
            index = -1;
            world = Vector3.zero;
            for (int i = 0; i < slots.Count; i++)
            {
                if (occupied[i]) continue;
                occupied[i] = true;
                colors[i] = color;
                index = i;
                world = slots[i].position;
                DebugManager.Log($"[Dock] Reserve idx:{i} color:{color}", DebugManager.MessageType.Log, slots[i]);

                if (IsFull())
                    MessageBroker.Default.Publish(new DockFullEvent());

                return true;
            }
            return false;
        }

        public void FreeSpot(int index)
        {
            if (index < 0 || index >= occupied.Count) return;
            occupied[index] = false;
            colors[index] = GridType.Empty;
            DebugManager.Log($"[Dock] Free idx:{index}", DebugManager.MessageType.Log);
        }

        public bool IsFull()
        {
            for (int i = 0; i < occupied.Count; i++)
                if (!occupied[i]) return false;
            return true;
        }

        public IEnumerable<int> OccupiedIndicesWithColor(GridType color)
        {
            for (int i = 0; i < slots.Count; i++)
                if (occupied[i] && colors[i] == color)
                    yield return i;
        }
    }
}
