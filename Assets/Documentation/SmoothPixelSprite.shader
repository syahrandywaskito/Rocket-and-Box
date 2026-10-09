// =============================================================================
// SmoothPixelSprite.shader  (Project Rocket)
// Lokasi tujuan: Assets/_Project/Art/Shaders/SmoothPixelSprite.shader
//
// Tujuan:
//   Menampilkan pixel art yang tepinya HALUS di skala berapa pun (tidak terlihat
//   kotak-kotak dan tidak buram), mirip pendekatan Conservation of Bass.
//   Cocok untuk SpriteRenderer dan TilemapRenderer di URP 2D.
//
// Cara kerja:
//   Tekstur disampel dengan filter Bilinear, tetapi koordinat UV digeser sehingga
//   pencampuran antar-texel hanya terjadi di pita selebar ~1 piksel LAYAR di
//   sekitar batas texel. Bagian dalam texel tetap tajam. Lebar pita dihitung dari
//   turunan UV (ddx/ddy), jadi tetap benar saat sprite diskala non-integer,
//   diputar, atau kamera berubah ukuran (LevelCameraFitter).
//
// Syarat tekstur (wajib, atur di Import Settings):
//   - Filter Mode  = Bilinear   (BUKAN Point; shader memerlukan interpolasi)
//   - Generate Mip Maps = OFF
//   - Compression  = None
//   - Wrap Mode    = Clamp
//   - Pixels Per Unit = ukuran tile dalam piksel (32 atau 64)
//
// Syarat platform: derivatif (ddx/ddy) dan SAMPLE_TEXTURE2D_GRAD, tersedia di
//   WebGL2 / GLES3+. Tidak mendukung WebGL1 / GLES2.
//
// Catatan varian: memakai multi_compile_local agar saklar A/B (keyword _SMOOTH_PIXEL)
//   tetap bisa diganti saat runtime di build WebGL (tidak di-strip).
// Catatan: dikerjakan tanpa Editor oleh agent. Jika ada error kompilasi atau
//   objek tampak magenta, salin pesan error dari Console dan laporkan.
// =============================================================================
Shader "ProjectRocket/SmoothPixelSprite"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1, 1, 1, 1)

        // Saklar uji A/B: 1 = smooth pixel aktif, 0 = sampling bilinear biasa.
        [Toggle(_SMOOTH_PIXEL)] _SmoothPixel ("Smooth Pixel", Float) = 1

        // Lebar pita penghalusan tepi dalam piksel layar. 1 = satu piksel layar.
        // Kecil = lebih tajam, besar = lebih lembut.
        _EdgeSoftness ("Edge Softness (piksel layar)", Range(0.25, 4)) = 1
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

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _MainTex_TexelSize; // x = 1/lebar, y = 1/tinggi, z = lebar, w = tinggi
            half4 _Color;
            float _EdgeSoftness;
        CBUFFER_END

        struct Attributes
        {
            float3 positionOS : POSITION;
            float4 color : COLOR;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            half4 color : COLOR;
            float2 uv : TEXCOORD0;
        };

        // Vertex: transformasi standar sprite; warna vertex membawa warna SpriteRenderer/Tilemap.
        Varyings Vert(Attributes input)
        {
            Varyings output;
            output.positionCS = TransformObjectToHClip(input.positionOS);
            output.uv = TRANSFORM_TEX(input.uv, _MainTex);
            output.color = half4(input.color) * _Color;
            return output;
        }

        // Menghitung UV baru agar interpolasi hanya terjadi di pita sempit pada batas texel.
        // Dikerjakan dalam float (bukan half) agar presisi UV tetap baik di GPU mobile.
        float2 SmoothPixelUV(float2 uv)
        {
            float2 textureSize = _MainTex_TexelSize.zw;
            float2 texelCoord = uv * textureSize;

            // Lebar satu piksel layar dalam satuan texel (benar juga untuk sprite yang diputar).
            float2 boxSize = clamp((abs(ddx(texelCoord)) + abs(ddy(texelCoord))) * _EdgeSoftness, 1e-5, 1.0);

            float2 shifted = texelCoord - 0.5 * boxSize;
            float2 blendOffset = smoothstep(1.0 - boxSize, 1.0, frac(shifted));
            return (floor(shifted) + 0.5 + blendOffset) / textureSize;
        }

        // Fragment: sampling smooth-pixel (atau bilinear biasa jika saklar mati).
        half4 Frag(Varyings input) : SV_Target
        {
        #if defined(_SMOOTH_PIXEL)
            float2 smoothUV = SmoothPixelUV(input.uv);
            half4 texColor = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, smoothUV, ddx(input.uv), ddy(input.uv));
        #else
            half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
        #endif
            return texColor * input.color;
        }
        ENDHLSL

        // URP 2D Renderer memakai pass "Universal2D" untuk sprite.
        Pass
        {
            Name "Smooth Pixel 2D"
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _SMOOTH_PIXEL
            ENDHLSL
        }

        // Cadangan: objek tanpa 2D Light tetap tergambar lewat pass Forward.
        Pass
        {
            Name "Smooth Pixel Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _SMOOTH_PIXEL
            ENDHLSL
        }
    }

    Fallback Off
}
