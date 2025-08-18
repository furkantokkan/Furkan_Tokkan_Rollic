namespace Core.Runtime.ColorAtlas
{
    public enum BaseColor
    {
        Red = 0, Blue = 1, Green = 2, Yellow = 3,
        Purple = 4, Orange = 5, Pink = 6, Cyan = 7,
        Brown = 8, White = 9, Black = 10, Gray = 11
    }
    
    public enum ColorTone  
    {
        Dark = 0, Medium = 1, Light = 2, Bright = 3,
        Pale = 4, Vibrant = 5, Neon = 6, Pastel = 7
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
        
        public static AtlasColor RedBright => new AtlasColor(BaseColor.Red, ColorTone.Bright);
        public static AtlasColor BlueMedium => new AtlasColor(BaseColor.Blue, ColorTone.Medium);
        public static AtlasColor GreenVibrant => new AtlasColor(BaseColor.Green, ColorTone.Vibrant);
        public static AtlasColor Red => new AtlasColor(BaseColor.Red, ColorTone.Vibrant);
        public static AtlasColor Green => new AtlasColor(BaseColor.Green, ColorTone.Vibrant);
        public static AtlasColor Pink => new AtlasColor(BaseColor.Pink, ColorTone.Bright);
        public static AtlasColor Blue => new AtlasColor(BaseColor.Blue, ColorTone.Vibrant);
        public static AtlasColor Yellow => new AtlasColor(BaseColor.Yellow, ColorTone.Bright);
        public static AtlasColor Teal => new AtlasColor(BaseColor.Cyan, ColorTone.Medium);
        public static AtlasColor Purple => new AtlasColor(BaseColor.Purple, ColorTone.Vibrant);
        public static AtlasColor Gray => new AtlasColor(BaseColor.Gray, ColorTone.Medium);
    }
}