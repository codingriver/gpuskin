using UnityEditor;

namespace CodingRiver.GpuSkin.Editor
{
    internal static class GpuSkinMenus
    {
        [MenuItem("Window/GPUSkin/单角色导出", priority = 2000)]
        private static void Single() => GpuSkinWindow.Open(GpuSkinWindow.Page.Single);

        [MenuItem("Window/GPUSkin/批量导出", priority = 2001)]
        private static void Batch() => GpuSkinWindow.Open(GpuSkinWindow.Page.Batch);

        [MenuItem("Window/GPUSkin/资源检查与修复", priority = 2002)]
        private static void Repair() => GpuSkinWindow.Open(GpuSkinWindow.Page.Repair);

        [MenuItem("Window/GPUSkin/绑点与配置", priority = 2003)]
        private static void Config() => GpuSkinWindow.Open(GpuSkinWindow.Page.Config);
    }
}
