#ifndef MY_TOON_INPUT_INCLUDED
#define MY_TOON_INPUT_INCLUDED

// 只声明自定义纹理
TEXTURE2D(_LightMap);           SAMPLER(sampler_LightMap);
TEXTURE2D(_FaceLightMap);       SAMPLER(sampler_FaceLightMap);
TEXTURE2D(_FaceShadow);         SAMPLER(sampler_FaceShadow);
TEXTURE2D(_MetalMap);           SAMPLER(sampler_MetalMap);
TEXTURE2D(_ShadowRamp);         SAMPLER(sampler_ShadowRamp);
TEXTURE2D(_NormalMap);          SAMPLER(sampler_NormalMap);

#endif