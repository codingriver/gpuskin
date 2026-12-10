using System;
using UnityEditor;
using UnityEngine;

namespace CodingRiver.GpuSkin.Editor
{
    internal sealed class GpuSkinWindow : EditorWindow
    {
        internal enum Page { Single, Batch, Repair, Config }
        [SerializeField] private Page page;
        [SerializeField] private BakeSettings settings = new BakeSettings();
        [SerializeField] private GpuSkinBatchConfig batch;
        [SerializeField] private GpuSkinData data;
        [SerializeField] private GpuSkinBakeProfile profile;
        private Vector2 scroll;
        private string result;

        internal static void Open(Page value)
        {
            var window = GetWindow<GpuSkinWindow>("GPUSkin");
            window.page = value;
            window.result = "";
            window.Show();
        }

        private void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            var view = new SerializedObject(this);
            var property = view.FindProperty(page == Page.Single ? "settings" : page == Page.Batch ? "batch" : page == Page.Repair ? "data" : "profile");
            if (page == Page.Single)
            {
                property.isExpanded = true;
                EditorGUILayout.PropertyField(property, new GUIContent("烘焙设置"), true);
            }
            else EditorGUILayout.PropertyField(property);
            view.ApplyModifiedProperties();
            System.Action submit = null;
            try
            {
                switch (page)
                {
                    case Page.Single:
                        if (settings.model) EditorGUILayout.SelectableLabel(GpuSkinBaker.OutputPath(settings), GUILayout.Height(20));
                        if (GUILayout.Button("开始烘焙")) submit = () => { var asset = GpuSkinBaker.Bake(settings, true); result = AssetDatabase.GetAssetPath(asset); EditorGUIUtility.PingObject(asset); };
                        break;
                    case Page.Batch:
                        if (!batch) break;
                        foreach (var role in batch.roles)
                            EditorGUILayout.LabelField(role && role.settings.model ? GpuSkinBaker.OutputPath(role.settings) : "缺少角色或模型");
                        if (GUILayout.Button("开始批量烘焙")) submit = () => result = GpuSkinBatchExporter.Bake(batch, true);
                        break;
                    case Page.Repair:
                        if (GUILayout.Button("检查")) submit = () => { GpuSkinRepair.Check(data, false); result = "检查通过"; };
                        if (GUILayout.Button("修复材质绑定、纹理采样和平滑法线")) submit = () => { GpuSkinRepair.Check(data, true); result = "修复完成"; };
                        break;
                    case Page.Config:
                        if (profile && GUILayout.Button("载入到模型烘焙"))
                        {
                            settings = JsonUtility.FromJson<BakeSettings>(JsonUtility.ToJson(profile.settings));
                            page = Page.Single;
                        }
                        if (GUILayout.Button("创建角色配置")) submit = CreateConfig<GpuSkinBakeProfile>;
                        if (GUILayout.Button("创建批量配置")) submit = CreateConfig<GpuSkinBatchConfig>;
                        if (GUILayout.Button("创建绑点模板")) submit = CreateConfig<GpuSkinAttachmentTemplate>;
                        break;
                }
            }
            catch (OperationCanceledException) { result = "已取消"; }
            catch (ExitGUIException) { throw; }
            catch (Exception error) { result = error.Message; }
            if (!string.IsNullOrEmpty(result)) EditorGUILayout.HelpBox(result, MessageType.Info);
            EditorGUILayout.EndScrollView();
            if (submit != null) EditorApplication.delayCall += () =>
            {
                if (!this) return;
                try { submit(); }
                catch (OperationCanceledException) { result = "已取消"; }
                catch (Exception error) { result = error.Message; Debug.LogException(error); }
                Repaint();
            };
        }

        private static void CreateConfig<T>() where T : ScriptableObject
        {
            string path = EditorUtility.SaveFilePanelInProject("保存配置", typeof(T).Name, "asset", "");
            if (string.IsNullOrEmpty(path)) return;
            if (System.IO.File.Exists(path)) throw new ArgumentException("目标已存在。");
            var config = CreateInstance<T>();
            AssetDatabase.CreateAsset(config, path);
            Selection.activeObject = config;
        }
    }
}
