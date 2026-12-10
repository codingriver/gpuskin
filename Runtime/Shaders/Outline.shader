Shader "CodingRiver/GPUSkin/Outline"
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
        _OutlineWidth ("Outline Width", Float) = 0.005
        _OutlineColor ("Outline Color", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Front
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SkinVertex
            #pragma fragment SkinFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #define SKIN_OUTLINE
            #include "Includes/Skin.hlsl"
            ENDHLSL
        }

    }
}
