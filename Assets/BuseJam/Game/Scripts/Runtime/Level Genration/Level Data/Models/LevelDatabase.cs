using Game.Runtime.Gameplay;
using UnityEngine;

namespace Game.Runtime.Level
{
    [CreateAssetMenu(fileName = "Level Database", menuName = "Game/Level/Level Database")]
    public class LevelDatabase : ScriptableObject
    {
        [SerializeField] private LevelData[] levels;
        [SerializeField] private GridObject[] placeableObjects;

        public LevelData[] Levels => levels;
        public GridObject[] PlaceableObjects => placeableObjects;

        public int LevelCount => levels != null ? levels.Length : 0;
        public bool IsEmpty => LevelCount == 0;

        public LevelData GetLevel(int index)
        {
            if (levels == null || levels.Length == 0)
            {
                Debug.LogWarning($"{name}: Levels array is empty.");
                return null;
            }

            if (index < 0 || index >= levels.Length)
            {
                Debug.LogWarning($"{name}: Level index {index} out of range [0..{levels.Length - 1}]. Clamping.");
                index = Mathf.Clamp(index, 0, levels.Length - 1);
            }

            return levels[index];
        }

        public LevelData GetRandomLevel(System.Random rnd = null)
        {
            if (levels == null || levels.Length == 0)
            {
                Debug.LogWarning($"{name}: Levels array is empty.");
                return null;
            }

            int idx = rnd != null ? rnd.Next(levels.Length) : Random.Range(0, levels.Length);
            return levels[idx];
        }

        public bool TryGetGridObject(GridType type, out GridObject obj)
        {
            obj = null;
            if (placeableObjects == null) return false;

            for (int i = 0; i < placeableObjects.Length; i++)
            {
                var item = placeableObjects[i];
                if (item != null && item.GridType == type)
                {
                    obj = item;
                    return true;
                }
            }

            return false;
        }

        private void OnValidate()
        {
            if (levels == null) return;

            for (int i = 0; i < levels.Length; i++)
            {
                var lvl = levels[i];
                if (lvl == null) continue;

                if (lvl.Width <= 0 || lvl.Height <= 0)
                    Debug.LogWarning($"{name}: Level '{lvl.name}' has non-positive Width/Height.");
            }
        }
    }
}
