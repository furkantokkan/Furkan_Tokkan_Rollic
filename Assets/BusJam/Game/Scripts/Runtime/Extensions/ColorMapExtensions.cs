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
                case BusType.Red: return GridType.Red;
                case BusType.Pink: return GridType.Pink;
                case BusType.Purple: return GridType.Purple;
                case BusType.Blue: return GridType.Blue;
                case BusType.Teal: return GridType.Teal;
                case BusType.Green: return GridType.Green;
                case BusType.Yellow: return GridType.Yellow;
                default: return GridType.Blue;
            }
        }

        public static bool Matches(this BusType bus, GridType grid)
        {
            switch (bus)
            {
                case BusType.Red: return grid == GridType.Red;
                case BusType.Pink: return grid == GridType.Pink;
                case BusType.Purple: return grid == GridType.Purple;
                case BusType.Blue: return grid == GridType.Blue;
                case BusType.Teal: return grid == GridType.Teal;
                case BusType.Green: return grid == GridType.Green;
                case BusType.Yellow: return grid == GridType.Yellow;
                default: return false;
            }
        }

        public static BaseColor ToBaseColor(this GridType t)
        {
            switch (t)
            {
                case GridType.Red: return BaseColor.Red;
                case GridType.Pink: return BaseColor.Pink;
                case GridType.Purple: return BaseColor.Purple;
                case GridType.Blue: return BaseColor.Blue;
                case GridType.Teal: return BaseColor.Cyan; 
                case GridType.Green: return BaseColor.Green;
                case GridType.Yellow: return BaseColor.Yellow;
                default: return BaseColor.Gray;
            }
        }

        public static BaseColor ToBaseColor(this BusType t) => t.ToGridType().ToBaseColor();

        public static int ToAtlasIndex(this BaseColor c)
        {
            switch (c)
            {
                case BaseColor.Red: return 1;
                case BaseColor.Pink: return 2;
                case BaseColor.Purple: return 3;
                case BaseColor.Blue: return 5;
                case BaseColor.Cyan: return 6;
                case BaseColor.Green: return 9;
                case BaseColor.Yellow: return 11;
                default: return 14; // Gray
            }
        }

        public static int ToAtlasIndex(this GridType t) => t.ToBaseColor().ToAtlasIndex();
        public static int ToAtlasIndex(this BusType t) => t.ToBaseColor().ToAtlasIndex();
    }
}
