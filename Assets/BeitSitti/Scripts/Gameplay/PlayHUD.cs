using System.Collections;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// واجهة اللعب الخفيفة: عدد النوى وحبات المشمش، تلميح "E" جنب الأشياء،
    /// بطاقة عنوان لما تفوت عالم جديد، وقائمة إيقاف (Esc). كلها بتنبنى بالكود وقت التشغيل.
    /// </summary>
    public class PlayHUD : MonoBehaviour
    {
        public static PlayHUD I;
        public static bool Paused;
        public TMP_FontAsset arabicFont;
        [TextArea] public string titleCard = "";
        [TextArea] public string subtitleCard = "";
        public bool showSeeds;
        public string seedLabel = "بزر ليمون", sparkLabel = "ليمون";

        public int Seeds { get; private set; }
        public int Sparks { get; private set; }
        public int SparksTotal;

        RectTransform root;
        RTLTextMeshPro seedText, sparkText, promptText, titleText, subText, hintText, pauseText;
        CanvasGroup titleGroup, promptGroup, pauseGroup, hintGroup, narGroup, memGroup;
        RTLTextMeshPro narText, memTitle; Image[] memSlots; bool memShown;
        Image seedIcon;

        void Awake()
        {
            I = this; Paused = false; Time.timeScale = 1f;
            var canvasGo = new GameObject("HUD_Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            root = canvasGo.GetComponent<RectTransform>();

            // عدّادات (يمين فوق — قراءة عربية)
            var counters = Panel("Counters", new Vector2(1, 1), new Vector2(-40, -36), new Vector2(360, 120));
            countersGroup = counters.gameObject.AddComponent<CanvasGroup>();
            seedIcon = Dot(counters, new Vector2(-30, -30), 34, new Color(0.62f, 0.38f, 0.2f));
            seedText = Text(counters, "", 40, new Vector2(-62, -30), new Vector2(340, 60), TextAlignmentOptions.Right); Pin(seedText);
            sparkIcon = Dot(counters, new Vector2(-30, -86), 34, new Color(1f, 0.6f, 0.15f));
            sparkText = Text(counters, "", 40, new Vector2(-62, -86), new Vector2(340, 60), TextAlignmentOptions.Right); Pin(sparkText);

            // ذكرى ستي: تلات قطع (فوق بالنص) — بيطلع بس بالعوالم اللي فيها قطع
            var mem = Panel("MemoryFrame", new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(520, 110));
            memGroup = mem.gameObject.AddComponent<CanvasGroup>(); memGroup.alpha = 0;
            var memBg = mem.gameObject.AddComponent<Image>(); memBg.color = new Color(0.16f, 0.09f, 0.04f, 0.38f); memBg.raycastTarget = false;
            memTitle = Text(mem, "ذكرى ستي", 30, new Vector2(0, -22), new Vector2(500, 44), TextAlignmentOptions.Center);
            memTitle.color = new Color(1f, 0.9f, 0.66f);
            memSlots = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var sl = new GameObject("Piece" + (i + 1), typeof(RectTransform)).GetComponent<RectTransform>();
                sl.SetParent(mem, false); sl.anchorMin = sl.anchorMax = new Vector2(0.5f, 1); sl.sizeDelta = new Vector2(46, 46);
                sl.anchoredPosition = new Vector2((1 - i) * 64f, -72f); sl.localRotation = Quaternion.Euler(0, 0, 45);
                var im = sl.gameObject.AddComponent<Image>(); im.color = new Color(1, 1, 1, 0.18f); im.raycastTarget = false;
                var ol = sl.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(1f, 0.85f, 0.5f, 0.8f); ol.effectDistance = new Vector2(2, -2);
                memSlots[i] = im;
            }

            // ترجمة الحكواتي (فوق التلميح)
            var nar = Panel("Narration", new Vector2(0.5f, 0), new Vector2(0, 285), new Vector2(1540, 150));
            narGroup = nar.gameObject.AddComponent<CanvasGroup>(); narGroup.alpha = 0;
            var narBg = nar.gameObject.AddComponent<Image>(); narBg.color = new Color(0.1f, 0.05f, 0.02f, 0.45f); narBg.raycastTarget = false;
            narText = Text(nar, "", 38, new Vector2(0, -12), new Vector2(1460, 118), TextAlignmentOptions.Center);
            narText.color = new Color(1f, 0.95f, 0.85f);
            narText.enableAutoSizing = true; narText.fontSizeMin = 26; narText.fontSizeMax = 38; narText.lineSpacing = -8;
            var who = narWho = Text(nar, "الحكواتي", 24, new Vector2(0, 62), new Vector2(400, 34), TextAlignmentOptions.Center);
            who.color = new Color(1f, 0.75f, 0.4f, 0.9f);

            // تلميح التفاعل (تحت بالنص)
            var pr = Panel("Prompt", new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(900, 80));
            promptGroup = pr.gameObject.AddComponent<CanvasGroup>(); promptGroup.alpha = 0;
            promptText = Text(pr, "", 42, Vector2.zero, new Vector2(900, 80), TextAlignmentOptions.Center);
            promptBadge = Badge(pr, "E", 40, out promptBadgeText); promptBadge.gameObject.SetActive(false);

            // تلميح التحكّم بأول اللعب: كل زر بمربّع لحالو، والكلمة العربية جنبو (ما بيتلخبط الترتيب)
            var hi = Panel("ControlsHint", new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(1800, 60));
            hintGroup = hi.gameObject.AddComponent<CanvasGroup>();
            if (false) BuildKeyRow(hi, new[] { ("WASD", "مشي"), ("Space", "نطّة"), ("Space ×2", "نطّتين"), ("E", "تفاعل"), ("F", "نفخة ضو"), ("Esc", "إيقاف") });

            // بطاقة العنوان
            var t = Panel("TitleCard", new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(1600, 300));
            titleGroup = t.gameObject.AddComponent<CanvasGroup>(); titleGroup.alpha = 0;
            titleText = Text(t, "", 96, new Vector2(0, 40), new Vector2(1600, 140), TextAlignmentOptions.Center);
            titleText.color = new Color(1f, 0.9f, 0.68f);
            subText = Text(t, "", 44, new Vector2(0, -60), new Vector2(1600, 80), TextAlignmentOptions.Center);

            // الإيقاف
            var pz = Panel("Pause", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080));
            var bg = pz.gameObject.AddComponent<Image>(); bg.color = new Color(0.1f, 0.06f, 0.03f, 0.7f);
            pauseGroup = pz.gameObject.AddComponent<CanvasGroup>(); pauseGroup.alpha = 0; pauseGroup.blocksRaycasts = false;
            pauseText = Text(pz, "استراحة\n\nEsc  رجوع للعب\nR  ارجع لآخر قنديل\nM  احفظ وارجع للقائمة", 56, Vector2.zero, new Vector2(1200, 700), TextAlignmentOptions.Center);

            Refresh();
        }

        void Start()
        {
            if (!string.IsNullOrEmpty(titleCard)) StartCoroutine(ShowTitle(titleCard, subtitleCard));
            StartCoroutine(HideHintLater());
        }

        IEnumerator HideHintLater()
        {
            yield return new WaitForSeconds(14f);
            for (float a = 1; a > 0; a -= Time.deltaTime) { hintGroup.alpha = a; yield return null; }
            hintGroup.alpha = 0;
        }

        public IEnumerator ShowTitle(string title, string sub, float hold = 3.2f)
        {
            titleText.text = title; subText.text = sub;
            for (float a = 0; a < 1; a += Time.deltaTime / 1.2f) { titleGroup.alpha = a; yield return null; }
            titleGroup.alpha = 1; yield return new WaitForSeconds(hold);
            for (float a = 1; a > 0; a -= Time.deltaTime / 1.2f) { titleGroup.alpha = a; yield return null; }
            titleGroup.alpha = 0;
        }

        // ── قطع الذكرى ──
        public int MemoryPieces { get; private set; }
        public void ShowMemoryFrame(bool on) { memShown = on; }
        public void AddMemoryPiece()
        {
            MemoryPieces = Mathf.Min(3, MemoryPieces + 1); memShown = true;
            StartCoroutine(PulseSlot(MemoryPieces - 1));
        }
        IEnumerator PulseSlot(int i)
        {
            var im = memSlots[i]; var r = im.rectTransform;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.7f)
            {
                float k = Mathf.Sin(t * Mathf.PI);
                r.localScale = Vector3.one * (1f + k * 0.7f);
                im.color = Color.Lerp(new Color(1, 1, 1, 0.18f), new Color(1f, 0.82f, 0.38f, 1f), Mathf.Min(1, t * 2));
                yield return null;
            }
            r.localScale = Vector3.one; im.color = new Color(1f, 0.82f, 0.38f, 1f);
        }

        // ── الحكواتي والتلميح الدائم ──
        float narUntil; string hintLine;
        RTLTextMeshPro narWho;
        /// بصورة الذكرى منزّل الترجمة لتحت لحتى ما تغطّي الوجوه
        public void NarrationLow(bool low) { var rt = narText ? (RectTransform)narText.transform.parent : null; if (rt) rt.anchoredPosition = new Vector2(0, low ? 95 : 285); }
        public void Narrate(string text, float seconds, string speaker = "الحكواتي") { narText.text = text; if (narWho) narWho.text = speaker; narUntil = Time.unscaledTime + seconds; }
        /// <summary>تلميح بيضل ظاهر (مثلاً "Space  نُطّ") لحتى تعمل الخطوة. null بيشيلو.</summary>
        public void Hint(string text)
        {
            hintLine = text;
            if (Time.unscaledTime >= sayUntil && (currentPrompt == null || currentPrompt == lastHintShown)) { currentPrompt = text; lastHintShown = text; if (text != null) SetLine(text); }
        }
        string lastHintShown;

        public void AddSeed(int n = 1) { Seeds += n; showSeeds = true; Refresh(); }
        public bool UseSeed() { if (Seeds <= 0) return false; Seeds--; Refresh(); return true; }
        public void AddSpark() { Sparks++; Refresh(); }
        CanvasGroup countersGroup; Image sparkIcon;
        /// بالمشاهد السينمائية (الذكرى) منخبّي العدّادات
        public void ShowCounters(bool on) { if (countersGroup) countersGroup.alpha = on ? 1 : 0; }

        void Refresh()
        {
            seedText.text = showSeeds ? seedLabel + ": " + Seeds : "";
            seedIcon.enabled = showSeeds;
            // بالبيت ما في شي ينجمع: ما منفرجي "ليمون: ٠"
            bool showSparks = SparksTotal > 0 || Sparks > 0;
            sparkText.text = !showSparks ? "" : SparksTotal > 0 ? sparkLabel + ": " + Sparks + " / " + SparksTotal : sparkLabel + ": " + Sparks;
            if (sparkIcon) sparkIcon.enabled = showSparks;
        }

        string currentPrompt; float sayUntil;
        /// جملة بيحكيها حدا (جدّو المشمش، ستي…): بتضل ظاهرة كم ثانية وما بيمحيها التلميح العادي
        public void Say(string text, float seconds)
        {
            sayUntil = Time.unscaledTime + seconds; currentPrompt = text; SetLine(text);
        }
        public void Prompt(string text)
        {
            if (Time.unscaledTime < sayUntil) return;
            if (string.IsNullOrEmpty(text) && hintLine != null) { text = hintLine; lastHintShown = hintLine; }
            if (text == currentPrompt) return;
            currentPrompt = text;
            if (!string.IsNullOrEmpty(text)) SetLine(text);
        }

        // "E  ازرع..." → مربّع فيه E، والجملة العربية لحالها (RTLTMPro بيلخبط إذا انخلط عربي وإنكليزي بنفس الجملة)
        static readonly string[] Keys = { "Space ×2", "Space", "WASD", "Esc", "E", "F", "R", "M" };
        void SetLine(string raw)
        {
            string key = null, body = raw ?? "";
            foreach (var k in Keys)
                if (body.StartsWith(k + "  ")) { key = k; body = body.Substring(k.Length).Trim(); break; }
            promptText.text = body;
            if (key == null) { promptBadge.gameObject.SetActive(false); return; }
            promptBadge.gameObject.SetActive(true);
            promptBadgeText.text = key;
            float bw = Mathf.Max(64f, 26f * key.Length + 30f);
            promptBadge.sizeDelta = new Vector2(bw, 64f);
            float tw = Mathf.Min(promptText.GetPreferredValues(promptText.text, 2400, 80).x, 880f);
            promptBadge.anchoredPosition = new Vector2(tw * 0.5f + 22f + bw * 0.5f, 0);
        }
        RectTransform promptBadge; TextMeshProUGUI promptBadgeText;

        RectTransform Badge(RectTransform p, string label, float size, out TextMeshProUGUI txt)
        {
            var g = new GameObject("Key_" + label, typeof(RectTransform)); var r = g.GetComponent<RectTransform>();
            r.SetParent(p, false); r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(Mathf.Max(size * 1.5f, 26f * label.Length + 30f), size * 1.55f);
            var img = g.AddComponent<Image>(); img.color = new Color(1f, 0.93f, 0.74f, 0.95f); img.raycastTarget = false;
            var sh = g.AddComponent<Shadow>(); sh.effectColor = new Color(0.25f, 0.13f, 0.05f, 0.6f); sh.effectDistance = new Vector2(0, -4);
            var tg = new GameObject("Label", typeof(RectTransform)); var tr = tg.GetComponent<RectTransform>();
            tr.SetParent(r, false); tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
            txt = tg.AddComponent<TextMeshProUGUI>(); if (arabicFont) txt.font = arabicFont;
            txt.text = label; txt.fontSize = size * 0.85f; txt.alignment = TextAlignmentOptions.Center; txt.color = new Color(0.32f, 0.17f, 0.06f);
            txt.fontStyle = FontStyles.Bold; txt.raycastTarget = false; txt.textWrappingMode = TextWrappingModes.NoWrap;
            return r;
        }

        // صف أزرار: من اليمين لليسار (قراءة عربية)، كل زر وبعدو كلمتو
        void BuildKeyRow(RectTransform p, (string key, string word)[] items)
        {
            var row = new System.Collections.Generic.List<(RectTransform r, float w)>();
            foreach (var it in items)
            {
                var b = Badge(p, it.key, 26f, out _);
                var w = Text(p, it.word, 28, Vector2.zero, new Vector2(300, 50), TextAlignmentOptions.Center);
                w.color = new Color(1, 1, 1, 0.92f);
                float ww = w.GetPreferredValues(it.word, 600, 50).x * 1.15f + 16f;
                w.rectTransform.sizeDelta = new Vector2(ww, 50);
                row.Add((b, b.sizeDelta.x)); row.Add((w.rectTransform, ww));
            }
            float gap = 10f, sep = 44f, total = 0;
            for (int i = 0; i < row.Count; i++) total += row[i].w + (i % 2 == 0 ? gap : (i < row.Count - 1 ? sep : 0));
            float x = total * 0.5f;
            for (int i = 0; i < row.Count; i++)
            {
                var (r, w) = row[i];
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                r.anchoredPosition = new Vector2(x - w * 0.5f, 0);
                x -= w + (i % 2 == 0 ? gap : sep);
            }
        }

        void Update()
        {
            if (sayUntil > 0 && Time.unscaledTime >= sayUntil) { sayUntil = 0; currentPrompt = null; }
            promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, string.IsNullOrEmpty(currentPrompt) ? 0 : 1, Time.unscaledDeltaTime * 5f);
            narGroup.alpha = Mathf.MoveTowards(narGroup.alpha, Time.unscaledTime < narUntil ? 1 : 0, Time.unscaledDeltaTime * 3f);
            memGroup.alpha = Mathf.MoveTowards(memGroup.alpha, memShown ? 1 : 0, Time.unscaledDeltaTime * 2f);

            if (PlayInput.PauseDown) SetPaused(!Paused);
            if (Paused && UnityEngine.InputSystem.Keyboard.current != null)
            {
                var k = UnityEngine.InputSystem.Keyboard.current;
                if (k.rKey.wasPressedThisFrame) { SetPaused(false); SirajPlayer.I?.Respawn(); }
                if (k.mKey.wasPressedThisFrame) { SetPaused(false); SaveSystem.Autosave(); SceneManager.LoadScene(SaveSystem.MenuScene); }
            }
        }

        void SetPaused(bool p)
        {
            Paused = p; Time.timeScale = p ? 0 : 1;
            pauseGroup.alpha = p ? 1 : 0;
            Cursor.lockState = p ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = p;
        }

        // ── أدوات بناء ──
        RectTransform Panel(string n, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var g = new GameObject(n, typeof(RectTransform)); var r = g.GetComponent<RectTransform>();
            r.SetParent(root, false); r.anchorMin = r.anchorMax = anchor; r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }

        RTLTextMeshPro Text(RectTransform p, string s, float size, Vector2 pos, Vector2 box, TextAlignmentOptions al)
        {
            var g = new GameObject("Text", typeof(RectTransform)); var r = g.GetComponent<RectTransform>();
            r.SetParent(p, false); r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            if (p.anchorMin.x > 0.99f) { r.anchorMin = r.anchorMax = new Vector2(1, 1); }
            r.anchoredPosition = pos; r.sizeDelta = box;
            var t = g.AddComponent<RTLTextMeshPro>();
            if (arabicFont) t.font = arabicFont;
            t.fontSize = size; t.alignment = al; t.color = Color.white; t.raycastTarget = false;
            t.outlineWidth = 0.18f; t.outlineColor = new Color32(40, 22, 10, 200);
            t.text = s;
            return t;
        }

        // عدّاد: النص بيبلّش من جنب الأيقونة لليسار، سطر واحد بلا لفّ
        static void Pin(RTLTextMeshPro t)
        {
            var r = t.rectTransform; r.pivot = new Vector2(1f, 0.5f);
            t.textWrappingMode = TMPro.TextWrappingModes.NoWrap; t.overflowMode = TMPro.TextOverflowModes.Overflow;
        }

        Image Dot(RectTransform p, Vector2 pos, float size, Color c)
        {
            var g = new GameObject("Icon", typeof(RectTransform)); var r = g.GetComponent<RectTransform>();
            r.SetParent(p, false); r.anchorMin = r.anchorMax = new Vector2(1, 1); r.anchoredPosition = pos; r.sizeDelta = new Vector2(size, size);
            var i = g.AddComponent<Image>(); i.color = c; i.raycastTarget = false;
            return i;
        }
    }

    /// <summary>شاشة سودا/ذهبية للانتقالات.</summary>
    public static class ScreenFader
    {
        static Image img;
        static void Ensure()
        {
            if (img) return;
            var go = new GameObject("ScreenFader"); Object.DontDestroyOnLoad(go);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 100;
            var ig = new GameObject("Fill", typeof(RectTransform)); ig.transform.SetParent(go.transform, false);
            var r = ig.GetComponent<RectTransform>(); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            img = ig.AddComponent<Image>(); img.raycastTarget = false; img.color = new Color(0, 0, 0, 0);
            runner = go.AddComponent<FaderRunner>();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) =>
            {
                // رجعة من ذكرى لبيت ستي (أو أي مشهد ما فيه FadeInOnStart): الشاشة ما بتضل مغطّاية
                if (!img || img.color.a <= 0.01f || Object.FindFirstObjectByType<FadeInOnStart>()) return;
                runner.StopAllCoroutines(); runner.StartCoroutine(FadeOutLater(img.color));
            };
        }
        static FaderRunner runner;
        class FaderRunner : MonoBehaviour { }
        static IEnumerator FadeOutLater(Color c) { yield return new WaitForSecondsRealtime(0.25f); yield return FadeTo(0f, 1.4f, c); }

        public static IEnumerator FadeTo(float alpha, float time, Color col)
        {
            Ensure();
            float a0 = img.color.a;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, time))
            {
                img.color = new Color(col.r, col.g, col.b, Mathf.Lerp(a0, alpha, Mathf.SmoothStep(0, 1, t)));
                yield return null;
            }
            img.color = new Color(col.r, col.g, col.b, alpha);
        }

        public static void SetInstant(float alpha, Color col) { Ensure(); img.color = new Color(col.r, col.g, col.b, alpha); }
    }
}
