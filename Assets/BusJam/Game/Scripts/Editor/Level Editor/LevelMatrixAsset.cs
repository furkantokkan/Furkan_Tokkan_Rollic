using System;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using UnityEngine;
using Game.Runtime.Gameplay;

namespace BusJam.LevelEditor
{
    [CreateAssetMenu(fileName = "LevelMatrixAsset", menuName = "BusJam/Level/Level Matrix Asset")]
    public class LevelMatrixAsset : SerializedScriptableObject
    {
        [MinValue(1), OnValueChanged(nameof(ResizeGrid))]
        [SerializeField] private int width = 12;

        [MinValue(1), OnValueChanged(nameof(ResizeGrid))]
        [SerializeField] private int height = 12;

        [OdinSerialize] public Cell[,] Grid;

        public int Width => width;
        public int Height => height;

        [Serializable]
        public class Cell
        {
            public GridType Type = GridType.None;
            [Range(0, 359)] public float RotY = 0f; 
        }

        private void ResizeGrid()
        {
            width = Mathf.Max(1, width);
            height = Mathf.Max(1, height);

            var newGrid = new Cell[width, height];

            if (Grid != null)
            {
                int w = Mathf.Min(width, Grid.GetLength(0));
                int h = Mathf.Min(height, Grid.GetLength(1));
                for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    newGrid[x, y] = Grid[x, y];
            }

            for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                newGrid[x, y] ??= new Cell();

            Grid = newGrid;

#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}