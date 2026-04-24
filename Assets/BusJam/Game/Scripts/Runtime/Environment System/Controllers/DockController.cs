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
        readonly CompositeDisposable cd = new CompositeDisposable();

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

        void OnEnable()
        {
            MessageBroker.Default.Receive<RestartLevelEvent>().Subscribe(_ => ResetAll()).AddTo(cd);
            MessageBroker.Default.Receive<NextLevelEvent>().Subscribe(_ => ResetAll()).AddTo(cd);
        }

        void OnDisable() => cd.Clear();

        public bool TryReserveSpot(GridType color, out int index, out Vector3 world, out Quaternion worldRot)
        {
            index = -1;
            world = Vector3.zero;
            worldRot = Quaternion.identity;

            for (int i = 0; i < slots.Count; i++)
            {
                if (occupied[i]) continue;
                occupied[i] = true;
                colors[i] = color;
                index = i;
                var t = slots[i];
                world = t.position;
                worldRot = t.rotation;

                if (IsFull())
                    MessageBroker.Default.Publish(new DockFullEvent());

                return true;
            }
            return false;
        }

        public bool TryGetSpotPose(int index, out Vector3 world, out Quaternion worldRot)
        {
            world = Vector3.zero;
            worldRot = Quaternion.identity;
            if (index < 0 || index >= slots.Count) return false;
            var t = slots[index];
            world = t.position;
            worldRot = t.rotation;
            return true;
        }

        public void FreeSpot(int index)
        {
            if (index < 0 || index >= occupied.Count) return;
            occupied[index] = false;
            colors[index] = GridType.Empty;
        }

        public bool IsFull()
        {
            for (int i = 0; i < occupied.Count; i++)
                if (!occupied[i]) return false;
            return true;
        }

        public bool HasAvailableSpot()
        {
            return !IsFull();
        }

        public IEnumerable<int> OccupiedIndicesWithColor(GridType color)
        {
            for (int i = 0; i < slots.Count; i++)
                if (occupied[i] && colors[i] == color)
                    yield return i;
        }

        public void ResetAll()
        {
            for (int i = 0; i < occupied.Count; i++)
            {
                occupied[i] = false;
                colors[i] = GridType.Empty;
            }
        }
    }
}
