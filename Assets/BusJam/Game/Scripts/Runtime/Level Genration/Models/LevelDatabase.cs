using Game.Runtime.Gameplay;
using System.Collections.Generic;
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
                return null;
            }

            if (index < 0 || index >= levels.Length)
            {
                index = Mathf.Clamp(index, 0, levels.Length - 1);
            }

            return levels[index];
        }

        public LevelData GetRandomLevel(System.Random rnd = null)
        {
            if (levels == null || levels.Length == 0)
            {
                return null;
            }

            int idx = rnd != null ? rnd.Next(levels.Length) : Random.Range(0, levels.Length);
            return levels[idx];
        }

        public int GetIndex(LevelData data)
        {
            if (Levels == null || data == null) return -1;
            for (int i = 0; i < Levels.Length; i++)
                if (Levels[i] == data) return i;
            return -1;
        }

#if UNITY_EDITOR
        public int EditorAppendLevel(LevelData data)
        {
            if (data == null) return -1;
            var list = Levels != null ? new List<LevelData>(Levels) : new List<LevelData>();
            list.Add(data);
            levels = list.ToArray();
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();
            return list.Count - 1;
        }

        public bool EditorRemoveLevel(LevelData data)
        {
            if (Levels == null || data == null) return false;
            var list = new List<LevelData>(Levels);
            bool removed = list.Remove(data);
            if (removed)
            {
                levels = list.ToArray();
                UnityEditor.EditorUtility.SetDirty(this);
                UnityEditor.AssetDatabase.SaveAssets();
            }
            return removed;
        }
#endif
    }
}
