using UnityEngine;
using UnityEngine.Video;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BeitSitti
{
    /// <summary>
    /// «امسك الذكرى» — لحظة فشل مقصود (متل That Dragon, Cancer): اللاعب بيحاول يمسك ذكرى ستّي وسراج الصغير
    /// بخيط الصوف الأحمر، الوقت بيبطّأ والألوان بتصمد شوي… بس الخيط بينقطع والغبرة بتاكل كل شي.
    /// نفس الحركة (كبسة مطوّلة) رح ترجع بآخر اللعبة وهالمرة الخيط بيصمد (متل Brothers: الحركة بتتعلّم وبعدين بترجع بمعنى جديد).
    /// شعرة صوف حمرا وحدة بتضل عالأرض = أمل صغير.
    /// </summary>
    [ExecuteAlways]
    public class MemoryHold : MonoBehaviour
    {
        public enum Phase { Memory, DustArrives, Holding, Snapped, Drain, Done }

        [Header("الفيديو")]
        public VideoPlayer video;               // باللعبة الحقيقية
        public float dustAt = 6.4f;             // ثانية بالفيديو لما تبلش الغبرة
        public float videoLength = 11.4f;       // منوقف عالحوش الرمادي الفاضي

        [Header("الخيط والفقاعة (uv)")]
        public Vector2 center = new Vector2(0.47f, 0.52f);
        public Vector2 threadFrom = new Vector2(0.64f, -0.04f);
        public Vector2 threadTo = new Vector2(0.54f, 0.38f);
        public float holdMax = 4.6f;            // مهما مسك اللاعب… الخيط بينقطع
        public float autoContinue = 7f;         // إذا ما عمل شي: الغبرة بتكمّل لحالها

        [Header("حالة (للقراءة)")]
        public Phase phase = Phase.Memory;
        public float videoTime, holdT, phaseT;
        public bool externalTime; public float time;
        public bool holdInput;                  // للمحاكاة / الريندر
        public Renderer target;

        float radius = 1.6f, dust, grey, threadOn, tension, snap = -1f, fray, hint, holdGlow, threadA = 1f;
        Vector4 fiber; float fiberVy;
        float snapU = 0.62f;
        MaterialPropertyBlock mpb;

        public float VideoSpeed { get; private set; } = 1f;

        public void ResetAll()
        {
            phase = Phase.Memory; videoTime = 0; holdT = 0; phaseT = 0; time = 0;
            radius = 1.6f; dust = 0; grey = 0; threadOn = 0; tension = 0; snap = -1f; fray = 0; hint = 0; holdGlow = 0; threadA = 1f;
            fiber = Vector4.zero; fiberVy = 0; VideoSpeed = 1f;
        }

        void SetPhase(Phase p) { phase = p; phaseT = 0; }

        bool InputHeld()
        {
            if (externalTime) return holdInput;
            bool h = holdInput;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) h = true;
            if (Mouse.current != null && Mouse.current.leftButton.isPressed) h = true;
            if (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed) h = true;
#endif
            return h;
        }

        void Rumble(float lo, float hi)
        {
#if ENABLE_INPUT_SYSTEM
            if (!externalTime && Application.isPlaying && Gamepad.current != null) Gamepad.current.SetMotorSpeeds(lo, hi);
#endif
        }

        public void Step(float dt)
        {
            time += dt; phaseT += dt;
            bool held = InputHeld();
            switch (phase)
            {
                case Phase.Memory:
                    VideoSpeed = 1f;
                    if (videoTime >= dustAt) SetPhase(Phase.DustArrives);
                    break;
                case Phase.DustArrives:   // الزمن بيبطّأ… والدعوة تطلع
                    VideoSpeed = Mathf.Lerp(VideoSpeed, 0.22f, 1 - Mathf.Exp(-dt * 4f));
                    radius = Mathf.Lerp(radius, 0.62f, 1 - Mathf.Exp(-dt * 0.9f));
                    dust = Mathf.MoveTowards(dust, 0.7f, dt * 0.5f);
                    hint = Mathf.MoveTowards(hint, 1f, dt * 2f);
                    if (held) { SetPhase(Phase.Holding); snapU = 0.55f + 0.12f * Mathf.PerlinNoise(time, 0.3f); }
                    else if (phaseT > autoContinue) { snap = 0f; SetPhase(Phase.Drain); }
                    break;
                case Phase.Holding:
                    holdT += dt;
                    float k = Mathf.Clamp01(holdT / holdMax);
                    VideoSpeed = Mathf.Lerp(VideoSpeed, 0.05f, 1 - Mathf.Exp(-dt * 6f));   // الوقت شبه واقف
                    threadOn = Mathf.MoveTowards(threadOn, 1f, dt / 0.35f);
                    hint = Mathf.MoveTowards(hint, 0f, dt * 3f);
                    holdGlow = Mathf.MoveTowards(holdGlow, 1f, dt * 2f);
                    float targetR = Mathf.Lerp(0.5f, 0.3f, k * k);
                    radius = Mathf.Lerp(radius, targetR, 1 - Mathf.Exp(-dt * (threadOn < 1 ? 1.5f : 6f)));
                    tension = Mathf.Lerp(0.25f, 1f, k);
                    fray = Mathf.Clamp01((k - 0.55f) / 0.45f);
                    dust = Mathf.MoveTowards(dust, 1f, dt * 0.2f);
                    Rumble(0.05f + 0.25f * k * k, 0.1f * k);
                    if (!held) holdT += dt * 2.5f;                                         // تركت؟ الخيط بيفلت أسرع
                    if (holdT >= holdMax) { snap = 0f; SetPhase(Phase.Snapped); Rumble(0.9f, 1f); }
                    break;
                case Phase.Snapped:      // انقطع… الذكرى بتفلت
                    snap += dt; tension = Mathf.MoveTowards(tension, 0, dt * 3f);
                    holdGlow = Mathf.MoveTowards(holdGlow, 0f, dt * 2f);
                    radius = Mathf.Lerp(radius, 0f, 1 - Mathf.Exp(-dt * 1.6f));
                    VideoSpeed = Mathf.Lerp(VideoSpeed, 1f, 1 - Mathf.Exp(-dt * 2f));
                    if (phaseT > 0.25f) Rumble(0, 0);
                    if (phaseT > 0.35f && fiber.z <= 0)
                        fiber = new Vector4(threadFrom.x + (threadTo.x - threadFrom.x) * snapU, threadFrom.y + (threadTo.y - threadFrom.y) * snapU + 0.06f, 0.01f, 0.4f);
                    if (phaseT > 1.2f) SetPhase(Phase.Drain);
                    break;
                case Phase.Drain:
                    if (snap >= 0) snap += dt;
                    radius = Mathf.Lerp(radius, 0f, 1 - Mathf.Exp(-dt * 1.6f));
                    VideoSpeed = 1f;
                    grey = Mathf.MoveTowards(grey, 1f, dt * 0.35f);
                    dust = Mathf.MoveTowards(dust, 0.45f, dt * 0.2f);
                    hint = Mathf.MoveTowards(hint, 0f, dt * 3f);
                    if (videoTime >= videoLength - 0.05f) SetPhase(Phase.Done);
                    break;
                case Phase.Done: break;
            }
            // شعرة الصوف: بتنزل بهدوء متل ريشة وبتستقر بأسفل الشاشة
            if (fiber.z > 0)
            {
                fiber.z = Mathf.MoveTowards(fiber.z, 1f, dt * 1.5f);
                if (fiber.y > 0.14f) { fiberVy = Mathf.Lerp(fiberVy, -0.06f, dt * 2f); fiber.y += fiberVy * dt; fiber.x += Mathf.Sin(time * 2.2f) * 0.012f * dt; fiber.w += dt * 0.8f; }
            }
            if (phase != Phase.Done) videoTime = Mathf.Min(videoTime + dt * VideoSpeed, videoLength);
            if (video && !externalTime && Application.isPlaying)
            {
                video.playbackSpeed = Mathf.Max(0.01f, VideoSpeed);
                if (phase == Phase.Done && video.isPlaying) video.Pause();
            }
            Push();
        }

        public bool PromptVisible => phase == Phase.DustArrives && phaseT > 0.5f;
        public bool IsHolding => phase == Phase.Holding;

        public void Push()
        {
            if (!target) return;
            mpb ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(mpb);
            mpb.SetVector("_Center", center); mpb.SetFloat("_Radius", radius); mpb.SetFloat("_Dust", dust); mpb.SetFloat("_Grey", grey);
            mpb.SetFloat("_T", time); mpb.SetFloat("_Hold", holdGlow); mpb.SetFloat("_Hint", hint);
            mpb.SetVector("_ThreadA", threadFrom); mpb.SetVector("_ThreadB", threadTo);
            mpb.SetFloat("_ThreadOn", threadOn); mpb.SetFloat("_Tension", tension); mpb.SetFloat("_Snap", snap < 0 ? 0 : Mathf.Max(snap, 0.0001f));
            mpb.SetFloat("_SnapU", snapU); mpb.SetFloat("_Fray", fray); mpb.SetFloat("_ThreadAlpha", threadA); mpb.SetVector("_Fiber", fiber);
            target.SetPropertyBlock(mpb);
        }

        public void SetFrame(Texture tex)
        {
            if (!target) return;
            mpb ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(mpb); mpb.SetTexture("_MainTex", tex); target.SetPropertyBlock(mpb);
        }

        void Update()
        {
            if (externalTime || !Application.isPlaying) return;
            if (video && video.texture) SetFrame(video.texture);
            if (video && video.isPlaying) videoTime = (float)video.time;
            Step(Time.deltaTime);
        }
    }
}
