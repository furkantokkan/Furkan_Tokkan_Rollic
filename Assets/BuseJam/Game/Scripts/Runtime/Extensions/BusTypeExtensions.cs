using Core.Runtime.ColorAtlas;
using Game.Runtime.Gameplay;

namespace Game.Runtime.Extensions
{
    public static class BusTypeExtensions
    {
        public static BaseColor ToBaseColor(this BusType t)
        {
            switch (t)
            {
                case BusType.Red: return BaseColor.Red;
                case BusType.Pink: return BaseColor.Pink;
                case BusType.Purple: return BaseColor.Purple;
                case BusType.Blue: return BaseColor.Blue;
                case BusType.Teal: return BaseColor.Cyan;
                case BusType.Green: return BaseColor.Green;
                case BusType.Yellow: return BaseColor.Yellow;
                default: return BaseColor.Gray;
            }
        }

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
    }
}