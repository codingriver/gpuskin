#ifndef CODINGRIVER_GPUSKIN_INCLUDED
#define CODINGRIVER_GPUSKIN_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_BoneTexture);
TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
TEXTURE2D(_DistortionMap); SAMPLER(sampler_DistortionMap);
TEXTURE2D(_DisolveMap); SAMPLER(sampler_DisolveMap);
TEXTURE2D(_SkinTintMask); SAMPLER(sampler_SkinTintMask);
CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST, _BaseColor, _BoneTexture_TexelSize, _OutlineColor;
float _BoneCount, _OutlineWidth;
#ifdef SKIN_EFFECT
float4 _MaskMap_ST, _DistortionMap_ST, _DisolveMap_ST;
float _Mask, _DistortionOn, _DistortionIntensity, _DissolveOn, _DisolveDuration, _RGBxA;
float _BaseUVType, _BaseSpeedX, _BaseSpeedY, _BaseOffsetX, _BaseOffsetY;
float _MaskUVType, _MaskSpeedX, _MaskSpeedY, _MaskOffsetX, _MaskOffsetY;
float _DistortionUVType, _DistortionSpeedX, _DistortionSpeedY, _DistortionOffsetX, _DistortionOffsetY;
float _DisolveUVType, _DisolveSpeedX, _DisolveSpeedY, _DisolveOffsetX, _DisolveOffsetY;
#endif
// Keep the per-material layout identical in forward, shadow and instanced variants.
float4 _SkinFrames;
#ifndef SKIN_EFFECT
float4 _SkinTint, _SkinEdge, _SkinOutline;
#endif
CBUFFER_END
#ifdef UNITY_INSTANCING_ENABLED
UNITY_INSTANCING_BUFFER_START(CodingRiverSkin)
    UNITY_DEFINE_INSTANCED_PROP(float4, _SkinFrames)
    #ifndef SKIN_EFFECT
    UNITY_DEFINE_INSTANCED_PROP(float4, _SkinTint)
    UNITY_DEFINE_INSTANCED_PROP(float4, _SkinEdge)
    UNITY_DEFINE_INSTANCED_PROP(float4, _SkinOutline)
    #endif
UNITY_INSTANCING_BUFFER_END(CodingRiverSkin)
#define SKIN_VALUE(name) UNITY_ACCESS_INSTANCED_PROP(CodingRiverSkin, name)
#else
#define SKIN_VALUE(name) name
#endif

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
    float4 bones : TEXCOORD1;
    float4 weights : TEXCOORD2;
    float3 smoothNormal : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    float3 normalWS : TEXCOORD1;
    float3 positionWS : TEXCOORD2;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

float4 ReadRow(uint index)
{
    uint width = (uint)_BoneTexture_TexelSize.z;
    return LOAD_TEXTURE2D_LOD(_BoneTexture, uint2(index % width, index / width), 0);
}

#ifdef SKIN_SHADOW
float3 _LightDirection;
float3 _LightPosition;
#endif

Varyings SkinVertex(Attributes v)
{
    UNITY_SETUP_INSTANCE_ID(v);
    float2 frames = SKIN_VALUE(_SkinFrames).xy;
    float3 position = 0, normal = 0;
    float3 sourceNormal = v.normalOS;
#ifdef SKIN_OUTLINE
    if (dot(v.smoothNormal, v.smoothNormal) > 0.001) sourceNormal = v.smoothNormal;
#endif
    [unroll] for (int i = 0; i < 4; i++)
    {
        uint bone = (uint)v.bones[i];
        uint frame = (uint)(bone >= 1000u ? frames.y : frames.x);
        uint row = (frame * (uint)_BoneCount + bone % 1000u) * 3u;
        float4 a = ReadRow(row), b = ReadRow(row + 1u), c = ReadRow(row + 2u);
        position += v.weights[i] * float3(dot(a,v.positionOS), dot(b,v.positionOS), dot(c,v.positionOS));
        normal += v.weights[i] * float3(dot(a.xyz,sourceNormal), dot(b.xyz,sourceNormal), dot(c.xyz,sourceNormal));
    }
#ifdef SKIN_OUTLINE
    float width = SKIN_VALUE(_SkinOutline).w;
    position += SafeNormalize(normal) * (width > 0 ? width : _OutlineWidth);
#endif
    Varyings o;
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    o.positionWS = TransformObjectToWorld(position);
    o.normalWS = TransformObjectToWorldNormal(normal);
    o.positionCS = TransformWorldToHClip(o.positionWS);
#ifdef SKIN_SHADOW
    float3 lightDirection = _LightDirection;
    #ifdef _CASTING_PUNCTUAL_LIGHT_SHADOW
        lightDirection = normalize(_LightPosition - o.positionWS);
    #endif
    o.positionCS = TransformWorldToHClip(ApplyShadowBias(o.positionWS, o.normalWS, lightDirection));
    #if UNITY_REVERSED_Z
        o.positionCS.z = min(o.positionCS.z, UNITY_NEAR_CLIP_VALUE * o.positionCS.w);
    #else
        o.positionCS.z = max(o.positionCS.z, UNITY_NEAR_CLIP_VALUE * o.positionCS.w);
    #endif
#endif
    o.uv = v.uv;
    return o;
}
#ifdef SKIN_EFFECT
float2 EffectUV(Varyings i, float mode, float4 st, float2 offset, float2 speed)
{
    float2 uv = i.uv;
    if (mode == 1)
    {
        float2 centered = uv - 0.5;
        uv = float2(atan2(centered.y, centered.x) * 0.15915494 + 0.5, length(centered) * 2);
    }
    else if (mode == 2) uv = GetNormalizedScreenSpaceUV(i.positionCS);
    else if (mode == 3) uv = i.positionWS.xy;
    else if (mode == 4) uv = i.positionWS.xz;
    return uv * st.xy + st.zw + offset + frac(_Time.y * speed);
}
#endif

