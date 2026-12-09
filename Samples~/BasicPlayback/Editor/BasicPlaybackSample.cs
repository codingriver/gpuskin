using System;
using System.IO;
using System.Linq;
using CodingRiver.GpuSkin.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CodingRiver.GpuSkin.Samples
{
    public static class BasicPlaybackSample
    {
        [MenuItem("Window/GPUSkin/示例/生成播放场景")]
        public static void CreateScene()
        {
            var script = AssetDatabase.FindAssets("BasicPlaybackSample t:MonoScript")
                .Select(AssetDatabase.GUIDToAssetPath).Single(p => p.EndsWith("/BasicPlaybackSample.cs"));
            string directory = Path.GetDirectoryName(Path.GetDirectoryName(script)).Replace('\\', '/');
            string scenePath = directory + "/Playback.unity";
            if (File.Exists(scenePath)) { EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(scenePath)); return; }
            var source = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var clip = new AnimationClip {name = "Wave", frameRate = 30};
            var points = ScriptableObject.CreateInstance<GpuSkinAttachmentTemplate>();
            var mask = new AvatarMask();
            try
            {
                source.color = new Color(0.22f, 0.72f, 0.9f);
                clip.SetCurve("Joint", typeof(Transform), "localPosition.y", new AnimationCurve(
                    new Keyframe(0,0), new Keyframe(0.5f,0.55f), new Keyframe(1,0)));
                var animationSettings = AnimationUtility.GetAnimationClipSettings(clip);
                animationSettings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, animationSettings);
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(directory + "/Flag.fbx");
                points.paths = new[] {"Joint"};
                mask.transformCount = 2;
                mask.SetTransformPath(1, "Joint/Tip");
                mask.SetTransformActive(1, true);
                mask.SetTransformPath(0, "Joint");
                mask.SetTransformActive(0, true);
                var settings = new BakeSettings {model = fbx, lod1 = fbx, sourceMaterial = source, clips = new[] {clip}, upperMask = mask,
                    attachments = points, outputRoot = directory + "/Generated", outline = true};
                var data = GpuSkinBaker.Bake(settings);
                settings.effect = true; settings.outline = false; settings.key = "FlagEffect";
                var effect = GpuSkinBaker.Bake(settings);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                try
                {
                    var player = Add(scene, "Role").AddComponent<GpuSkinPlayer>();
                    player.data = data;
                    var marker = Add(scene, "Joint attachment").AddComponent<GpuSkinAttachment>();
                    marker.player = player; marker.bonePath = "Joint";
                    var second = Add(scene, "Effect").AddComponent<GpuSkinPlayer>();
                    second.transform.position = Vector3.right * 1.4f;
                    second.data = effect; second.renderPath = SkinRenderPath.SrpBatcher;
                    var camera = Add(scene, "Camera").AddComponent<Camera>();
                    camera.tag = "MainCamera";
                    camera.transform.position = new Vector3(0.2f,0.6f,4);
                    camera.transform.rotation = Quaternion.Euler(0, 180, 0);
                    camera.orthographic = true; camera.orthographicSize = 1.6f;
                    var light = Add(scene, "Sun").AddComponent<Light>();
                    light.type = LightType.Directional;
                    light.transform.rotation = Quaternion.Euler(35, 160, 0);
                    if (!EditorSceneManager.SaveScene(scene, scenePath)) throw new IOException(scenePath);
                }
                finally { EditorSceneManager.CloseScene(scene, true); }
                EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(scenePath));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source); UnityEngine.Object.DestroyImmediate(clip);
                UnityEngine.Object.DestroyImmediate(points); UnityEngine.Object.DestroyImmediate(mask);
            }
        }

        private static GameObject Add(Scene scene, string name)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }
    }
}
