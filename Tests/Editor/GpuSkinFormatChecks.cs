using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CodingRiver.GpuSkin.Editor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CodingRiver.GpuSkin.Tests
{
    public static class GpuSkinFormatChecks
    {
        private static void CheckRenderedFrames(GpuSkinData data)
        {
            const int size = 96;
            var target = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            var previous = RenderTexture.active;
            var material = new Material(data.material) {enableInstancing = false};
            try
            {
                var projection = GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(-2, 2, -2, 2, 0.01f, 12), true);
                int Centroid(int frame, bool reverse)
                {
                    material.SetVector("_SkinFrames", new Vector4(frame,frame,0,0));
                    using (var commands = new UnityEngine.Rendering.CommandBuffer())
                    {
                        commands.SetRenderTarget(target);
                        commands.ClearRenderTarget(true, true, Color.clear);
                        var camera = Matrix4x4.TRS(new Vector3(0, 0, reverse ? 4 : -4),
                            Quaternion.Euler(0, reverse ? 180 : 0, 0), Vector3.one);
                        commands.SetViewProjectionMatrices(Matrix4x4.Scale(new Vector3(1,1,-1)) * camera.inverse, projection);
                        commands.DrawMesh(data.levels[0].meshes[0], Matrix4x4.identity, material, 0, 0);
                        Graphics.ExecuteCommandBuffer(commands);
                    }
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                    var pixels = image.GetPixels32();
                    int sum = 0, count = 0;
                    for (int i = 0; i < pixels.Length; i++)
                        if (pixels[i].a > 128) { sum += i / size; count++; }
                    return count == 0 ? -1 : sum / count;
                }
                bool reverse = false;
                int first = Centroid(0, false);
                if (first < 0) { reverse = true; first = Centroid(0,true); }
                int last = Centroid(3,reverse);
                if (first < 0 || last < 0 || Math.Abs(Math.Abs(last - first) - 18) > 2)
                    throw new InvalidDataException($"GPU sample centroid expected 18 px displacement, observed {first} -> {last}");
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image); Object.DestroyImmediate(material);
            }
        }

        public static string CheckSample()
        {
            const string package = "io.github.codingriver.gpuskin";
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(GpuSkinData).Assembly);
            if (info == null || info.name != package) throw new InvalidOperationException("GPUSkin package identity");
            string folder = "Assets/GPUSkinCheck_" + Guid.NewGuid().ToString("N");
            var clip = new AnimationClip {name = "Travel"};
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var mask = new AvatarMask();
            var template = ScriptableObject.CreateInstance<GpuSkinAttachmentTemplate>();
            try
            {
                AssetDatabase.CreateFolder("Assets", Path.GetFileName(folder));
                string path = folder + "/Flag.fbx";
                File.Copy(Path.Combine(info.resolvedPath, "Tests/Fixtures/BasicPlayback/Flag.fbx"), path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!model) throw new InvalidDataException("Sample FBX import failed");
                clip.SetCurve("Joint", typeof(Transform), "localPosition.y", AnimationCurve.Linear(0,0,1,1));
                mask.transformCount = 2;
                mask.SetTransformPath(1, "Joint/Tip");
                mask.SetTransformActive(1, true);
                mask.SetTransformPath(0, "Joint");
                mask.SetTransformActive(0, true);
                template.paths = new[] {"Joint"};
                var settings = new BakeSettings { model = model, lod1 = model, clips = new[] {clip}, sourceMaterial = material,
                    outputRoot = folder, key = "Result", fps = 4, upperMask = mask, attachments = template, outline = true };
                var result = GpuSkinBaker.Bake(settings);
                GpuSkinRepair.Check(result, false);
                var entry = result.clips.Single();
                if (entry.frameCount != 4 || result.levels.Length != 2 || !result.outlineMaterial)
                    throw new InvalidDataException("Sample clip/LOD/outline");
                var track = entry.attachments.Single();
                var displacement = track.frames[3].GetColumn(3) - track.frames[0].GetColumn(3);
                if (Math.Abs(displacement.y - 0.75f) > 0.005f) throw new InvalidDataException("Sample attachment delta " + displacement);
                var mesh = result.levels[0].meshes[0];
                var indices = new List<Vector4>(); mesh.GetUVs(1, indices);
                var weights = new List<Vector4>(); mesh.GetUVs(2, weights);
                if (indices.Any(v => v.x < 1000 || v.y < 1000) || weights.Any(v => v.y <= 0 || Math.Abs(v.x + v.y - 1) > 0.001f))
                    throw new InvalidDataException("Sample bone encoding");
                var position = mesh.vertices[0];
                var texture = result.animationTexture;
                float SampleY(int frame)
                {
                    int idx = frame * result.boneCount * 3 + 1;
                    Vector4 row = texture.GetPixel(idx % texture.width, idx / texture.width);
                    return Vector4.Dot(row, new Vector4(position.x, position.y, position.z, 1));
                }
                if (Math.Abs(SampleY(3) - SampleY(0) - 0.75f) > 0.005f) throw new InvalidDataException("Sample deformed vertex");
                try
                {
                    GpuSkinBaker.Bake(settings, false, (name, progress) => true);
                    throw new InvalidOperationException("Cancellation was ignored");
                }
                catch (OperationCanceledException)
                {
                    if (AssetDatabase.LoadAssetAtPath<GpuSkinData>(GpuSkinBaker.OutputPath(settings)) != result)
                        throw new InvalidDataException("Cancellation replaced existing asset");
                }
                CheckRenderedFrames(result);
                result.material.SetFloat("_BoneCount", 0);
                GpuSkinRepair.Check(result, true);
                GpuSkinRepair.Check(result, false);
                settings.effect = true; settings.outline = false; settings.key = "Effect";
                var effect = GpuSkinBaker.Bake(settings);
                if (effect.material.shader.name != "CodingRiver/GPUSkin/Effect") throw new InvalidDataException("Effect variant");
                var conflict = ScriptableObject.CreateInstance<GpuSkinAttachmentTemplate>();
                AssetDatabase.CreateFolder(folder, "Collision");
                AssetDatabase.CreateAsset(conflict, folder + "/Collision/Collision.asset");
                settings.key = "Collision";
                try { GpuSkinBaker.Bake(settings); throw new InvalidOperationException("Output conflict accepted"); }
                catch (IOException) { if (!conflict) throw; }
                return "passed";
            }
            finally
            {
                Object.DestroyImmediate(clip); Object.DestroyImmediate(material);
                Object.DestroyImmediate(mask); Object.DestroyImmediate(template);
                if (AssetDatabase.IsValidFolder(folder) && !AssetDatabase.DeleteAsset(folder)) throw new IOException("Failed to remove sample fixture: " + folder);
            }
        }
    }
}
