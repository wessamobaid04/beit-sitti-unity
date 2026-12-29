using UnityEngine;

namespace BeitSitti
{
    /// <summary>
    /// "مخ" شعلة سراج: بيحوّل المزاج (شجاع/حزين/خايف/مبسوط) والطاقة (0..8 قطب)
    /// لحركة الجسم بالشيدر، التنفّس، الرمش، الحواجب، التم، الإيدين، الضو، الشرار، والشال.
    /// ملفات الأنيميشن (Animator) بتحرّك الأرقام العامة فوق، وهاد السكربت بينفّذها بنعومة.
    /// </summary>
    [ExecuteAlways]
    public class SirajFlame : MonoBehaviour
    {
        [Header("المزاج (0..1) — بيتحرّكوا من الأنيميشن")]
        [Range(0, 1)] public float brave;
        [Range(0, 1)] public float sad;
        [Range(0, 1)] public float scared;
        [Range(0, 1)] public float happy;
        [Tooltip("الطاقة = عدد القطب المضوّية بالشال (بدل HUD)")]
        [Range(0, 8)] public float energy = 8;
        [Range(-1, 1)] public float lookX, lookY;
        [Range(0, 1)] public float blinkOverride;
        public bool autoBlink = true;
        [Tooltip("قاعد على طرف (البحرة بالقائمة): الإجرين بيتدلّوا وبيهزّوا")]
        [Range(0, 1)] public float sit;
        public float swingSpeed = 0.75f;   // هزّة بالثانية

        [Header("References")]
        public Renderer body;
        public Renderer shell;
        public Transform model, eyeL, eyeR, browL, browR, handL, handR, footL, footR;
        public SkinnedMeshRenderer mouth;
        public Renderer[] stitches = new Renderer[8];
        public Light flameLight;
        public ParticleSystem embers;
        public SirajScarfTail scarf;

        [Header("Look")]
        public Color stitchOn = new Color(3.4f, 1.9f, 0.55f);
        public Color stitchOff = new Color(0.02f, 0.01f, 0f);
        public float baseLight = 1.6f;
        public Vector3 faceForward = Vector3.forward;   // باتجاه الوجه (فضاء الموديل)

        [Header("Time")]
        public bool externalTime;                       // لما الريندر بيتحكّم بالوقت
        public float simTime;

        // وضعيات الراحة (بتنحفظ من الـ builder)
        [SerializeField, HideInInspector] Vector3 rModelScale = Vector3.one;
        [SerializeField, HideInInspector] Vector3 rEyeL, rEyeR, rBrowL, rBrowR, rHandL, rHandR, rFootL, rFootR;
        [SerializeField, HideInInspector] Quaternion rBrowLRot = Quaternion.identity, rBrowRRot = Quaternion.identity;
        [SerializeField, HideInInspector] float browSignL = 1, browSignR = 1;
        [SerializeField, HideInInspector] int smileIdx = -1, frownIdx = -1, openIdx = -1;
        [SerializeField, HideInInspector] bool rested;

        float nextBlink = 1.7f, blinkStart = -10f, swingPhase;
        [System.NonSerialized] public float walk;          // 0 واقف … 1 ماشي بأقصى سرعة (من SirajPlayer)
        float walkPhase; Vector3 rModelPos; bool modelRestCaptured;   // الموديل بيرجع لمكانه لما يوقف
        MaterialPropertyBlock mpb;

        static readonly int ID_Time = Shader.PropertyToID("_FlameTime");
        static readonly int ID_Bend = Shader.PropertyToID("_Bend"), ID_Stretch = Shader.PropertyToID("_Stretch"),
            ID_Shake = Shader.PropertyToID("_Shake"), ID_Heat = Shader.PropertyToID("_Heat"),
            ID_Int = Shader.PropertyToID("_Intensity"), ID_WA = Shader.PropertyToID("_WobbleAmp"),
            ID_WS = Shader.PropertyToID("_WobbleSpeed"), ID_Emis = Shader.PropertyToID("_EmissionColor");

