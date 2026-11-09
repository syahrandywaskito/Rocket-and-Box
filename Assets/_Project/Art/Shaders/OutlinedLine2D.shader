Shader "ProjectRocket/OutlinedLine2D"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        [MainColor] _Color ("Core Tint", Color) = (1, 1, 1, 1)
        _OutlineColor ("Outline Color", Color) = (0.078431375, 0.039215688, 0.20392157, 1) // #140A34
        _OutlineThickness ("Outline Ratio (Each Side)", Range(0.0, 0.45)) = 0.25
        _EdgeSmoothness ("Edge Smoothness", Range(0.001, 0.1)) = 0.02
        _MaskTex ("Mask", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}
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
        }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex vert
            #pragma fragment frag

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _OutlineColor;
                float _OutlineThickness;
                float _EdgeSmoothness;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // LineRenderer: input.uv.y adalah 0..1 melintang lebar garis
                float distFromCenter = abs(input.uv.y - 0.5) * 2.0; // 0 di tengah, 1 di pinggir luar
                float threshold = 1.0 - (_OutlineThickness * 2.0);

                // Anti-aliased blend antara warna tengah (input.color) dan warna outline (_OutlineColor)
                float t = smoothstep(threshold - _EdgeSmoothness, threshold + _EdgeSmoothness, distFromCenter);
                half4 blendedColor = lerp(input.color, _OutlineColor, t);

                // Outer edge fade untuk kehalusan tepi luar garis
                float outerFade = 1.0 - smoothstep(1.0 - _EdgeSmoothness, 1.0, distFromCenter);
                blendedColor.a *= outerFade;

                return CommonLitFragment(input, blendedColor);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" "Queue"="Transparent" "RenderType"="Transparent" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex vertUnlit
            #pragma fragment fragUnlit

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _OutlineColor;
                float _OutlineThickness;
                float _EdgeSmoothness;
            CBUFFER_END

            Varyings vertUnlit(Attributes input)
            {
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color;
                return o;
            }

            half4 fragUnlit(Varyings input) : SV_Target
            {
                float distFromCenter = abs(input.uv.y - 0.5) * 2.0;
                float threshold = 1.0 - (_OutlineThickness * 2.0);

                float t = smoothstep(threshold - _EdgeSmoothness, threshold + _EdgeSmoothness, distFromCenter);
                half4 blendedColor = lerp(input.color, _OutlineColor, t);

                float outerFade = 1.0 - smoothstep(1.0 - _EdgeSmoothness, 1.0, distFromCenter);
                blendedColor.a *= outerFade;

                return CommonUnlitFragment(input, blendedColor);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/2D/Sprite-Lit-Default"
}
