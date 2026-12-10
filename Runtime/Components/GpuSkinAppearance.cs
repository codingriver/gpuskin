using System;
using UnityEngine;

namespace CodingRiver.GpuSkin
{
    public enum TintRegion { All, Red, Green, Blue }
    public enum SkinOutlineMode { Baked, Off, Custom }

    [Serializable]
    public sealed class GpuSkinAppearance
    {
        public bool tintEnabled;
        public Color tintColor = Color.white;
        [Range(0, 1)] public float tintStrength = 1;
        public TintRegion tintRegion;
        public bool rimEnabled, xrayEnabled;
        [ColorUsage(false, true)] public Color rimColor = Color.cyan, xrayColor = Color.cyan;
        [Min(0)] public float rimIntensity = 2, xrayIntensity = 2;
        [Range(0.1f, 12)] public float edgePower = 2;
        public SkinOutlineMode outlineMode;
        public Color outlineColor = Color.black;
        [Min(0)] public float outlineWidth = 0.02f;
        [Tooltip("Optional GPUSkin Outline material for Custom mode when the bake has no outline.")]
        public Material outlineTemplate;
    }

    internal struct SkinVisuals
    {
        internal static readonly int TintId = Shader.PropertyToID("_SkinTint");
        internal static readonly int EdgeId = Shader.PropertyToID("_SkinEdge");
        internal static readonly int OutlineId = Shader.PropertyToID("_SkinOutline");
        internal Vector4 tint, edge, outline;

        // Alpha carries blend weight, signed rim intensity or extrusion width, respectively.
        static Vector4 Pack(Color color, float value)
        {
            Color c = QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
            return new Vector4(c.r, c.g, c.b, value);
        }

        internal SkinVisuals(GpuSkinAppearance settings)
        {
            tint = settings.tintEnabled ? Pack(settings.tintColor, Mathf.Clamp01(settings.tintStrength)) : Vector4.zero;
            edge = settings.xrayEnabled ? Pack(settings.xrayColor, -1 - Mathf.Max(0, settings.xrayIntensity)) :
                settings.rimEnabled ? Pack(settings.rimColor, Mathf.Max(0, settings.rimIntensity)) : Vector4.zero;
            outline = settings.outlineMode == SkinOutlineMode.Custom ? Pack(settings.outlineColor, Mathf.Max(0, settings.outlineWidth)) : Vector4.zero;
        }

        internal bool Active => tint.w != 0 || edge.w != 0 || outline.w != 0;

        internal void Apply(Material material)
        {
            material.SetVector(TintId, tint);
            material.SetVector(EdgeId, edge);
            material.SetVector(OutlineId, outline);
        }
    }
}
