using UnityEngine;

namespace Core.Runtime.ColorAtlas
{
    public class AtlasColorController : MonoBehaviour
    {
        [Header("Color Settings")]
        [SerializeField] private BaseColor baseColor = BaseColor.Red;
        [SerializeField] private ColorTone colorTone = ColorTone.Bright;
        [SerializeField] private bool enableOutline = false;

        [Header("Runtime Info")]
        [SerializeField, ReadOnly] private string currentColorInfo;

        private Renderer[] renderers;
        private MaterialPropertyBlock mpb;
        private static readonly int ColorIndexProperty = Shader.PropertyToID("_ColorIndex");
        private static readonly int ToneIndexProperty = Shader.PropertyToID("_ToneIndex");
        private static readonly int EnableOutlineProperty = Shader.PropertyToID("_EnableOutline");

        private BaseColor lastBaseColor;
        private ColorTone lastColorTone;
        private bool lastOutlineState;
        private bool isDirty = true;

        private void Awake()
        {
            CacheRenderers();
            if (mpb == null) mpb = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            isDirty = true;
            ApplyColorSettings();
        }

        private void Update()
        {
            if (baseColor != lastBaseColor || colorTone != lastColorTone || enableOutline != lastOutlineState)
            {
                isDirty = true;
                ApplyColorSettings();
            }
        }

        private void CacheRenderers()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
        }

        private void ApplyColorSettings()
        {
            if (!isDirty) return;
            if (renderers == null || renderers.Length == 0) CacheRenderers();
            if (renderers == null || renderers.Length == 0) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();

            currentColorInfo = $"{baseColor}_{colorTone} (Outline: {enableOutline})";

            for (int r = 0; r < renderers.Length; r++)
            {
                var ren = renderers[r];
                if (ren == null) continue;

                int matCount = ren.sharedMaterials != null ? ren.sharedMaterials.Length : 0;
                if (matCount == 0) continue;

                for (int i = 0; i < matCount; i++)
                {
                    ren.GetPropertyBlock(mpb, i);
                    mpb.SetFloat(ColorIndexProperty, (int)baseColor);
                    mpb.SetFloat(ToneIndexProperty, (int)colorTone);
                    mpb.SetFloat(EnableOutlineProperty, enableOutline ? 1f : 0f);
                    ren.SetPropertyBlock(mpb, i);
                }
            }

            lastBaseColor = baseColor;
            lastColorTone = colorTone;
            lastOutlineState = enableOutline;
            isDirty = false;
        }

        public void SetColor(AtlasColor color)
        {
            baseColor = color.baseColor;
            colorTone = color.tone;
            isDirty = true;
            ApplyColorSettings();
        }

        public void SetColor(BaseColor color, ColorTone tone)
        {
            baseColor = color;
            colorTone = tone;
            isDirty = true;
            ApplyColorSettings();
        }

        public void SetBaseColor(BaseColor color)
        {
            baseColor = color;
            isDirty = true;
            ApplyColorSettings();
        }

        public void SetTone(ColorTone tone)
        {
            colorTone = tone;
            isDirty = true;
            ApplyColorSettings();
        }

        public void SetOutline(bool enabled)
        {
            enableOutline = enabled;
            isDirty = true;
            ApplyColorSettings();
        }

        public AtlasColor GetColor() => new AtlasColor(baseColor, colorTone);
        public bool CanMatchWith(AtlasColorController other) => baseColor == other.baseColor;

        public void SetRandomColor()
        {
            baseColor = (BaseColor)Random.Range(0, 12);
            colorTone = (ColorTone)Random.Range(0, 8);
            isDirty = true;
            ApplyColorSettings();
        }

        public void SetRandomColor(ColorTone fixedTone)
        {
            baseColor = (BaseColor)Random.Range(0, 12);
            colorTone = fixedTone;
            isDirty = true;
            ApplyColorSettings();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            CacheRenderers();
            if (mpb == null) mpb = new MaterialPropertyBlock();
            isDirty = true;
            ApplyColorSettings();
        }
#endif
    }

    public class ReadOnlyAttribute : PropertyAttribute { }

#if UNITY_EDITOR
    [UnityEditor.CustomPropertyDrawer(typeof(ReadOnlyAttribute))]
    public class ReadOnlyDrawer : UnityEditor.PropertyDrawer
    {
        public override void OnGUI(Rect position, UnityEditor.SerializedProperty property, GUIContent label)
        {
            GUI.enabled = false;
            UnityEditor.EditorGUI.PropertyField(position, property, label, true);
            GUI.enabled = true;
        }
    }
#endif
}
