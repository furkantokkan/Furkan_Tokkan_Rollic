using UnityEngine;
using Core.Pool;
using Game.Runtime.Gameplay;
using Sirenix.OdinInspector;
using UnityEditor.Callbacks;

namespace Game.Runtime.Level
{
    [System.Serializable]
    public class GridObject
    {
        [SerializeField, OnValueChanged("SetSelectedType"), OnInspectorGUI("SetSelectedType")] GridType gridType;
        public GridType GridType => gridType;


        [SerializeField, HideIf("gridTypeMatch")] GameObject prefab;
        public GameObject Prefab => prefab;

        [SerializeField] Color editorColor;
        public Color EditorColor => editorColor;

        private ComponentPool<Transform> pool;

#if UNITY_EDITOR
        private bool gridTypeMatch;

        private void SetSelectedType()
        {
            gridTypeMatch = gridType == GridType.Empty || gridType == GridType.Tile;
        }
#endif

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