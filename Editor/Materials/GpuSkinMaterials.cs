using System;
using UnityEngine;

namespace CodingRiver.GpuSkin.Editor
{
    internal static class GpuSkinMaterials
    {
        internal static Material Create(Material source, string variant, GpuSkinData data)
        {
            var shader = Shader.Find("CodingRiver/GPUSkin/" + variant);
            if (!shader) throw new InvalidOperationException("缺少 Shader: " + variant);
            var result = new Material(shader) {name = variant == "Outline" ? "Outline" : "Material", enableInstancing = true};
            result.CopyMatchingPropertiesFromMaterial(source);
            foreach (var key in new[] {"_BaseMap", "_MainTex", "_BaseColorMap", "_AlbedoMap"})
                if (source.HasProperty(key) && source.GetTexture(key))
                {
                    result.SetTexture("_BaseMap", source.GetTexture(key));
                    result.SetTextureOffset("_BaseMap", source.GetTextureOffset(key));
                    result.SetTextureScale("_BaseMap", source.GetTextureScale(key));
                    break;
                }
            if (source.HasProperty("_BaseColor")) result.SetColor("_BaseColor", source.GetColor("_BaseColor"));
            else if (source.HasProperty("_Color")) result.SetColor("_BaseColor", source.GetColor("_Color"));
            Bind(result, data);
            return result;
        }

        internal static void Bind(Material material, GpuSkinData data)
        {
            material.enableInstancing = true;
            material.SetTexture("_BoneTexture", data.animationTexture);
            material.SetFloat("_BoneCount", data.boneCount);
        }
    }
}
