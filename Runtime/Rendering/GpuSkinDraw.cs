using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CodingRiver.GpuSkin
{
    [DefaultExecutionOrder(1000)]
    internal sealed class GpuSkinDraw : MonoBehaviour
    {
        private sealed class Batch
        {
            public readonly Matrix4x4[] matrices = new Matrix4x4[1023];
            public readonly Vector4[] frames = new Vector4[1023];
            public readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
            public Vector4[] tints, edges, outlines;
            public bool hasVisuals;
            public void SetVisuals(SkinVisuals values)
            {
                if (values.Active)
                {
                    hasVisuals = true;
                    if (tints == null)
                    {
                        tints = new Vector4[frames.Length];
                        edges = new Vector4[frames.Length];
                        outlines = new Vector4[frames.Length];
                    }
                }
                if (tints == null) return;
                tints[count] = values.tint;
                edges[count] = values.edge;
                outlines[count] = values.outline;
            }

            public int count;
            public int lastSubmission;
        }

        private static GpuSkinDraw owner;
        private readonly List<GpuSkinPlayer> players = new List<GpuSkinPlayer>();
        private readonly Dictionary<(Mesh mesh, int sub, Material mat, int layer, ShadowCastingMode shadow, GpuSkinData overlayData), Batch> batches =
            new();
        private readonly List<(Mesh mesh, int sub, Material mat, int layer, ShadowCastingMode shadow, GpuSkinData overlayData)> unusedOverlays =
            new();

        internal static void Register(GpuSkinPlayer player)
        {
            if (!owner)
            {
                var go = new GameObject("GPUSkin Draw") { hideFlags = HideFlags.HideAndDontSave };
                DontDestroyOnLoad(go);
                owner = go.AddComponent<GpuSkinDraw>();
            }
            owner.players.Add(player);
        }

        internal static void Unregister(GpuSkinPlayer player)
        {
            if (!owner) return;
            owner.players.Remove(player);
            owner.batches.Clear();
            if (owner.players.Count == 0)
            {
                Destroy(owner.gameObject);
                owner = null;
            }
        }

        internal static void Add(Mesh mesh, int sub, Material mat, int layer, ShadowCastingMode shadow, Matrix4x4 matrix, Vector4 frame, GpuSkinData overlayData = null, SkinVisuals visuals = default)
        {
            var key = (mesh, sub, mat, layer, shadow, overlayData);
            if (!owner.batches.TryGetValue(key, out var batch))
                owner.batches.Add(key, batch = new Batch());
            batch.lastSubmission = Time.frameCount;
            batch.matrices[batch.count] = matrix;
            batch.SetVisuals(visuals);
            batch.frames[batch.count++] = frame;
            if (batch.count == 1023) Flush(key, batch);
        }

        private static void Flush((Mesh mesh, int sub, Material mat, int layer, ShadowCastingMode shadow, GpuSkinData overlayData) key, Batch batch)
        {
            if (batch.count == 0) return;
            batch.properties.Clear();
            if (batch.hasVisuals)
            {
                batch.properties.SetVectorArray(SkinVisuals.TintId, batch.tints);
                batch.properties.SetVectorArray(SkinVisuals.EdgeId, batch.edges);
                batch.properties.SetVectorArray(SkinVisuals.OutlineId, batch.outlines);
                batch.hasVisuals = false;
            }
            if (key.overlayData)
            {
                batch.properties.SetTexture(GpuSkinPlayer.BoneTexture, key.overlayData.animationTexture);
                batch.properties.SetFloat(GpuSkinPlayer.BoneCount, key.overlayData.boneCount);
            }
            batch.properties.SetVectorArray(GpuSkinPlayer.FrameProperty, batch.frames);
            Graphics.DrawMeshInstanced(key.mesh, key.sub, key.mat, batch.matrices, batch.count, batch.properties, key.shadow, true, key.layer);
            batch.count = 0;
        }

        private void LateUpdate()
        {
            foreach (var player in players) player.Submit();
            foreach (var pair in batches)
            {
                Flush(pair.Key, pair.Value);
                if (!ReferenceEquals(pair.Key.overlayData, null) && pair.Value.lastSubmission != Time.frameCount)
                    unusedOverlays.Add(pair.Key);
            }
            foreach (var key in unusedOverlays) batches.Remove(key);
            unusedOverlays.Clear();
        }
    }
}
