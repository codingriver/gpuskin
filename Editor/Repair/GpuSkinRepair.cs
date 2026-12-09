using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CodingRiver.GpuSkin.Editor
{
    public static class GpuSkinRepair
    {
        public static void Check(GpuSkinData data, bool repair)
        {
            if (!data || !data.animationTexture || !data.material || data.boneCount <= 0 || data.fps <= 0)
                throw new ArgumentException("缺少有效的烘焙数据、材质或纹理，请重新导出。");
            var tex = data.animationTexture;
            if (tex.format != TextureFormat.RGBAHalf || tex.mipmapCount != 1 || data.ActiveClips == null ||
                data.ActiveClips.Any(c => c.frameCount <= 0 || c.startFrame < 0 ||
                ((long)c.startFrame + c.frameCount) * data.boneCount * 3 > (long)tex.width * tex.height))
                throw new ArgumentException("动画表与纹理格式或容量不匹配，请重新导出。");
            var meshes = data.levels.SelectMany(l => l.meshes).ToArray();
            foreach (var mesh in meshes)
                if (!mesh || mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord1) != 4 ||
                    mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord2) != 4)
                    throw new ArgumentException("Mesh 的骨骼索引或权重通道损坏，请重新导出。");
            foreach (var mat in new[] {data.material, data.outlineMaterial}.Where(m => m))
            {
                if (repair)
                {
                    Undo.RecordObject(mat, "Repair GPUSkin material");
                    GpuSkinMaterials.Bind(mat, data);
                    EditorUtility.SetDirty(mat);
                }
                else if (mat.GetTexture("_BoneTexture") != tex || mat.GetFloat("_BoneCount") != data.boneCount)
                    throw new ArgumentException("材质的骨骼参数需要修复。");
            }
            if (repair)
            {
                Undo.RecordObject(tex, "Repair GPUSkin texture");
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                EditorUtility.SetDirty(tex);
                foreach (var mesh in meshes)
                {
                    Undo.RegisterCompleteObjectUndo(mesh, "Repair outline normals");
                    BakeSkeleton.WriteSmoothNormals(mesh);
                    EditorUtility.SetDirty(mesh);
                }
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssetIfDirty(data);
            }
            else if (tex.filterMode != FilterMode.Point || tex.wrapMode != TextureWrapMode.Clamp)
                throw new ArgumentException("纹理采样需要修复。");
        }
    }
}
