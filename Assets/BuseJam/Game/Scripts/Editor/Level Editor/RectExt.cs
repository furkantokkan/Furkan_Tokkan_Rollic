using UnityEngine;

namespace BusJam.LevelEditor
{
    public static class RectExt
    {
        public static Rect Padding(this Rect r, float p) =>
            new Rect(r.x + p, r.y + p, r.width - 2 * p, r.height - 2 * p);
    }
}