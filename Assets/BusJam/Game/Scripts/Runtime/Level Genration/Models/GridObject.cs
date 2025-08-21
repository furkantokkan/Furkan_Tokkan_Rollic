using UnityEngine;
using Core.Pool;
using Game.Runtime.Gameplay;
using Sirenix.OdinInspector;

namespace Game.Runtime.Level
{
    [System.Serializable]
    public class GridObject
    {
        [SerializeField]
        private GridType gridType;
        public GridType GridType => gridType;

        [SerializeField, HideIf(nameof(HidePrefabField))]
        private GameObject prefab;
        public GameObject Prefab => prefab;

        [SerializeField]
        private Color editorColor = Color.white;
        public Color EditorColor => editorColor;

        private ComponentPool<Transform> pool;

        private bool HidePrefabField => gridType == GridType.Empty || gridType == GridType.Tile;

        public void InitPool(Transform parent = null)
        {
            if (prefab == null) return;
            pool = new ComponentPool<Transform>(prefab.transform, parent);
        }

        public GameObject Spawn()
        {
            var t = pool?.Rent();
            if (t == null) return null;
            return t.gameObject;
        }

        public void Despawn(GameObject obj)
        {
            if (obj == null) return;
            pool?.Return(obj.transform);
        }

        public void DisposePool()
        {
            pool?.Dispose();
        }
    }
}