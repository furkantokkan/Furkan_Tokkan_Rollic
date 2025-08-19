namespace Core.Runtime.ColorAtlas
{
    public enum BaseColor
    {
        Red,
        Pink,
        Purple,
        Blue,
        Cyan,
        Green,
        Yellow,
        Gray
    }

    public enum ColorTone
    {
        Pastel = 13
    }

    [System.Serializable]
    public struct AtlasColor
    {
        public BaseColor baseColor;
        public ColorTone tone;

        public AtlasColor(BaseColor color, ColorTone colorTone)
        {
            baseColor = color;
            tone = colorTone;
        }

        public int GetColorIndex() => (int)baseColor;
        public int GetToneIndex() => (int)tone;
        public bool SameBaseColor(AtlasColor other) => baseColor == other.baseColor;
        public override string ToString() => $"{baseColor}_{tone}";
    }
}