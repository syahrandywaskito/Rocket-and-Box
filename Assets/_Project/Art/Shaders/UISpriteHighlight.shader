Shader "ProjectRocket/UI/SpriteHighlight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)

        [Header(Highlight Settings)]
        _HighlightColor ("Highlight Color", Color) = (1.0, 1.0, 1.0, 1.0)
        _Frequency ("Frequency", Range(0.0, 25.0)) = 0.35
        _HighlightSpeed ("Highlight Speed", Range(0.0, 25.0)) = 6.0
        _HighlightWidth ("Highlight Width", Range(0.0, 50.0)) = 15.0
        _HighlightDirection ("Highlight Direction (UV X, Y)", Vector) = (1.0, -1.0, 0.0, 0.0)

        [Header(Stencil)]
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255

        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;

            fixed4 _HighlightColor;
            float _Frequency;
            float _HighlightSpeed;
            float _HighlightWidth;
            float4 _HighlightDirection;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);

                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 input_color = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd) * IN.color;

                #ifdef UNITY_UI_CLIP_RECT
                input_color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(input_color.a - 0.001);
                #endif

                // Width of the highlight flash
                float width = 0.001 * _Frequency * _HighlightWidth / 2.0;

                // Diagonal sweep formula matching Godot canvas_item shader:
                // dot(UV, dir) controls the direction of the sweep (default: UV.x - UV.y)
                float dir = dot(IN.texcoord.xy, _HighlightDirection.xy);
                float value = floor(sin(_Frequency * (dir + _Time.y * _HighlightSpeed)) + width);

                // When peak of sine wave exceeds (1.0 - width), highlight becomes 1.0
                float highlight = value > 0.5 ? 1.0 : 0.0;
                half3 new_color = lerp(input_color.rgb, _HighlightColor.rgb, highlight);

                return half4(new_color, input_color.a);
            }
            ENDCG
        }
    }
}
