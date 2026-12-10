using UnityEditor;

namespace CodingRiver.GpuSkin.Editor
{
    internal static class GpuSkinMenus
    {
        [MenuItem("Window/GPUSkin/模型烘焙", priority = 100)]
        private static void Single() => GpuSkinWindow.Open(GpuSkinWindow.Page.Single);

        [MenuItem("Window/GPUSkin/批量烘焙", priority = 101)]
        private static void Batch() => GpuSkinWindow.Open(GpuSkinWindow.Page.Batch);

        [MenuItem("Window/GPUSkin/资源检查与修复", priority = 102)]
        private static void Repair() => GpuSkinWindow.Open(GpuSkinWindow.Page.Repair);

        [MenuItem("Window/GPUSkin/绑点与配置", priority = 103)]
        private static void Config() => GpuSkinWindow.Open(GpuSkinWindow.Page.Config);
    }
}
