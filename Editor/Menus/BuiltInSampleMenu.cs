using System;
using System.IO;
using System.Linq;
using CodingRiver.GpuSkin.BuiltInSamples;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CodingRiver.GpuSkin.Editor
{
    internal static class BuiltInSampleMenu
    {
        private const string Menu = "Window/GPUSkin/示例/";
        private const string PackageRoot = "Packages/io.github.codingriver.gpuskin/";
        private const string Output = "Assets/GPUSkinSamples/";
        private const string Ribbon = "BasicPlayback";
        private const string Skel = "Skel";
        private const string CrowdOutput = Output + "CrowdBenchmark";

        private const string BakeModelMenu = Menu + "烘焙示例模型";
        private const string EffectsMenu = Menu + "角色特效";
        private const string PerformanceMenu = Menu + "性能对比（1000 实例）";

        [MenuItem(BakeModelMenu, priority = 110)]
        private static void BakeModel()
        {
            var data = PrepareSkeletonData(CrowdOutput, true);
            Selection.activeObject = data;
            EditorGUIUtility.PingObject(data);
        }

        [MenuItem(EffectsMenu, priority = 111)]
        private static void OpenEffects() => PrepareEffects(CrowdOutput);

        [MenuItem(PerformanceMenu, priority = 112)]
        private static void OpenCrowd() => PrepareCrowd(CrowdOutput);

        private static void PrepareEffects(string outputDirectory)
        {
            const string filename = "SkeletonWarrior_Effects.unity";
            string path = outputDirectory + "/" + filename;
            if (!CanSwitchTo(path)) return;
            var data = PrepareSkeletonData(outputDirectory, false);
            if (File.Exists(path))
            {
                var existing = OpenExistingScene(path);
                bool changed = false;
                foreach (var player in existing.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<GpuSkinPlayer>(true)))
                {
                    if (player.data || (player.name != "Subject" && player.name != "Control")) continue;
                    player.data = data;
                    changed = true;
                }
                SaveBindings(existing, changed);
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.SetPositionAndRotation(new Vector3(0, 1, 4), Quaternion.Euler(0, 180, 0));
            camera.orthographic = true;
            camera.orthographicSize = 1.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.14f, 0.15f, 0.19f);
            var light = new GameObject("Key Light", typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(32, 155, 0);
            GpuSkinPlayer Runner(string name, float x)
            {
                var player = new GameObject(name).AddComponent<GpuSkinPlayer>();
                player.transform.position = new Vector3(x, 0, 0);
                player.data = data;
                player.initialClip = "Running_A";
                player.shadows = UnityEngine.Rendering.ShadowCastingMode.Off;
                return player;
            }
            var subject = Runner("Subject", 1.5f);
            Runner("Control", -1.5f);
            subject.appearance.outlineTemplate = SourceAsset<Material>(Skel, "Materials/Skel_Outline.mat");
            var sample = subject.gameObject.AddComponent<SkeletonEffectsSample>();
            sample.flow = SourceAsset<Material>(Skel, "Materials/Skel_FlowOverlay.mat");
            sample.fire = SourceAsset<Material>(Skel, "Materials/Skel_FireOverlay.mat");
            sample.lightning = SourceAsset<Material>(Skel, "Materials/Skel_LightningOverlay.mat");
            sample.overlay = SkeletonEffectsSample.Overlay.Fire;
            if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException("无法保存角色特效场景：" + path);
            Selection.activeGameObject = subject.gameObject;
        }

        [MenuItem(BakeModelMenu, true)]
        [MenuItem(EffectsMenu, true)]
        [MenuItem(PerformanceMenu, true)]
        private static bool CanOpen() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

        private static string SourcePath(string sample, string file)
        {
            string root = sample == Ribbon ? "Tests/Fixtures/" : "Samples/";
            return PackageRoot + root + sample + "/" + file;
        }

        private static T SourceAsset<T>(string sample, string relative) where T : Object
        {
            string path = SourcePath(sample, relative);
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new FileNotFoundException("缺少示例源资产：" + path);
            return asset;
        }

        private static GpuSkinData PrepareData(BakeSettings settings, bool force)
        {
            string path = GpuSkinBaker.OutputPath(settings);
            GpuSkinAssetWriter.CheckOwner(path, AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(settings.model)));
            var data = AssetDatabase.LoadAssetAtPath<GpuSkinData>(path);
            return force || !data ? GpuSkinBaker.Bake(settings) : data;
        }

        public static string PrepareRibbon(bool force)
        {
            const string sceneFile = "Playback.unity";
            if (!CanOpen() || !CanSwitchTo(Output + Ribbon + "/" + sceneFile)) return string.Empty;
            var model = SourceAsset<GameObject>(Ribbon, "Flag.fbx");
            var points = ScriptableObject.CreateInstance<GpuSkinAttachmentTemplate>();
            var mask = new AvatarMask();
            GpuSkinData solid, flow;
            try
            {
                points.paths = new[] { "Joint", "Joint/Tip" };
                mask.transformCount = points.paths.Length;
                for (int i = 0; i < points.paths.Length; i++)
                {
                    mask.SetTransformPath(i, points.paths[i]);
                    mask.SetTransformActive(i, true);
                }
                var settings = new BakeSettings
                {
                    model = model, lod1 = model, key = "Flag", fps = 30,
                    sourceMaterial = SourceAsset<Material>(Ribbon, "RibbonSolid.mat"),
                    clips = new[] { SourceAsset<AnimationClip>(Ribbon, "Wave.anim") },
                    upperMask = mask, attachments = points, outline = true,
                    outputRoot = Output + Ribbon + "/Generated"
                };
                solid = PrepareData(settings, force);
                settings.key = "FlagEffect";
                settings.effect = true;
                settings.outline = false;
                settings.sourceMaterial = SourceAsset<Material>(Ribbon, "RibbonEffect.mat");
                flow = PrepareData(settings, force);
            }
            finally
            {
                Object.DestroyImmediate(points);
                Object.DestroyImmediate(mask);
            }
            var scene = OpenScene(Ribbon, sceneFile);
            var players = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<GpuSkinPlayer>(true)).ToArray();
            var role = players.Single(p => p.name == "Role");
            var effect = players.Single(p => p.name == "Effect");
            bool changed = !role.data || !effect.data;
            if (!role.data) role.data = solid;
            if (!effect.data) effect.data = flow;
            SaveBindings(scene, changed);
            return scene.path;
        }

        private static void PrepareCrowd(string outputDirectory)
        {
            const string sceneFile = "SkeletonWarrior_1000.unity";
            string scenePath = outputDirectory + "/" + sceneFile;
            if (!CanSwitchTo(scenePath)) return;
            var data = PrepareSkeletonData(outputDirectory, false);
            var gpu = PrepareGpuPrefab(outputDirectory, data);
            OpenCrowdScene(scenePath, gpu);
        }

        private static GpuSkinData PrepareSkeletonData(string outputDirectory, bool force)
        {
            var model = SourceAsset<GameObject>(Skel, "Models/Skel.fbx");
            var clips = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(model)).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal)).ToDictionary(c => c.name);
            string[] names = { "Idle", "Walking_A", "Running_A", "1H_Melee_Attack_Chop", "1H_Melee_Attack_Stab", "Hit_A", "Death_A" };
            var tintMask = SourceAsset<Texture2D>(Skel, "Textures/Skel_TintMask.tga");
            var data = PrepareData(new BakeSettings
            {
                model = model, sourceMaterial = SourceAsset<Material>(Skel, "Materials/Skel_Base.mat"),
                tintMask = tintMask, clips = names.Select(name => clips[name]).ToArray(), fps = 30,
                key = "Skeleton_Warrior", outputRoot = outputDirectory + "/Generated"
            }, force);

            if (!data.material.GetTexture("_SkinTintMask"))
            {
                data.material.SetTexture("_SkinTintMask", tintMask);
                EditorUtility.SetDirty(data.material);
                AssetDatabase.SaveAssetIfDirty(data.material);
            }
            return data;
        }

        private static GameObject PrepareGpuPrefab(string directory, GpuSkinData data)
        {
            const string name = "SkeletonWarrior_GPUSkin";
            string path = directory + "/" + name + ".prefab";
            var flow = SourceAsset<Material>(Skel, "Materials/Skel_FlowOverlay.mat");
            if (File.Exists(path))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab || !prefab.TryGetComponent<GpuSkinPlayer>(out var player))
                    throw new InvalidDataException("已有预制体缺少 GpuSkinPlayer：" + path);
                if (!player.data || !player.effectMaterial)
                {
                    using var edit = new PrefabUtility.EditPrefabContentsScope(path);
                    player = edit.prefabContentsRoot.GetComponent<GpuSkinPlayer>();
                    if (!player.data) player.data = data;
                    if (!player.effectMaterial) player.effectMaterial = flow;
                }
                return prefab;
            }
            var root = new GameObject(name);
            try
            {
                var player = root.AddComponent<GpuSkinPlayer>();
                player.data = data;
                player.initialClip = "Running_A";
                player.renderPath = SkinRenderPath.Instancing;
                player.shadows = UnityEngine.Rendering.ShadowCastingMode.Off;
                player.effectMaterial = flow;
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                if (!prefab) throw new IOException("无法生成预制体：" + path);
                return prefab;
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void OpenCrowdScene(string path, GameObject gpu)
        {
            var animatorPrefab = SourceAsset<GameObject>(Skel, "Prefabs/Skel_Animator.prefab");
            if (File.Exists(path))
            {
                var existing = OpenExistingScene(path);
                var crowd = existing.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<CrowdBenchmark>(true)).Single();
                bool changed = !crowd.fbxPrefab || !crowd.gpuSkinPrefab;
                if (!crowd.fbxPrefab) crowd.fbxPrefab = animatorPrefab;
                if (!crowd.gpuSkinPrefab) crowd.gpuSkinPrefab = gpu;
                SaveBindings(existing, changed);
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var benchmark = new GameObject("CrowdBenchmark").AddComponent<CrowdBenchmark>();
            benchmark.fbxPrefab = animatorPrefab;
            benchmark.gpuSkinPrefab = gpu;
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.SetPositionAndRotation(new Vector3(0, 1, 30), Quaternion.Euler(0, 180, 0));
            camera.orthographic = true;
            camera.orthographicSize = 40;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.1f, 0.12f, 0.15f);
            camera.allowHDR = camera.allowMSAA = camera.useOcclusionCulling = false;
            var light = new GameObject("Key Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(30, 150, 0);
            if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException("无法保存千人对比场景：" + path);
        }

        private static bool CanSwitchTo(string path)
        {
            var target = SceneManager.GetSceneByPath(path);
            return target.isLoaded || EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        }

        private static string CopyIfMissing(string sample, string sourceFile, string targetFile)
        {
            string path = Output + sample + "/" + targetFile;
            if (!AssetDatabase.LoadMainAssetAtPath(path) &&
                !AssetDatabase.CopyAsset(SourcePath(sample, sourceFile), path))
                throw new IOException("无法创建示例资产：" + path);
            return path;
        }

        private static Scene OpenScene(string sample, string filename)
        {
            return OpenExistingScene(CopyIfMissing(sample, filename, filename));
        }

        private static Scene OpenExistingScene(string path)
        {
            var scene = SceneManager.GetSceneByPath(path);
            if (!scene.isLoaded) return EditorSceneManager.OpenScene(path);
            SceneManager.SetActiveScene(scene);
            return scene;
        }

        private static void SaveBindings(Scene scene, bool changed)
        {
            if (!changed) return;
            bool hadEdits = scene.isDirty;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!hadEdits && !EditorSceneManager.SaveScene(scene))
                throw new IOException("无法保存示例场景：" + scene.path);
        }
    }
}
