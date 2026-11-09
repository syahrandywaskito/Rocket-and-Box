// =============================================================================
// RocketScanLit.shader (Project Rocket)
// 2D Lit Sprite Shader with Holographic Vertical Scan Sweep for Landing Verification
// =============================================================================
Shader "ProjectRocket/RocketScanLit"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1, 1, 1, 1)

        [Header(Scan Settings)]
        _ScanProgress ("Scan Progress (0 to 1)", Range(0, 1)) = 0.0
        _ScanActive ("Scan Active (0 or 1)", Float) = 0.0
        _ScanOriginY ("Scan Origin Y (World)", Float) = 0.0
        _ScanHeight ("Scan Height (World)", Float) = 1.0
        _ScanWidth ("Scan Beam Width", Float) = 0.08
        [HDR] _ScanColor ("Scan Beam Color", Color) = (0.2, 0.95, 1.0, 1.0)
        _ScanGlow ("Scan Beam Glow Intensity", Float) = 2.5
        _ScanBehindTint ("Scan Behind Scanned Tint", Color) = (0.1, 0.85, 1.0, 0.2)
        _ScanHoloDensity ("Hologram Scanline Density", Float) = 90.0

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

            #pragma vertex RocketScanVertex
            #pragma fragment RocketScanFragment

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
                float worldY       : TEXCOORD4;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _ScanProgress;
                float _ScanActive;
                float _ScanOriginY;
                float _ScanHeight;
                float _ScanWidth;
                half4 _ScanColor;
                float _ScanGlow;
                half4 _ScanBehindTint;
                float _ScanHoloDensity;
            CBUFFER_END

            Varyings RocketScanVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                o.worldY = TransformObjectToWorld(input.positionOS.xyz).y;
                return o;
            }

            half4 RocketScanFragment(Varyings input) : SV_Target
            {
                half4 finalColor = CommonLitFragment(input, input.color);

                if (_ScanActive > 0.5)
                {
                    // Garis scan bergerak vertikal dalam koordinat dunia
                    float currentScanY = _ScanOriginY + _ScanProgress * _ScanHeight;
                    float dist = abs(input.worldY - currentScanY);

                    // 1. Garis laser pemindai (Scanning Beam)
                    if (dist < _ScanWidth)
                    {
                        float beam = pow(1.0 - (dist / _ScanWidth), 2.0);
                        finalColor.rgb += _ScanColor.rgb * (beam * _ScanGlow) * finalColor.a;
                    }

                    // 2. Area holografik di belakang garis pemindai yang sudah terverifikasi
                    if (input.worldY < currentScanY)
                    {
                        float scanline = 0.5 + 0.5 * sin(input.worldY * _ScanHoloDensity);
                        half3 holo = lerp(finalColor.rgb, _ScanBehindTint.rgb, 0.25 * scanline);
                        finalColor.rgb = lerp(finalColor.rgb, holo, 0.55);
                    }

                    // 3. Efek kilatan lembut di akhir pemindaian (Scan Complete)
                    if (_ScanProgress >= 0.96)
                    {
                        float flash = sin((_ScanProgress - 0.96) / 0.04 * 3.14159);
                        finalColor.rgb += _ScanColor.rgb * (flash * 0.7) * finalColor.a;
                    }
                }

                return finalColor;
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" "Queue"="Transparent" "RenderType"="Transparent" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex RocketScanUnlitVertex
            #pragma fragment RocketScanUnlitFragment

            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color        : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color        : COLOR;
                float worldY       : TEXCOORD4;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _ScanProgress;
                float _ScanActive;
                float _ScanOriginY;
                float _ScanHeight;
                float _ScanWidth;
                half4 _ScanColor;
                float _ScanGlow;
                half4 _ScanBehindTint;
                float _ScanHoloDensity;
            CBUFFER_END

            Varyings RocketScanUnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = (Varyings)0;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                o.color = input.color * _Color * unity_SpriteColor;
                o.worldY = TransformObjectToWorld(input.positionOS.xyz).y;
                return o;
            }

            half4 RocketScanUnlitFragment(Varyings input) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 finalColor = texColor * input.color;

                if (_ScanActive > 0.5)
                {
                    float currentScanY = _ScanOriginY + _ScanProgress * _ScanHeight;
                    float dist = abs(input.worldY - currentScanY);

                    if (dist < _ScanWidth)
                    {
                        float beam = pow(1.0 - (dist / _ScanWidth), 2.0);
                        finalColor.rgb += _ScanColor.rgb * (beam * _ScanGlow) * finalColor.a;
                    }

                    if (input.worldY < currentScanY)
                    {
                        float scanline = 0.5 + 0.5 * sin(input.worldY * _ScanHoloDensity);
                        half3 holo = lerp(finalColor.rgb, _ScanBehindTint.rgb, 0.25 * scanline);
                        finalColor.rgb = lerp(finalColor.rgb, holo, 0.55);
                    }

                    if (_ScanProgress >= 0.96)
                    {
                        float flash = sin((_ScanProgress - 0.96) / 0.04 * 3.14159);
                        finalColor.rgb += _ScanColor.rgb * (flash * 0.7) * finalColor.a;
                    }
                }

                return finalColor;
            }
            ENDHLSL
        }
    }
}