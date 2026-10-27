// =============================================================================
// VineHangingLit.shader (Project Rocket)
// 2D Hanging Vine Shader for URP 2D with Universal2D lighting support.
// Pinned at ceiling (top) and sways at bottom tip.
// Supports interactive rope-like pushing and pendulum swinging via MaterialPropertyBlock.
// Compatible with GPU Instancing.
// =============================================================================
Shader "ProjectRocket/VineHangingLit"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1, 1, 1, 1)
        _MaskTex ("Mask", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}

        [Header(Ambient Wind)]
        _WindSpeed ("Wind Speed", Float) = 2.0
        _WindStrength ("Wind Strength", Float) = 0.35
        _WorldOffsetScale ("World Variation Scale", Float) = 0.35

        [Header(Hanging Geometry)]
        _CeilingY ("Ceiling Anchor Y (Top)", Float) = 4.52
        _TipY ("Tip Y (Bottom)", Float) = -4.52

        [Header(Interactive Push)]
        _PushOffset ("Push Offset", Float) = 0.0
        _ContactY ("Contact Y", Float) = 0.0
        _TipLag ("Tip Inertia Lag", Float) = 0.0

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

            #pragma vertex VineLitVertex
            #pragma fragment VineLitFragment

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

            UNITY_INSTANCING_BUFFER_START(UnityPerMaterial)
                UNITY_DEFINE_INSTANCED_PROP(half4, _Color)
                UNITY_DEFINE_INSTANCED_PROP(float, _WindSpeed)
                UNITY_DEFINE_INSTANCED_PROP(float, _WindStrength)
                UNITY_DEFINE_INSTANCED_PROP(float, _WorldOffsetScale)
                UNITY_DEFINE_INSTANCED_PROP(float, _CeilingY)
                UNITY_DEFINE_INSTANCED_PROP(float, _TipY)
                UNITY_DEFINE_INSTANCED_PROP(float, _PushOffset)
                UNITY_DEFINE_INSTANCED_PROP(float, _ContactY)
                UNITY_DEFINE_INSTANCED_PROP(float, _TipLag)
            UNITY_INSTANCING_BUFFER_END(UnityPerMaterial)

            Varyings VineLitVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                float ceilingY = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _CeilingY);
                float tipY = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _TipY);
                float windSpeed = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _WindSpeed);
                float windStrength = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _WindStrength);
                float worldOffsetScale = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _WorldOffsetScale);
                float pushOffset = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _PushOffset);
                float contactY = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _ContactY);
                float tipLag = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _TipLag);

                // Bobot gantungan: 0 di plafon/atap (ceilingY), 1 di ujung bawah (tipY)
                float totalLength = max(0.01, ceilingY - tipY);
                float hangingWeight = saturate((ceilingY - input.positionOS.y) / totalLength);

                // 1. Ayunan angin sepoi-sepoi ambient
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                float worldOffset = (worldPos.x + worldPos.y * 0.2) * worldOffsetScale;
                float t = _Time.y;
                float ambientSway = (sin(t * windSpeed + worldOffset) + 0.35 * sin(t * (windSpeed * 0.45) + worldOffset * 1.8)) 
                                  * windStrength * pow(hangingWeight, 1.3);

                // 2. Deformasi interaksi tali (Rope Push)
                float ropeDisplacement = 0.0;
                float contactDistAbove = max(0.01, ceilingY - contactY);
                float contactDistBelow = max(0.01, contactY - tipY);

                if (input.positionOS.y >= contactY)
                {
                    float upperT = saturate((ceilingY - input.positionOS.y) / contactDistAbove);
                    // Kurva kubik halus dari plafon ke kontak
                    ropeDisplacement = pushOffset * (upperT * upperT * (3.0 - 2.0 * upperT));
                }
                else
                {
                    float lowerT = saturate((contactY - input.positionOS.y) / contactDistBelow);
                    // Dari titik kontak ke ujung bawah menjuntai dengan inersia
                    ropeDisplacement = pushOffset + tipLag * (lowerT * lowerT);
                }

                float totalDisplacement = ambientSway + ropeDisplacement;

                // 3. Efek pemendekan vertikal (arc rope conservation of length)
                float verticalLift = -abs(totalDisplacement) * 0.1 * hangingWeight;

                input.positionOS.x += totalDisplacement;
                input.positionOS.y += verticalLift;

                Varyings o = CommonLitVertex(input);
                half4 tintColor = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _Color);
                o.color = input.color * tintColor * unity_SpriteColor;
                return o;
            }

            half4 VineLitFragment(Varyings input) : SV_Target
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

            #pragma vertex VineUnlitVertex
            #pragma fragment VineUnlitFragment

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

            UNITY_INSTANCING_BUFFER_START(UnityPerMaterial)
                UNITY_DEFINE_INSTANCED_PROP(half4, _Color)
                UNITY_DEFINE_INSTANCED_PROP(float, _WindSpeed)
                UNITY_DEFINE_INSTANCED_PROP(float, _WindStrength)
                UNITY_DEFINE_INSTANCED_PROP(float, _WorldOffsetScale)
                UNITY_DEFINE_INSTANCED_PROP(float, _CeilingY)
                UNITY_DEFINE_INSTANCED_PROP(float, _TipY)
                UNITY_DEFINE_INSTANCED_PROP(float, _PushOffset)
                UNITY_DEFINE_INSTANCED_PROP(float, _ContactY)
                UNITY_DEFINE_INSTANCED_PROP(float, _TipLag)
            UNITY_INSTANCING_BUFFER_END(UnityPerMaterial)

            Varyings VineUnlitVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                float ceilingY = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _CeilingY);
                float tipY = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _TipY);
                float windSpeed = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _WindSpeed);
                float windStrength = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _WindStrength);
                float worldOffsetScale = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _WorldOffsetScale);
                float pushOffset = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _PushOffset);
                float contactY = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _ContactY);
                float tipLag = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _TipLag);

                float totalLength = max(0.01, ceilingY - tipY);
                float hangingWeight = saturate((ceilingY - input.positionOS.y) / totalLength);

                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                float worldOffset = (worldPos.x + worldPos.y * 0.2) * worldOffsetScale;
                float t = _Time.y;
                float ambientSway = (sin(t * windSpeed + worldOffset) + 0.35 * sin(t * (windSpeed * 0.45) + worldOffset * 1.8)) 
                                  * windStrength * pow(hangingWeight, 1.3);

                float ropeDisplacement = 0.0;
                float contactDistAbove = max(0.01, ceilingY - contactY);
                float contactDistBelow = max(0.01, contactY - tipY);

                if (input.positionOS.y >= contactY)
                {
                    float upperT = saturate((ceilingY - input.positionOS.y) / contactDistAbove);
                    ropeDisplacement = pushOffset * (upperT * upperT * (3.0 - 2.0 * upperT));
                }
                else
                {
                    float lowerT = saturate((contactY - input.positionOS.y) / contactDistBelow);
                    ropeDisplacement = pushOffset + tipLag * (lowerT * lowerT);
                }

                float totalDisplacement = ambientSway + ropeDisplacement;
                float verticalLift = -abs(totalDisplacement) * 0.1 * hangingWeight;

                input.positionOS.x += totalDisplacement;
                input.positionOS.y += verticalLift;

                Varyings o = CommonUnlitVertex(input);
                half4 tintColor = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _Color);
                o.color = input.color * tintColor * unity_SpriteColor;
                return o;
            }

            half4 VineUnlitFragment(Varyings input) : SV_Target
            {
                return CommonUnlitFragment(input, input.color);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/2D/Sprite-Lit-Default"
}
