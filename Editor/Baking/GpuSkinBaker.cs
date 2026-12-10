using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CodingRiver.GpuSkin.Editor
{
    public static class GpuSkinBaker
    {
        public static string OutputPath(BakeSettings settings)
        {
            if (!settings.model) throw new ArgumentException("请选择模型。");
            string key = string.IsNullOrWhiteSpace(settings.key) ? settings.model.name : settings.key;
            string root = settings.outputRoot?.Replace('\\', '/').TrimEnd('/');
            if (root == null || !(root == "Assets" || root.StartsWith("Assets/", StringComparison.Ordinal)) ||
                root.Split('/').Concat(new[] {key}).Any(part => string.IsNullOrWhiteSpace(part) || part == "." || part == ".." ||
                    part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || part.Contains("/") || part.Contains("\\")))
                throw new ArgumentException("输出目录必须位于 Assets 下，角色键必须是单个有效文件名。");
            return root + "/" + key + "/" + key + ".asset";
        }

        public static AnimationClip[] ResolveClips(BakeSettings settings)
        {
            IEnumerable<AnimationClip> clips = settings.clips ?? Array.Empty<AnimationClip>();
            if (!clips.Any() && settings.controller) clips = settings.controller.animationClips;
            if (!clips.Any())
            {
                string model = AssetDatabase.GetAssetPath(settings.model);
                string directory = Path.GetDirectoryName(model).Replace('\\','/');
                string prefix = settings.model.name.Split('@')[0] + "@";
                clips = Directory.GetFiles(directory).OrderBy(file => file, StringComparer.Ordinal)
                    .Where(file => Path.GetExtension(file).Equals(".fbx", StringComparison.OrdinalIgnoreCase) &&
                        Path.GetFileName(file).StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                        !Path.GetFileNameWithoutExtension(file).EndsWith("@skin", StringComparison.OrdinalIgnoreCase))
                    .SelectMany(file => ImportedClips(file.Replace('\\','/'))).ToArray();
                if (!clips.Any()) clips = ImportedClips(model);
            }
            var result = clips.Distinct().ToArray();
            if (result.Length == 0 || result.Any(clip => !clip)) throw new ArgumentException("动画列表为空或有丢失引用。");
            if (result.GroupBy(clip => clip.name, StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1))
                throw new ArgumentException("动作名称重复，请选择唯一命名的 Clip。");
            return result;
        }

        private static IEnumerable<AnimationClip> ImportedClips(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));

        public static GpuSkinData Bake(BakeSettings settings, bool showProgress = false, Func<string, float, bool> cancel = null)
        {
            var path = OutputPath(settings);
            string source = AssetDatabase.GetAssetPath(settings.model);
            string guid = AssetDatabase.AssetPathToGUID(source);
            GpuSkinAssetWriter.CheckOwner(path, guid);
            if (!settings.sourceMaterial) throw new ArgumentException("请选择原材质。");
            if (settings.fps < 1 || settings.fps > 120) throw new ArgumentOutOfRangeException("fps");
            if (!settings.lod1 && settings.lod2) throw new ArgumentException("LOD2 需要 LOD1。");
            var clips = ResolveClips(settings);
            var tempObjects = new List<Object>();
            string work = "Assets/GPUSkinBake_" + Guid.NewGuid().ToString("N");
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                AssetDatabase.CreateFolder("Assets", Path.GetFileName(work));
                var model = InstantiateInput(settings.model, work, "Base", scene);
                var skeleton = new BakeSkeleton(model.transform, settings.upperMask);
                var levels = new List<MeshLevel>();
                foreach (var input in new[] {settings.model, settings.lod1, settings.lod2})
                {
                    if (!input) break;
                    var instance = levels.Count == 0 ? model : InstantiateInput(input, work, "LOD" + levels.Count, scene);
                    var meshes = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                        .Select((r,i) => skeleton.BuildMesh(instance.transform, r, "LOD" + levels.Count + "_" + i, settings.smoothNormals, tempObjects)).ToArray();
                    if (meshes.Length == 0) throw new InvalidOperationException(input.name + " 缺少蒙皮 Mesh。");
                    levels.Add(new MeshLevel {meshes = meshes});
                }
                var data = ScriptableObject.CreateInstance<GpuSkinData>();
                tempObjects.Add(data);
                data.sourceGuid = guid;
                data.boneCount = skeleton.Count;
                data.fps = settings.fps;
                data.levels = levels.ToArray();
                BakeFrames(settings, clips, model, skeleton, data, tempObjects, showProgress, cancel);
                data.material = GpuSkinMaterials.Create(settings.sourceMaterial, settings.effect ? "Effect" : "Role", data);
                if (!settings.effect && settings.tintMask) data.material.SetTexture("_SkinTintMask", settings.tintMask);
                tempObjects.Add(data.material);
                if (settings.outline)
                {
                    data.outlineMaterial = GpuSkinMaterials.Create(settings.sourceMaterial, "Outline", data);
                    tempObjects.Add(data.outlineMaterial);
                }
                return GpuSkinAssetWriter.Save(path, data);
            }
            finally
            {
                if (showProgress) EditorUtility.ClearProgressBar();
                EditorSceneManager.ClosePreviewScene(scene);
                foreach (var item in tempObjects)
                    if (item && !EditorUtility.IsPersistent(item)) Object.DestroyImmediate(item);
                if (AssetDatabase.IsValidFolder(work)) AssetDatabase.DeleteAsset(work);
            }
        }

        private static GameObject InstantiateInput(GameObject input, string work, string label, Scene scene)
        {
            string source = AssetDatabase.GetAssetPath(input);
            if (!source.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("需要模型 FBX: " + source);
            string copy = work + "/" + label + ".fbx";
            if (!AssetDatabase.CopyAsset(source, copy)) throw new IOException("无法复制 FBX: " + source);
            var importer = (ModelImporter)AssetImporter.GetAtPath(copy);
            importer.isReadable = true;
            importer.optimizeGameObjects = false;
            importer.optimizeBones = false;
            if (importer.animationType != ModelImporterAnimationType.Human) importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.SaveAndReimport();
            return (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(copy), scene);
        }

        private static void BakeFrames(BakeSettings settings, AnimationClip[] clips, GameObject root, BakeSkeleton skeleton,
            GpuSkinData data, List<Object> owned, bool showProgress, Func<string, float, bool> cancel)
        {
            string[] paths = settings.attachments ? settings.attachments.paths : Array.Empty<string>();
            var points = paths.Select(skeleton.Resolve).ToArray();
            int offset = 0;
            data.clips = clips.Select(clip =>
            {
                int count = Math.Max(1, Mathf.FloorToInt(clip.averageDuration * settings.fps + 0.5f));
                var entry = new BakedClip {name = clip.name, startFrame = offset, frameCount = count, loop = clip.isLooping,
                    attachments = paths.Select(p => new AttachmentTrack {path = p, frames = new Matrix4x4[count]}).ToArray()};
                offset = checked(offset + count);
                return entry;
            }).ToArray();
            long required = (long)offset * data.boneCount * 3;
            int width = 1, height = 1;
            while ((long)width * height < required)
            {
                if (width == height) width *= 2; else height *= 2;
                if (width > SystemInfo.maxTextureSize)
                    throw new InvalidOperationException($"{root.name}: {required} texels required, limit {(long)SystemInfo.maxTextureSize * SystemInfo.maxTextureSize}.");
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBAHalf, false, true)
                { name = "Animation", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            owned.Add(texture);
            var pose = root.GetComponentsInChildren<Transform>(true)
                .Select(t => (t, t.localPosition, t.localRotation, t.localScale)).ToArray();
            for (int i = 0; i < clips.Length; i++)
            {
                var clip = clips[i];
                var entry = data.clips[i];
                foreach (var p in pose) { p.t.localPosition = p.localPosition; p.t.localRotation = p.localRotation; p.t.localScale = p.localScale; }
                for (int j = 0; j < entry.frameCount; j++)
                {
                    if (j % 32 == 0)
                    {
                        float progress = (entry.startFrame + j) / (float)offset;
                        if (cancel?.Invoke(clip.name, progress) == true ||
                            (showProgress && EditorUtility.DisplayCancelableProgressBar("GPUSkin", clip.name, progress)))
                            throw new OperationCanceledException();
                    }
                    clip.SampleAnimation(root, clip.length * j / entry.frameCount);
                    var inverse = root.transform.worldToLocalMatrix;
                    skeleton.WriteFrame(texture, (entry.startFrame + j) * data.boneCount * 3, inverse);
                    for (int k = 0; k < points.Length; k++) entry.attachments[k].frames[j] = inverse * points[k].localToWorldMatrix;
                }
            }
            texture.Apply(false, false);
            data.animationTexture = texture;
            skeleton.ApplyBounds(data.levels);
        }
    }
}
