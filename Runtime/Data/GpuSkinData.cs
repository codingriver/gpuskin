using System;
using UnityEngine;

namespace CodingRiver.GpuSkin
{
    [Serializable]
    public sealed class AttachmentTrack
    {
        public string path;
        public Matrix4x4[] frames;
    }

    [Serializable]
    public sealed class BakedClip
    {
        public string name;
        public int startFrame, frameCount;
        public bool loop;
        public AttachmentTrack[] attachments;

        public int FrameAt(double seconds, int fps)
        {
            double frame = Math.Floor(Math.Max(0, seconds) * fps);
            return startFrame + (int)(loop ? frame % frameCount : Math.Min(frame, frameCount - 1));
        }
    }

    [Serializable]
    public sealed class MeshLevel
    {
        public Mesh[] meshes;
    }

    public sealed class GpuSkinData : ScriptableObject
    {
        [HideInInspector] public string sourceGuid;
        public int fps, boneCount;
        public Texture2D animationTexture;
        public Material material, outlineMaterial;
        public MeshLevel[] levels;
        public BakedClip[] clips;
        public GpuSkinClipLibrary sharedClips;
        public BakedClip[] ActiveClips => sharedClips ? sharedClips.clips : clips;

        public BakedClip FindClip(string clipName)
        {
            return Array.Find(ActiveClips, clip => string.Equals(clip.name, clipName, StringComparison.OrdinalIgnoreCase));
        }
    }
}
