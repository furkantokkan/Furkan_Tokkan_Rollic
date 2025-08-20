using Core.Runtime.ColorAtlas;
using Game.Runtime.Gameplay;

namespace Game.Runtime.Extensions
{
    public static class BusTypeExtensions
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

        public static int ToAtlasVerticalIndex(this BusType t)
        {
            switch (t)
            {
                case BusType.Red: return 1;
                case BusType.Pink: return 2;
                case BusType.Purple: return 3;
                case BusType.Blue: return 5;
                case BusType.Teal: return 6; // Cyan
                case BusType.Green: return 9;
                case BusType.Yellow: return 11;
                default: return 1;
            }
        }

        public static BaseColor ToBaseColor(this BusType t) => (BaseColor)ToAtlasVerticalIndex(t);
    }
} 
