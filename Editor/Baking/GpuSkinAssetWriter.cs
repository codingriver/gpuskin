using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CodingRiver.GpuSkin.Editor
{
    internal static class GpuSkinAssetWriter
    {
        internal static void CheckOwner(string path, string guid)
        {
            if (!File.Exists(path) && !AssetDatabase.LoadMainAssetAtPath(path)) return;
            var data = AssetDatabase.LoadAssetAtPath<GpuSkinData>(path);
            if (!data || data.sourceGuid != guid) throw new IOException("输出已被其他资产占用: " + path);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\','/');
            EnsureFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, Path.GetFileName(path))))
                throw new IOException("无法创建输出目录: " + path);
        }

        internal static GpuSkinData Save(string path, GpuSkinData fresh)
        {
            CheckOwner(path, fresh.sourceGuid);
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\','/'));
            var target = AssetDatabase.LoadAssetAtPath<GpuSkinData>(path);
            var old = new Dictionary<(Type, string), Object>();
            if (target)
            {
                var owned = new List<Object> {target.animationTexture, target.material, target.outlineMaterial};
                foreach (var level in target.levels) owned.AddRange(level.meshes);
                foreach (var item in owned.Where(item => item && AssetDatabase.GetAssetPath(item) == path))
                    old[(item.GetType(), item.name)] = item;
                var shared = target.sharedClips;
                if (shared && (shared.clips == null || shared.clips.Length != fresh.clips.Length ||
                    !shared.clips.Zip(fresh.clips, (a,b) => a.name == b.name && a.startFrame == b.startFrame &&
                        a.frameCount == b.frameCount).All(match => match)))
                    throw new InvalidOperationException("共享动作表与重导的帧布局不匹配，请先移除共享引用。");
            }
            bool existed = target;
            string backup = existed ? FileUtil.GetUniqueTempPathInProject() : null;
            if (existed)
            {
                AssetDatabase.SaveAssetIfDirty(target);
                File.Copy(path, backup);
            }
            try
            {
                if (!target)
                {
                    target = ScriptableObject.CreateInstance<GpuSkinData>();
                    AssetDatabase.CreateAsset(target, path);
                }
                T Persist<T>(T item) where T : Object
                {
                    var key = (item.GetType(), item.name);
                    if (old.TryGetValue(key, out var saved))
                    {
                        old.Remove(key);
                        EditorUtility.CopySerialized(item, saved);
                        EditorUtility.SetDirty(saved);
                        return (T)saved;
                    }
                    AssetDatabase.AddObjectToAsset(item, target);
                    return item;
                }
                fresh.animationTexture = Persist(fresh.animationTexture);
                GpuSkinMaterials.Bind(fresh.material, fresh);
                fresh.material = Persist(fresh.material);
                if (fresh.outlineMaterial)
                {
                    GpuSkinMaterials.Bind(fresh.outlineMaterial, fresh);
                    fresh.outlineMaterial = Persist(fresh.outlineMaterial);
                }
                foreach (var level in fresh.levels)
                    for (int i = 0; i < level.meshes.Length; i++) level.meshes[i] = Persist(level.meshes[i]);
                fresh.name = Path.GetFileNameWithoutExtension(path);
                fresh.sharedClips = target.sharedClips;
                EditorUtility.CopySerialized(fresh, target);
                foreach (var item in old.Values) Object.DestroyImmediate(item, true);
                EditorUtility.SetDirty(target);
                AssetDatabase.SaveAssetIfDirty(target);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                return AssetDatabase.LoadAssetAtPath<GpuSkinData>(path);
            }
            catch
            {
                if (existed)
                {
                    File.Copy(backup, path, true);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
                else if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
                throw;
            }
            finally { if (backup != null && File.Exists(backup)) File.Delete(backup); }
        }
    }
}
