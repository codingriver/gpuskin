using UnityEngine;

namespace CodingRiver.GpuSkin
{
    [CreateAssetMenu(menuName = "GPUSkin/Clip Library")]
    public sealed class GpuSkinClipLibrary : ScriptableObject
    {
        public BakedClip[] clips;
    }
}
