using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Core.Runtime.ColorAtlas
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class AtlasColorController : MonoBehaviour
    {
        [SerializeField] private BaseColor baseColor = BaseColor.Pink;
        [FormerlySerializedAs("targetRenderer")]
        [SerializeField, HideInInspector] private Renderer legacyTargetRenderer;
        [FormerlySerializedAs("additionalRenderers")]
        [SerializeField] private Renderer[] renderers;
        [SerializeField, HideInInspector] private string currentColorInfo;
        [SerializeField, HideInInspector] private int controlledRendererCount;
        [SerializeField, HideInInspector] private int colorIndexOverride = -1;
        [SerializeField, HideInInspector] private int toneIndexOverride = -1;
        [FormerlySerializedAs("useOutline")]
        [SerializeField] private bool enableOutline = true;
        [SerializeField, HideInInspector] private float outlineWidthOverride = -1f;

        private MaterialPropertyBlock propertyBlock;
        private Renderer[] controlledRenderers;
        private bool isDirty = true;

#if UNITY_EDITOR
        private readonly Dictionary<Renderer, Material[]> editorOriginalSharedMaterials = new();
        private readonly HashSet<Material> editorOwnedMaterials = new();
#endif

        private static readonly int ColorIndexProperty = Shader.PropertyToID("_ColorIndex");
        private static readonly int ToneIndexProperty = Shader.PropertyToID("_ToneIndex");
        private static readonly int EnableOutlineProperty = Shader.PropertyToID("_EnableOutline");
        private static readonly int OutlineWidthOverrideProperty = Shader.PropertyToID("_OutlineWidthOverride");
        private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorProperty = Shader.PropertyToID("_EmissionColor");

        public BaseColor BaseColor => baseColor;
        public bool EnableOutline => enableOutline;

        protected virtual void Awake()
        {
            UpgradeLegacyRendererData();
            CacheRenderers(true);
            ApplyColorSettings();
        }

        protected virtual void OnEnable()
        {
            isDirty = true;
            UpgradeLegacyRendererData();
            CacheRenderers(false);
            ApplyColorSettings();
        }

        protected virtual void Start()
        {
            UpgradeLegacyRendererData();
            CacheRenderers(true);
            ApplyColorSettings();
        }

        protected virtual void OnDisable()
        {
#if UNITY_EDITOR
            RestoreEditorMaterialSettings();
#endif
        }

        protected virtual void OnDestroy()
        {
#if UNITY_EDITOR
            RestoreEditorMaterialSettings();
#endif
        }

        private void LateUpdate()
        {
            if (isDirty)
                ApplyColorSettings();
        }

        public void SetColor(BaseColor color)
        {
            if (baseColor == color
                && colorIndexOverride < 0
                && toneIndexOverride < 0)
            {
                return;
            }

            baseColor = color;
            colorIndexOverride = -1;
            toneIndexOverride = -1;
            isDirty = true;
            ApplyColorSettings();
        }

        public void SetColor(AtlasColor color)
        {
            SetColorAndTone(color.GetColorIndex(), color.GetToneIndex());
        }

        public void SetColorIndex(int colorIndex)
        {
            int clampedColorIndex = AtlasPaletteConstants.ClampColorIndex(colorIndex);
            if (colorIndexOverride == clampedColorIndex)
                return;

            colorIndexOverride = clampedColorIndex;
            isDirty = true;
            ApplyColorSettings();
        }

        public void SetToneIndex(int toneIndex)
        {
            int clampedToneIndex = AtlasPaletteConstants.ClampToneIndex(toneIndex);
            if (toneIndexOverride == clampedToneIndex)
                return;

            toneIndexOverride = clampedToneIndex;
            isDirty = true;
            ApplyColorSettings();
        }

        public void SetColorAndTone(int colorIndex, int toneIndex)
        {
            int clampedColorIndex = AtlasPaletteConstants.ClampColorIndex(colorIndex);
            int clampedToneIndex = AtlasPaletteConstants.ClampToneIndex(toneIndex);
            if (colorIndexOverride == clampedColorIndex
                && toneIndexOverride == clampedToneIndex)
            {
                return;
            }

            colorIndexOverride = clampedColorIndex;
            toneIndexOverride = clampedToneIndex;
            isDirty = true;
            ApplyColorSettings();
        }

        public void SetOutline(bool enabled)
        {
            if (enableOutline == enabled)
                return;

            enableOutline = enabled;
            isDirty = true;
            ApplyColorSettings();
        }

        public void SetOutlineWidth(float width)
        {
            float resolvedWidth = width < 0f ? -1f : Mathf.Max(0f, width);
            if (Mathf.Approximately(outlineWidthOverride, resolvedWidth))
                return;

            outlineWidthOverride = resolvedWidth;
            isDirty = true;
            ApplyColorSettings();
        }

        public AtlasColor GetColor()
        {
            return new AtlasColor(
                AtlasPaletteUtility.ResolveBaseColor(ResolveColorIndex()),
                (ColorTone)ResolveToneIndex());
        }

        [ContextMenu("Fill Renderers")]
        private void FillRenderers()
        {
            UpgradeLegacyRendererData();
            renderers = CollectDiscoveredRenderers();
            isDirty = true;
            CacheRenderers(true);
            ApplyColorSettings();

#if UNITY_EDITOR
            EditorUtility.SetDirty(this);
#endif
        }

        private void UpgradeLegacyRendererData()
        {
            if (legacyTargetRenderer == null)
                return;

            if (renderers == null || renderers.Length == 0)
            {
                renderers = new[] { legacyTargetRenderer };
            }
            else
            {
                bool alreadyExists = false;
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == legacyTargetRenderer)
                    {
                        alreadyExists = true;
                        break;
                    }
                }

                if (!alreadyExists)
                {
                    var expanded = new Renderer[renderers.Length + 1];
                    for (int i = 0; i < renderers.Length; i++)
                        expanded[i] = renderers[i];

                    expanded[renderers.Length] = legacyTargetRenderer;
                    renderers = expanded;
                }
            }

            legacyTargetRenderer = null;
        }

        private void CacheRenderers(bool forceRefresh)
        {
            if (!forceRefresh
                && controlledRenderers != null
                && controlledRenderers.Length > 0)
            {
                return;
            }

            int rendererCount = 0;

            if (renderers != null && renderers.Length > 0)
            {
                controlledRenderers = new Renderer[renderers.Length];
                for (int i = 0; i < renderers.Length; i++)
                    TryAddRenderer(renderers[i], ref rendererCount);
            }
            else
            {
                Renderer[] discoveredRenderers = GetComponentsInChildren<Renderer>(true);
                controlledRenderers = new Renderer[discoveredRenderers.Length];
                for (int i = 0; i < discoveredRenderers.Length; i++)
                    TryAddRenderer(discoveredRenderers[i], ref rendererCount);
            }

            if (rendererCount != controlledRenderers.Length)
            {
                var trimmedRenderers = new Renderer[rendererCount];
                for (int i = 0; i < rendererCount; i++)
                    trimmedRenderers[i] = controlledRenderers[i];

                controlledRenderers = trimmedRenderers;
            }

            controlledRendererCount = rendererCount;
        }

        private void TryAddRenderer(Renderer rendererCandidate, ref int rendererCount)
        {
            if (!IsValidTargetRenderer(rendererCandidate))
                return;

            if (!ShouldControlRenderer(rendererCandidate))
                return;

            for (int i = 0; i < rendererCount; i++)
            {
                if (controlledRenderers[i] == rendererCandidate)
                    return;
            }

            controlledRenderers[rendererCount] = rendererCandidate;
            rendererCount++;
        }

        protected virtual bool ShouldControlRenderer(Renderer rendererCandidate)
        {
            return rendererCandidate != null;
        }

        protected void RefreshControlledRenderers()
        {
#if UNITY_EDITOR
            RestoreEditorMaterialSettings();
#endif
            controlledRenderers = null;
            controlledRendererCount = 0;
            isDirty = true;
            CacheRenderers(true);
            ApplyColorSettings();
        }

        private static bool IsValidTargetRenderer(Renderer rendererCandidate)
        {
            return rendererCandidate != null
                && SupportsAtlasProperties(rendererCandidate);
        }

        private static bool SupportsAtlasProperties(Renderer rendererCandidate)
        {
            if (rendererCandidate == null)
                return false;

            Material[] sharedMaterials = rendererCandidate.sharedMaterials;
            if (sharedMaterials == null || sharedMaterials.Length == 0)
                return false;

            for (int i = 0; i < sharedMaterials.Length; i++)
            {
                Material material = sharedMaterials[i];
                if (material == null)
                    continue;

                if (material.HasProperty(ColorIndexProperty) && material.HasProperty(ToneIndexProperty))
                    return true;
            }

            return false;
        }

        private void ApplyColorSettings()
        {
            CacheRenderers(false);
            if (!isDirty || controlledRenderers == null || controlledRenderers.Length == 0)
                return;

#if UNITY_EDITOR
            if (ShouldUseEditorMaterialMode())
            {
                ApplyEditorMaterialSettings();
                isDirty = false;
                return;
            }

            RestoreEditorMaterialSettings();
#endif

            ApplyRuntimePropertyBlockSettings();
            isDirty = false;
        }

        private void ApplyRuntimePropertyBlockSettings()
        {
            propertyBlock ??= new MaterialPropertyBlock();
            propertyBlock.Clear();

            int resolvedColorIndex = ResolveColorIndex();
            int resolvedToneIndex = ResolveToneIndex();
            propertyBlock.SetFloat(ColorIndexProperty, resolvedColorIndex);
            propertyBlock.SetFloat(ToneIndexProperty, resolvedToneIndex);
            propertyBlock.SetFloat(EnableOutlineProperty, enableOutline ? 1f : 0f);
            if (outlineWidthOverride >= 0f)
                propertyBlock.SetFloat(OutlineWidthOverrideProperty, outlineWidthOverride);

            int appliedRendererCount = 0;
            for (int i = 0; i < controlledRenderers.Length; i++)
            {
                Renderer rendererCandidate = controlledRenderers[i];
                if (!IsValidTargetRenderer(rendererCandidate))
                    continue;

                rendererCandidate.SetPropertyBlock(propertyBlock);
                appliedRendererCount++;
            }

            controlledRendererCount = appliedRendererCount;
            currentColorInfo = $"Color:{resolvedColorIndex} Tone:{resolvedToneIndex} Outline:{enableOutline} Renderers:{appliedRendererCount}";
        }

        private int ResolveColorIndex()
        {
            return colorIndexOverride >= 0
                ? AtlasPaletteConstants.ClampColorIndex(colorIndexOverride)
                : AtlasPaletteUtility.ResolveColorIndex(baseColor);
        }

        private int ResolveToneIndex()
        {
            return toneIndexOverride >= 0
                ? AtlasPaletteConstants.ClampToneIndex(toneIndexOverride)
                : AtlasPaletteConstants.DefaultToneIndex;
        }

