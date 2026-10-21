// =============================================================================
// FlagWaveLit.shader (Project Rocket)
// 2D Sprite Waving Flag Shader for URP 2D with Universal2D lighting support
// =============================================================================
Shader "ProjectRocket/FlagWaveLit"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1, 1, 1, 1)
        _MaskTex ("Mask", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}

        [Header(Wave Settings)]
        _WaveSpeed ("Wave Speed", Float) = 4.0
        _WaveFreq ("Wave Frequency", Float) = 8.0
        _WaveAmp ("Wave Amplitude", Float) = 0.05
        _WaveTilt ("Wave Horizontal Shift", Float) = 0.02

        [HideInInspector] _RendererColor ("RendererColor", Color) = (1, 1, 1, 1)
        [HideInInspector] _Flip ("Flip", Vector) = (1, 1, 1, 1)
        [HideInInspector] _AlphaCutoff ("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex FlagLitVertex
            #pragma fragment FlagLitFragment

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color        : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color        : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _WaveSpeed;
                float _WaveFreq;
                float _WaveAmp;
                float _WaveTilt;
            CBUFFER_END

            Varyings FlagLitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 FlagLitFragment(Varyings input) : SV_Target
            {
                // Bendera terikat di tiang sebelah kiri (uv.x = 0).
                // Semakin ke kanan (uv.x mendekati 1), kibaran semakin kencang.
                float pinWeight = saturate(input.uv.x);
                float wavePhase = input.uv.x * _WaveFreq - _Time.y * _WaveSpeed;
                
                // Gelombang vertikal (kibaran atas-bawah)
                float waveY = sin(wavePhase) * _WaveAmp * pinWeight;
                // Sedikit gelombang horizontal (dorongan angin)
                float waveX = cos(wavePhase * 0.7) * _WaveTilt * pinWeight;

                float2 distortedUV = input.uv - float2(waveX, waveY);

                // Jika UV keluar dari batas [0, 1] akibat distorsi, clamp alpha transparan agar tepian bersih
                half edgeMask = (distortedUV.x >= 0.0 && distortedUV.x <= 1.0 && distortedUV.y >= 0.0 && distortedUV.y <= 1.0) ? 1.0 : 0.0;

                input.uv = clamp(distortedUV, 0.0, 1.0);

                half4 finalColor = CommonLitFragment(input, input.color);
                finalColor *= edgeMask;
                return finalColor;
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" "Queue"="Transparent" "RenderType"="Transparent" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex FlagUnlitVertex
            #pragma fragment FlagUnlitFragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _WaveSpeed;
                float _WaveFreq;
                float _WaveAmp;
                float _WaveTilt;
            CBUFFER_END

            Varyings FlagUnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 FlagUnlitFragment(Varyings input) : SV_Target
            {
                float pinWeight = saturate(input.uv.x);
                float wavePhase = input.uv.x * _WaveFreq - _Time.y * _WaveSpeed;
                
                float waveY = sin(wavePhase) * _WaveAmp * pinWeight;
                float waveX = cos(wavePhase * 0.7) * _WaveTilt * pinWeight;

                float2 distortedUV = input.uv - float2(waveX, waveY);
                half edgeMask = (distortedUV.x >= 0.0 && distortedUV.x <= 1.0 && distortedUV.y >= 0.0 && distortedUV.y <= 1.0) ? 1.0 : 0.0;

                input.uv = clamp(distortedUV, 0.0, 1.0);

                half4 finalColor = CommonUnlitFragment(input, input.color);
                finalColor *= edgeMask;
                return finalColor;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/2D/Sprite-Lit-Default"
}
