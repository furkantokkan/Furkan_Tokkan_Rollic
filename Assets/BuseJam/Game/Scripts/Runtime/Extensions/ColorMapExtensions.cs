using Game.Runtime.Gameplay;
using Core.Runtime.ColorAtlas;

namespace Game.Runtime.Extensions
{
    public static class ColorMapExtensions
    {
        public static GridType ToGridType(this BusType t)
        {
            switch (t)
            {
                case BusType.Blue: return GridType.Blue;
                case BusType.Green: return GridType.Green;
                case BusType.Pink: return GridType.Pink;
                case BusType.Purple: return GridType.Purple;
                case BusType.Red: return GridType.Red;
                case BusType.Teal: return GridType.Teal;
                case BusType.Yellow: return GridType.Yellow;
                default: return GridType.Blue;
            }
        }

        public static int ToAtlasIndex(this GridType t)
        {
            switch (t)
            {
                case GridType.Red: return 1;
                case GridType.Pink: return 2;
                case GridType.Purple: return 3;
                case GridType.Blue: return 5;
                case GridType.Teal: return 6;
                case GridType.Green: return 9;
                case GridType.Yellow: return 11;
                default: return 1;
            }
        }

        public static int ToAtlasIndex(this BusType t) => t.ToGridType().ToAtlasIndex();
        public static BaseColor ToBaseColor(this BusType t) => (BaseColor)t.ToAtlasIndex();
        public static BaseColor ToBaseColor(this GridType t) => (BaseColor)t.ToAtlasIndex();
    }
}