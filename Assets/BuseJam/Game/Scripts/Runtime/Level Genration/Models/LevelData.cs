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
        [SerializeField] private int width = 8;
        [SerializeField] private int height = 8;
        [SerializeField] private LevelGeneratorInformation[] generatorInformation;

        [SerializeField] private BusType[] busOrder;
        public BusType[] BusOrder => busOrder;

        public int Width => width;
        public int Height => height;
        public LevelGeneratorInformation[] GeneratorInformation => generatorInformation;

        float emprtRatio = 0.10f;

        static readonly GridType[] CharacterColors =
        {
            GridType.Red, GridType.Green, GridType.Pink,
            GridType.Blue, GridType.Yellow, GridType.Teal, GridType.Purple
        };

        [ContextMenu("Generate/Fill Tiles Only")]
        void FillTilesOnly()
        {
            var list = new List<LevelGeneratorInformation>(width * height);
            ForEachCell((x, y) =>
            {
                list.Add(new LevelGeneratorInformation(GridType.Tile, new GridPosition(x, y), CharacterStatusType.None));
            });

            generatorInformation = list.ToArray();
            MarkDirty();
        }

        [ContextMenu("Generate/Random (Tiles + Triplets)")]
        void GenerateRandomTriplets()
        {
            int total = width * height;

            // Tüm hücrelerin listesi
            var all = new List<Vector2Int>(total);
            ForEachCell((x, y) => all.Add(new Vector2Int(x, y)));
            all.Shuffle(); // CoreExtensions

            // Boþ býrakýlacak hücreler
            int emptyCount = Mathf.Clamp(Mathf.RoundToInt(emprtRatio * total), 0, total);
            var emptySet = new HashSet<Vector2Int>();
            for (int i = 0; i < emptyCount && i < all.Count; i++)
                emptySet.Add(all[i]);

            // Boþ olmayan uygun hücreler
            var usable = new List<Vector2Int>(total - emptySet.Count);
            ForEachCell((x, y) =>
            {
                var c = new Vector2Int(x, y);
                if (!emptySet.Contains(c))
                    usable.Add(c);
            });
            usable.Shuffle();

            int tripletSetCount = Mathf.FloorToInt(usable.Count / 3f);

            var characterCells = new List<Vector2Int>(tripletSetCount * 3);
            for (int s = 0, idx = 0; s < tripletSetCount && idx + 2 < usable.Count; s++, idx += 3)
            {
                characterCells.Add(usable[idx + 0]);
                characterCells.Add(usable[idx + 1]);
                characterCells.Add(usable[idx + 2]);
            }
            var characterSet = new HashSet<Vector2Int>(characterCells);

            var list = new List<LevelGeneratorInformation>(total);
            ForEachCell((x, y) =>
            {
                var c = new Vector2Int(x, y);
                if (emptySet.Contains(c) || characterSet.Contains(c)) return;

                list.Add(new LevelGeneratorInformation(GridType.Tile, new GridPosition(x, y), CharacterStatusType.None));
            });

            for (int i = 0; i < characterCells.Count; i += 3)
            {
                var color = CharacterColors.GetRandomItem(); // CoreExtensions
                for (int k = 0; k < 3 && i + k < characterCells.Count; k++)
                {
                    var c = characterCells[i + k];
                    list.Add(new LevelGeneratorInformation(color, new GridPosition(c.x, c.y), CharacterStatusType.None));
                }
            }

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
#else
        void MarkDirty() { }
#endif
    }
}
