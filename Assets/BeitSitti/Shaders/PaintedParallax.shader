// لوحة الحوش المرسومة: باراللاكس من خريطة العمق + مي بتلمع + ورق شجر بيتمايل + توهّج الكتاب
Shader "BeitSitti/PaintedParallax"
{
    Properties
    {
        _MainTex ("Painting", 2D) = "white" {}
        _DepthTex ("Depth (white = near)", 2D) = "black" {}
        _MaskTex ("Mask R=water G=foliage B=book", 2D) = "black" {}
        _Offset ("Parallax offset (uv)", Vector) = (0,0,0,0)
        _Focus ("Focus depth", Range(0,1)) = 0.3
        _Sway ("Foliage sway", Float) = 0.0011
        _Ripple ("Water ripple", Float) = 0.0014
        _Sparkle ("Water sparkle", Float) = 0.35
        _Glow ("Book glow", Float) = 0
        _Bright ("Brightness", Float) = 1
        _Tint ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_DepthTex); SAMPLER(sampler_DepthTex);
            TEXTURE2D(_MaskTex); SAMPLER(sampler_MaskTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; float4 _Offset; float _Focus, _Sway, _Ripple, _Sparkle, _Glow, _Bright; float4 _Tint;
            CBUFFER_END
            float _MenuTime;
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert (A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv; return o; }
            float4 frag (V i) : SV_Target
            {
                float t = _MenuTime;
                float2 uv = i.uv;
                // fixed-point parallax: نقرأ العمق بالمكان المزاح ونكرر لتقل الأخطاء عند الحواف
                [unroll] for (int k = 0; k < 6; k++)
                {
                    float d = SAMPLE_TEXTURE2D_LOD(_DepthTex, sampler_DepthTex, uv, 0).r;
                    uv = i.uv - _Offset.xy * (d - _Focus);
                }
                float3 m = SAMPLE_TEXTURE2D_LOD(_MaskTex, sampler_MaskTex, uv, 0).rgb;
                // ورق الشجر والنباتات: نسمة خفيفة
                float gust = 0.6 + 0.4 * sin(t * 0.7 + uv.x * 3.0);
                uv += m.g * gust * _Sway * float2(sin(t * 1.7 + uv.y * 55.0 + uv.x * 31.0), 0.6 * cos(t * 1.3 + uv.x * 47.0));
                // المي: تموّج
                uv += m.r * _Ripple * float2(sin(t * 2.1 + uv.y * 420.0 + uv.x * 60.0), 0.5 * cos(t * 1.8 + uv.x * 300.0));
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                // لمعات شمس عالمي
                float s1 = sin(uv.x * 900.0 + t * 3.1) * sin(uv.y * 1500.0 - t * 2.3) * sin(uv.x * 340.0 - uv.y * 610.0 + t * 1.7);
                float sp = pow(saturate(s1), 10.0);
                c.rgb += m.r * sp * _Sparkle * float3(1.0, 0.98, 0.9);
                // توهّج الكتاب
                c.rgb += m.b * _Glow * float3(1.0, 0.78, 0.38);
                c.rgb = c.rgb * _Bright * _Tint.rgb;
                return float4(c.rgb, 1);
            }
            ENDHLSL
        }
    }
}
