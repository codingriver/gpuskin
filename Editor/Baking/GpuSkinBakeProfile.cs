using System;
using UnityEditor;
using UnityEngine;

namespace CodingRiver.GpuSkin.Editor
{
    [Serializable]
    public sealed class BakeSettings
    {
        public GameObject model, lod1, lod2;
        public RuntimeAnimatorController controller;
        public AnimationClip[] clips = Array.Empty<AnimationClip>();
        public Material sourceMaterial;
        public AvatarMask upperMask;
        public GpuSkinAttachmentTemplate attachments;
        public bool effect, smoothNormals = true, outline;
        [Range(1, 120)] public int fps = 30;
        public string outputRoot = "Assets/GPUSkinGenerated";
        public string key;
    }

    public sealed class GpuSkinBakeProfile : ScriptableObject
    {
        public BakeSettings settings = new BakeSettings();
    }
}
