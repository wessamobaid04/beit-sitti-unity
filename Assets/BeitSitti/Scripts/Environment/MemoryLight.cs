using System.Collections.Generic;
using UnityEngine;

namespace BeitSitti
{
    /// <summary>
    /// "ضو الذكرى": كل ضو من هدول بيرجّع الألوان حواليه بالحاضر الرمادي (شيدر MemoryColorBubble).
    /// - على سراج: نص القطر مربوط بالطاقة (القطب الـ 8 بالشال) — طاقة أقل = دايرة ألوان أصغر.
    /// - Pulse(): نبضة الضو (زر E) بتطلق موجة ألوان بتنتشر بالحوش وبترجع (متل GRIS لما بيرجع اللون).
    /// - على السراج القديم بالليوان: دايرة صغيرة ثابتة.
    /// </summary>
    [ExecuteAlways]
    public class MemoryLight : MonoBehaviour
    {
        public SirajFlame flame;                         // اختياري: الطاقة بتتحكم بالقطر
        public Vector3 offset = new Vector3(0f, 0.2f, 0f);
        public float fixedRadius = 0f;                   // > 0 = قطر ثابت (السراج القديم)
        public float minRadius = 0.55f, maxRadius = 2.1f;
        [Range(0f, 0.2f)] public float breathe = 0.04f;
        [Range(0f, 1f)] public float presence = 1f;          // 0 = مطفية (جزيرة ذكرى لسّا ما رجعت)

        [Header("نبضة الضو (E)")]
        public float pulseRadius = 7.5f;
        public float pulseOut = 1.15f, pulseHold = 0.7f, pulseBack = 2.4f;

        [Header("وقت خارجي (للريندر)")]
        public bool externalTime;
        public float time;

        float pulseT = -1f;
        static readonly List<MemoryLight> All = new List<MemoryLight>();
        static readonly Vector4[] Buf = new Vector4[4];
        static readonly int ID_B = Shader.PropertyToID("_MemBubbles"), ID_N = Shader.PropertyToID("_MemBubbleCount"),
                            ID_T = Shader.PropertyToID("_MemTime");

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); PushGlobals(); }

        public void Pulse() { pulseT = 0f; }
        public bool Pulsing => pulseT >= 0f;

        static float EaseOut(float x) { x = Mathf.Clamp01(x); return 1f - Mathf.Pow(1f - x, 3f); }
        static float EaseInOut(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        public float BaseRadius()
        {
            if (fixedRadius > 0f) return fixedRadius * presence * (1f + breathe * Mathf.Sin(time * 2.1f));
            float e = flame ? Mathf.Clamp01(flame.energy / 8f) : 1f;
            return Mathf.Lerp(minRadius, maxRadius, e) * (1f + breathe * Mathf.Sin(time * 2.4f) + 0.5f * breathe * Mathf.Sin(time * 5.3f));
        }

        public float Radius()
        {
            float r = BaseRadius();
            if (pulseT < 0f) return r;
            float big = Mathf.Max(pulseRadius, r);
            if (pulseT < pulseOut) return Mathf.Lerp(r, big, EaseOut(pulseT / pulseOut));
            if (pulseT < pulseOut + pulseHold) return big;
            return Mathf.Lerp(big, r, EaseInOut((pulseT - pulseOut - pulseHold) / pulseBack));
        }

        public void Step(float dt)
        {
            time += dt;
            if (pulseT >= 0f) { pulseT += dt; if (pulseT > pulseOut + pulseHold + pulseBack) pulseT = -1f; }
        }

        void Update()
        {
            if (!externalTime) Step(Application.isPlaying ? Time.deltaTime : 1f / 60f);
            PushGlobals();
        }

        public static void PushGlobals()
        {
            int n = 0; float t = 0f;
            for (int i = 0; i < All.Count && n < 4; i++)
            {
                var m = All[i]; if (!m || !m.isActiveAndEnabled) continue;
                Vector3 p = m.transform.TransformPoint(m.offset);
                Buf[n++] = new Vector4(p.x, p.y, p.z, m.Radius());
                t = Mathf.Max(t, m.time);
            }
            for (int i = n; i < 4; i++) Buf[i] = Vector4.zero;
            Shader.SetGlobalVectorArray(ID_B, Buf);
            Shader.SetGlobalFloat(ID_N, n);
            Shader.SetGlobalFloat(ID_T, t);
        }
    }
}
