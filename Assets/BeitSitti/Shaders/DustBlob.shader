// غبار النسيان: كتل دخان ناعمة (sphere meshes) — مش أسود ومش مرعب: رمادي رمادي باهت متل غبرة على صورة قديمة
// تقنيات من VFX الألعاب: inverted Fresnel للحواف الطرية، noise بالـ vertex مشان ما تبين كرة،
// scrolling noise جوّا، وdepth fade مشان ما يبين خط قصّ وين بتلمس الأرض.
Shader "BeitSitti/DustBlob"
{
    Properties
    {
        _Light ("Lit side", Color) = (0.80, 0.80, 0.85, 1)
        _Dark ("Shadow side", Color) = (0.36, 0.36, 0.43, 1)
        _Edge ("Edge tint", Color) = (0.66, 0.62, 0.74, 1)
        _Density ("Density", Range(0, 2)) = 0.8
        _Displace ("Displace", Range(0, 1)) = 0.32
        _Soft ("Depth fade (m)", Float) = 0.18
        _Fade ("Fade", Range(0, 1)) = 1
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Dust"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Light, _Dark, _Edge; float _Density, _Displace, _Soft, _Fade, _Seed;
            CBUFFER_END
            float _DustTime;

            float hash13(float3 p) { p = frac(p * 0.1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
            float vnoise(float3 p)
            {
                float3 i = floor(p); float3 f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash13(i), hash13(i + float3(1,0,0)), f.x), lerp(hash13(i + float3(0,1,0)), hash13(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(hash13(i + float3(0,0,1)), hash13(i + float3(1,0,1)), f.x), lerp(hash13(i + float3(0,1,1)), hash13(i + float3(1,1,1)), f.x), f.y), f.z);
            }
            float fbm(float3 p) { float a = 0.5, s = 0; [unroll] for (int k = 0; k < 3; k++) { s += a * vnoise(p); p = p * 2.1 + 7.7; a *= 0.5; } return s / 0.875; }

            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float4 sp : TEXCOORD2; };

            V vert(A i)
            {
                V o;
                float3 wp0 = TransformObjectToWorld(i.pos.xyz);
                float3 wn = TransformObjectToWorldNormal(i.n);
                float t = _DustTime + _Seed;
                float d = fbm(wp0 * 2.6 + float3(0, -t * 0.35, t * 0.2)) - 0.45;
                float scale = length(TransformObjectToWorld(float3(1, 0, 0)) - TransformObjectToWorld(float3(0, 0, 0)));
                float3 wp = wp0 + wn * d * _Displace * scale;
                o.wp = wp; o.n = wn; o.pos = TransformWorldToHClip(wp); o.sp = ComputeScreenPos(o.pos);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float3 N = normalize(i.n);
                float3 Vd = GetWorldSpaceNormalizeViewDir(i.wp);
                float ndv = saturate(dot(N, Vd));
                float t = _DustTime + _Seed;
                float wisps = fbm(i.wp * 4.2 + float3(0, -t * 0.45, 0));
                float a = pow(ndv, 1.35) * (0.45 + 0.9 * wisps) * _Density;
                // depth fade (ما في خط قصّ عالأرض)
                float2 suv = i.sp.xy / i.sp.w;
                float scene = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float self = LinearEyeDepth(i.pos.z, _ZBufferParams);
                a *= saturate((scene - self) / max(_Soft, 1e-3));
                a = saturate(a) * _Fade;
                float up = saturate(N.y * 0.5 + 0.5);
                float3 c = lerp(_Dark.rgb, _Light.rgb, up * 0.8 + wisps * 0.3);
                c = lerp(c, _Edge.rgb, pow(1.0 - ndv, 2.0) * 0.6);
                return half4(c * (SampleSH(N) * 0.55 + 0.6), a);
            }
            ENDHLSL
        }
    }
}
