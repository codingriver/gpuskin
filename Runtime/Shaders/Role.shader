Shader "CodingRiver/GPUSkin/Role"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1,1,1,1)
        [NoScaleOffset] _BoneTexture ("Animation", 2D) = "black" {}
        [HideInInspector] _BoneCount ("Bone Count", Float) = 1
        [HideInInspector] _SkinFrames ("Frames", Vector) = (0,0,0,0)
        [HideInInspector] _SkinTint ("Instance Tint", Vector) = (0,0,0,0)
        [HideInInspector] _SkinEdge ("Instance Rim or XRay", Vector) = (0,0,0,0)
        [HideInInspector] _SkinOutline ("Instance Outline", Vector) = (0,0,0,0)
        [NoScaleOffset] _SkinTintMask ("RGB Tint Regions", 2D) = "white" {}
        _OutlineWidth ("Outline Width", Float) = 0.005
        _OutlineColor ("Outline Color", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SkinVertex
            #pragma fragment SkinFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            
            #include "Includes/Skin.hlsl"
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SkinVertex
            #pragma fragment SkinFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #define SKIN_SHADOW
            #include "Includes/Skin.hlsl"
            ENDHLSL
        }
    }
}
