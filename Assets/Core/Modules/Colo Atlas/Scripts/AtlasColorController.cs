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
        
        // Performance cache
        private MaterialPropertyBlock propertyBlock;
        private Renderer objectRenderer;
        private static readonly int ColorIndexProperty = Shader.PropertyToID("_ColorIndex");
        private static readonly int ToneIndexProperty = Shader.PropertyToID("_ToneIndex");
        private static readonly int EnableOutlineProperty = Shader.PropertyToID("_EnableOutline");
        
        // State tracking
        private BaseColor lastBaseColor;
        private ColorTone lastColorTone;
        private bool lastOutlineState;
        private bool isDirty = true;
        
        private void Awake()
        {
            objectRenderer = GetComponent<Renderer>();
            propertyBlock = new MaterialPropertyBlock();
        }
        
        private void Start()
        {
            ApplyColorSettings();
        }
        
        private void Update()
        {
            // Check for inspector changes
            if (baseColor != lastBaseColor || 
                colorTone != lastColorTone || 
                enableOutline != lastOutlineState)
            {
                isDirty = true;
                ApplyColorSettings();
            }
        }
        
        #region Public API
        
        /// <summary>
        /// Set color using AtlasColor struct
        /// </summary>
        public void SetColor(AtlasColor color)
        {
            baseColor = color.baseColor;
            colorTone = color.tone;
            isDirty = true;
            ApplyColorSettings();
        }
        
        /// <summary>
        /// Set color using enum values
        /// </summary>
        public void SetColor(BaseColor color, ColorTone tone)
        {
            baseColor = color;
            colorTone = tone;
            isDirty = true;
            ApplyColorSettings();
        }
        
        /// <summary>
        /// Set only base color, keep current tone
        /// </summary>
        public void SetBaseColor(BaseColor color)
        {
            baseColor = color;
            isDirty = true;
            ApplyColorSettings();
        }
        
        /// <summary>
        /// Set only tone, keep current base color
        /// </summary>
        public void SetTone(ColorTone tone)
        {
            colorTone = tone;
            isDirty = true;
            ApplyColorSettings();
        }
        
        /// <summary>
        /// Toggle outline effect
        /// </summary>
        public void SetOutline(bool enabled)
        {
            enableOutline = enabled;
            isDirty = true;
            ApplyColorSettings();
        }
        
        /// <summary>
        /// Get current color as struct
        /// </summary>
        public AtlasColor GetColor() => new AtlasColor(baseColor, colorTone);
        
        /// <summary>
        /// Check if this can match with another controller (same base color)
        /// </summary>
        public bool CanMatchWith(AtlasColorController other)
        {
            return baseColor == other.baseColor;
        }
        
        /// <summary>
        /// Set random color
        /// </summary>
        public void SetRandomColor()
        {
            baseColor = (BaseColor)Random.Range(0, 12);
            colorTone = (ColorTone)Random.Range(0, 8);
            isDirty = true;
            ApplyColorSettings();
        }
        
        /// <summary>
        /// Set random color with fixed tone
        /// </summary>
        public void SetRandomColor(ColorTone fixedTone)
        {
            baseColor = (BaseColor)Random.Range(0, 12);
            colorTone = fixedTone;
            isDirty = true;
            ApplyColorSettings();
        }
        
        #endregion
        
        #region Private Methods
        
        private void ApplyColorSettings()
        {
            if (!isDirty || propertyBlock == null || objectRenderer == null) return;
            
            // Clear and set properties
            propertyBlock.Clear();
            propertyBlock.SetFloat(ColorIndexProperty, (int)baseColor);
            propertyBlock.SetFloat(ToneIndexProperty, (int)colorTone);
            propertyBlock.SetFloat(EnableOutlineProperty, enableOutline ? 1f : 0f);
            
            // Apply to renderer
            objectRenderer.SetPropertyBlock(propertyBlock);
            
            // Update state tracking
            lastBaseColor = baseColor;
            lastColorTone = colorTone;
            lastOutlineState = enableOutline;
            isDirty = false;
            
            // Update debug info
            currentColorInfo = $"{baseColor}_{colorTone} (Outline: {enableOutline})";
        }
        
        #endregion
        
        #region Editor Helpers
        
        private void OnValidate()
        {
            if (Application.isPlaying)
            {
                isDirty = true;
            }
        }
        
        #endregion
    }
    
    // ReadOnly attribute for inspector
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