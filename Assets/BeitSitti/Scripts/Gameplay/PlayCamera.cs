using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// كاميرا بتلحق سراج من ورا وبتدور حوله بالماوس/الذراع اليمين.
    /// إذا ما حرّكت الكاميرا وكنت عم تمشي، بترجع لحالها شوي شوي لورا ظهره.
    /// بتقرّب إذا في حيط بينها وبين سراج حتى ما تنحجب الشعلة.
    /// </summary>
    public class PlayCamera : MonoBehaviour
    {
        public static PlayCamera I;
        public Transform target;
        public float distance = 3.4f, height = 0.45f, pitchMin = -15f, pitchMax = 65f;
        public float yaw, pitch = 16f, follow = 10f, recenterDelay = 1.6f, recenterSpeed = 1.6f;
        public LayerMask collide = ~0;

        Vector3 focus; float lastLook = -10f;
        [HideInInspector] public Transform overrideShot;   // لقطة سينمائية (الدخول بالليمونة)
        public float overrideBlend;

        void Awake() { I = this; }

        void Start()
        {
            if (target) { focus = target.position; SnapBehind(); }
        }

        public void SnapBehind()
        {
            if (!target) return;
            yaw = target.eulerAngles.y; focus = target.position + Vector3.up * height;
            Place(1f);
        }

        void LateUpdate()
        {
            if (!target) return;
            if (PlayInput.ClickDown && Cursor.lockState != CursorLockMode.Locked && !PlayHUD.Paused) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

            Vector2 look = PlayInput.Look;
            if (look.sqrMagnitude > 0.0001f) lastLook = Time.time;
            yaw += look.x; pitch = Mathf.Clamp(pitch - look.y, pitchMin, pitchMax);

            var p = SirajPlayer.I;
            if (p && Time.time - lastLook > recenterDelay)
            {
                Vector3 v = p.Velocity; v.y = 0;
                // ما منرجّع الكاميرا إذا سراج ماشي باتجاهها (كبست لورا) أو عالجنب تقريباً:
                // هاد كان سبب اللفّة حوالين حاله، لأن الكاميرا كانت تلف فيتقلب معنى "لورا".
                Vector3 camFwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                bool movingAway = v.sqrMagnitude > 1f && Vector3.Dot(v.normalized, camFwd) > 0.25f;
                if (movingAway)
                {
                    float targetYaw = Quaternion.LookRotation(v).eulerAngles.y;
                    yaw = Mathf.LerpAngle(yaw, targetYaw, recenterSpeed * Time.deltaTime);
                }
            }
            Place(follow * Time.deltaTime);
        }

        void Place(float t)
        {
            Vector3 want = target.position + Vector3.up * height;
            focus = Vector3.Lerp(focus, want, Mathf.Clamp01(t));
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
            Vector3 back = rot * Vector3.back;
            float d = distance;
            if (Physics.SphereCast(focus, 0.15f, back, out var hit, distance, collide, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(target)) d = Mathf.Max(0.6f, hit.distance - 0.05f);
            Vector3 pos = focus + back * d;
            Quaternion look = Quaternion.LookRotation(focus - pos);

            if (overrideShot && overrideBlend > 0)
            {
                pos = Vector3.Lerp(pos, overrideShot.position, overrideBlend);
                look = Quaternion.Slerp(look, overrideShot.rotation, overrideBlend);
            }
            transform.SetPositionAndRotation(pos, look);
        }
    }
}
