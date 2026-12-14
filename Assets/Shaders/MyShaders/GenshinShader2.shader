Shader "MyShaders/URPGenshinToon2.0"
{
    Properties
    {
        [Header(General)]
        [MainTexture]_BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1,1,1,1)
        [ToggleUI] _IsDay("Is Day", Float) = 1
        [Toggle(_DOUBLE_SIDED)] _DoubleSided("Double Sided", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Dst Blend", Float) = 0

        [Header(Shadow)]
        _LightMap("Light Map", 2D) = "white" {}
        _ShadowOffset("Shadow Offset", Float) = 0
        _ShadowSmoothness("Shadow Smoothness", Float) = 0
        _ShadowColor("Shadow Color", Color) = (1,1,1,1)
        _ShadowRamp("Shadow Ramp", 2D) = "white" {}
        [ToggleUI] _UseCustomMaterialType("Use Custom Material Type", Float) = 0
        _CustomMaterialType("Custom Material Type", Float) = 1

        [Header(Emission)]
        [Toggle(_EMISSION)] _UseEmission("Use Emission", Float) = 0
        _EmissionIntensity("Emission Intensity", Float) = 1

        [Header(Normal)]
        [Toggle(_NORMAL_MAP)] _UseNormalMap("Use Normal Map", Float) = 0
        [Normal] _NormalMap("Normal Map", 2D) = "bump" {}

        [Header(Face)]
        [Toggle(_IS_FACE)] _IsFace("Is Face", Float) = 0
        _FaceDirection("Face Direction", Vector) = (0,0,1,0)
        _FaceShadowOffset("Face Shadow Offset", Float) = 0
        _FaceBlushColor("Face Blush Color", Color) = (1,1,1,1)
        _FaceBlushStrength("Face Blush Strength", Float) = 1
        _FaceLightMap("Face Light Map", 2D) = "white" {}
        _FaceShadow("Face Shadow", 2D) = "white" {}

        [Header(Specular)]
        [Toggle(_SPECULAR)] _UseSpecular("Use Specular", Float) = 0
        _SpecularSmoothness("Specular Smoothness", Float) = 1
        _NonmetallicIntensity("Nonmetallic Intensity", Float) = 1
        _MetallicIntensity("Metallic Intensity", Float) = 1
        _MetalMap("Metal Map", 2D) = "white" {}

        [Header(Rim Light)]
        [Toggle(_RIM)] _UseRim("Use Rim", Float) = 0
        _RimOffset("Rim Offset", Float) = 1
        _RimThreshold("Rim Threshold", Float) = 1
        _RimIntensity("Rim Intensity", Float) = 1

        [Header(Outline)]
        _OutlineWidth("Outline Width", Float) = 1
        _OutlineColor("Outline Color", Color) = (0,0,0,1)

        [Header(Transparency Dithering)]
        [Toggle(_DITHER_TRANSPARENCY)] _UseDitherTransparency("Use Dither Transparency", Float) = 0
        _Transparency("Transparency", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Src Blend", Float) = 5 // SrcAlpha
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Dst Blend", Float) = 10 // OneMinusSrcAlpha
        [Enum(Off,0,On,1)] _ZWrite("ZWrite", Float) = 0 // 透明物体通常关闭深度写入
        
        [Header(Alpha Clipping)]
        [Toggle(_ALPHA_CLIP)] _UseAlphaClip("Enable Alpha Clip", Float) = 0
        _Cutoff("Alpha Cutoff", Range(0,1)) = 0
    }

    Subshader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "IgnoreProjector" = "True"
            "Queue" = "Transparent" // 设置为透明队列
        }

        Pass
        {
            Name "Forward"
            Tags {"LightMode" = "UniversalForward"}
            
            Blend[_SrcBlend][_DstBlend]
            ZWrite[_ZWrite]
            Cull[_Cull]

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl" // 包含标准属性
            #include "ToonCBuffer.hlsl"
            #include "ToonInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "ToonForwardPass.hlsl"
            
            #pragma shader_feature _DITHER_TRANSPARENCY
            #pragma shader_feature _ALPHA_CLIP
            #pragma shader_feature_local_fragment _DOUBLE_SIDED
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _NORMAL_MAP
            #pragma shader_feature_local_fragment _IS_FACE
            #pragma shader_feature_local_fragment _SPECULAR
            #pragma shader_feature_local_fragment _RIM
            
            #pragma vertex ForwardPassVertex
            #pragma fragment ForwardPassFragment
            
            // ========== 在ToonForwardPass.hlsl中添加以下代码 ========== ok
            // 在片元着色器函数中，在计算最终颜色后添加：
            /*
            half4 ForwardPassFragment(v2f i) : SV_Target
            {
                // ... 原有颜色计算逻辑
                half4 baseColor = CalculateBaseColor(i); 
                
                // === 新增像素剔除 ===
                #ifdef _ALPHA_CLIP
                    clip(baseColor.a - _Cutoff); // 关键裁剪指令
                #endif
                
                return baseColor;
            }
            */
            // =====================================================

            ENDHLSL
        }
            
        Pass
        {
            Name "ShadowCaster"
            Tags{"LightMode" = "ShadowCaster"}

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull[_Cull]

            HLSLPROGRAM
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "ToonCBuffer.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"

            #include "ToonInput.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"

            // ========== 新增编译指令 ==========
            #pragma shader_feature _DITHER_TRANSPARENCY
            #pragma shader_feature _ALPHA_CLIP
            // ================================
            
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            
            // ========== 在ShadowCasterPass.hlsl中添加以下代码 ========== ok
            // 在片元着色器函数中，在计算最终颜色后添加：
            /*
            half4 ShadowPassFragment(Varyings input) : SV_TARGET
            {
                // ... 原有阴影计算逻辑
                
                // === 新增像素剔除 ===
                #ifdef _ALPHA_CLIP
                    half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                    clip(alpha - _Cutoff);
                #endif
                
                return 0;
            }
            */
            // =======================================================

            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags{"LightMode" = "DepthOnly"}

            ZWrite On
            ColorMask R
            Cull[_Cull]

            HLSLPROGRAM

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "ToonCBuffer.hlsl"

            #include "ToonInput.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #include "ToonForwardPass.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            
            // ========== 新增编译指令 ==========
            #pragma shader_feature _DITHER_TRANSPARENCY
            #pragma shader_feature _ALPHA_CLIP
            // ================================
            
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            
            // ========== 在DepthOnlyPass.hlsl中添加以下代码 ========== ok
            // 在片元着色器函数中，在计算最终颜色后添加：
            /*
            half4 DepthOnlyFragment(Varyings input) : SV_TARGET
            {
                // ... 原有深度计算逻辑
                
                // === 新增像素剔除 ===
                #ifdef _ALPHA_CLIP
                    half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                    clip(alpha - _Cutoff);
                #endif
                
                return 0;
            }
            */
            // ======================================================

            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags{"LightMode" = "DepthNormals"}

            ZWrite On
            Cull[_Cull]

            HLSLPROGRAM
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "ToonCBuffer.hlsl"

            #include "ToonInput.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #include "ToonForwardPass.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            
            // ========== 新增编译指令 ==========
            #pragma shader_feature _DITHER_TRANSPARENCY
            #pragma shader_feature _ALPHA_CLIP
            // ================================
            
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            
            // ========== 在LitDepthNormalsPass.hlsl中添加以下代码 ==========
            // 在片元着色器函数中，在计算最终颜色后添加：
            /*
            void DepthNormalsFragment(Varyings input)
            {
                // ... 原有深度法线计算逻辑
                
                // === 新增像素剔除 ===
                #ifdef _ALPHA_CLIP
                    half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                    clip(alpha - _Cutoff);
                #endif
            }
            */
            // ===========================================================

            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags {"LightMode" = "SRPDefaultUnlit"}

            Cull Front

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl" // 包含标准属性
            #include "ToonCBuffer.hlsl"
            #include "ToonInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "ToonOutlinePass.hlsl"
            
            #pragma shader_feature _DITHER_TRANSPARENCY
            #pragma shader_feature _ALPHA_CLIP
            #pragma vertex OutlinePassVertex
            #pragma fragment OutlinePassFragment

            // ========== 在ToonOutlinePass.hlsl中添加以下代码 ==========
            // 在片元着色器函数中，在计算最终颜色后添加：
            /*
            half4 OutlinePassFragment(v2f i) : SV_Target
            {
                // ... 原有轮廓计算逻辑
                
                // === 新增像素剔除 ===
                #ifdef _ALPHA_CLIP
                    clip(baseColor.a - _Cutoff);
                #endif
                
                return outlineColor;
            }
            */
            // =======================================================

            ENDHLSL
        }
    }
}