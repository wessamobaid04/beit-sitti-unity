// المقدمة الكاملة (06_Intro_Video): «اضغط E لتبدأ الحكاية» فوق أول كادر من خيال الظل،
// بعدين الفيديو كامل (خيال الظل ← الباب ← الصورة ← السراج ← «بيت ستّي») مع ترجمة،
// وعند السراج المغبّر الفيديو بيوقف واللاعب بيمسحه بالماوس بنفسه، وبالآخر ضو دهبي ← المنيو.
using System.Collections;
using System.IO;
using BeitSitti.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace BeitSitti
{
    public class IntroCinematic : MonoBehaviour
    {
        public string videoFile = "Video/Intro_Full_1080p.mp4";
        [Tooltip("وقت ما بيوقف الفيديو عند السراج المغبّر")] public float wipeAt = 122.28f;
        [Tooltip("وين بيكمل الفيديو بعد المسح (السراج نضيف ولمعته خلصت)")] public float resumeAt = 127.28f;
        public float holdToSkip = 1.1f;
        [Tooltip("الكادر اللي بيضل واقف تحت «اضغط E» (شاشة خيال الظل مضوّية، قبل صوت الحكواتي)")] public float waitFrame = 1.0f;
        public static bool ForcePlay;   // «شوف المقدمة من جديد» من الإعدادات

        struct Cue { public string f; public float a, b; public Cue(string f, float a, float b) { this.f = f; this.a = a; this.b = b; } }
        static readonly Cue[] cues =
        {
            new Cue("S_00",1.6f,3.4f), new Cue("S_01",3.7f,10.5f), new Cue("S_02",10.7f,14.0f), new Cue("S_03",14.1f,18.5f),
            new Cue("S_04",18.6f,20.25f), new Cue("S_05",20.35f,22.5f), new Cue("S_06",22.7f,24.7f), new Cue("S_07",30.1f,33.75f),
            new Cue("S_08",33.9f,36.0f), new Cue("S_09",36.3f,39.25f), new Cue("S_10",39.35f,43.15f), new Cue("S_11",43.35f,48.3f),
            new Cue("S_12",48.5f,51.8f),
            // الباب
            new Cue("S_13",72.78f,76.3f), new Cue("S_14",78.48f,81.75f), new Cue("S_15",84.58f,89.7f),
            // الصورة
            new Cue("S_16",97.73f,103.75f),
            // السراج
            new Cue("S_17",106.13f,109.5f), new Cue("S_18",117.59f,122.2f),
        };

        enum St { Loading, WaitPress, Playing, Wipe, Ending }
        St st = St.Loading;
        VideoPlayer vp; RenderTexture rt;
        RawImage screen; Image fade, sub, prompt, wipeHint, ring; CanvasGroup skipGroup;
        ImageWipe wipe; AudioSource amb, rub, chime;
        Sprite[] subSpr; int curSub = -1;
        float t, stT, hold, skipShow = -9f, lastVt; bool wiped, resuming, loaded; float stallVt = -1, stallT;
        Color cream = new Color(1f, 0.93f, 0.8f);

        static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void Awake()
        {
            // كاميرا سودا + كانفاس
            var cam = new GameObject("IntroCam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 0;
            cam.gameObject.AddComponent<AudioListener>();
            var cgo = new GameObject("IntroCanvas", typeof(Canvas), typeof(CanvasScaler));
            var cv = cgo.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay;
            var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
            var root = cgo.transform;

            rt = new RenderTexture(1920, 1080, 0); rt.Create();
            screen = Full<RawImage>("Video", root); screen.texture = rt; screen.color = Color.white;
            Cover(screen.rectTransform);   // يعبّي الشاشة كلها بأي نسبة عرض بلا ما يمطّ الصورة

            // تدرّج غامق تحت الترجمة
            var shade = Make<RawImage>("SubShade", root); var srt = shade.rectTransform;
            srt.anchorMin = new Vector2(0, 0); srt.anchorMax = new Vector2(1, 0); srt.pivot = new Vector2(0.5f, 0); srt.sizeDelta = new Vector2(0, 260); srt.anchoredPosition = Vector2.zero;
            var g = new Texture2D(4, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 128; y++) { float a = 1f - y / 127f; for (int x = 0; x < 4; x++) g.SetPixel(x, y, new Color(0, 0, 0, a * a * 0.45f)); }
            g.Apply(); shade.texture = g;

            sub = Make<Image>("Subtitle", root); Bottom(sub.rectTransform, 90); sub.color = new Color(1, 1, 1, 0);
            subSpr = new Sprite[cues.Length];
            for (int i = 0; i < cues.Length; i++) subSpr[i] = Spr("IntroSubs/" + cues[i].f);

            // اللمسة: مسح السراج
            var wImg = Full<RawImage>("LampWipe", root);
            Cover(wImg.rectTransform);
            wImg.gameObject.SetActive(false);
            wipe = wImg.gameObject.AddComponent<ImageWipe>();
            wipe.dusty = Resources.Load<Texture2D>("StartFlow/LN_Wipe_Dusty");
            wipe.clean = Resources.Load<Texture2D>("StartFlow/LN_Wipe_Clean");
            amb = Src("StartFlow/amb_night", true, 0f);
            rub = Src("StartFlow/rub", true, 0f); rub.Play();
            chime = Src("StartFlow/glint", false, 0.8f);
            wipe.rubLoop = rub; wipe.cleanChime = chime;
            wipe.onClean = new UnityEngine.Events.UnityEvent(); wipe.onClean.AddListener(OnWiped);
            wipeHint = Make<Image>("WipeHint", root); Bottom(wipeHint.rectTransform, 110); wipeHint.sprite = Spr("StartFlow/P_Wipe"); wipeHint.SetNativeSize(); wipeHint.color = new Color(1, 1, 1, 0);

            prompt = Make<Image>("PressE", root); var prt = prompt.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0); prt.anchoredPosition = new Vector2(0, 80);
            prompt.sprite = Spr("StartFlow/P_PressE"); prompt.SetNativeSize(); prompt.color = new Color(1, 1, 1, 0);

            // تخطّي بالضغط المطوّل
            var sk = new GameObject("Skip", typeof(RectTransform), typeof(CanvasGroup)); sk.transform.SetParent(root, false);
            var krt = (RectTransform)sk.transform; krt.anchorMin = krt.anchorMax = new Vector2(1, 0); krt.pivot = new Vector2(1, 0); krt.anchoredPosition = new Vector2(-50, 40); krt.sizeDelta = new Vector2(420, 80);
            skipGroup = sk.GetComponent<CanvasGroup>(); skipGroup.alpha = 0;
            var lab = Make<Image>("Label", sk.transform); lab.sprite = Spr("IntroSubs/K_Skip"); lab.SetNativeSize();
            var lrt = lab.rectTransform; lrt.anchorMin = lrt.anchorMax = new Vector2(1, 0.5f); lrt.pivot = new Vector2(1, 0.5f); lrt.anchoredPosition = new Vector2(-80, 0);
            var ringSpr = Spr("IntroSubs/K_Ring");
            var rbg = Make<Image>("RingBg", sk.transform); rbg.sprite = ringSpr; rbg.color = new Color(1f, 0.94f, 0.84f, 0.25f); RingPos(rbg.rectTransform);
            ring = Make<Image>("Ring", sk.transform); ring.sprite = ringSpr; ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillAmount = 0; ring.color = new Color(1f, 0.94f, 0.84f, 1f); RingPos(ring.rectTransform);

            fade = Full<Image>("Fade", root); fade.color = Color.black;

            // الفيديو
            vp = gameObject.AddComponent<VideoPlayer>();
            vp.playOnAwake = false; vp.source = VideoSource.Url; vp.url = Path.Combine(Application.streamingAssetsPath, videoFile);
            vp.renderMode = VideoRenderMode.RenderTexture; vp.targetTexture = rt; vp.audioOutputMode = VideoAudioOutputMode.Direct; vp.skipOnDrop = true;
            vp.prepareCompleted += OnPrepared; vp.loopPointReached += _ => End();
            vp.seekCompleted += _ => { if (resuming) StartCoroutine(HideWipeSoon()); };
            vp.Prepare();
        }

        void OnPrepared(VideoPlayer v)
        {
            // نعرض أول كادر ونستنّى «E»
            v.SetDirectAudioMute(0, true); v.Play(); StartCoroutine(FirstFrame());
        }
        IEnumerator FirstFrame()
        {
            yield return null; yield return null;
            vp.Pause(); vp.time = waitFrame; yield return null; vp.SetDirectAudioMute(0, false);
            Go(St.WaitPress); amb.volume = 0f; amb.Play();
        }

        void Go(St s) { st = s; stT = t; }

        public static bool SimPress;    // للفحص الآلي بس
        bool Pressed() => SimPress ||
            (Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame) ||
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
        bool Holding() =>
            (Keyboard.current != null && (Keyboard.current.spaceKey.isPressed || Keyboard.current.enterKey.isPressed || Keyboard.current.escapeKey.isPressed)) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed) ||
            (Mouse.current != null && Mouse.current.rightButton.isPressed);
        bool AnyInput() =>
            (Keyboard.current != null && Keyboard.current.anyKey.isPressed) ||
            (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 4f) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed);

        void Update()
        {
            float dt = Time.deltaTime; t += dt; float s = t - stT;
            switch (st)
            {
                case St.Loading: fade.color = Color.black; break;
                case St.WaitPress:
                    fade.color = new Color(0, 0, 0, 1f - S(s / 1.4f));
                    prompt.color = new Color(1, 1, 1, S((s - 0.8f) / 0.8f) * (0.72f + 0.28f * Mathf.Sin(t * 2.6f)));
                    amb.volume = Mathf.MoveTowards(amb.volume, 0.35f, dt * 0.3f);
                    if (s > 0.6f && Pressed()) { vp.Play(); Go(St.Playing); }
                    break;
                case St.Playing:
                    prompt.color = new Color(1, 1, 1, Mathf.MoveTowards(prompt.color.a, 0, dt * 3f));
                    amb.volume = Mathf.MoveTowards(amb.volume, 0f, dt * 0.5f);
                    fade.color = new Color(0, 0, 0, 0);
                    float vt = vp.isPlaying ? (float)vp.time : lastVt; lastVt = vt;
                    Subs(vt, dt);
                    if (!wiped && !resuming && vt >= wipeAt && vt < resumeAt) StartWipe();
                    // حارس: إذا الفيديو وصل لآخرو أو علّق، منكمّل للمنيو بدل ما نضل واقفين
                    if (vp.length > 1 && vt >= vp.length - 0.12) End();
                    if (Mathf.Abs(vt - stallVt) > 0.001f) { stallVt = vt; stallT = 0; } else stallT += dt;
                    if (stallT > 2.5f && s > 3f) { if (vp.length > 1 && vt > vp.length - 2) End(); else { vp.Play(); stallT = 0; } }
                    Skip(dt);
                    break;
                case St.Wipe:
                    Subs(-1, dt);
                    amb.volume = Mathf.MoveTowards(amb.volume, 0.4f, dt * 0.6f);
                    float want = wipe.progress < 0.08f && s > 1.0f ? 0.75f + 0.25f * Mathf.Sin(t * 2.6f) : 0f;
                    wipeHint.color = new Color(1, 1, 1, Mathf.MoveTowards(wipeHint.color.a, want, dt * 2.5f));
                    Skip(dt);
                    break;
                case St.Ending:
                    Subs(-1, dt);
                    float k = S(s / 1.1f);
                    fade.color = new Color(cream.r, cream.g, cream.b, k);
                    vp.SetDirectAudioVolume(0, 1f - k); amb.volume *= 1f - k; rub.volume = 0;
                    if (s > 1.3f && !loaded)
                    {
                        loaded = true; SaveSystem.IntroSeen = true; ForcePlay = false;
                        string next = string.IsNullOrEmpty(SaveSystem.AfterIntro) ? SaveSystem.MenuScene : SaveSystem.AfterIntro;
                        SaveSystem.AfterIntro = null;
                        SceneManager.LoadScene(next);
                    }
                    break;
            }
        }

        void Skip(float dt)
        {
            if (AnyInput()) skipShow = t;
            skipGroup.alpha = Mathf.MoveTowards(skipGroup.alpha, t - skipShow < 2.5f || hold > 0 ? 1f : 0f, dt * 3f);
            hold = Holding() ? hold + dt : Mathf.MoveTowards(hold, 0, dt * 3f);
            ring.fillAmount = Mathf.Clamp01(hold / holdToSkip);
            if (hold >= holdToSkip) End();
        }

        void Subs(float vt, float dt)
        {
            int idx = -1;
            if (GameSettings.Subtitles && vt >= 0)
                for (int i = 0; i < cues.Length; i++) if (vt >= cues[i].a - 0.15f && vt <= cues[i].b + 0.25f) { idx = i; break; }
            if (idx >= 0)
            {
                if (idx != curSub && subSpr[idx]) { sub.sprite = subSpr[idx]; sub.SetNativeSize(); curSub = idx; }
                float a = S((vt - (cues[idx].a - 0.15f)) / 0.25f) * (1f - S((vt - cues[idx].b) / 0.25f));
                sub.color = new Color(1, 1, 1, a); sub.rectTransform.anchoredPosition = new Vector2(0, 90f + 6f * (1f - a));
            }
            else sub.color = new Color(1, 1, 1, Mathf.MoveTowards(sub.color.a, 0, dt * 4f));
        }

        void StartWipe()
        {
            vp.Pause();
            wipe.gameObject.SetActive(true);
            Cursor.visible = true; Cursor.lockState = CursorLockMode.None;
            Go(St.Wipe);
        }

        void OnWiped()
        {
            wiped = true; resuming = true;
            wipeHint.color = new Color(1, 1, 1, 0);
            vp.time = resumeAt; vp.Play();
            Go(St.Playing);
        }

        IEnumerator HideWipeSoon()
        {
            yield return new WaitForSeconds(0.12f);
            wipe.gameObject.SetActive(false); resuming = false;
        }

        void End()
        {
            if (st == St.Ending) return;
            if (wipe) wipe.gameObject.SetActive(false);
            Go(St.Ending);
        }

        void OnDestroy() { if (rt) rt.Release(); }

        // ── أدوات ──
        static Sprite Spr(string path)
        {
            var tex = Resources.Load<Texture2D>(path);
            return tex ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f) : null;
        }
        AudioSource Src(string path, bool loop, float vol)
        {
            var a = gameObject.AddComponent<AudioSource>(); a.clip = Resources.Load<AudioClip>(path); a.loop = loop; a.volume = vol; a.playOnAwake = false; a.spatialBlend = 0; return a;
        }
        static T Make<T>(string n, Transform p) where T : Graphic
        {
            var go = new GameObject(n, typeof(RectTransform)); go.transform.SetParent(p, false);
            var gr = go.AddComponent<T>(); gr.raycastTarget = false; return gr;
        }
        static void Cover(RectTransform r)
        {
            var f = r.gameObject.AddComponent<AspectRatioFitter>();
            f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; f.aspectRatio = 16f / 9f;
        }

        static T Full<T>(string n, Transform p) where T : Graphic
        {
            var gr = Make<T>(n, p); var r = gr.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return gr;
        }
        static void Bottom(RectTransform r, float y) { r.anchorMin = r.anchorMax = new Vector2(0.5f, 0); r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = new Vector2(0, y); }
        static void RingPos(RectTransform r) { r.anchorMin = r.anchorMax = new Vector2(1, 0.5f); r.pivot = new Vector2(1, 0.5f); r.anchoredPosition = new Vector2(-10, 0); r.sizeDelta = new Vector2(56, 56); }
    }
}
