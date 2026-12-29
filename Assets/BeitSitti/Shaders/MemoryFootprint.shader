// خطوات ستّي المضوّية: بتشتعل وحدة ورا التانية (chase) من الليوان لعند الليمونة
// uv  = شكل الخطوة (شحاطة / رأس العكازة)
// uv2 = x: مكانها عالطريق (0..1)، y: رقم عشوائي
// بتنرسم بعد "دايرة الذكرى" (طبقة MemoryGlow) فبتضل دهبية حتى بالعالم الرمادي.
Shader "BeitSitti/MemoryFootprint"
{
    Properties
    {
        _MainTex ("Shape", 2D) = "white" {}
        [HDR] _Color ("Glow", Color) = (3.2, 1.75, 0.5, 1)
        _Fade ("Fade", Range(0, 1)) = 1
        _Base ("Steady glow", Range(0, 2)) = 0.55
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Footprint"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha   // premultiplied: بتغمّق الرخام الأبيض شوي وبتضوّي دهبي = تباين واضح
            ZWrite Off
            Cull Off
            Offset -2, -2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; float4 _Color; float _Fade; float _Base;
            CBUFFER_END
            float _TrailHead;      // رأس الاشتعال على الطريق (0..1+)
            float _TrailSeconds;   // قديش بياخد الطريق كلّو ليشتعل (ثواني)
            float _TrailTime;
            float _TrailFade;      // 0..1 (تلاشي عام)

            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 sr : TEXCOORD1; };

            V vert(A i)
            {
                V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv; o.sr = i.uv2; return o;
            }

            half4 frag(V i) : SV_Target
            {
                float a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
                float s = i.sr.x, rnd = i.sr.y;
                float age = (_TrailHead - s) * _TrailSeconds;              // ثواني من لحظة الاشتعال
                if (age <= 0.0) return 0;
                float on = saturate(age * 5.0);
                float flash = exp(-age * 2.6) * 2.2;                       // ومضة الاشتعال
                float breathe = 0.88 + 0.12 * sin(_TrailTime * 2.1 + rnd * 6.28);
                float wave = frac(s * 2.2 - _TrailTime * 0.32);             // لمعة ماشية عالطريق باتجاه الليمونة
                float shimmer = pow(saturate(1.0 - abs(wave - 0.5) * 2.0), 10.0) * 1.2;
                float k = on * (_Base * breathe + flash + shimmer) * _Fade * saturate(_TrailFade);
                float cover = saturate(a * min(k, 1.0) * 0.55);
                return half4(_Color.rgb * a * k, cover);
            }
            ENDHLSL
        }
    }
}
