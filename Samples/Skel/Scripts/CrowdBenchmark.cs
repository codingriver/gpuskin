using UnityEngine;

namespace CodingRiver.GpuSkin.BuiltInSamples
{
    public enum CrowdMode
    {
        FBX = 0,
        [InspectorName("GPUSkin SRP")] GPUSkinSrp = 2,
        [InspectorName("GPUSkin Instancing")] GPUSkin = 1
    }

    public sealed class CrowdBenchmark : MonoBehaviour
    {
        public GameObject fbxPrefab;
        public GameObject gpuSkinPrefab;
        public CrowdMode mode;

        public const int Columns = 40, Rows = 25;
        const float ColumnSpacing = 2.5f, RowSpacing = 2.9f;
        Camera view;
        GameObject crowd;
        CrowdMode spawnedMode;
        int oldVSync, oldTarget, removedAt = -1;
        float lastAspect;

        public static Vector3 Position(int index) => new Vector3(
            (index % Columns - (Columns - 1) * 0.5f) * ColumnSpacing,
            (index / Columns - (Rows - 1) * 0.5f) * RowSpacing, 0);

        void OnEnable()
        {
            view = Camera.main;
            oldVSync = QualitySettings.vSyncCount;
            oldTarget = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            lastAspect = 0;
        }

        void Update()
        {
            if (view && view.aspect != lastAspect)
            {
                lastAspect = view.aspect;
                view.orthographicSize = Mathf.Max(Rows * RowSpacing, Columns * ColumnSpacing / lastAspect) * 0.52f;
            }
            if (mode == CrowdMode.GPUSkin && !SystemInfo.supportsInstancing)
            {
                mode = crowd ? spawnedMode : CrowdMode.FBX;
                Debug.LogWarning("GPUSkin Instancing requires hardware instancing. Select FBX or GPUSkin SRP.", this);
            }
            if (crowd)
            {
                if (mode != spawnedMode) RemoveCrowd();
                return;
            }
            if (Time.frameCount == removedAt) return;
            var prefab = mode == CrowdMode.FBX ? fbxPrefab : gpuSkinPrefab;
            if (!prefab || (mode != CrowdMode.FBX && !prefab.GetComponent<GpuSkinPlayer>()))
            {
                Debug.LogError("Assign the FBX prefab and a GPU prefab with a GpuSkinPlayer on its root.", this);
                enabled = false;
                return;
            }
            spawnedMode = mode;
            crowd = new GameObject("Crowd - " + mode);
            crowd.transform.SetParent(transform, false);
            for (int i = 0; i < Columns * Rows; ++i)
            {
                var instance = Instantiate(prefab, Position(i), Quaternion.identity, crowd.transform);
                if (mode != CrowdMode.FBX)
                    instance.GetComponent<GpuSkinPlayer>().renderPath = mode == CrowdMode.GPUSkinSrp
                        ? SkinRenderPath.SrpBatcher : SkinRenderPath.Instancing;
            }
        }

        void RemoveCrowd()
        {
            if (!crowd) return;
            crowd.SetActive(false);
            Destroy(crowd);
            crowd = null;
            removedAt = Time.frameCount;
        }

        void OnDisable()
        {
            RemoveCrowd();
            QualitySettings.vSyncCount = oldVSync;
            Application.targetFrameRate = oldTarget;
        }
    }
}
