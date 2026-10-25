// =============================================================================
// FoliageLit.shader (Project Rocket)
// 2D Sprite Foliage / Tree Sway Shader for URP 2D with Universal2D lighting
// Simulates realistic wind sway & leaf flutter pinned at the trunk base.
// =============================================================================
Shader "ProjectRocket/FoliageLit"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1, 1, 1, 1)
        _MaskTex ("Mask", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}

        [Header(Wind Dynamics)]
        _WindSpeed ("Wind Speed", Float) = 2.0
        _WindStrength ("Wind Strength", Float) = 0.12
        _BendingExponent ("Bending Exponent (Stiffness)", Range(1.0, 4.0)) = 2.0

        [Header(Leaf Flutter)]
        _FlutterSpeed ("Flutter Speed", Float) = 5.5
        _FlutterStrength ("Flutter Strength", Float) = 0.02
        _FlutterFrequency ("Flutter Frequency", Float) = 12.0

        [Header(Height Mapping)]
        _BaseY ("Base Y (Roots Offset)", Float) = -2.55
        _TreeHeight ("Tree Height", Float) = 5.11
        _WorldOffsetScale ("World Variation Scale", Float) = 0.35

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

            #pragma vertex FoliageLitVertex
            #pragma fragment FoliageLitFragment

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _WindSpeed;
                float _WindStrength;
                float _BendingExponent;
                float _FlutterSpeed;
                float _FlutterStrength;
                float _FlutterFrequency;
                float _BaseY;
                float _TreeHeight;
                float _WorldOffsetScale;
            CBUFFER_END

            Varyings FoliageLitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                // Hitung posisi world untuk variasi fase angin antar pohon
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                float worldOffset = (worldPos.x + worldPos.y * 0.3) * _WorldOffsetScale;

                // Bobot ketinggian: 0 di pangkal akar (BaseY), 1 di pucuk pohon
                float safeHeight = max(0.01, _TreeHeight);
                float heightWeight = saturate((input.positionOS.y - _BaseY) / safeHeight);
                float bendCurve = pow(heightWeight, _BendingExponent);

                // Ayunan batang utama (dual-harmonic wave: gerakan lambat + sedikit dorongan cepat)
                float t = _Time.y;
                float mainSway = sin(t * _WindSpeed + worldOffset) 
                               + 0.35 * sin(t * (_WindSpeed * 0.45) + worldOffset * 2.1);
                float horizontalDisplacement = mainSway * _WindStrength * bendCurve;

                // Getaran daun / dedaunan atas (frekuensi lebih tinggi)
                float flutter = sin(t * _FlutterSpeed + input.uv.x * _FlutterFrequency + worldOffset * 3.0) 
                              * _FlutterStrength * heightWeight;
                horizontalDisplacement += flutter;

                // Sedikit penurunan vertikal saat condong tertiup angin
                float verticalDip = -abs(horizontalDisplacement) * 0.12 * bendCurve;

                input.positionOS.x += horizontalDisplacement;
                input.positionOS.y += verticalDip;

                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 FoliageLitFragment(Varyings input) : SV_Target
            {
                return CommonLitFragment(input, input.color);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" "Queue"="Transparent" "RenderType"="Transparent" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex FoliageUnlitVertex
            #pragma fragment FoliageUnlitFragment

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
                float _WindSpeed;
                float _WindStrength;
                float _BendingExponent;
                float _FlutterSpeed;
                float _FlutterStrength;
                float _FlutterFrequency;
                float _BaseY;
                float _TreeHeight;
                float _WorldOffsetScale;
            CBUFFER_END

            Varyings FoliageUnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                float worldOffset = (worldPos.x + worldPos.y * 0.3) * _WorldOffsetScale;

                float safeHeight = max(0.01, _TreeHeight);
                float heightWeight = saturate((input.positionOS.y - _BaseY) / safeHeight);
                float bendCurve = pow(heightWeight, _BendingExponent);

                float t = _Time.y;
                float mainSway = sin(t * _WindSpeed + worldOffset) 
                               + 0.35 * sin(t * (_WindSpeed * 0.45) + worldOffset * 2.1);
                float horizontalDisplacement = mainSway * _WindStrength * bendCurve;

                float flutter = sin(t * _FlutterSpeed + input.uv.x * _FlutterFrequency + worldOffset * 3.0) 
                              * _FlutterStrength * heightWeight;
                horizontalDisplacement += flutter;

                float verticalDip = -abs(horizontalDisplacement) * 0.12 * bendCurve;

                input.positionOS.x += horizontalDisplacement;
                input.positionOS.y += verticalDip;

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 FoliageUnlitFragment(Varyings input) : SV_Target
            {
                return CommonUnlitFragment(input, input.color);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/2D/Sprite-Lit-Default"
}
