Shader "CodingRiver/GPUSkin/Effect"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1,1,1,1)
        [NoScaleOffset] _BoneTexture ("Animation", 2D) = "black" {}
        [HideInInspector] _BoneCount ("Bone Count", Float) = 1
        [HideInInspector] _SkinFrames ("Frames", Vector) = (0,0,0,0)
        _OutlineWidth ("Outline Width", Float) = 0.005
        _OutlineColor ("Outline Color", Color) = (0,0,0,1)
        [Toggle] _Mask ("Mask Enabled", Float) = 0
        _MaskMap ("Mask", 2D) = "white" {}
        [Toggle] _DistortionOn ("Distortion Enabled", Float) = 0
        _DistortionMap ("Distortion Map", 2D) = "black" {}
        _DistortionIntensity ("Distortion Intensity", Range(0,1)) = 0.1
        [Toggle] _DissolveOn ("Dissolve Enabled", Float) = 0
        _DisolveMap ("Dissolve Map", 2D) = "black" {}
        _DisolveDuration ("Dissolve Duration", Range(0,1)) = 1
        [Toggle] _RGBxA ("Premultiply RGB", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination Blend", Float) = 10
        [Enum(Mesh,0,Polar,1,Screen,2,WorldXY,3,WorldXZ,4)] _BaseUVType ("Base UV", Float) = 0
        _BaseOffsetX ("Base OffsetX", Float) = 0
        _BaseOffsetY ("Base OffsetY", Float) = 0
        _BaseSpeedX ("Base SpeedX", Float) = 0
        _BaseSpeedY ("Base SpeedY", Float) = 0
        [Enum(Mesh,0,Polar,1,Screen,2,WorldXY,3,WorldXZ,4)] _MaskUVType ("Mask UV", Float) = 0
        _MaskOffsetX ("Mask OffsetX", Float) = 0
        _MaskOffsetY ("Mask OffsetY", Float) = 0
        _MaskSpeedX ("Mask SpeedX", Float) = 0
        _MaskSpeedY ("Mask SpeedY", Float) = 0
        [Enum(Mesh,0,Polar,1,Screen,2,WorldXY,3,WorldXZ,4)] _DistortionUVType ("Distortion UV", Float) = 0
        _DistortionOffsetX ("Distortion OffsetX", Float) = 0
        _DistortionOffsetY ("Distortion OffsetY", Float) = 0
        _DistortionSpeedX ("Distortion SpeedX", Float) = 0
        _DistortionSpeedY ("Distortion SpeedY", Float) = 0
        [Enum(Mesh,0,Polar,1,Screen,2,WorldXY,3,WorldXZ,4)] _DisolveUVType ("Disolve UV", Float) = 0
        _DisolveOffsetX ("Disolve OffsetX", Float) = 0
        _DisolveOffsetY ("Disolve OffsetY", Float) = 0
        _DisolveSpeedX ("Disolve SpeedX", Float) = 0
        _DisolveSpeedY ("Disolve SpeedY", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SkinVertex
            #pragma fragment SkinFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #define SKIN_EFFECT
            #include "Includes/Skin.hlsl"
            ENDHLSL
        }

    }
}
