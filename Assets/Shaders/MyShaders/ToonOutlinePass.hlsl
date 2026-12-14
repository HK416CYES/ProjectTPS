// ToonOutlinePass.hlsl
#ifndef TOON_OUTLINE_PASS_HLSL
#define TOON_OUTLINE_PASS_HLSL

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"

// 包含统一的常量缓冲区
#include "ToonCBuffer.hlsl"
#include "ToonInput.hlsl"

// 使用唯一的结构体名称，避免与其它文件冲突
struct OutlineAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float4 tangentOS : TANGENT;
    float2 uv : TEXCOORD0;
};

struct OutlineVaryings
{
    float2 uv : TEXCOORD0;
    float4 positionCS : SV_POSITION;
};

float3 GetOutlinePosition(VertexPositionInputs vertexInput, VertexNormalInputs normalInput)
{
    float z = abs(vertexInput.positionVS.z);
    float width = _OutlineWidth * saturate(z) * 0.001;
    return vertexInput.positionWS + normalInput.normalWS * width;
}

OutlineVaryings OutlinePassVertex(OutlineAttributes input)
{
    VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
    VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

    float3 positionWS = GetOutlinePosition(vertexInput, normalInput);

    OutlineVaryings output = (OutlineVaryings) 0;
    output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
    output.positionCS = TransformWorldToHClip(positionWS);

    return output;
}

half4 OutlinePassFragment(OutlineVaryings input) : SV_TARGET
{
    // 采样基础纹理获取alpha值
    half4 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
    half alpha = baseMap.a;
    
    // 像素剔除检查
#ifdef _ALPHA_CLIP
    // 添加调试输出
    clip(alpha - _Cutoff);
    // 如果裁剪失败，可以尝试强制输出一个颜色来调试
    // if (alpha < _Cutoff) discard;
#endif
    
    return _OutlineColor;
}

#endif