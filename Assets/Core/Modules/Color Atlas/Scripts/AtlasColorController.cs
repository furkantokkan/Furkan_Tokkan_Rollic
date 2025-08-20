using System.Collections.Generic;
using UnityEngine;

namespace Core.Runtime.ColorAtlas
{
    public class AtlasColorController : MonoBehaviour
    {
        [SerializeField] private BaseColor baseColor = BaseColor.Red;
        [SerializeField] private Renderer targetRenderer;

        [SerializeField, ReadOnly] private string currentColorInfo;

        private MaterialPropertyBlock propertyBlock;
        private Renderer objectRenderer;

        private static readonly int ColorIndexProperty = Shader.PropertyToID("_ColorIndex");
        private static readonly int ToneIndexProperty = Shader.PropertyToID("_ToneIndex");
        private static readonly int EnableOutlineProperty = Shader.PropertyToID("_EnableOutline");

        [SerializeField] private bool enableOutline = false;

        private BaseColor lastBaseColor;
        private bool lastOutlineState;
        private bool isDirty = true;

        private static readonly Dictionary<BaseColor, float> RowByColor = new Dictionary<BaseColor, float>
        {
            { BaseColor.Red, 1f },
            { BaseColor.Pink, 2f },
            { BaseColor.Purple, 3f },
            { BaseColor.Blue, 5f },
            { BaseColor.Cyan, 6f },
            { BaseColor.Green, 9f },
            { BaseColor.Yellow, 11f },
            { BaseColor.Gray, 14f },
        };

        private const float ToneIndexConst = 13f;

        private void Awake()
        {
            if (targetRenderer != null)
            {
                objectRenderer = targetRenderer;
            }
            else
            {
                objectRenderer = GetComponentInChildren<Renderer>();
            }

            if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
        }

        private void Start()
        {
            ApplyColorSettings();
        }

        private void Update()
        {
            if (baseColor != lastBaseColor || enableOutline != lastOutlineState)
            {
                isDirty = true;
                ApplyColorSettings();
            }
        }

        public void SetColor(BaseColor color)
        {
            baseColor = color;
            isDirty = true;
            ApplyColorSettings();
        }

        public void SetColor(AtlasColor color)
        {
            baseColor = color.baseColor;
            isDirty = true;
            ApplyColorSettings();
        }

        public void SetOutline(bool enabled)
        {
            enableOutline = enabled;
            isDirty = true;
            ApplyColorSettings();
        }

        public AtlasColor GetColor() => new AtlasColor(baseColor, ColorTone.Pastel);


        private void ApplyColorSettings()
        {
            if (!isDirty || objectRenderer == null) return;
            if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();

            propertyBlock.Clear();
            propertyBlock.SetFloat(ColorIndexProperty, RowByColor.TryGetValue(baseColor, out var row) ? row : 14f);
            propertyBlock.SetFloat(ToneIndexProperty, ToneIndexConst);
            propertyBlock.SetFloat(EnableOutlineProperty, enableOutline ? 1f : 0f);

            objectRenderer.SetPropertyBlock(propertyBlock);

            lastBaseColor = baseColor;
            lastOutlineState = enableOutline;
            isDirty = false;

            currentColorInfo = $"{baseColor}_Tone{ToneIndexConst} Outline:{enableOutline}";
        }

        private void OnValidate()
        {
            if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
            if (objectRenderer == null) TryGetComponent(out objectRenderer);
            isDirty = true;
            if (Application.isPlaying) ApplyColorSettings();
        }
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