#if UNITY_EDITOR
        private void ApplyEditorMaterialSettings()
        {
            int appliedRendererCount = 0;
            int resolvedColorIndex = ResolveColorIndex();
            int resolvedToneIndex = ResolveToneIndex();
            Color fallbackColor = ResolveEditorPreviewColor(resolvedColorIndex, resolvedToneIndex);

            for (int i = 0; i < controlledRenderers.Length; i++)
            {
                Renderer rendererCandidate = controlledRenderers[i];
                if (!IsValidTargetRenderer(rendererCandidate))
                    continue;

                Material[] sourceMaterials = rendererCandidate.sharedMaterials;
                if (sourceMaterials == null || sourceMaterials.Length == 0)
                    continue;

                if (!editorOriginalSharedMaterials.ContainsKey(rendererCandidate))
                    editorOriginalSharedMaterials[rendererCandidate] = (Material[])sourceMaterials.Clone();

                var editorMaterials = new Material[sourceMaterials.Length];
                bool requiresAssignment = false;

                for (int materialIndex = 0; materialIndex < sourceMaterials.Length; materialIndex++)
                {
                    Material sourceMaterial = sourceMaterials[materialIndex];
                    if (sourceMaterial == null)
                        continue;

                    Material materialInstance;
                    if (editorOwnedMaterials.Contains(sourceMaterial))
                    {
                        materialInstance = sourceMaterial;
                    }
                    else
                    {
                        materialInstance = new Material(sourceMaterial)
                        {
                            hideFlags = HideFlags.HideAndDontSave
                        };
                        editorOwnedMaterials.Add(materialInstance);
                        requiresAssignment = true;
                    }

                    ApplyEditorMaterialColorSettings(materialInstance, fallbackColor);
                    editorMaterials[materialIndex] = materialInstance;
                }

                if (requiresAssignment)
                    rendererCandidate.sharedMaterials = editorMaterials;

                rendererCandidate.SetPropertyBlock(null);
                appliedRendererCount++;
            }

            controlledRendererCount = appliedRendererCount;
            currentColorInfo = $"Color:{resolvedColorIndex} Tone:{resolvedToneIndex} EditorMaterial Renderers:{appliedRendererCount}";
        }

        private void ApplyEditorMaterialColorSettings(Material material, Color fallbackColor)
        {
            if (material == null)
                return;

            int resolvedColorIndex = ResolveColorIndex();
            int resolvedToneIndex = ResolveToneIndex();

            if (material.HasProperty(ColorIndexProperty))
                material.SetFloat(ColorIndexProperty, resolvedColorIndex);

            if (material.HasProperty(ToneIndexProperty))
                material.SetFloat(ToneIndexProperty, resolvedToneIndex);

            if (material.HasProperty(EnableOutlineProperty))
                material.SetFloat(EnableOutlineProperty, enableOutline ? 1f : 0f);

            if (material.HasProperty(OutlineWidthOverrideProperty))
                material.SetFloat(OutlineWidthOverrideProperty, outlineWidthOverride >= 0f ? outlineWidthOverride : -1f);

            if (material.HasProperty(BaseColorProperty))
                material.SetColor(BaseColorProperty, fallbackColor);

            if (material.HasProperty(ColorProperty))
                material.SetColor(ColorProperty, fallbackColor);

            if (material.HasProperty(EmissionColorProperty))
                material.SetColor(EmissionColorProperty, Color.black);
        }

        private void RestoreEditorMaterialSettings()
        {
            if (editorOriginalSharedMaterials.Count == 0 && editorOwnedMaterials.Count == 0)
                return;

            foreach (var pair in editorOriginalSharedMaterials)
            {
                if (pair.Key == null)
                    continue;

                pair.Key.sharedMaterials = pair.Value;
                pair.Key.SetPropertyBlock(null);
            }

            foreach (Material material in editorOwnedMaterials)
            {
                if (material != null)
                    DestroyImmediate(material);
            }

            editorOriginalSharedMaterials.Clear();
            editorOwnedMaterials.Clear();
        }

        private bool ShouldUseEditorMaterialMode()
        {
            return !Application.isPlaying
                && gameObject.scene.IsValid()
                && !EditorUtility.IsPersistent(this);
        }

        private static Color ResolveEditorPreviewColor(int colorIndex, int toneIndex)
        {
            Color previewBaseColor = AtlasPreviewPaletteUtility.ResolveBaseColor(colorIndex);
            float toneLerp = AtlasPaletteConstants.ClampToneIndex(toneIndex) / (float)AtlasPaletteConstants.MaxToneIndex;
            float brightness = Mathf.Lerp(0.28f, 1f, toneLerp);
            return Color.Lerp(Color.black, previewBaseColor, brightness);
        }
