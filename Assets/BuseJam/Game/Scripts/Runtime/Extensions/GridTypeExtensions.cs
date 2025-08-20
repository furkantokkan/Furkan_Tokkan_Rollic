using Core.Runtime.ColorAtlas;
using Game.Runtime.Gameplay;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime.Extensions
{
    public static class GridTypeExtensions
    {
        public static int ToAtlasVerticalIndex(this GridType t)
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

        public static BaseColor ToBaseColor(this GridType t) => (BaseColor)ToAtlasVerticalIndex(t);
    }
}
