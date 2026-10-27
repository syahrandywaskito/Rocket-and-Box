// =============================================================================
// VineLineLit.shader (Project Rocket)
// 2D LineRenderer shader for vertical vine sprites (URP 2D Lit).
// Maps LineRenderer UVs (uv.x along line, uv.y across width) to vertical vine texture.
// =============================================================================
Shader "ProjectRocket/VineLineLit"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1, 1, 1, 1)
        _MaskTex ("Mask", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}
        [Toggle] _FlipU ("Flip Horizontal", Float) = 0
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
                float _FlipU;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // LineRenderer: uv.x adalah 0..1 sepanjang garis (atas ke bawah)
                //               uv.y adalah 0..1 melintang lebar garis
                // Tekstur vertikal: X adalah lebar, Y adalah tinggi (1 di atas, 0 di bawah)
                float u = (_FlipU > 0.5) ? (1.0 - input.uv.y) : input.uv.y;
                float v = 1.0 - input.uv.x;
                input.uv = float2(u, v);

                return CommonLitFragment(input, input.color);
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
                float _FlipU;
            CBUFFER_END

            Varyings vertUnlit(Attributes input)
            {
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color;
                return o;
            }

            half4 fragUnlit(Varyings input) : SV_Target
            {
                float u = (_FlipU > 0.5) ? (1.0 - input.uv.y) : input.uv.y;
                float v = 1.0 - input.uv.x;
                input.uv = float2(u, v);

                return CommonUnlitFragment(input, input.color);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/2D/Sprite-Lit-Default"
}