#endif

        private Renderer[] CollectDiscoveredRenderers()
        {
            Renderer[] discoveredRenderers = GetComponentsInChildren<Renderer>(true);
            Renderer[] collectedRenderers = new Renderer[discoveredRenderers.Length];
            int rendererCount = 0;

            for (int i = 0; i < discoveredRenderers.Length; i++)
            {
                Renderer rendererCandidate = discoveredRenderers[i];
                if (!IsValidTargetRenderer(rendererCandidate))
                    continue;

                if (!ShouldControlRenderer(rendererCandidate))
                    continue;

                bool alreadyAdded = false;
                for (int j = 0; j < rendererCount; j++)
                {
                    if (collectedRenderers[j] == rendererCandidate)
                    {
                        alreadyAdded = true;
                        break;
                    }
                }

                if (alreadyAdded)
                    continue;

                collectedRenderers[rendererCount] = rendererCandidate;
                rendererCount++;
            }

            if (rendererCount == 0)
                return Array.Empty<Renderer>();

            if (rendererCount == collectedRenderers.Length)
                return collectedRenderers;

            var trimmedRenderers = new Renderer[rendererCount];
            for (int i = 0; i < rendererCount; i++)
                trimmedRenderers[i] = collectedRenderers[i];

            return trimmedRenderers;
        }

        protected virtual void OnValidate()
        {
            isDirty = true;
            UpgradeLegacyRendererData();
            CacheRenderers(true);
            ApplyColorSettings();
        }
    }

    public sealed class ReadOnlyAttribute : PropertyAttribute { }

#if UNITY_EDITOR
    [UnityEditor.CustomPropertyDrawer(typeof(ReadOnlyAttribute))]
    public sealed class ReadOnlyDrawer : UnityEditor.PropertyDrawer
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
