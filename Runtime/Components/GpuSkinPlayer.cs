using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace CodingRiver.GpuSkin
{
    public enum SkinRenderPath { Instancing, SrpBatcher }

    public sealed class GpuSkinPlayer : MonoBehaviour
    {
        public GpuSkinData data;
        public SkinRenderPath renderPath;
        public string initialClip;
        [Min(0)] public float speed = 1;
        public float lod1Distance = 25, lod2Distance = 60;
        public ShadowCastingMode shadows = ShadowCastingMode.On;
        public Transform lodReference;
        public bool effectEnabled;
        [Tooltip("Transparent GPUSkin material drawn over the animated meshes.")]
        public Material effectMaterial;

        public GpuSkinAppearance appearance = new GpuSkinAppearance();

        private Material effectInstance, effectSource;
        internal static readonly int BoneTexture = Shader.PropertyToID("_BoneTexture");
        internal static readonly int BoneCount = Shader.PropertyToID("_BoneCount");
        internal static readonly int FrameProperty = Shader.PropertyToID("_SkinFrames");
        private BakedClip lower, upper;
        private double lowerTime, upperTime;
        private GpuSkinData activeData;
        private Material instanceMaterial, sourceMaterial, outlineInstance, sourceOutline;
        public double PlaybackTime => lowerTime;
        public int CurrentFrame => lower == null ? 0 : lower.FrameAt(lowerTime, data.fps);
        public int UpperFrame => upper == null ? CurrentFrame : upper.FrameAt(upperTime, data.fps);

        private void OnEnable() => GpuSkinDraw.Register(this);
        private void OnDisable()
        {
            GpuSkinDraw.Unregister(this);
            ReleaseEffectInstance();
            if (instanceMaterial) Destroy(instanceMaterial);
            if (outlineInstance) Destroy(outlineInstance);
            outlineInstance = sourceOutline = null;
            sourceMaterial = null;
            instanceMaterial = null;
        }

        public void SetEffect(bool active, Material material = null)
        {
            if (material) effectMaterial = material;
            effectEnabled = active;
        }

        private void ReleaseEffectInstance()
        {
            if (effectInstance) Destroy(effectInstance);
            effectInstance = effectSource = null;
        }

        private Material PrepareEffect(bool instanced, Vector4 frames)
        {
            if (!effectEnabled || !effectMaterial || instanced)
            {
                if (effectInstance) ReleaseEffectInstance();
                return effectEnabled && instanced ? effectMaterial : null;
            }
            if (!effectInstance || effectSource != effectMaterial)
            {
                ReleaseEffectInstance();
                effectSource = effectMaterial;
                effectInstance = new Material(effectMaterial) { enableInstancing = false };
            }
            effectInstance.SetTexture(BoneTexture, data.animationTexture);
            effectInstance.SetFloat(BoneCount, data.boneCount);
            effectInstance.SetVector(FrameProperty, frames);
            return effectInstance;
        }

        private bool Prepare()
        {
            if (!data || data.ActiveClips == null || data.ActiveClips.Length == 0) return false;
            if (activeData != data || lower == null)
            {
                activeData = data;
                lower = data.FindClip(initialClip) ?? data.ActiveClips[0];
                upper = null;
                lowerTime = upperTime = 0;
            }
            return true;
        }

        public bool Play(string clipName, bool upperBody = false)
        {
            if (!Prepare()) return false;
            var clip = data.FindClip(clipName);
            if (clip == null) return false;
            if (upperBody) { upper = clip; upperTime = 0; }
            else { lower = clip; lowerTime = 0; }
            return true;
        }

        public void ClearUpperLayer() => upper = null;
        private void Update()
        {
            if (!Prepare()) return;
            double delta = Time.deltaTime * Mathf.Max(0, speed);
            lowerTime += delta;
            upperTime += delta;
        }

        public bool TryGetAttachment(string path, bool upperBody, out Matrix4x4 world)
        {
            world = Matrix4x4.identity;
            if (!Prepare()) return false;
            var clip = upperBody && upper != null ? upper : lower;
            var track = Array.Find(clip.attachments, item => item.path == path);
            if (track == null) return false;
            int frame = upperBody ? UpperFrame : CurrentFrame;
            world = transform.localToWorldMatrix * track.frames[frame - clip.startFrame];
            return true;
        }

        internal void Submit()
        {
            if (!Prepare() || !data.material || data.levels.Length == 0) return;
            Transform reference = lodReference;
            if (!reference && Camera.main) reference = Camera.main.transform;
            float distance = reference ? Vector3.Distance(transform.position, reference.position) : 0;
            int level = distance >= lod2Distance ? 2 : distance >= lod1Distance ? 1 : 0;
            var meshes = data.levels[Math.Min(level, data.levels.Length - 1)].meshes;
            var frames = new Vector4(CurrentFrame, UpperFrame, (int)appearance.tintRegion, Mathf.Max(0.1f, appearance.edgePower));
            var visuals = new SkinVisuals(appearance);
            var outline = data.outlineMaterial;
            if (appearance.outlineMode == SkinOutlineMode.Custom && !outline) outline = appearance.outlineTemplate;
            bool drawOutline = outline && appearance.outlineMode != SkinOutlineMode.Off &&
                (appearance.outlineMode != SkinOutlineMode.Custom || appearance.outlineWidth > 0);
            bool instanced = renderPath == SkinRenderPath.Instancing && SystemInfo.supportsInstancing;
            if (!instanced)
            {
                if (sourceMaterial != data.material || !instanceMaterial)
                {
                    if (instanceMaterial) Destroy(instanceMaterial);
                    sourceMaterial = data.material;
                    instanceMaterial = new Material(sourceMaterial) { enableInstancing = false };
                }
                instanceMaterial.SetVector(FrameProperty, frames);
                if (sourceMaterial.HasProperty(SkinVisuals.TintId)) visuals.Apply(instanceMaterial);
            }
            bool instanceOutline = instanced && outline && outline.enableInstancing;
            if (drawOutline && !instanceOutline)
            {
                if (sourceOutline != outline || !outlineInstance)
                {
                    if (outlineInstance) Destroy(outlineInstance);
                    sourceOutline = outline;
                    outlineInstance = sourceOutline ? new Material(sourceOutline) { enableInstancing = false } : null;
                }
                outlineInstance.SetVector(FrameProperty, frames);
                outlineInstance.SetTexture(BoneTexture, data.animationTexture);
                outlineInstance.SetFloat(BoneCount, data.boneCount);
                visuals.Apply(outlineInstance);
            }
            bool instanceEffect = instanced && effectMaterial && effectMaterial.enableInstancing;
            var overlay = PrepareEffect(instanceEffect, frames);
            foreach (var mesh in meshes)
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    if (instanced)
                    {
                        GpuSkinDraw.Add(mesh, sub, data.material, gameObject.layer, shadows, transform.localToWorldMatrix, frames, visuals: visuals);
                    }
                    else
                    {
                        Graphics.DrawMesh(mesh, transform.localToWorldMatrix, instanceMaterial, gameObject.layer, null, sub, null, shadows, true);
                    }
                    if (drawOutline)
                    {
                        if (instanceOutline)
                            GpuSkinDraw.Add(mesh, sub, outline, gameObject.layer, ShadowCastingMode.Off, transform.localToWorldMatrix, frames, data, visuals);
                        else
                            Graphics.DrawMesh(mesh, transform.localToWorldMatrix, outlineInstance, gameObject.layer, null, sub, null, ShadowCastingMode.Off, false);
                    }
                    if (overlay)
                    {
                        if (instanceEffect)
                            GpuSkinDraw.Add(mesh, sub, overlay, gameObject.layer, ShadowCastingMode.Off, transform.localToWorldMatrix, frames, data);
                        else
                            Graphics.DrawMesh(mesh, transform.localToWorldMatrix, overlay, gameObject.layer, null, sub, null, ShadowCastingMode.Off, false);
                    }
                }
        }
    }
}
