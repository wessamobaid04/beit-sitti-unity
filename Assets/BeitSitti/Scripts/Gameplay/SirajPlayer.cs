using System.Collections;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// تحكّم شعلة سراج. الإحساس مأخوذ من طريقة Celeste:
    /// coyote time (بتقدر تنط لحظة بعد ما توقع عن الحافة)، jump buffer (إذا ضغطت قبل ما توصل للأرض بشوي)،
    /// نطّة قصيرة إذا تركت الزر بكير، جاذبية أخف بقمة النطّة، و"هوي" إذا ضليت ضاغط وانت نازل.
    /// ما في موت: إذا وقعت بالمي أو تحت العالم، الشعلة بتخفت وبترجع بلطف لآخر قنديل.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class SirajPlayer : MonoBehaviour
    {
        public static SirajPlayer I;

        [Header("مشي")]
        public float moveSpeed = 3.4f;
        public float accel = 22f, airAccel = 9f, turnSpeed = 14f;
        [Header("نطّة")]
        public float jumpHeight = 1.3f;
        public float gravity = -24f;
        public float coyoteTime = 0.12f, jumpBuffer = 0.14f;
        public float doubleJumpHeight = 0.65f, fallMul = 1.35f, maxFall = 16f;
        public static System.Action<Vector3> OnDoubleJump, OnJump;
        int airJumps; float flipT = 1f;
        public int AirJumps => airJumps;
        [Header("أمان")]
        public float killY = -6f;

        [HideInInspector] public float speedMul = 1f, jumpMul = 1f;   // ألواح قمر الدين بتبطّئ
        [HideInInspector] public bool frozen;

        CharacterController cc;
        SirajFlame flame;
        Vector3 vel;
        float lastGrounded = -10f, lastJumpPress = -10f;
        bool jumping, wasGrounded;
        Vector3 checkpoint; Quaternion checkpointRot;
        Transform cam;
        float airTime;

        public bool Grounded => cc.isGrounded;
        public Vector3 Velocity => vel;

        void Awake()
        {
            I = this;
            cc = GetComponent<CharacterController>();
            flame = GetComponentInChildren<SirajFlame>();
            if (flame)
            {   // محور الشقلبة بنص جسم الشعلة
                var r = flame.GetComponentsInChildren<Renderer>();
                float mid = 0.35f;
                if (r.Length > 0) { Bounds b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds); mid = b.center.y - transform.position.y; }
                var piv = new GameObject("FlipPivot").transform;
                piv.SetParent(flame.transform.parent, false); piv.position = transform.position + Vector3.up * mid; piv.rotation = flame.transform.rotation;
                flame.transform.SetParent(piv, true);
                flipPivot = piv;
            }
            SetCheckpoint(transform.position, transform.rotation);
        }

        void Start() { if (Camera.main) cam = Camera.main.transform; }

        public void SetCheckpoint(Vector3 p, Quaternion r) { checkpoint = p; checkpointRot = r; }

        void Update()
        {
            if (frozen) { vel = Vector3.zero; Animate(Vector3.zero); return; }
            float dt = Time.deltaTime;

            // ── اتجاه المشي حسب الكاميرا ──
            Vector2 mv = PlayInput.Move;
            Vector3 fwd = cam ? Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 want = (fwd * mv.y + right * mv.x) * moveSpeed * speedMul;

            bool grounded = cc.isGrounded;
            if (grounded) { lastGrounded = Time.time; if (vel.y < 0) jumping = false; }
            if (PlayInput.JumpDown) lastJumpPress = Time.time;

            Vector3 hv = new Vector3(vel.x, 0, vel.z);
            hv = Vector3.MoveTowards(hv, want, (grounded ? accel : airAccel) * moveSpeed * dt / 3f);
            vel.x = hv.x; vel.z = hv.z;

            // ── نطّة (Space) ونطّة مزدوجة (Space مرة تانية بالهوا). ما في تطويل بالكبسة الطويلة ──
            if (grounded && !jumping) airJumps = 0;
            bool wantJump = Time.time - lastJumpPress <= jumpBuffer;
            if (wantJump && Time.time - lastGrounded <= coyoteTime && !jumping)
            {
                vel.y = Mathf.Sqrt(2f * jumpHeight * jumpMul * -gravity);
                jumping = true; lastJumpPress = -10f; lastGrounded = -10f; airJumps = 0;
                PlayAudio.I?.Play("jump", 0.55f);
                if (flame) flame.brave = 1f;
                OnJump?.Invoke(transform.position);
            }
            else if (PlayInput.JumpDown && !grounded && airJumps < 1 && Time.time - lastGrounded > coyoteTime)
            {
                vel.y = Mathf.Sqrt(2f * doubleJumpHeight * jumpMul * -gravity);
                jumping = true; airJumps++; lastJumpPress = -10f; flipT = 0f;
                PlayAudio.I?.Play("doublejump", 0.6f);
                if (flame) { flame.brave = 1f; flame.happy = 1f; }
                OnDoubleJump?.Invoke(transform.position);
            }

            // ── جاذبية: نزلة أسرع شوي من الطلعة (إحساس أنعم وأوضح) ──
            float g = gravity * (vel.y < 0 ? fallMul : 1f);
            vel.y += g * dt;
            vel.y = Mathf.Max(vel.y, -maxFall);
            if (grounded && vel.y < 0) vel.y = -2f;

            cc.Move(vel * dt);

            // ── وقعة ──
            if (cc.isGrounded && !wasGrounded && airTime > 0.25f) PlayAudio.I?.Play("land", Mathf.Clamp01(airTime) * 0.7f);
            airTime = cc.isGrounded ? 0 : airTime + dt;
            wasGrounded = cc.isGrounded;

            // ── لف الوجه باتجاه المشي ──
            Vector3 face = new Vector3(vel.x, 0, vel.z);
            if (face.sqrMagnitude > 0.05f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face), turnSpeed * dt);

            Animate(face);
            if (transform.position.y < killY) Respawn();
        }

        void Animate(Vector3 face)
        {
            if (!flame) return;
            float sp = face.magnitude / moveSpeed;
            float walkTarget = cc.isGrounded ? Mathf.Clamp01(sp * 1.2f) : 0f;
            flame.walk = Mathf.MoveTowards(flame.walk, walkTarget, Time.deltaTime * 6f);
            flame.happy = Mathf.Lerp(flame.happy, 0.35f + sp * 0.5f, Time.deltaTime * 3f);
            flame.brave = Mathf.Lerp(flame.brave, cc.isGrounded ? 0.2f : 0.8f, Time.deltaTime * 4f);
            // شقلبة لقدّام بالنطّة المزدوجة
            if (flipT < 1f)
            {
                flipT = Mathf.Min(1f, flipT + Time.deltaTime / 0.42f);
                float e = 1f - (1f - flipT) * (1f - flipT);
                if (flipPivot) flipPivot.localRotation = Quaternion.Euler(e * 360f, 0, 0);
            }
            else if (flipPivot && flipPivot.localRotation != Quaternion.identity) flipPivot.localRotation = Quaternion.identity;
        }
        Transform flipPivot;

        /// ضربة لطيفة (نواية، غصن): بتدفشه لورا وبتخلي الشعلة تخاف شوي — بدون موت
        public void Knock(Vector3 from, float force = 5f)
        {
            Vector3 d = transform.position - from; d.y = 0;
            if (d.sqrMagnitude < 0.001f) d = -transform.forward;
            d = d.normalized * force; vel.x = d.x; vel.z = d.z; vel.y = Mathf.Max(vel.y, 4.5f);
            jumping = true;
            if (flame) flame.scared = 1f;
            PlayAudio.I?.Play("bonk", 0.8f);
            StartCoroutine(CalmDown());
        }
        IEnumerator CalmDown() { yield return new WaitForSeconds(0.9f); if (flame) flame.scared = 0f; }

        public void Respawn() { if (!respawning) StartCoroutine(RespawnRoutine()); }
        bool respawning;

        IEnumerator RespawnRoutine()
        {
            respawning = true; frozen = true;
            PlayAudio.I?.Play("splash", 0.8f);
            if (flame) { flame.scared = 1f; }
            yield return ScreenFader.FadeTo(1f, 0.45f, new Color(0.08f, 0.05f, 0.03f));
            cc.enabled = false; transform.SetPositionAndRotation(checkpoint, checkpointRot); cc.enabled = true;
            vel = Vector3.zero;
            if (flame) { flame.scared = 0f; flame.happy = 1f; }
            PlayCamera.I?.SnapBehind();
            yield return ScreenFader.FadeTo(0f, 0.5f, new Color(0.08f, 0.05f, 0.03f));
            PlayAudio.I?.Play("respawn", 0.6f);
            frozen = false; respawning = false;
        }

    }
}
