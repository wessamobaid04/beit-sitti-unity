// القائمة الرئيسية الجديدة: حوش مشمس مرسوم (باراللاكس بالعمق) + سراج الشعلة قاعد عالبحرة وعم يهز إجريه.
// «ابدأ الحكاية» ← سراج بينط وبيطير لجوّا الكتاب، الكتاب بيضوي، الكاميرا بتغطس فيه، وضو دهبي بيعبّي الشاشة.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BeitSitti
{
    public class MainMenuCourtyard : MonoBehaviour
    {
        [Header("Scene")]
        public Camera cam;
        public Material paintMat;
        public float quadDist = 10f;
        public Vector2 quadSize = new Vector2(9.527f, 5.359f);
        public float focus = 0.3f;
        public Vector2 maxOffset = new Vector2(0.006f, 0.0035f);

        [Header("Siraj")]
        public SirajFlame siraj;
        public Transform sirajRoot;
        public Vector3 sirajBase;          // مكان القعدة
        public float sirajDepthZ = 6f;
        public float seatDepth = 0.46f;    // قيمة العمق باللوحة عند مكان القعدة
        public Transform halo, pool, bookFlash;

        [Header("Book")]
        public Vector2 bookUV = new Vector2(0.19f, 0.18f);

        [Header("UI")]
        public CanvasGroup ui;
        public RectTransform title;
        public MenuButton[] buttons;
        public Image fade;
        public ParticleSystem motes;

        [Header("Flow")]
        public string nextScene = "06_Intro_Video";
        public string fallbackScene = "05_Intro_Door";
        public bool externalTime;
        public float time;

        public int hover = -1;
        public float startAt = -1f, quitAt = -1f;
        public Vector2 pointer;            // -1..1 (بيتحدّث من الماوس، أو من الريندر)
        Vector2 off;
        float[] hov = new float[4];
        int choice; bool hasSave; MenuOverlay overlay; int pressIdx = 0;
        bool loaded;
        static readonly int ID_T = Shader.PropertyToID("_MenuTime");

        static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void Start()
        {
            if (Application.isPlaying)
            {
                overlay = gameObject.AddComponent<MenuOverlay>();
                hasSave = BeitSitti.Gameplay.SaveSystem.HasSave;
                if (hasSave && buttons != null && buttons.Length == 3) SetupContinue();
            }
            if (Application.isPlaying && buttons != null && buttons.Length > 0 && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(buttons[0].gameObject);
            if (cam && Application.isPlaying) baseFov = cam.fieldOfView;
        }

        // الرسمة تعبّي الشاشة كلها بأي نسبة عرض (بلا حواف عالجنب): إذا الشاشة أعرض من 16:9 منضيّق الزاوية شوي
        float baseFov = -1;
        void LateUpdate()
        {
            if (!Application.isPlaying || !cam || baseFov <= 0) return;
            float a = cam.aspect, wide = 16f / 9f;
            float fov = baseFov;
            if (a > wide + 0.001f)
                fov = 2f * Mathf.Atan(Mathf.Tan(baseFov * 0.5f * Mathf.Deg2Rad) * wide / a * 0.97f) * Mathf.Rad2Deg;
            if (Mathf.Abs(cam.fieldOfView - fov) > 0.001f) cam.fieldOfView = fov;
        }

        void Update()
        {
            if (externalTime) return;
            if (Application.isPlaying)
            {
                Vector3 mp = UnityEngine.InputSystem.Mouse.current != null ? (Vector3)UnityEngine.InputSystem.Mouse.current.position.ReadValue() : new Vector3(Screen.width / 2f, Screen.height / 2f);
                pointer = new Vector2(mp.x / Mathf.Max(1, Screen.width) * 2f - 1f, mp.y / Mathf.Max(1, Screen.height) * 2f - 1f);
                pointer = Vector2.ClampMagnitude(pointer, 1.2f);
            }
            Step(Application.isPlaying ? Time.deltaTime : 1f / 60f);
        }

        public void Hover(int i) { if (startAt < 0 && quitAt < 0) hover = i; }
        public void Unhover(int i) { if (hover == i) hover = -1; }
        public void Click(int i)
        {
            if (startAt >= 0 || quitAt >= 0 || MenuOverlay.IsOpen) return;
            if (i == 0) { choice = hasSave ? 1 : 0; pressIdx = 0; startAt = time; }          // تابع (أو ابدأ إذا ما في حفظ)
            else if (i == 3) { if (overlay) overlay.Confirm(() => { choice = 0; pressIdx = 3; startAt = time; }); } // حكاية جديدة
            else if (i == 1) { if (overlay) overlay.OpenSettings(); }
            else if (i == 2) quitAt = time;
        }

        // إذا في حكاية محفوظة: «تابع الحكاية» مكان «ابدأ»، وزر «حكاية جديدة» تحته
        void SetupContinue()
        {
            Sprite L(string n) { var t = Resources.Load<Texture2D>("StartFlow/" + n); return t ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f)) : null; }
            var b0 = buttons[0];
            var nb = Instantiate(b0.gameObject, b0.transform.parent).GetComponent<MenuButton>();
            nb.name = "Btn_New"; nb.index = 3; nb.menu = this;
            void Set(MenuButton b, string n)
            {
                var sn = L(n); var sg = L(n + "_Hover"); if (!sn || !sg) return;
                b.normal.sprite = sn; b.normal.SetNativeSize(); b.glow.sprite = sg; b.glow.SetNativeSize();
                ((RectTransform)b.transform).sizeDelta = new Vector2(sg.rect.width, sg.rect.height);
            }
            Set(b0, "B_Continue"); Set(nb, "B_New"); b0.baseScale = 0.9f; nb.baseScale = 0.72f;
            float x = ((RectTransform)b0.transform).anchoredPosition.x;
            ((RectTransform)b0.transform).anchoredPosition = new Vector2(x, 540 - 618);
            ((RectTransform)nb.transform).anchoredPosition = new Vector2(x, 540 - 700);
            ((RectTransform)buttons[1].transform).anchoredPosition = new Vector2(x, 540 - 780);
            ((RectTransform)buttons[2].transform).anchoredPosition = new Vector2(x, 540 - 855);
            buttons = new[] { b0, buttons[1], buttons[2], nb };
        }

        Vector3 RayPoint(Vector2 uv, float z)
        {
            var local = new Vector3((uv.x - 0.5f) * quadSize.x, (uv.y - 0.5f) * quadSize.y, quadDist) * (z / quadDist);
            return local;
        }

        public void Step(float dt)
        {
            time += dt; float t = time;
            Shader.SetGlobalFloat(ID_T, t);
            float so = startAt >= 0 ? t - startAt : -1f;
            float qo = quitAt >= 0 ? t - quitAt : -1f;

            // ---- باراللاكس: الماوس + تنفّس بطيء للكاميرا ----
            Vector2 drift = new Vector2(Mathf.Sin(t * 0.23f) * 0.35f, Mathf.Sin(t * 0.17f + 1.3f) * 0.3f);
            Vector2 target = Vector2.Scale(pointer * 0.75f + drift, maxOffset);
            if (so >= 0) target *= 1f - S(so / 1.2f);
            off = Vector2.Lerp(off, target, 1f - Mathf.Exp(-dt * 3.5f));
            if (paintMat) paintMat.SetVector("_Offset", new Vector4(-off.x, -off.y, 0, 0));
            Vector2 shift = off * (seatDepth - focus);
            Vector3 wshift = new Vector3(-shift.x * quadSize.x, -shift.y * quadSize.y, 0) * (sirajDepthZ / quadDist);

            // ---- مزاج سراج حسب الزر ----
            float hS = hover == 0 || hover == 3 ? 1 : 0, hSet = hover == 1 ? 1 : 0, hQ = hover == 2 ? 1 : 0;
            if (so >= 0) { hS = 1; hSet = 0; hQ = 0; }
            if (qo >= 0) { hQ = 1; hS = 0; hSet = 0; }
            float k = 1f - Mathf.Exp(-dt * 6f);
            if (siraj)
            {
                siraj.happy = Mathf.Lerp(siraj.happy, 0.35f + 0.65f * hS, k);
                siraj.brave = Mathf.Lerp(siraj.brave, 0.45f * hSet, k);
                siraj.sad = Mathf.Lerp(siraj.sad, 0.75f * hQ, k);
                float look = hover >= 0 || so >= 0 ? 0.9f : 0.12f * Mathf.Sin(t * 0.4f);
                siraj.lookX = Mathf.Lerp(siraj.lookX, look, k);
                siraj.lookY = Mathf.Lerp(siraj.lookY, hSet * 0.35f * Mathf.Sin(t * 7f), k); // هزّة راس صغيرة عالإعدادات
                siraj.sit = so >= 0 ? 1f - S((so - 0.25f) / 0.3f) : 1f;
                siraj.swingSpeed = Mathf.Lerp(siraj.swingSpeed, 0.75f + 0.75f * hS - 0.45f * hQ, k);
                if (externalTime) siraj.Tick(dt);
            }

            // ---- مكان سراج: قعدة، نطّة، طيران عالكتاب ----
            Vector3 seat = sirajBase + wshift;
            Vector3 pos = seat; float scl = 1f; bool show = true;
            if (hS > 0 && so < 0) pos += Vector3.up * 0.04f * Mathf.Abs(Mathf.Sin(t * 5.5f)) * (sirajDepthZ / 6f);
            if (so >= 0)
            {
                Vector3 book = RayPoint(bookUV, sirajDepthZ * 0.8f);
                float hop = S(so / 0.45f);
                Vector3 up = seat + Vector3.up * 0.28f * Mathf.Sin(Mathf.Clamp01(so / 0.5f) * Mathf.PI);
                float f = S((so - 0.45f) / 1.0f);
                Vector3 ctrl = Vector3.Lerp(seat, book, 0.5f) + Vector3.up * 0.9f;
                Vector3 bez = (1 - f) * (1 - f) * seat + 2 * (1 - f) * f * ctrl + f * f * book;
                pos = so < 0.45f ? up : bez;
                scl = Mathf.Lerp(1f, 0.35f, f);
                show = so < 1.45f;
                if (siraj && siraj.embers) { var em = siraj.embers.emission; em.rateOverTime = so > 0.4f ? 60f : 10f; }
            }
            if (sirajRoot) { sirajRoot.localPosition = pos; sirajRoot.localScale = Vector3.one * scl * baseScale; sirajRoot.gameObject.SetActive(show); }
            if (halo) { halo.localPosition = pos + new Vector3(0, 0.12f, 0.15f) * scl; halo.localScale = Vector3.one * 0.9f * scl * (1f + 0.05f * Mathf.Sin(t * 2.3f)); halo.gameObject.SetActive(show); }
            if (pool) { pool.localPosition = seat + new Vector3(0, -0.02f, 0.2f); var pr = pool.GetComponent<Renderer>(); if (pr) pr.sharedMaterial.SetColor("_Color", new Color(1f, 0.62f, 0.25f, 0.35f + 0.05f * Mathf.Sin(t * 2.6f)) * (so >= 0 ? 1f - S((so - 0.4f) / 0.4f) : 1f)); }

            // ---- الكتاب: توهّج + وميض ----
            float glow = so >= 0 ? S((so - 1.3f) / 0.4f) * (0.55f + 0.15f * Mathf.Sin(so * 9f)) : 0.08f + 0.06f * Mathf.Sin(t * 1.6f);
            if (paintMat) paintMat.SetFloat("_Glow", glow);
            if (bookFlash)
            {
                bookFlash.localPosition = RayPoint(bookUV, quadDist * 0.9f);
                float fl = so >= 0 ? S((so - 1.35f) / 0.25f) * (1f - 0.4f * S((so - 1.8f) / 0.8f)) : 0f;
                bookFlash.localScale = Vector3.one * (0.6f + 2.2f * fl);
                var r = bookFlash.GetComponent<Renderer>(); if (r) r.sharedMaterial.SetColor("_Color", new Color(1f, 0.8f, 0.45f, fl));
            }

            // ---- الغطسة ----
            if (cam)
            {
                float dive = so >= 0 ? S((so - 1.5f) / 1.7f) : 0f;
                Vector3 bookOnQuad = RayPoint(bookUV, quadDist);
                // الكاميرا بتمشي لقدّام الكتاب مباشرة وبتغطس فيه (الكتاب بيصير بنص الشاشة وبيعبّيها)
                Vector3 diveTarget = new Vector3(bookOnQuad.x, bookOnQuad.y, quadDist - 1.5f);
                cam.transform.localPosition = Vector3.Lerp(Vector3.zero, diveTarget, dive);
            }

            // ---- الواجهة ----
            float uiA = S((t - 0.3f) / 1.2f);
            if (so >= 0) uiA *= 1f - S(so / 0.45f);
            if (qo >= 0) uiA *= 1f - S((qo - 0.4f) / 0.5f);
            if (ui) ui.alpha = uiA;
            if (title) title.localScale = Vector3.one * (1f + 0.012f * Mathf.Sin(t * 1.1f));
            if (buttons != null)
                for (int i = 0; i < buttons.Length && i < hov.Length; i++)
                {
                    float target01 = hover == i ? 1f : 0f;
                    hov[i] = Mathf.Lerp(hov[i], target01, 1f - Mathf.Exp(-dt * 12f));
                    float press = (i == pressIdx && so >= 0 && so < 0.3f) ? Mathf.Sin(so / 0.3f * Mathf.PI) : 0f;
                    buttons[i].Apply(hov[i], press, t);
                }

            // ---- فيد دهبي ----
            float a = 1f - S(t / 0.8f);                         // فيد إن بالبداية
            if (so >= 0) a = Mathf.Max(a, S((so - 2.5f) / 0.8f));
            if (qo >= 0) a = Mathf.Max(a, S((qo - 0.6f) / 0.6f));
            if (fade)
            {
                var c = so >= 0 ? new Color(1f, 0.8f, 0.48f) : new Color(1f, 0.93f, 0.8f);
                if (qo >= 0) c = Color.black;
                c.a = a; fade.color = c;
            }

            if (motes && externalTime) motes.Simulate(dt, true, false, false);

            if (Application.isPlaying && !loaded)
            {
                if (so >= 3.5f) { loaded = true; LoadNext(); }
                if (qo >= 1.3f) { loaded = true; Application.Quit();
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#endif
                }
            }
        }

        public float baseScale = 1f;

        void LoadNext()
        {
            if (Application.isPlaying)
            {
                if (choice == 1 && BeitSitti.Gameplay.SaveSystem.Continue()) return;
                BeitSitti.Gameplay.SaveSystem.NewGame(); return;
            }
            if (Application.CanStreamedLevelBeLoaded(nextScene)) SceneManager.LoadScene(nextScene);
            else SceneManager.LoadScene(fallbackScene);
        }
    }
}
