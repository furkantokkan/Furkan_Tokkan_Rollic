using System;
using System.Collections.Generic;
using UnityEngine;
using Core.Extensions;
using Game.Runtime.Actor;
using Game.Runtime.Gameplay;

namespace Game.Runtime.Level
{
    [CreateAssetMenu(fileName = "Level Data", menuName = "Game/Level/Level Data")]
    public class LevelData : ScriptableObject
    {
        [SerializeField] int width = 8;
        [SerializeField] int height = 8;
        [SerializeField] float timeLimit = 100f;
        [SerializeField] LevelGeneratorInformation[] generatorInformation;
        [SerializeField] BusType[] busOrder;

        public int Width => width;
        public int Height => height;
        public float TimeLimit => timeLimit;
        public LevelGeneratorInformation[] GeneratorInformation => generatorInformation;
        public BusType[] BusOrder => busOrder;

        [ContextMenu("Generate/Fill Tiles Only")]
        void FillTilesOnly()
        {
            var list = new List<LevelGeneratorInformation>(width * height);
            ForEachCell((x, y) =>
                list.Add(new LevelGeneratorInformation(GridType.Tile, new GridPosition(x, y), CharacterStatusType.None)));
            generatorInformation = list.ToArray();
            MarkDirty();
        }

        [ContextMenu("Generate/Clear")]
        void ClearGenerator()
        {
            generatorInformation = Array.Empty<LevelGeneratorInformation>();
            MarkDirty();
        }

        void ForEachCell(Action<int, int> act)
        {
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    act(x, y);
        }

#if UNITY_EDITOR
        void MarkDirty()
        {
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneView.RepaintAll();
        }
        public void EditorApply(int width, int height, float timeLimit, LevelGeneratorInformation[] generator)
        {
            this.width = width;
            this.height = height;
            this.timeLimit = timeLimit;            
            this.generatorInformation = generator ?? Array.Empty<LevelGeneratorInformation>();
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();
        }
        public void EditorSetBusOrder(BusType[] busOrder)
        {
            this.busOrder = busOrder ?? Array.Empty<BusType>();
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();
        }
        public void EditorClearGrid()
        {
            generatorInformation = Array.Empty<LevelGeneratorInformation>();
        }
#else

        void MarkDirty() { }
#endif
    }
}