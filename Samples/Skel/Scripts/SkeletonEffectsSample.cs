using UnityEngine;

namespace CodingRiver.GpuSkin.BuiltInSamples
{
    [RequireComponent(typeof(GpuSkinPlayer))]
    public sealed class SkeletonEffectsSample : MonoBehaviour
    {
        public enum Overlay { None, Flow, Fire, Lightning }
        public Overlay overlay;
        public Material flow, fire, lightning;
        private GpuSkinPlayer player;
        private Overlay applied;

        private void OnEnable()
        {
            player = GetComponent<GpuSkinPlayer>();
            Select(overlay);
        }

        private void Update()
        {
            if (overlay != applied) Select(overlay);
        }

        public void Select(Overlay value)
        {
            overlay = applied = value;
            Material material = value switch
            {
                Overlay.Flow => flow,
                Overlay.Fire => fire,
                Overlay.Lightning => lightning,
                _ => null
            };
            player.SetEffect(material != null, material);
        }
    }
}