half4 SkinFragment(Varyings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
#ifdef SKIN_OUTLINE
    float4 custom = SKIN_VALUE(_SkinOutline);
    return custom.w > 0 ? half4(custom.rgb, 1) : _OutlineColor;
#elif defined(SKIN_EFFECT)
    float2 uv = EffectUV(i, _BaseUVType, _BaseMap_ST, float2(_BaseOffsetX, _BaseOffsetY), float2(_BaseSpeedX, _BaseSpeedY));
    if (_DistortionOn > 0.5)
    {
        float2 noiseUV = EffectUV(i, _DistortionUVType, _DistortionMap_ST, float2(_DistortionOffsetX, _DistortionOffsetY), float2(_DistortionSpeedX, _DistortionSpeedY));
        uv += SAMPLE_TEXTURE2D(_DistortionMap, sampler_DistortionMap, noiseUV).r * _DistortionIntensity;
    }
    half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
    if (_Mask > 0.5)
    {
        float2 maskUV = EffectUV(i, _MaskUVType, _MaskMap_ST, float2(_MaskOffsetX, _MaskOffsetY), float2(_MaskSpeedX, _MaskSpeedY));
        color.a *= SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, maskUV).r;
    }
    if (_DissolveOn > 0.5)
    {
        float2 dissolveUV = EffectUV(i, _DisolveUVType, _DisolveMap_ST, float2(_DisolveOffsetX, _DisolveOffsetY), float2(_DisolveSpeedX, _DisolveSpeedY));
        half noise = SAMPLE_TEXTURE2D(_DisolveMap, sampler_DisolveMap, dissolveUV).r;
        half threshold = saturate(1.0h - _DisolveDuration);
        color.a *= smoothstep(threshold - 0.02h, threshold + 0.02h, noise);
    }
    if (_RGBxA > 0.5) color.rgb *= color.a;
    return color;
#elif defined(SKIN_SHADOW)
    return 0;
#else
    Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
    half3 normal = normalize(i.normalWS);
    half3 illumination = SampleSH(normal) + light.color * saturate(dot(normal, light.direction)) * light.shadowAttenuation;
    half4 color = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,TRANSFORM_TEX(i.uv, _BaseMap)) * _BaseColor;
    half3 surface = color.rgb * illumination;
    float4 tint = SKIN_VALUE(_SkinTint);
    if (tint.w > 0)
    {
        int region = (int)SKIN_VALUE(_SkinFrames).z;
        half coverage = 1;
        if (region > 0)
        {
            half3 mask = SAMPLE_TEXTURE2D(_SkinTintMask, sampler_SkinTintMask, i.uv).rgb;
            coverage = region == 1 ? mask.r : region == 2 ? mask.g : mask.b;
        }
        surface = lerp(surface, tint.rgb * (0.35h + 0.65h * Luminance(color.rgb)), saturate(coverage * tint.w));
    }
    float4 edge = SKIN_VALUE(_SkinEdge);
    if (edge.w != 0)
    {
        half facing = saturate(dot(normal, GetWorldSpaceNormalizeViewDir(i.positionWS)));
        half fresnel = pow(1 - facing, max(0.1, SKIN_VALUE(_SkinFrames).w));
        surface = edge.w < 0 ? edge.rgb * fresnel * (-edge.w - 1) : surface + edge.rgb * fresnel * edge.w;
    }
    return half4(surface, color.a);
#endif
}
#endif
