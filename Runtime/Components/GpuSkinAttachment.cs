using UnityEngine;

namespace CodingRiver.GpuSkin
{
    public sealed class GpuSkinAttachment : MonoBehaviour
    {
        public GpuSkinPlayer player;
        public string bonePath;
        public bool upperBody;
        public Vector3 localOffset;
        public Vector3 localEulerAngles;
        private void LateUpdate()
        {
            if (player && player.TryGetAttachment(bonePath, upperBody, out var matrix))
                transform.SetPositionAndRotation(matrix.MultiplyPoint3x4(localOffset), matrix.rotation * Quaternion.Euler(localEulerAngles));
        }
    }
}
