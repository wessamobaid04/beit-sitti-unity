// بيت ستّي — "دايرة الذكرى": الحاضر رمادي، وضو سراج بيرجّع الألوان حواليه
// Full Screen Pass (URP): بنرجّع موقع كل بكسل بالعالم من الـ depth،
// وكل بكسل قريب من ضو (سراج / السراج القديم) بيرجعلو لونو، بحافة متل الألوان المائية:
//   - حافة متموّجة بالـ noise (الصبغة بتسيل على الورق)
//   - edge darkening: الصبغة بتتجمّع عالحافة وهي عم تنشف (Curtis et al., SIGGRAPH 1997)
// العالم برّا الدايرة: رمادي بارد خفيف + حبيبات ورق ناعمة.
Shader "BeitSitti/MemoryColorBubble"
{
    Properties
    {
        _GreySat ("Grey world saturation", Range(0, 1)) = 0.28
        _GreyTint ("Grey tint", Color) = (0.93, 0.97, 1.04, 1)
        _InsideWarm ("Inside warmth", Color) = (1.05, 1.0, 0.93, 1)
        _InsideSat ("Inside extra saturation", Range(0, 1)) = 0.12
        _EdgeNoise ("Edge bleed (m)", Float) = 0.55
        _EdgeDark ("Edge darkening", Range(0, 1)) = 0.45
        _Feather ("Feather (part of radius)", Range(0.05, 0.9)) = 0.32
        _Paper ("Paper grain on grey", Range(0, 0.2)) = 0.05
        _GreyExposure ("Grey world exposure", Range(0.5, 1.2)) = 0.86
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "MemoryColorBubble"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _GreySat, _InsideSat, _EdgeNoise, _EdgeDark, _Feather, _Paper, _GreyExposure;
            float4 _GreyTint, _InsideWarm;
            // بيتعبّوا من السكربتات (CourtyardMood + MemoryLight)
            float _MemGrey;            // 0 = ذكرى ملوّنة، 1 = حاضر رمادي
            float4 _MemBubbles[4];     // xyz موقع الضو، w نص القطر (متر)
            float _MemBubbleCount;
            float _MemTime;
            float4 _MemDust[4];        // xyz مركز الغبار، w نص القطر

            float hash13(float3 p) { p = frac(p * 0.1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
            float vnoise(float3 p)
            {
                float3 i = floor(p); float3 f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash13(i), hash13(i + float3(1,0,0)), f.x), lerp(hash13(i + float3(0,1,0)), hash13(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(hash13(i + float3(0,0,1)), hash13(i + float3(1,0,1)), f.x), lerp(hash13(i + float3(0,1,1)), hash13(i + float3(1,1,1)), f.x), f.y), f.z);
            }
            float fbm(float3 p)
            {
                float a = 0.5, s = 0.0;
                [unroll] for (int k = 0; k < 4; k++) { s += a * vnoise(p); p = p * 2.07 + 13.7; a *= 0.5; }
                return s / 0.9375;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half4 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                if (_MemGrey <= 0.001) return col;

                #if UNITY_REVERSED_Z
                    float d = SampleSceneDepth(uv);
                #else
                    float d = lerp(UNITY_NEAR_CLIP_VALUE, 1, SampleSceneDepth(uv));
                #endif
                float3 wp = ComputeWorldSpacePosition(uv, d, UNITY_MATRIX_I_VP);

                float n = fbm(wp * 1.7 + float3(0, _MemTime * 0.06, 0));
                float colorMask = 0.0, edge = 0.0;
                int count = (int)_MemBubbleCount;
                [unroll] for (int i = 0; i < 4; i++)
                {
                    if (i >= count) break;
                    float4 b = _MemBubbles[i];
                    if (b.w <= 0.001) continue;
                    float bleed = _EdgeNoise * saturate(b.w * 0.6);
                    float dist = distance(wp, b.xyz) + (n - 0.5) * bleed;
                    float inner = b.w * (1.0 - _Feather);
                    float m = 1.0 - smoothstep(inner, b.w, dist);
                    colorMask = max(colorMask, m);
                    float mid = lerp(inner, b.w, 0.55);
                    float e = smoothstep(inner - 0.05 * b.w, mid, dist) * (1.0 - smoothstep(mid, b.w, dist));
                    edge = max(edge, e);
                }

                // غبار النسيان بياكل اللون: حتى جوّا دايرة سراج، وين ما في غبار بيرجع رمادي
                float dust = 0.0;
                [unroll] for (int j = 0; j < 4; j++)
                {
                    float4 g = _MemDust[j];
                    if (g.w <= 0.001) continue;
                    float dd = distance(wp, g.xyz) + (n - 0.5) * 0.35 * g.w;
                    dust = max(dust, 1.0 - smoothstep(g.w * 0.45, g.w, dd));
                }
                colorMask *= 1.0 - dust;
                edge *= 1.0 - dust;

                float lum = dot(col.rgb, float3(0.2126, 0.7152, 0.0722));
                // العالم المنسي: ألوان مطفية + برودة + حبيبات ورق
                float grain = (vnoise(float3(uv * _ScreenParams.xy * 0.35, 3.1)) - 0.5) * _Paper;
                float3 grey = lerp(lum.xxx, col.rgb, _GreySat) * _GreyTint.rgb * _GreyExposure * (1.0 + grain);
                // جوّا الدايرة: الذكرى رجعت — أدفى وأغنى شوي
                float3 inside = lerp(lum.xxx, col.rgb, 1.0 + _InsideSat + 0.35 * edge) * _InsideWarm.rgb;
                inside *= 1.0 - _EdgeDark * 0.45 * edge;          // تجمّع الصبغة عالحافة
                float3 c = lerp(grey, inside, colorMask);
                c = lerp(col.rgb, c, _MemGrey);
                return half4(max(c, 0), col.a);
            }
            ENDHLSL
        }
    }
}