        public void CaptureRest()
        {
            rModelScale = model.localScale;
            rEyeL = eyeL.localPosition; rEyeR = eyeR.localPosition;
            rBrowL = browL.localPosition; rBrowR = browR.localPosition;
            rBrowLRot = browL.localRotation; rBrowRRot = browR.localRotation;
            rHandL = handL.localPosition; rHandR = handR.localPosition;
            rFootL = footL.localPosition; rFootR = footR.localPosition;
            browSignL = InnerUpSign(rBrowL); browSignR = InnerUpSign(rBrowR);
            var m = mouth.sharedMesh;
            smileIdx = m.GetBlendShapeIndex("Smile"); frownIdx = m.GetBlendShapeIndex("Frown"); openIdx = m.GetBlendShapeIndex("Open");
            if (smileIdx < 0) for (int i = 0; i < m.blendShapeCount; i++)
                {
                    string n = m.GetBlendShapeName(i);
                    if (n.EndsWith("Smile")) smileIdx = i; else if (n.EndsWith("Frown")) frownIdx = i; else if (n.EndsWith("Open")) openIdx = i;
                }
            rested = true;
        }

        // زاوية موجبة = الطرف الداخلي (لجهة النص) بيطلع لفوق
        float InnerUpSign(Vector3 browPos)
        {
            Vector3 side = Vector3.Cross(Vector3.up, faceForward).normalized;
            float sx = Mathf.Sign(Vector3.Dot(browPos, side));
            Vector3 inner = -side * sx;
            Vector3 r = Quaternion.AngleAxis(10f, faceForward) * inner;
            return r.y > 0 ? 1f : -1f;
        }

        void Update()
        {
            if (externalTime) return;
            float dt = Application.isPlaying ? Time.deltaTime : 1f / 60f;
            Tick(dt);
        }

        static float S(float x) => x * x * (3f - 2f * x);

