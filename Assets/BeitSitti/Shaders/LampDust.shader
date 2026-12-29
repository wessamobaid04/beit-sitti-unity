// غبرة سنين على السراج: طبقة غبار ناعمة فوق النحاس، والماوس بيمسحها (مسحات محفوظة كنقاط بفضاء السراج)
// أسلوب PowerWash: الوسخ بيروح فوراً تحت الأداة → إحساس "مُرضي". والغبرة بتتجمّع عحافة المسحة (متل الحقيقة).
Shader "BeitSitti/LampDust"
{
    Properties
    {
        _DustTex ("Dust", 2D) = "white" {}
        _Color ("Dust tint", Color) = (0.74, 0.72, 0.68, 1)
        _Sheen ("Fuzz sheen", Float) = 2.4
        _Lift ("Ambient lift", Float) = 0.07
        _Inflate ("Inflate (m)", Float) = 0.0009
        _Opacity ("Opacity", Range(0, 1)) = 0.93
        _TriScale ("Triplanar scale", Float) = 9
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_DustTex); SAMPLER(sampler_DustTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _DustTex_ST, _Color; float _Inflate, _Opacity, _TriScale, _Sheen, _Lift;
            CBUFFER_END
            float4 _WipePts[200];
            float _WipeCount, _WipeClear, _WipeHint, _WipeTime;
            float4x4 _WipeW2L;
            float4 _WipeWarmPos, _WipeWarmCol;     // ضو الشعلة لما تولع

            float hash13(float3 p) { p = frac(p * 0.1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
            float vnoise(float3 p)
            {
                float3 i = floor(p); float3 f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash13(i), hash13(i + float3(1,0,0)), f.x), lerp(hash13(i + float3(0,1,0)), hash13(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(hash13(i + float3(0,0,1)), hash13(i + float3(1,0,1)), f.x), lerp(hash13(i + float3(0,1,1)), hash13(i + float3(1,1,1)), f.x), f.y), f.z);
            }

            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; };
            V vert(A i)
            {
                V o; float3 p = i.pos.xyz + i.n * _Inflate;
                o.wp = TransformObjectToWorld(p); o.n = TransformObjectToWorldNormal(i.n); o.pos = TransformWorldToHClip(o.wp); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 lp = mul(_WipeW2L, float4(i.wp, 1)).xyz;
                float3 N = normalize(i.n);
                // triplanar dust
                float3 w = pow(abs(N), 4); w /= (w.x + w.y + w.z);
                float3 q = lp * _TriScale;
                float4 d = SAMPLE_TEXTURE2D(_DustTex, sampler_DustTex, q.zy) * w.x + SAMPLE_TEXTURE2D(_DustTex, sampler_DustTex, q.xz) * w.y + SAMPLE_TEXTURE2D(_DustTex, sampler_DustTex, q.xy) * w.z;
                // المسحات
                float edgeN = vnoise(lp * 260.0) - 0.5;
                float keep = 1.0, rim = 0.0;
                int cnt = (int)_WipeCount;
                [loop] for (int k = 0; k < cnt; k++)
                {
                    float4 s = _WipePts[k];
                    float dist = distance(lp, s.xyz) + edgeN * s.w * 0.35;
                    keep = min(keep, smoothstep(s.w * 0.62, s.w, dist));
                    rim = max(rim, smoothstep(s.w * 0.8, s.w, dist) * (1.0 - smoothstep(s.w, s.w * 1.25, dist)));
                }
                // الغبرة أكتر بالزوايا والأماكن يلي ما بتنلمس (فوق البطن أقل)
                float thick = 0.75 + 0.25 * (1.0 - saturate(N.y)) + 0.15 * (vnoise(lp * 40.0) - 0.5);
                float a = d.a * keep * thick * _Opacity * (1.0 - _WipeClear);
                a = saturate(a + rim * 0.35 * (1.0 - _WipeClear) * keep);
                // إضاءة بسيطة ناعمة (الغبار مطفي)
                Light L = GetMainLight(TransformWorldToShadowCoord(i.wp));
                float ndl = saturate(dot(N, L.direction) * 0.5 + 0.5);
                float3 col = _Color.rgb * d.rgb * (L.color * ndl * L.shadowAttenuation + SampleSH(N) * 1.2);
                float3 toW = _WipeWarmPos.xyz - i.wp; float att = 1.0 / (1.0 + dot(toW, toW) * 60.0);
                col += _Color.rgb * _WipeWarmCol.rgb * att * saturate(dot(N, normalize(toW)) * 0.5 + 0.5);
                // الغبار ناعم متل المخمل: بيلقط الضو عالحواف (velvet / peach-fuzz sheen) + الأضواء الإضافية (باب ستّي والشعلة)
                float3 V = normalize(GetWorldSpaceViewDir(i.wp));
                float fres = pow(1.0 - saturate(dot(N, V)), 2.5);
                float3 lightSum = L.color * L.shadowAttenuation * saturate(dot(N, L.direction) * 0.6 + 0.4);
                #ifdef _ADDITIONAL_LIGHTS
                uint nl = GetAdditionalLightsCount();
                for (uint li = 0u; li < nl; li++)
                {
                    Light al = GetAdditionalLight(li, i.wp);
                    float3 c = al.color * al.distanceAttenuation * al.shadowAttenuation;
                    col += _Color.rgb * d.rgb * c * saturate(dot(N, al.direction) * 0.5 + 0.5);
                    lightSum += c;
                }
                #endif
                col += _Color.rgb * (lightSum + SampleSH(N)) * fres * _Sheen * (0.6 + 0.4 * d.r);
                col += _Color.rgb * d.rgb * _Lift;              // الغبار بيبعثر ضو القمر: ما بيصير أسود أبداً
                col *= 1.0 + rim * 0.15;                                          // الحافة متجمّعة وأفتح شوي
                // تلميح: لمعات صغيرة بالغبار لما يوقف اللاعب
                float tw = step(0.985, hash13(floor(lp * 180.0) + floor(_WipeTime * 2.0))) * _WipeHint;
                col += tw * float3(1.0, 0.85, 0.55) * 2.0 * keep;
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}
