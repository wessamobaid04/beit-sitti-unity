// مسح الغبرة عن صورة السراج (لقطة 4): بيخلط الصورة المغبّرة بالنضيفة حسب ماسك المسح
// + لمعة دهبية خفيفة على حافة المسح + تلميح بيلمع وين لسّا في غبرة + لمعة بتمرق على السراج لما يخلص
Shader "BeitSitti/ImageWipe"
{
    Properties
    {
        _MainTex ("Dusty", 2D) = "white" {}
        _CleanTex ("Clean", 2D) = "white" {}
        _MaskTex ("Wipe mask (R)", 2D) = "black" {}
        _Region ("Lamp region (x,y,w,h uv)", Vector) = (0.42,0.22,0.33,0.50)
        _EdgeGlow ("Edge glow", Float) = 0.25
        _Hint ("Hint pulse", Range(0,1)) = 0
        _Shine ("Finish shine 0..1", Range(0,1)) = 0
        _Fade ("Fade to black", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_CleanTex); SAMPLER(sampler_CleanTex);
            TEXTURE2D(_MaskTex); SAMPLER(sampler_MaskTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; float4 _Region; float _EdgeGlow, _Hint, _Shine, _Fade;
            CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float4 col : COLOR; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 col : COLOR; };
            V vert (A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv; o.col = i.col; return o; }
            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float4 frag (V i) : SV_Target
            {
                float t = _Time.y;
                float3 d = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb;
                float3 c = SAMPLE_TEXTURE2D(_CleanTex, sampler_CleanTex, i.uv).rgb;
                float m = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, i.uv).r;
                float w = smoothstep(0.08, 0.9, m);
                float3 col = lerp(d, c, w);
                // حافة المسح: لمعة دهبية ناعمة مع ذرّات
                float edge = saturate(1 - abs(m - 0.45) * 3.2) * step(0.02, m) * step(m, 0.95);
                float spark = step(0.985, hash(floor(i.uv * float2(480, 270)) + floor(t * 12)));
                col += float3(1.0, 0.78, 0.38) * edge * (_EdgeGlow + spark * 0.9);
                // تلميح: الغبرة الباقية بمنطقة السراج بتلمع شوي
                float2 r = (i.uv - _Region.xy) / _Region.zw;
                float inR = step(0, r.x) * step(r.x, 1) * step(0, r.y) * step(r.y, 1);
                float pulse = 0.5 + 0.5 * sin(t * 4.0);
                col += float3(1.0, 0.85, 0.5) * _Hint * pulse * (1 - w) * inR * 0.18;
                // لمعة بتمرق قطري على السراج لما يخلص المسح
                float band = r.x + r.y * 0.5 - (_Shine * 2.2 - 0.4);
                float sh = exp(-band * band * 90) * inR * step(0.001, _Shine) * step(_Shine, 0.999);
                col += float3(1.0, 0.9, 0.6) * sh * 0.55 * saturate(dot(c, float3(0.3,0.59,0.11)) * 1.6);
                col *= (1 - _Fade);
                return float4(col, i.col.a);
            }
            ENDHLSL
        }
    }
}
