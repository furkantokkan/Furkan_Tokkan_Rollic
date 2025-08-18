using UnityEngine;
using Core.Pool;

namespace Game.Runtime.Level
{
    [System.Serializable]
    public class GridObject
    {
        [SerializeField] GridType gridType;
        public GridType GridType => gridType;

        [SerializeField] GameObject prefab;
        public GameObject Prefab => prefab;

        [SerializeField] Color editorColor;
        public Color EditorColor => editorColor;

        private ComponentPool<Transform> pool;

        public void InitPool(Transform parent = null)
        {
            if (prefab == null) return;

            var transformPrefab = prefab.transform;
            pool = new ComponentPool<Transform>(transformPrefab, parent);
        }

        public GameObject Spawn()
        {
            var transform = pool?.Rent();
            return transform?.gameObject;
        }

        public void Despawn(GameObject obj)
        {
            if (obj != null)
            {
                pool?.Return(obj.transform);
            }
        }

        public void DisposePool()
        {
            pool?.Dispose();
        }

        public bool CharacterGrid(GridType type)
        {
            int typeID = (int)type;
            return typeID >= 10 && typeID < 100;
        }
    }
}