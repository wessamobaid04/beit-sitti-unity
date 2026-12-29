using UnityEngine;

namespace BeitSitti
{
    /// <summary>
    /// أول لغز بالحوش: "ضوّي يا سراج… شوف شو مخبّى"
    /// نبضة الضو (E) →
    ///   1) خطوات ستّي (شحاطة + رأس العكازة) بتشتعل وحدة ورا التانية من الليوان لعند الليمونة (breadcrumbs متحرّكة)
    ///   2) الياسمين بيفتّح ورا الموجة (ورق + براعم زهرية بتفتح بيضا)
    ///   3) الياسمين يلي فتّح بيضل ملوّن (جزيرة ذكرى رجعت) — متل GRIS: يلي بيرجع ما بيروح
    /// </summary>
    [ExecuteAlways]
    public class MemoryReveal : MonoBehaviour
    {
        public MemoryLight sirajLight;
        public MemoryLight jasmineLight;          // جزيرة لون دايمة بعد ما يفتّح الياسمين
        public Transform jasmineCenter;
        public ParticleSystem motes;               // ذرّات دهب بتطلع من كل خطوة لما تشتعل
        public Vector3[] stepPoints = new Vector3[0];
        public float[] stepS = new float[0];

        [Header("التوقيت")]
        public float trailDelay = 0.55f;           // بعد النبضة
        public float trailSeconds = 3.4f;          // الطريق كلّو
        public float waveSpeed = 6.5f;             // نفس سرعة موجة اللون تقريباً
        public float jasmineRadius = 2.6f;

        [Header("وقت خارجي (للريندر)")]
        public bool externalTime;
        public float now;

        float pulseAt = -1f, lastHead = -1f, presence;
        static readonly int ID_Now = Shader.PropertyToID("_BloomNow"), ID_Start = Shader.PropertyToID("_BloomStart"),
            ID_Speed = Shader.PropertyToID("_BloomSpeed"), ID_Org = Shader.PropertyToID("_BloomOrigin"),
            ID_Head = Shader.PropertyToID("_TrailHead"), ID_Sec = Shader.PropertyToID("_TrailSeconds"),
            ID_TT = Shader.PropertyToID("_TrailTime"), ID_Fade = Shader.PropertyToID("_TrailFade");

        void OnEnable() { ResetReveal(); }

        public void ResetReveal()
        {
            pulseAt = -1f; lastHead = -1f; presence = 0f;
            Shader.SetGlobalFloat(ID_Start, 1e6f);
            Shader.SetGlobalFloat(ID_Head, -1f);
            Shader.SetGlobalFloat(ID_Fade, 1f);
            if (jasmineLight) jasmineLight.presence = 0f;
        }

        /// <summary>سراج عمل نبضة ضو</summary>
        public void Trigger()
        {
            pulseAt = now;
            Vector3 o = sirajLight ? sirajLight.transform.TransformPoint(sirajLight.offset) : transform.position;
            Shader.SetGlobalVector(ID_Org, o);
            Shader.SetGlobalFloat(ID_Start, now + 0.12f);
            Shader.SetGlobalFloat(ID_Speed, waveSpeed);
            if (sirajLight) sirajLight.Pulse();
        }

        public void Tick(float dt)
        {
            now += dt;
            Shader.SetGlobalFloat(ID_Now, now);
            Shader.SetGlobalFloat(ID_TT, now);
            Shader.SetGlobalFloat(ID_Sec, trailSeconds);
            if (pulseAt < 0f) { Shader.SetGlobalFloat(ID_Head, -1f); return; }
            float since = now - pulseAt;
            float head = (since - trailDelay) / trailSeconds;
            Shader.SetGlobalFloat(ID_Head, head);

            // ذرّات دهب عند كل خطوة لحظة اشتعالها
            if (motes)
            {
                for (int i = 0; i < stepPoints.Length; i++)
                    if (stepS[i] > lastHead && stepS[i] <= head)
                    {
                        var ep = new ParticleSystem.EmitParams { position = stepPoints[i] + Vector3.up * 0.01f, applyShapeToPosition = true };
                        motes.Emit(ep, 5);
                    }
            }
            lastHead = head;

            // الياسمين: بعد ما توصلو الموجة وبيفتّح، بيضل ملوّن
            if (jasmineLight && jasmineCenter && sirajLight)
            {
                float arrive = Vector3.Distance(jasmineCenter.position, sirajLight.transform.position) / waveSpeed + 0.9f;
                float target = since > arrive ? 1f : 0f;
                presence = Mathf.MoveTowards(presence, target, dt / 2.2f);
                jasmineLight.presence = presence * presence * (3f - 2f * presence);
                jasmineLight.fixedRadius = jasmineRadius;
            }
        }

        void Update()
        {
            if (!externalTime) Tick(Application.isPlaying ? Time.deltaTime : 0f);
        }
    }
}
