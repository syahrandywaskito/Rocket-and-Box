Shader "ProjectRocket/UIRocketCutout"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _CutoutTex ("Rocket Silhouette Texture", 2D) = "white" {}
        _Color ("Outside Color", Color) = (0.078431, 0.039216, 0.203922, 1)
        _CutoutCenter ("Cutout Center Viewport UV", Vector) = (0.5, 0.5, 0, 0)
        _CutoutScale ("Cutout Scale", Float) = 0.0
        _CutoutAspect ("Cutout Width/Height Aspect", Float) = 0.6667
        _ScreenAspect ("Screen Width/Height Aspect", Float) = 1.7778

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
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
            Name "UIRocketCutoutPass"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            sampler2D _MainTex;
            sampler2D _CutoutTex;
            fixed4 _Color;
            float4 _ClipRect;
            float4 _CutoutCenter;
            float _CutoutScale;
            float _CutoutAspect;
            float _ScreenAspect;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(v.vertex);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 outsideColor = IN.color;

                #ifdef UNITY_UI_CLIP_RECT
                outsideColor.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                if (_CutoutScale <= 0.0005)
                {
                    return outsideColor;
                }

                float2 delta = IN.texcoord - _CutoutCenter.xy;
                delta.x *= _ScreenAspect / max(0.01, _CutoutAspect);

                float2 cutoutUV = (delta / _CutoutScale) + 0.5;

                float insideBounds = step(0.0, cutoutUV.x) * step(cutoutUV.x, 1.0)
                                   * step(0.0, cutoutUV.y) * step(cutoutUV.y, 1.0);

                float rawAlpha = tex2D(_CutoutTex, saturate(cutoutUV)).a;
                float aaWidth = clamp(fwidth(rawAlpha) * 0.75, 0.02, 0.45);
                float holeAlpha = smoothstep(0.5 - aaWidth, 0.5 + aaWidth, rawAlpha) * insideBounds;

                outsideColor.a *= saturate(1.0 - holeAlpha);
                return outsideColor;
            }
            ENDCG
        }
    }
}
