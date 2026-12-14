#ifndef TOON_CBUFFER_HLSL
#define TOON_CBUFFER_HLSL

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// 不在这里定义 _BaseMap_ST，它会从 URP 的标准头文件中获取

CBUFFER_START(UnityPerMaterialToon)

    // 透明度属性
half _Transparency;

    // 阴影属性
half _ShadowOffset;
half _ShadowSmoothness;
half4 _ShadowColor;

    // 材质类型属性
half _UseCustomMaterialType;
half _CustomMaterialType;

    // 自发光属性
half _EmissionIntensity;

    // 面部属性
half4 _FaceDirection;
half _FaceShadowOffset;
half4 _FaceBlushColor;
half _FaceBlushStrength;

    // 高光属性
half _SpecularSmoothness;
half _NonmetallicIntensity;
half _MetallicIntensity;

    // 边缘光属性
half _RimOffset;
half _RimThreshold;
half _RimIntensity;

    // 轮廓属性
half _OutlineWidth;
half4 _OutlineColor;

    // 其他状态属性
half _IsDay;
half _Cull;
half _SrcBlend;
half _DstBlend;
CBUFFER_END

#endif