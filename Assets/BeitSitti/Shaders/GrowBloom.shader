// الياسمين بيفتّح ورا موجة الضو (time-lapse):
// كل ورقة/زهرة إلها نقطة ارتكاز (uv2.xyz بفضاء الموديل، w رقم عشوائي) حسبناها بالـ Editor.
// الموجة بتوصل لكل زهرة بوقت = بعدها عن سراج ÷ سرعة الموجة، فبتطلع:
//   ورق: بيكبر من الساق مع overshoot خفيف (easeOutBack)
//   زهر: برعم زهري صغير (متل الياسمين الحقيقي) → بيفتح أبيض بخمس بتلات
Shader "BeitSitti/GrowBloom"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.28, 0.55, 0.2, 1)
        _BudColor ("Bud color (flowers)", Color) = (0.93, 0.5, 0.66, 1)
        _Emission ("Fake translucency", Color) = (0.04, 0.08, 0.02, 1)
        _IsFlower ("Is Flower", Float) = 0
        _Dur ("Grow duration (s)", Float) = 0.9
        _Jitter ("Random delay (s)", Float) = 0.6
        _Wrap ("Light wrap", Range(0, 1)) = 0.45
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _BudColor, _Emission;
            float _IsFlower, _Dur, _Jitter, _Wrap;
        CBUFFER_END
        float _BloomNow, _BloomStart, _BloomSpeed, _MemBloomForce;
        float4 _BloomOrigin;

        float EaseOutBack(float x) { x = saturate(x); const float c1 = 1.70158; const float c3 = c1 + 1.0; float y = x - 1.0; return 1.0 + c3 * y * y * y + c1 * y * y; }

        // بيرجّع: الموقع الجديد، ومقدار الفتح (للون)
        float3 Grow(float3 p, float4 piv, out float openOut)
        {
            float3 pw = TransformObjectToWorld(piv.xyz);
            float arrive = _BloomStart + distance(pw, _BloomOrigin.xyz) / max(_BloomSpeed, 0.01) + piv.w * _Jitter;
            float x = (_BloomNow - arrive) / _Dur;
            float scale, open;
            if (_IsFlower > 0.5)
            {
                float grow = EaseOutBack(x * 1.7);          // البرعم بيطلع
                open = EaseOutBack(x * 1.4 - 0.55);          // وبعدين بيفتح
                scale = saturate(grow) * lerp(0.28, 1.0, saturate(open)) + (grow - saturate(grow)) * 0.4;
            }
            else { scale = EaseOutBack(x); open = 1; }
            if (_MemBloomForce > 0.5) { scale = 1; open = 1; }
            scale = max(scale, 0.0);
            openOut = saturate(open);
            return piv.xyz + (p - piv.xyz) * scale;
        }

        struct A { float4 pos : POSITION; float3 n : NORMAL; float4 piv : TEXCOORD2; };
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            struct V { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float open : TEXCOORD2; };
            V vert(A i)
            {
                V o; float op;
                float3 p = Grow(i.pos.xyz, i.piv, op);
                o.wp = TransformObjectToWorld(p); o.pos = TransformWorldToHClip(o.wp);
                o.n = TransformObjectToWorldNormal(i.n); o.open = op; return o;
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 N = normalize(i.n) * (front ? 1 : -1);
                float3 albedo = _IsFlower > 0.5 ? lerp(_BudColor.rgb, _BaseColor.rgb, smoothstep(0.35, 0.95, i.open)) : _BaseColor.rgb;
                Light L = GetMainLight(TransformWorldToShadowCoord(i.wp));
                float ndl = saturate((dot(N, L.direction) + _Wrap) / (1.0 + _Wrap));
                float3 c = albedo * (L.color * ndl * L.shadowAttenuation + SampleSH(N)) + _Emission.rgb * (_IsFlower > 0.5 ? i.open : 1);
                return half4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float3 _LightDirection;
            float4 vert(A i) : SV_POSITION
            {
                float op; float3 p = Grow(i.pos.xyz, i.piv, op);
                float3 wp = TransformObjectToWorld(p); float3 wn = TransformObjectToWorldNormal(i.n);
                float4 c = TransformWorldToHClip(ApplyShadowBias(wp, wn, _LightDirection));
                #if UNITY_REVERSED_Z
                    c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return c;
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A i) : SV_POSITION { float op; return TransformObjectToHClip(Grow(i.pos.xyz, i.piv, op)); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(A i) { V o; float op; o.pos = TransformObjectToHClip(Grow(i.pos.xyz, i.piv, op)); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
