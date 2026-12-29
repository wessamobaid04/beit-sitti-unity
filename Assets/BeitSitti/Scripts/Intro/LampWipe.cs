using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BeitSitti
{
    /// <summary>
    /// مشهد السراج بالليل (المقدّمة): اللاعب بيمسح غبرة السنين عن السراج بطرف شال ستّي الأحمر،
    /// ولما يلمع، بيضغط E ليلمس الفتيل → الشعلة بتولع (نفس لفّة شعلة سراج) → الألوان بترجع للّيوان.
    /// - المسح: نقاط بفضاء السراج بتنبعت للشيدر LampDust (بدون RenderTexture، ما بيتأثّر بالـ UV).
    /// - التقدّم: نسبة نقاط العيّنة (الجهة يلي شايفها اللاعب) يلي انمسحت → 72% = نظيف (أسلوب PowerWash).
    /// - التلميح: إذا وقف اللاعب 4 ثواني، الغبرة بتلمع وين لسّا في وسخ.
    /// </summary>
    [ExecuteAlways]
    public class LampWipe : MonoBehaviour
    {
        public Transform lampRoot;
        public Camera cam;
        public Collider[] hitColliders;
        public Vector3[] samplesLocal = new Vector3[0];
        public float brush = 0.028f;
        public float cleanAt = 0.72f;

        [Header("ردّ الفعل")]
        public ParticleSystem puff;
        public Transform cloth;            // كمشة الشال الأحمر
        public LineRenderer clothTail;     // طرف الشال طالع لإيد سراج (برّا الكادر)
        public MemoryLight colourIsland;   // الألوان بترجع للسراج مع المسح
        public Transform flame;            // شعلة السراج (نفس شكل سراج بدون وجه)
        public Light flameLight;
        public Transform wickTip;

        [Header("الحالة")]
        [Range(0, 1)] public float progress;
        public bool clean, lit;
        public bool interactive = true;
        public bool externalTime; public float time;

        readonly List<Vector4> pts = new List<Vector4>();
        bool[] wiped;
        float clearT = -1f, litT = -1f, idle;
        Vector3 lastLocal = Vector3.one * 999f;
        static readonly Vector4[] Buf = new Vector4[200];
        static readonly int ID_P = Shader.PropertyToID("_WipePts"), ID_C = Shader.PropertyToID("_WipeCount"),
            ID_Clear = Shader.PropertyToID("_WipeClear"), ID_W2L = Shader.PropertyToID("_WipeW2L"),
            ID_Hint = Shader.PropertyToID("_WipeHint"), ID_T = Shader.PropertyToID("_WipeTime"),
            ID_WP = Shader.PropertyToID("_WipeWarmPos"), ID_WC = Shader.PropertyToID("_WipeWarmCol"),
            ID_FT = Shader.PropertyToID("_FlameTime");

        public void ResetLamp()
        {
            pts.Clear(); wiped = new bool[samplesLocal.Length]; progress = 0; clean = lit = false;
            clearT = litT = -1f; idle = 0; lastLocal = Vector3.one * 999f;
            if (flame) flame.localScale = Vector3.zero;
            if (flameLight) flameLight.intensity = 0;
            if (colourIsland) { colourIsland.presence = 0; }
            if (cloth) cloth.gameObject.SetActive(false);
            if (clothTail) clothTail.enabled = false;
            Push();
        }

        void OnEnable() { if (wiped == null || wiped.Length != samplesLocal.Length) ResetLamp(); }

        /// <summary>مسحة بنقطة على سطح السراج (من الماوس أو من الريندر)</summary>
        public void WipeAt(Vector3 worldPoint, Vector3 worldNormal)
        {
            if (clean) return;
            idle = 0;
            Vector3 lp = lampRoot.InverseTransformPoint(worldPoint);
            if (cloth)
            {
                cloth.gameObject.SetActive(true);
                cloth.position = Vector3.Lerp(cloth.position, worldPoint + worldNormal * 0.012f, 0.6f);
                cloth.rotation = Quaternion.LookRotation(-worldNormal, Vector3.up) * Quaternion.Euler(0, 0, Mathf.Sin(time * 14f) * 12f);
            }
            if ((lp - lastLocal).magnitude < brush * 0.42f || pts.Count >= 200) return;
            lastLocal = lp;
            pts.Add(new Vector4(lp.x, lp.y, lp.z, brush));
            if (puff)
            {
                var ep = new ParticleSystem.EmitParams { position = worldPoint + worldNormal * 0.006f, velocity = worldNormal * 0.03f + Random.insideUnitSphere * 0.02f, applyShapeToPosition = true };
                puff.Emit(ep, 3);
            }
            int done = 0;
            for (int i = 0; i < samplesLocal.Length; i++)
            {
                if (!wiped[i] && (samplesLocal[i] - lp).magnitude < brush * 0.85f) wiped[i] = true;
                if (wiped[i]) done++;
            }
            progress = samplesLocal.Length > 0 ? done / (float)samplesLocal.Length : 0;
            if (progress >= cleanAt) Finish();
        }

        public void ReleaseCloth() { if (cloth) cloth.gameObject.SetActive(false); if (clothTail) clothTail.enabled = false; }

        public bool setPresentGrey;        // بمشهد الليل: الحاضر رمادي
        public float litIntensity = 0.75f;  // شدة ضو الشعلة بعد ما تولع

        public void Finish()
        {
            if (clean) return;
            clean = true; clearT = 0f;
            if (puff) { var ep = new ParticleSystem.EmitParams { applyShapeToPosition = true }; for (int i = 0; i < 12; i++) { ep.position = lampRoot.TransformPoint(samplesLocal[Random.Range(0, samplesLocal.Length)]); ep.velocity = Random.onUnitSphere * 0.05f + Vector3.up * 0.03f; puff.Emit(ep, 4); } }
        }

        /// <summary>سراج بيلمس الفتيل</summary>
        public void Ignite() { if (clean && !lit) { lit = true; litT = 0f; ReleaseCloth(); } }

        static float EaseOutBack(float x) { x = Mathf.Clamp01(x); const float c1 = 1.70158f, c3 = c1 + 1; float y = x - 1; return 1 + c3 * y * y * y + c1 * y * y; }

        public void Step(float dt)
        {
            time += dt; idle += dt;
            if (clearT >= 0f) clearT += dt;
            if (litT >= 0f) litT += dt;
            Shader.SetGlobalFloat(ID_FT, time);
            if (colourIsland)
            {
                float target = lit ? 1f : (clean ? 0.32f : 0.24f * Mathf.Sqrt(progress));
                colourIsland.presence = Mathf.MoveTowards(colourIsland.presence, target, dt * (lit ? 0.55f : 0.8f));
                colourIsland.fixedRadius = lit ? Mathf.Lerp(0.5f, 4.2f, Mathf.SmoothStep(0, 1, litT / 2.4f)) : 1.2f;
            }
            if (lit && flame)
            {
                float s = EaseOutBack(litT / 0.9f);
                flame.localScale = Vector3.one * Mathf.Max(0, s);
                if (flameLight) flameLight.intensity = litIntensity * Mathf.Clamp01(litT / 0.7f) * (0.9f + 0.1f * Mathf.PerlinNoise(time * 8f, 0.3f));
            }
            if (clothTail && cloth && cam && cloth.gameObject.activeSelf)
            {
                clothTail.enabled = true;
                Vector3 hand = cam.transform.position + cam.transform.forward * 0.3f - cam.transform.up * 0.22f + cam.transform.right * 0.2f;
                for (int i = 0; i < clothTail.positionCount; i++)
                {
                    float u = i / (float)(clothTail.positionCount - 1);
                    Vector3 p = Vector3.Lerp(cloth.position, hand, u) + Vector3.down * Mathf.Sin(u * Mathf.PI) * 0.03f
                              + cam.transform.right * Mathf.Sin(u * 7f + time * 6f) * 0.004f;
                    clothTail.SetPosition(i, p);
                }
            }
            Push();
        }

        void Push()
        {
            if (setPresentGrey) Shader.SetGlobalFloat("_MemGrey", 1f);
            int n = Mathf.Min(pts.Count, 200);
            for (int i = 0; i < 200; i++) Buf[i] = i < n ? pts[i] : Vector4.zero;
            Shader.SetGlobalVectorArray(ID_P, Buf);
            Shader.SetGlobalFloat(ID_C, n);
            Shader.SetGlobalFloat(ID_Clear, clearT < 0 ? 0 : Mathf.SmoothStep(0, 1, clearT / 0.9f));
            Shader.SetGlobalFloat(ID_Hint, !clean && idle > 4f ? Mathf.Clamp01((idle - 4f) / 0.8f) : 0f);
            Shader.SetGlobalFloat(ID_T, time);
            if (lampRoot) Shader.SetGlobalMatrix(ID_W2L, lampRoot.worldToLocalMatrix);
            if (wickTip) Shader.SetGlobalVector(ID_WP, wickTip.position);
            Shader.SetGlobalColor(ID_WC, flameLight ? flameLight.color * flameLight.intensity * 0.4f : Color.black);
        }

        void Update()
        {
            if (externalTime) return;
            float dt = Application.isPlaying ? Time.deltaTime : 1f / 60f;
#if ENABLE_INPUT_SYSTEM
            if (Application.isPlaying && interactive && cam && Mouse.current != null)
            {
                if (Mouse.current.leftButton.isPressed)
                {
                    var ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
                    foreach (var c in hitColliders)
                        if (c && c.Raycast(ray, out var hit, 5f)) { WipeAt(hit.point, hit.normal); break; }
                }
                else ReleaseCloth();
                if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) Ignite();
            }
#endif
            Step(dt);
        }
    }
}
