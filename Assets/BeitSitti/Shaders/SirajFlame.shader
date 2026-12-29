// شعلة سراج — جسم نار حي (URP)
// الجسم: لون حسب الحرارة (قلب أصفر-أبيض ← برتقالي ← حواف حمرا) + نار طالعة لفوق بالـ noise + Fresnel
// الغلاف (Shell): نفس الموديل منفوخ شوي، Additive، بيتآكل بالـ noise (alpha erosion) فبيطلع ألسنة نار عالحواف
// الحركة: تموّج بالـ vertex (البصلة/الوجه ثابتين، الّولب بيتحرك)، + Bend/Stretch/Shake حسب المزاج
Shader "BeitSitti/SirajFlame"
{
    Properties
    {
        [HDR]_ColCore ("Core", Color) = (1.55, 1.25, 0.62, 1)
        [HDR]_ColHot  ("Hot", Color) = (1.5, 0.78, 0.17, 1)
        [HDR]_ColMid  ("Mid", Color) = (1.3, 0.38, 0.055, 1)
        [HDR]_ColEdge ("Edge", Color) = (0.85, 0.1, 0.025, 1)
        [HDR]_ColRoot ("Root (blue)", Color) = (0.18, 0.32, 1.25, 1)
        _FaceDir ("Face Dir (object)", Vector) = (0, 0, 1, 0)
        _FaceS ("Face height (s)", Float) = 0.3
        _FaceCalm ("Face Calm", Range(0,1)) = 0.8
        _Bands ("Cel Band Softness", Range(0.005, 0.2)) = 0.035
        _RootAmt ("Root/Below Amount", Range(0,1)) = 1
        _Blush ("Cheek Blush", Range(0,1)) = 0
        _Intensity ("Intensity", Float) = 1
        _Heat ("Heat", Float) = 0
        _NoiseScale ("Noise Scale", Float) = 16
        _Rise ("Rise Speed", Float) = 1
        _FresPow ("Fresnel Power", Float) = 1.6
        _WobbleAmp ("Wobble (m)", Float) = 0.012
        _WobbleSpeed ("Wobble Speed", Float) = 2.0
        _Bend ("Bend (droop)", Float) = 0
        _Stretch ("Stretch (brave)", Float) = 0
        _Shake ("Shake (scared)", Float) = 0
        _CurlSide ("Curl Side", Float) = -1
        _Inflate ("Inflate (m)", Float) = 0
        _Erode ("Erode", Float) = 0.42
        _Shell ("Shell", Float) = 0
        _ObjScale ("Object Scale", Float) = 1
        _Seed ("Seed", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 0
        _ZWrite ("ZWrite", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _ColCore, _ColHot, _ColMid, _ColEdge, _ColRoot, _FaceDir;
            float _FaceS, _FaceCalm, _Bands, _RootAmt, _Blush;
            float _Intensity, _Heat, _NoiseScale, _Rise, _FresPow, _WobbleAmp, _WobbleSpeed;
            float _Bend, _Stretch, _Shake, _CurlSide, _Inflate, _Erode, _Shell, _ObjScale, _Seed;
            float _SrcBlend, _DstBlend, _ZWrite;
        CBUFFER_END
        float _FlameTime;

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
            [unroll] for (int k = 0; k < 4; k++) { s += a * vnoise(p); p = p * 2.03 + 17.1; a *= 0.5; }
            return s / 0.9375;
        }

        float3 Deform(float3 p, float3 n, float s)
        {
            float t = _FlameTime + _Seed;
            float sc = _ObjScale;
            float w = smoothstep(0.30, 1.0, s);
            p += n * _Inflate * sc * (0.55 + 0.9 * s);
            float wx = vnoise(float3(s * 3.0 - t * _WobbleSpeed, t * 0.37, 1.7)) - 0.5;
            float wz = vnoise(float3(s * 3.0 - t * _WobbleSpeed * 0.9, t * 0.29, 9.3)) - 0.5;
            p.x += wx * 2.0 * _WobbleAmp * sc * w;
            p.z += wz * 2.0 * _WobbleAmp * sc * w;
            p.x += _Bend * _CurlSide * w * w * 0.13 * sc;
            p.y -= abs(_Bend) * w * w * w * 0.11 * sc;
            p.y += _Stretch * w * 0.075 * sc;
            p.x -= _Stretch * _CurlSide * w * w * 0.02 * sc;
            p.x += sin(t * 47.0 + s * 13.0) * _Shake * w * 0.011 * sc;
            p.z += cos(t * 41.0 + s * 11.0) * _Shake * w * 0.009 * sc;
            return p;
        }

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv2 : TEXCOORD1; };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS   : TEXCOORD1;
            float3 positionOS : TEXCOORD2;
            float  s          : TEXCOORD3;
            float3 normalOS   : TEXCOORD4;
        };

        Varyings vert(Attributes IN)
        {
            Varyings o;
            float s = IN.uv2.x;
            float3 p = Deform(IN.positionOS.xyz, IN.normalOS, s);
            VertexPositionInputs pi = GetVertexPositionInputs(p);
            o.positionCS = pi.positionCS;
            o.positionWS = pi.positionWS;
            o.normalWS = TransformObjectToWorldNormal(IN.normalOS);
            o.positionOS = p;
            o.s = s;
            o.normalOS = IN.normalOS;
            return o;
        }

        half4 frag(Varyings IN) : SV_Target
        {
            float t = _FlameTime + _Seed;
            float3 N = normalize(IN.normalWS);
            float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
            float ndv = saturate(dot(N, V));
            float fres = pow(1.0 - ndv, _FresPow);
            float s = IN.s;
            float3 q = IN.positionOS / max(_ObjScale, 1e-4) * _NoiseScale;

            if (_Shell > 0.5)
            {
                float n2 = fbm(float3(q.x * 1.1, q.y * 0.7 - t * _Rise * 3.2, q.z * 1.1) + 7.3);
                float edge = saturate(fres * 1.9 - 0.08);
                float er = _Erode + s * 0.30;
                float a = edge * smoothstep(er, er + 0.22, n2);
                float3 c = lerp(_ColEdge.rgb, _ColMid.rgb, saturate(n2 * 1.3 - 0.2)) * a * _Intensity;
                return half4(c, a);
            }

            // قناع الوجه: النار حول الوجه هادية ودافية (درس Elemental: النار ما لازم تشتّت عن التمثيل)
            float faceDot = dot(normalize(IN.normalOS), normalize(_FaceDir.xyz));
            float face = smoothstep(0.25, 0.8, faceDot) * (1.0 - smoothstep(0.09, 0.2, abs(s - _FaceS))) * _FaceCalm;

            float n = fbm(q * 0.85 + float3(0, -t * _Rise * 1.7, t * 0.22));
            float licks = fbm(float3(q.x * 1.35, q.y * 0.4 - t * _Rise * 2.5, q.z * 1.35) + 3.1);
            float amp = 1.0 - 0.8 * face;
            float heat = (1.0 - fres) * 0.55 + (n - 0.5) * 0.7 * amp + (licks - 0.5) * 0.8 * amp - s * 0.78 + 0.32 + _Heat;
            heat = lerp(heat, 0.64 + (n - 0.5) * 0.08 + _Heat * 0.5, face * 0.9);

            // طبقات Cel ناعمة (أسلوب RiME / It Takes Two): أحمر ← برتقالي ← أصفر ← قلب فاتح
            float b = _Bands;
            float3 c = _ColEdge.rgb;
            c = lerp(c, _ColMid.rgb,  smoothstep(0.22 - b, 0.22 + b, heat));
            c = lerp(c, _ColHot.rgb,  smoothstep(0.46 - b, 0.46 + b, heat));
            c = lerp(c, _ColCore.rgb, smoothstep(0.80 - b, 0.80 + b, heat));
            // جذر أزرق متل الشمعة الحقيقية، تحت الشال بس
            float below = 1.0 - smoothstep(0.06, 0.15, s);          // تحت الشال: أغمق وأحمر
            c = lerp(c, lerp(_ColMid.rgb, _ColEdge.rgb, 0.35), below * 0.65 * _RootAmt);
            float root = (1.0 - smoothstep(0.01, 0.07, s)) * (0.55 + 0.45 * n);
            c = lerp(c, _ColRoot.rgb, root * 0.6 * _RootAmt);
            // خدود (blush) دافية تحت العيون — لمسة Pixar
            float3 fd = normalize(_FaceDir.xyz);
            float3 sd = normalize(cross(float3(0, 1, 0), fd));
            float3 nO = normalize(IN.normalOS);
            float3 cL = normalize(fd * 0.72 + sd * 0.62 - float3(0, 0.3, 0));
            float3 cR = normalize(fd * 0.72 - sd * 0.62 - float3(0, 0.3, 0));
            float blush = max(smoothstep(0.955, 0.992, dot(nO, cL)), smoothstep(0.955, 0.992, dot(nO, cR))) * _Blush;
            c = lerp(c, _ColMid.rgb * 1.15, blush * 0.5);
            // حافة دافية (rim) + لمعة "pops" صغيرة بتطلع لفوق
            c += _ColMid.rgb * pow(fres, 2.0) * 0.45;
            float pops = smoothstep(0.83, 0.9, fbm(q * 2.6 + float3(0, -t * _Rise * 3.5, 5.0))) * (1.0 - face);
            c += _ColHot.rgb * pops * 0.5;
            return half4(c * _Intensity, 1);
        }

        half4 fragDepth(Varyings IN) : SV_Target { return 0; }
        half4 fragDepthNormals(Varyings IN) : SV_Target { return half4(NormalizeNormalPerPixel(IN.normalWS), 0.0); }
        ENDHLSL

        Pass
        {
            Name "Flame"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragDepth
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragDepthNormals
            ENDHLSL
        }
    }
}
