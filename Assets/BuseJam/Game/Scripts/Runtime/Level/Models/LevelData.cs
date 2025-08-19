using UnityEngine;

namespace Game.Runtime.Level
{
    [CreateAssetMenu(fileName = "Level Data", menuName = "Game/Level/Level Data")]
    public class LevelData : ScriptableObject
    {
        [SerializeField] private int width = 8;
        [SerializeField] private int height = 8;
        [SerializeField] private LevelGeneratorInformation[] generatorInformation;

        public int Width => width;
        public int Height => height;
        public LevelGeneratorInformation[] GeneratorInformation => generatorInformation;
    }
}