        public void Tick(float dt)
        {
            if (!rested || !body) return;
            simTime += dt;
            float t = simTime;
            Shader.SetGlobalFloat(ID_Time, t);
            float e01 = Mathf.Clamp01(energy / 8f);

            // ---- جسم النار ----
            mpb ??= new MaterialPropertyBlock();
            float inten = (1f + 0.22f * brave - 0.3f * sad + 0.1f * happy + 0.05f * scared) * Mathf.Lerp(0.6f, 1f, e01);
            float heat = 0.12f * brave - 0.3f * sad + 0.06f * happy + 0.1f * scared;
            float wa = 0.012f * (1f + 0.7f * scared + 0.35f * happy - 0.45f * sad);
            float ws = 2f * (1f + 1.3f * scared - 0.45f * sad + 0.35f * brave + 0.3f * happy);
            foreach (var r in new[] { body, shell })
            {
                if (!r) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetFloat(ID_Bend, sad);
                mpb.SetFloat(ID_Stretch, brave + 0.25f * happy - 0.25f * scared);
                mpb.SetFloat(ID_Shake, scared);
                mpb.SetFloat(ID_Heat, heat);
                mpb.SetFloat(ID_Int, inten * (r == shell ? (1.1f + 0.4f * scared) : 1f));
                mpb.SetFloat(ID_WA, wa * (r == shell ? 1.25f : 1f));
                mpb.SetFloat(ID_WS, ws);
                r.SetPropertyBlock(mpb);
            }

            // ---- تنفّس (squash & stretch بيحافظ عالحجم) ----
            float bf = 0.42f * (1f - 0.35f * sad + 0.9f * scared + 0.3f * happy);
            float ba = 0.022f * (1f - 0.45f * sad + 0.2f * brave);
            float sy = 1f + ba * Mathf.Sin(t * Mathf.PI * 2f * bf);
            float size = 1f + 0.04f * brave - 0.07f * sad - 0.05f * scared;
            model.localScale = Vector3.Scale(rModelScale, new Vector3(1f / Mathf.Sqrt(sy), sy, 1f / Mathf.Sqrt(sy)) * size);

            // ---- رمش ----
            float blink = blinkOverride;
            if (autoBlink)
            {
                if (t >= nextBlink) { blinkStart = t; nextBlink = t + Random.Range(2.2f, 4.8f) * (scared > 0.5f ? 0.5f : 1f); }
                float bt = (t - blinkStart) / 0.17f;
                if (bt >= 0f && bt <= 1f) blink = Mathf.Max(blink, 1f - Mathf.Abs(bt * 2f - 1f));
            }
            float open = 1f - 0.3f * sad + 0.18f * scared - 0.12f * brave;
            float eyeY = Mathf.Lerp(open, 0.08f, S(Mathf.Clamp01(blink)));
            float eyeX = 1f + 0.08f * scared;
            Vector3 side = Vector3.Cross(Vector3.up, faceForward).normalized;
            float jit = scared * 0.0012f * Mathf.Sin(t * 53f);
            Vector3 look = side * (lookX * 0.0055f + jit) + Vector3.up * ((lookY - 0.5f * sad) * 0.004f);
            eyeL.localPosition = rEyeL + look; eyeR.localPosition = rEyeR + look;
            eyeL.localScale = eyeR.localScale = new Vector3(eyeX, eyeY, 1f);

            // ---- حواجب ----
            float inner = 24f * sad + 14f * scared - 20f * brave + 4f * happy;
            float lift = 0.0055f * scared + 0.003f * happy - 0.0015f * brave - 0.001f * sad;
            browL.localRotation = Quaternion.AngleAxis(inner * browSignL, faceForward) * rBrowLRot;
            browR.localRotation = Quaternion.AngleAxis(inner * browSignR, faceForward) * rBrowRRot;
            browL.localPosition = rBrowL + Vector3.up * lift; browR.localPosition = rBrowR + Vector3.up * lift;

            // ---- التم ----
            if (mouth)
            {
                float sm = Mathf.Clamp01(happy + 0.5f * brave) * (1f - scared);
                if (smileIdx >= 0) mouth.SetBlendShapeWeight(smileIdx, 100f * sm);
                if (frownIdx >= 0) mouth.SetBlendShapeWeight(frownIdx, 100f * sad * (1f - 0.5f * scared));
                if (openIdx >= 0) mouth.SetBlendShapeWeight(openIdx, 100f * Mathf.Clamp01(scared + 0.15f * happy * (0.5f + 0.5f * Mathf.Sin(t * 9f))));
            }

            // ---- إيدين ورجلين جمر عايمين ----
            Vector3 fwd = faceForward;
            Vector3 Hand(Vector3 rest, float ph)
            {
                float sx = Mathf.Sign(Vector3.Dot(rest, side));
                Vector3 pos = rest + Vector3.up * (0.008f * Mathf.Sin(t * 3.4f + ph));
                pos += side * sx * (0.02f * brave - 0.015f * sad - 0.06f * scared) + Vector3.up * (0.03f * brave - 0.05f * sad + 0.05f * scared);
                pos += fwd * (0.05f * scared + 0.01f * brave);
                pos += Vector3.up * happy * 0.02f * Mathf.Abs(Mathf.Sin(t * 6f + ph));
                pos += (side * Mathf.Sin(t * 37f + ph) + Vector3.up * Mathf.Cos(t * 31f + ph)) * 0.003f * scared;
                return pos;
            }
            handL.localPosition = Hand(rHandL, 0f); handR.localPosition = Hand(rHandR, 1.9f);
            footL.localPosition = rFootL + Vector3.up * (0.004f * Mathf.Sin(t * 3.4f + 0.7f) - 0.008f * sad);
            footR.localPosition = rFootR + Vector3.up * (0.004f * Mathf.Sin(t * 3.4f + 2.6f) - 0.008f * sad);
            // ---- مشي: كل إجر بتطلع لقدّام وهي مرفوعة، وبترجع لورا عالأرض، والإيدين بيتأرجحوا عكسها ----
            float wk = S(Mathf.Clamp01(walk));
            if (wk > 0.001f)
            {
                if (!modelRestCaptured) { rModelPos = model.localPosition; modelRestCaptured = true; }
                walkPhase += dt * Mathf.Lerp(6f, 12f, Mathf.Clamp01(walk));
                Vector3 Step(Vector3 rest, float ph)
                {
                    float sw = Mathf.Sin(walkPhase + ph), lift = Mathf.Max(0f, Mathf.Cos(walkPhase + ph));
                    return rest + (fwd * (0.042f * sw) + Vector3.up * (0.034f * lift)) * wk;
                }
                footL.localPosition = Vector3.Lerp(footL.localPosition, Step(rFootL, 0f), wk);
                footR.localPosition = Vector3.Lerp(footR.localPosition, Step(rFootR, Mathf.PI), wk);
                handL.localPosition += fwd * (-0.028f * Mathf.Sin(walkPhase) * wk);
                handR.localPosition += fwd * (0.028f * Mathf.Sin(walkPhase) * wk);
                // نطّة زغيرة مع كل خطوة (مرتين بالدورة)
                model.localPosition = rModelPos + Vector3.up * (0.014f * Mathf.Abs(Mathf.Sin(walkPhase)) * wk);
            }
            else if (modelRestCaptured) { model.localPosition = rModelPos; modelRestCaptured = false; }

            if (sit > 0f)
            {
                // الإجرين بيتدلّوا قدّام طرف القعدة وبيهزّوا وحدة ورا التانية
                swingPhase += dt * swingSpeed * Mathf.PI * 2f;
                float amp = Mathf.Deg2Rad * (32f * (1f - 0.5f * sad) + 8f * happy);
                Vector3 Swing(Vector3 rest, float sgn)
                {
                    Vector3 piv = rest + fwd * 0.09f + Vector3.up * 0.05f;
                    float a = amp * sgn * Mathf.Sin(swingPhase);
                    return piv + (-Vector3.up * Mathf.Cos(a) + fwd * Mathf.Sin(a)) * 0.045f;
                }
                float k = S(Mathf.Clamp01(sit));
                footL.localPosition = Vector3.Lerp(footL.localPosition, Swing(rFootL, 1f), k);
                footR.localPosition = Vector3.Lerp(footR.localPosition, Swing(rFootR, -1f), k);
            }

            // ---- الضو ----
            if (flameLight)
            {
                float fl = 0.86f + 0.14f * Mathf.PerlinNoise(t * 7.3f, 0.37f) + 0.06f * Mathf.PerlinNoise(t * 19f, 4.1f);
                fl *= 1f + 0.25f * scared * Mathf.Sin(t * 29f);
                flameLight.intensity = baseLight * inten * fl;
                flameLight.color = Color.Lerp(new Color(1f, 0.6f, 0.26f), new Color(1f, 0.45f, 0.18f), sad);
            }

            // ---- الشرار ----
            if (embers)
            {
                var em = embers.emission;
                em.rateOverTime = (5f + 10f * brave + 18f * scared + 6f * happy) * (0.25f + 0.75f * e01) * (1f - 0.6f * sad);
            }

            // ---- القطب الـ 8 = الطاقة ----
            for (int i = 0; i < stitches.Length; i++)
            {
                var r = stitches[i]; if (!r) continue;
                float lit = Mathf.Clamp01(energy - i);
                bool last = energy - i > 0f && energy - i <= 1.001f;
                float pulse = 1f + (last ? 0.35f : 0.12f) * Mathf.Sin(t * (last ? 5f : 2.2f) + i * 0.8f);
                r.GetPropertyBlock(mpb);
                mpb.SetColor(ID_Emis, Color.Lerp(stitchOff, stitchOn * pulse, S(lit)));
                r.SetPropertyBlock(mpb);
            }

            if (scarf) scarf.Step(dt);
        }
    }
}
