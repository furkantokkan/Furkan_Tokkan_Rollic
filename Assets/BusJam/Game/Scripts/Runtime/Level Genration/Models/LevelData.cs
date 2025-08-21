using System;
using UnityEngine;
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