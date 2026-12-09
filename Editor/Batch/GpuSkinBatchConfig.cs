using UnityEngine;

namespace CodingRiver.GpuSkin.Editor
{
    public sealed class GpuSkinBatchConfig : ScriptableObject
    {
        public GpuSkinBakeProfile[] roles = System.Array.Empty<GpuSkinBakeProfile>();
    }
}
