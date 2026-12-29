// «امسك الذكرى»: فوق فيديو الذكرى (ستّي حاضنة سراج) — الغبرة بتاكل الألوان من الأطراف،
// واللاعب بيمسك الذكرى بخيط صوف أحمر (نفس خيط الحرام الأحمر/شال سراج = "الخيط الأحمر" بالقصة).
// الخيط دايماً ملوّن (متل معطف البنت الأحمر بـ Schindler's List) حتى لما العالم رمادي.
Shader "BeitSitti/MemoryHold"
{
    Properties
    {
        _MainTex ("Video frame", 2D) = "black" {}
        _Aspect ("Aspect", Float) = 1.7777
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Overlay" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float _Aspect;
            float4 _Center;          // xy = مركز فقاعة الألوان (uv)
            float _Radius, _Dust, _Grey, _T, _Hold, _Hint;
            float4 _ThreadA, _ThreadB;     // xy = بداية الخيط (إيد سراج تحت الشاشة) ونهايته (حضن ستّي)
            float _ThreadOn, _Tension, _Snap, _SnapU, _Fray, _ThreadAlpha;
            float4 _Fiber;                  // xy موقع شعرة الصوف يلي بتضل، z الشفافية، w الدوران

            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv; return o; }

            float h21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float vn(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(h21(i), h21(i + float2(1, 0)), f.x), lerp(h21(i + float2(0, 1)), h21(i + float2(1, 1)), f.x), f.y); }
            float fbm(float2 p) { float s = 0, a = 0.5; for (int k = 0; k < 5; k++) { s += a * vn(p); p = p * 2.03 + 17.1; a *= 0.5; } return s; }

            float2 Bez(float2 a, float2 b, float2 c, float t) { float u = 1 - t; return u * u * a + 2 * u * t * b + t * t * c; }

            // نقطة على الخيط مع كل حالاته (تمدّد، شد، اهتزاز، انقطاع وارتداد)
            float2 ThreadPt(float t, out float alive)
            {
                float2 a = _ThreadA.xy, c = _ThreadB.xy;
                float2 mid = (a + c) * 0.5;
                float sag = 0.10 * (1 - _Tension * 0.85);
                float2 dir = normalize((c - a) * float2(_Aspect, 1)); float2 nrm = float2(-dir.y, dir.x) / float2(_Aspect, 1);
                float2 b = mid + float2(0.0, -sag) + nrm * sin(_T * 47.0) * 0.0045 * _Tension * _Tension;
                alive = step(t, _ThreadOn);
                float2 p = Bez(a, b, c, t);
                // اهتزاز الشد على طول الخيط
                p += nrm * sin(t * 25.0 - _T * 60.0) * 0.0018 * _Tension * sin(t * 3.14159);
                if (_Snap > 0)
                {
                    float r = 1 - exp(-_Snap * 5.0);
                    if (t < _SnapU)
                    {   // النص يلي بإيد سراج بيرتد لعنده متل السوط
                        float k = t / _SnapU;
                        float2 home = Bez(a, b, c, t * (1 - r * 0.92));
                        p = home + nrm * sin(k * 18.0 - _Snap * 26.0) * 0.03 * exp(-_Snap * 2.5) * k;
                        p.y -= 0.12 * r * r * k;
                    }
                    else
                    {   // النص يلي بحضن ستّي بيرتخي وبيذوب بالغبرة
                        float k = (t - _SnapU) / (1 - _SnapU);
                        float2 home = Bez(a, b, c, lerp(t, 1, r * 0.9));
                        p = home + nrm * sin(k * 14.0 + _Snap * 20.0) * 0.02 * exp(-_Snap * 2.0) * (1 - k);
                        p.y -= 0.05 * r * (1 - k);
                        alive *= 1 - smoothstep(0.2, 1.2, _Snap);
                    }
                }
                return p;
            }

            half4 frag(V i) : SV_Target
            {
                float2 uv = i.uv;
                float3 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb;
                float2 asp = float2(_Aspect, 1);

                // ---- فقاعة الذكرى: جوّا ملوّن، برّا رمادي بارد مع حافة ألوان مائية
                float d = length((uv - _Center.xy) * asp);
                d += (fbm(uv * 5.0 + _T * 0.15) - 0.5) * 0.09 + (vn(uv * 40.0) - 0.5) * 0.012;
                float inside = 1 - smoothstep(_Radius - 0.035, _Radius + 0.015, d);
                float edge = smoothstep(_Radius - 0.07, _Radius - 0.005, d) * (1 - smoothstep(_Radius - 0.005, _Radius + 0.02, d));
                float g = dot(col, float3(0.299, 0.587, 0.114));
                float paper = (vn(uv * 900.0) - 0.5) * 0.035;
                float3 greyC = g * float3(0.93, 0.965, 1.03) * 0.93 + paper;
                float3 warm = col * (1 + 0.10 * _Hold) + float3(0.02, 0.01, 0) * _Hold;
                float3 c = lerp(greyC, warm, inside * (1 - _Grey));
                c *= 1 - edge * 0.22 * (1 - _Grey);                              // تجمّع الصبغة عالحافة

                // ---- غبرة النسيان: ضباب فاتح بيزحف من الأطراف
                float2 wq = uv * 2.6 + float2(_T * 0.04, -_T * 0.025);
                float2 warp = float2(fbm(wq + 3.1), fbm(wq + 7.7));
                float haze = fbm(uv * 3.2 + warp * 1.6 - float2(0, _T * 0.05));
                float creep = smoothstep(0.0, 0.35, d - _Radius + 0.1);
                float dust = saturate(haze * 1.3 - 0.25) * _Dust * lerp(0.35, 1.0, creep);
                c = lerp(c, float3(0.80, 0.80, 0.82), dust * 0.42);

                // ---- تلميح: حلقة بتنبض فوق حضن ستّي
                float hd = length((uv - _ThreadB.xy) * asp);
                float ring = frac(_T * 0.7);
                c += float3(1.0, 0.55, 0.35) * _Hint * smoothstep(0.006, 0.0, abs(hd - ring * 0.09)) * (1 - ring) * 0.9;
                c += float3(1.0, 0.35, 0.2) * _Hint * exp(-hd / 0.012) * 0.35;

                // ---- الخيط الأحمر
                float best = 1e9, bestT = 0, bestAlive = 0;
                float2 prev; float pa;
                prev = ThreadPt(0, pa);
                [loop] for (int k = 1; k <= 56; k++)
                {
                    float t = k / 56.0; float al;
                    float2 p = ThreadPt(t, al);
                    float2 e = (p - prev) * asp, w = (uv - prev) * asp;
                    float h = saturate(dot(w, e) / max(dot(e, e), 1e-8));
                    float dd = length(w - e * h);
                    bool cut = (_Snap > 0) && ((t - 1.0 / 56.0) < _SnapU) && (t > _SnapU);
                    if (!cut && al * pa > 0.5 && dd < best) { best = dd; bestT = lerp(t - 1.0 / 56.0, t, h); bestAlive = 1; }
                    prev = p; pa = al;
                }
                float fray = _Fray * exp(-pow((bestT - _SnapU) / 0.035, 2));
                float wdt = 0.0062 * (1 - fray * 0.55);
                float s = best / wdt;
                float hairs = step(0.55, vn(float2(bestT * 900.0, s * 3.0 + _T))) * smoothstep(2.2, 1.0, s) * (0.25 + fray);
                float body = smoothstep(1.0, 0.75, s);
                float ply = frac(bestT * 160.0 + s * 0.35);                        // لفّة الصوف (ply)
                float plyShade = 0.72 + 0.28 * smoothstep(0.0, 0.5, ply) * smoothstep(1.0, 0.5, ply);
                float cyl = sqrt(saturate(1 - s * s));
                float3 yarn = float3(0.66, 0.06, 0.05) * (0.45 + 0.75 * cyl) * plyShade + float3(1.0, 0.45, 0.32) * pow(cyl, 6) * 0.25;
                float glow = exp(-best / 0.018) * (0.25 + 0.4 * _Tension);
                float ta = _ThreadAlpha * bestAlive;
                c += float3(0.9, 0.22, 0.12) * glow * ta * 0.45;
                c = lerp(c, yarn, saturate(body + hairs * 0.6) * ta);

                // ---- شعرة الصوف الأحمر يلي بتضل بعد ما ينقطع الخيط (تلميح للأمل)
                if (_Fiber.z > 0.001)
                {
                    float fb = 1e9; float2 fp0 = _Fiber.xy;
                    [unroll] for (int q = 1; q <= 10; q++)
                    {
                        float tt = q / 10.0;
                        float ang = _Fiber.w + tt * 2.4;
                        float2 p = _Fiber.xy + float2(cos(ang), sin(ang)) * 0.026 * tt / float2(_Aspect, 1) + float2(tt * 0.03, 0);
                        float2 e = (p - fp0) * asp, w = (uv - fp0) * asp;
                        float h = saturate(dot(w, e) / max(dot(e, e), 1e-8)); fb = min(fb, length(w - e * h)); fp0 = p;
                    }
                    c = lerp(c, float3(0.75, 0.1, 0.07), smoothstep(0.0034, 0.0014, fb) * _Fiber.z);
                    c += float3(1, 0.3, 0.15) * exp(-fb / 0.01) * 0.25 * _Fiber.z;
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
