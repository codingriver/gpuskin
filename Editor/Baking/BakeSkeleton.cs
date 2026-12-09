using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CodingRiver.GpuSkin.Editor
{
    internal sealed class BakeSkeleton
    {
        private readonly Transform root;
        private readonly List<Transform> bones = new List<Transform>();
        private readonly List<Matrix4x4> binds = new List<Matrix4x4>();
        private readonly HashSet<string> upper = new HashSet<string>();
        private readonly List<Bounds> envelopes = new List<Bounds>();
        private readonly HashSet<int> used = new HashSet<int>();
        private Bounds bounds;
        private bool hasBounds;
        internal int Count => bones.Count;

        internal BakeSkeleton(Transform root, AvatarMask mask)
        {
            this.root = root;
            if (mask)
                for (int i = 0; i < mask.transformCount; i++)
                    if (mask.GetTransformActive(i)) upper.Add(mask.GetTransformPath(i));
        }

        internal Transform Resolve(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("骨骼路径为空。");
            var exact = root.Find(path);
            if (exact) return exact;
            var matches = root.GetComponentsInChildren<Transform>(true).Where(t => t.name == path).ToArray();
            if (matches.Length == 1) return matches[0];
            throw new ArgumentException("骨骼缺失或重名，请使用模型内的相对路径: " + path);
        }

        internal Mesh BuildMesh(Transform levelRoot, SkinnedMeshRenderer renderer, string name, bool smooth, List<Object> owned)
        {
            Mesh source = renderer.sharedMesh;
            var transforms = renderer.bones;
            var bindposes = source.bindposes;
            if (transforms.Length == 0 || transforms.Length != bindposes.Length) throw new ArgumentException("缺少骨架: " + renderer.name);
            var map = new int[transforms.Length];
            for (int i = 0; i < transforms.Length; i++)
            {
                if (!transforms[i]) throw new ArgumentException("缺失骨骼: " + renderer.name);
                string path = AnimationUtility.CalculateTransformPath(transforms[i], levelRoot);
                var bone = levelRoot == root ? transforms[i] : Resolve(path);
                int index = -1;
                for (int j = 0; j < Count; j++)
                    if (bones[j] == bone && binds[j] == bindposes[i]) { index = j; break; }
                if (index < 0)
                {
                    index = Count;
                    if (index >= 1000) throw new ArgumentException("骨骼索引超出分层编码容量。");
                    bones.Add(bone); binds.Add(bindposes[i]); envelopes.Add(default);
                }
                map[i] = index + (upper.Contains(path) || upper.Contains(bone.name) ? 1000 : 0);
            }
            var mesh = Object.Instantiate(source);
            owned.Add(mesh);
            mesh.name = name;
            var ids = new List<Vector4>(mesh.vertexCount);
            var weights = new List<Vector4>(mesh.vertexCount);
            var vertices = mesh.vertices;
            var influences = mesh.boneWeights;
            if (influences.Length != vertices.Length) throw new ArgumentException("顶点权重数量不匹配。");
            for (int i = 0; i < vertices.Length; i++)
            {
                var w = influences[i];
                var weight = new Vector4(w.weight0, w.weight1, w.weight2, w.weight3);
                float sum = Vector4.Dot(weight, Vector4.one);
                if (!(sum > 0)) throw new ArgumentException("存在无权重顶点: " + i);
                var indices = new Vector4(w.boneIndex0, w.boneIndex1, w.boneIndex2, w.boneIndex3);
                for (int slot = 0; slot < 4; slot++)
                {
                    if (weight[slot] <= 0) {indices[slot] = 0; continue;}
                    int id = map[(int)indices[slot]];
                    indices[slot] = id;
                    int k = id % 1000;
                    Bounds box = envelopes[k];
                    if (used.Add(k)) box = new Bounds(vertices[i], Vector3.zero); else box.Encapsulate(vertices[i]);
                    envelopes[k] = box;
                }
                weights.Add(weight / sum); ids.Add(indices);
            }
            mesh.SetUVs(1, ids); mesh.SetUVs(2, weights);
            if (smooth) WriteSmoothNormals(mesh);
            mesh.boneWeights = Array.Empty<BoneWeight>();
            mesh.bindposes = Array.Empty<Matrix4x4>();
            return mesh;
        }

        internal static void WriteSmoothNormals(Mesh mesh)
        {
            var sums = new Dictionary<Vector3, Vector3>();
            var vertices = mesh.vertices;
            if (mesh.normals.Length != vertices.Length) mesh.RecalculateNormals();
            var normals = mesh.normals;
            for (int i = 0; i < vertices.Length; i++)
            {
                sums.TryGetValue(vertices[i], out var sum);
                sums[vertices[i]] = sum + normals[i];
            }
            mesh.SetUVs(3, vertices.Select(p => sums[p].normalized).ToList());
        }

        internal void WriteFrame(Texture2D texture, int pixel, Matrix4x4 inverse)
        {
            for (int i = 0; i < Count; i++)
            {
                var matrix = inverse * bones[i].localToWorldMatrix * binds[i];
                for (int row = 0; row < 3; row++, pixel++)
                    texture.SetPixel(pixel % texture.width, pixel / texture.width, matrix.GetRow(row));
                if (!used.Contains(i)) continue;
                var box = envelopes[i];
                Vector3 c = matrix.MultiplyPoint3x4(box.center), e = box.extents;
                Vector3 a = matrix.MultiplyVector(new Vector3(e.x,0,0)), b = matrix.MultiplyVector(new Vector3(0,e.y,0)), d = matrix.MultiplyVector(new Vector3(0,0,e.z));
                e = Abs(a) + Abs(b) + Abs(d);
                if (!hasBounds) { bounds = new Bounds(c, Vector3.zero); hasBounds = true; }
                bounds.Encapsulate(c + e); bounds.Encapsulate(c - e);
            }
        }
        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        internal void ApplyBounds(MeshLevel[] levels)
        {
            foreach (var level in levels) foreach (var mesh in level.meshes) mesh.bounds = bounds;
        }
    }
}
