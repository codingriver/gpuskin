using System;
using System.Collections.Generic;
using UnityEditor;

namespace CodingRiver.GpuSkin.Editor
{
    public static class GpuSkinBatchExporter
    {
        public static string Bake(GpuSkinBatchConfig config, bool showProgress = false)
        {
            if (!config || config.roles == null || config.roles.Length == 0) throw new ArgumentException("请选择含角色的批量配置。");
            var results = new List<string>();
            var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var role in config.roles)
            {
                if (!role || !targets.Add(GpuSkinBaker.OutputPath(role.settings))) throw new ArgumentException("批量配置含空条目或重复输出路径。");
            }
            foreach (var role in config.roles)
            {
                try { results.Add(AssetDatabase.GetAssetPath(GpuSkinBaker.Bake(role.settings, showProgress))); }
                catch (OperationCanceledException) { results.Add("已取消"); break; }
                catch (Exception error) { results.Add(role.name + ": " + error.Message); }
            }
            return string.Join("\n", results);
        }
    }
}
