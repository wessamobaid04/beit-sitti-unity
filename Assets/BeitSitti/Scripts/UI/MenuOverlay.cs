// لوحات المنيو فوق الحوش: «الإعدادات» و«متأكد؟» (حكاية جديدة فوق حفظ قديم). كلها بتنبنى بالكود.
using System;
using BeitSitti.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BeitSitti
{
    public class MenuOverlay : MonoBehaviour
    {
        public static bool IsOpen;
        RectTransform root; CanvasGroup settingsGroup, confirmGroup, dimGroup;
        GameObject firstSettings, firstConfirm; Action onYes; GameObject returnFocus;
        static Sprite white;

        void Awake()
        {
            IsOpen = false;
            white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            var cgo = new GameObject("MenuOverlayCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(transform, false);
            var cv = cgo.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 50;
            var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
            root = (RectTransform)cgo.transform;

            var dim = Box("Dim", root, Vector2.zero, Vector2.zero, new Color(0.08f, 0.04f, 0.01f, 0.55f), true);
            dimGroup = dim.gameObject.AddComponent<CanvasGroup>(); dimGroup.alpha = 0; dimGroup.blocksRaycasts = false;

            // ---- الإعدادات ----
            var sp = Box("Settings", root, new Vector2(1000, 760), Vector2.zero, new Color(0.17f, 0.09f, 0.04f, 0.9f), false);
            settingsGroup = Group(sp);
            Label(sp, "L_SettingsTitle", new Vector2(0, 300));
            float y = 170;
            var vol = MakeSlider(sp, "L_Volume", y, GameSettings.Volume, 0f, 1f, v => GameSettings.Volume = v); y -= 110;
            MakeToggle(sp, "L_Subs", y, GameSettings.Subtitles, v => GameSettings.Subtitles = v); y -= 110;
            MakeToggle(sp, "L_Full", y, GameSettings.Fullscreen, v => GameSettings.Fullscreen = v); y -= 110;
            // حساسية الماوس مخفية هلأ: كاميرا اللعب بتلحق سراج لحالها (بلا ماوس). منرجّعها إذا صار في دوران بالماوس.
            // MakeSlider(sp, "L_Mouse", y, GameSettings.MouseSensitivity, 0.25f, 2f, v => GameSettings.MouseSensitivity = v);
            y -= 10;
            TextButton(sp, "B_ReplayIntro", new Vector2(160, y), () => { GameSettings.Save(); IntroCinematic.ForcePlay = true; SceneManager.LoadScene(SaveSystem.IntroScene); });
            TextButton(sp, "B_Back", new Vector2(-320, y), Close);
            firstSettings = vol.gameObject;

            // ---- متأكد؟ ----
            var cp = Box("Confirm", root, new Vector2(960, 360), Vector2.zero, new Color(0.17f, 0.09f, 0.04f, 0.92f), false);
            confirmGroup = Group(cp);
            Label(cp, "L_Confirm", new Vector2(0, 70));
            var yes = TextButton(cp, "B_Yes", new Vector2(190, -80), () => { var a = onYes; Close(); a?.Invoke(); });
            TextButton(cp, "B_No", new Vector2(-210, -80), Close);
            firstConfirm = yes;
        }

        public void OpenSettings() { Show(settingsGroup); Select(firstSettings); }
        public void Confirm(Action yes) { onYes = yes; Show(confirmGroup); Select(firstConfirm); }

        void Show(CanvasGroup g)
        {
            returnFocus = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            IsOpen = true; dimGroup.alpha = 1; dimGroup.blocksRaycasts = true;
            g.alpha = 1; g.interactable = g.blocksRaycasts = true;
        }
        public void Close()
        {
            GameSettings.Save();
            IsOpen = false; dimGroup.alpha = 0; dimGroup.blocksRaycasts = false;
            foreach (var g in new[] { settingsGroup, confirmGroup }) { g.alpha = 0; g.interactable = g.blocksRaycasts = false; }
            if (returnFocus) Select(returnFocus);
        }
        void Select(GameObject go) { if (EventSystem.current && go) EventSystem.current.SetSelectedGameObject(go); }

        void Update()
        {
            if (IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }

        // ── بناء ──
        static Sprite Spr(string n)
        {
            var tex = Resources.Load<Texture2D>("StartFlow/" + n);
            return tex ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f)) : null;
        }
        static RectTransform Box(string n, Transform p, Vector2 size, Vector2 pos, Color c, bool full)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image)); go.transform.SetParent(p, false);
            var r = (RectTransform)go.transform; var im = go.GetComponent<Image>(); im.sprite = white; im.color = c;
            if (full) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
            else { r.sizeDelta = size; r.anchoredPosition = pos; }
            return r;
        }
        static CanvasGroup Group(RectTransform r) { var g = r.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0; g.interactable = g.blocksRaycasts = false; return g; }
        static Image Label(RectTransform p, string spr, Vector2 pos)
        {
            var go = new GameObject(spr, typeof(RectTransform), typeof(Image)); go.transform.SetParent(p, false);
            var im = go.GetComponent<Image>(); im.sprite = Spr(spr); im.SetNativeSize(); im.raycastTarget = false;
            ((RectTransform)go.transform).anchoredPosition = pos; return im;
        }
        static GameObject TextButton(RectTransform p, string spr, Vector2 pos, Action click)
        {
            var im = Label(p, spr, pos); im.raycastTarget = true;
            var b = im.gameObject.AddComponent<Button>(); b.targetGraphic = im;
            var cb = b.colors; cb.normalColor = new Color(1, 1, 1, 0.9f); cb.highlightedColor = new Color(1f, 0.85f, 0.5f); cb.selectedColor = new Color(1f, 0.85f, 0.5f); cb.pressedColor = new Color(1f, 0.7f, 0.3f); b.colors = cb;
            b.onClick.AddListener(() => click());
            return b.gameObject;
        }
        // الكلمة يمين، والأداة يسار (قراءة عربية)
        static Slider MakeSlider(RectTransform p, string spr, float y, float v, float min, float max, Action<float> set)
        {
            var lab = Label(p, spr, new Vector2(0, y)); var lr = lab.rectTransform; lr.anchoredPosition = new Vector2(440 - lr.sizeDelta.x * 0.5f, y);
            var go = new GameObject("Slider_" + spr, typeof(RectTransform)); go.transform.SetParent(p, false);
            var r = (RectTransform)go.transform; r.sizeDelta = new Vector2(420, 26); r.anchoredPosition = new Vector2(-210, y);
            var bg = Box("Bg", r, Vector2.zero, Vector2.zero, new Color(0.36f, 0.2f, 0.09f, 1f), true);
            var fa = new GameObject("FillArea", typeof(RectTransform)); fa.transform.SetParent(r, false); var far = (RectTransform)fa.transform; far.anchorMin = Vector2.zero; far.anchorMax = Vector2.one; far.offsetMin = far.offsetMax = Vector2.zero;
            var fill = Box("Fill", far, Vector2.zero, Vector2.zero, new Color(1f, 0.78f, 0.38f, 1f), true);
            var ha = new GameObject("HandleArea", typeof(RectTransform)); ha.transform.SetParent(r, false); var har = (RectTransform)ha.transform; har.anchorMin = Vector2.zero; har.anchorMax = Vector2.one; har.offsetMin = new Vector2(12, 0); har.offsetMax = new Vector2(-12, 0);
            var h = Box("Handle", har, new Vector2(34, 46), Vector2.zero, new Color(1f, 0.93f, 0.8f, 1f), false);
            var s = go.AddComponent<Slider>(); s.fillRect = fill; s.handleRect = h; s.targetGraphic = h.GetComponent<Image>(); s.direction = UnityEngine.UI.Slider.Direction.RightToLeft;
            s.minValue = min; s.maxValue = max; s.value = v; s.onValueChanged.AddListener(x => set(x));
            var cb = s.colors; cb.highlightedColor = cb.selectedColor = new Color(1f, 0.8f, 0.4f); s.colors = cb;
            return s;
        }
        static Toggle MakeToggle(RectTransform p, string spr, float y, bool v, Action<bool> set)
        {
            var lab = Label(p, spr, new Vector2(0, y)); var lr = lab.rectTransform; lr.anchoredPosition = new Vector2(440 - lr.sizeDelta.x * 0.5f, y);
            var box = Box("Toggle_" + spr, p, new Vector2(54, 54), new Vector2(-393, y), new Color(0.36f, 0.2f, 0.09f, 1f), false);
            var mark = Box("Check", box, new Vector2(36, 36), Vector2.zero, new Color(1f, 0.78f, 0.38f, 1f), false);
            var t = box.gameObject.AddComponent<Toggle>(); t.targetGraphic = box.GetComponent<Image>(); t.graphic = mark.GetComponent<Image>(); t.isOn = v;
            var cb = t.colors; cb.highlightedColor = cb.selectedColor = new Color(1f, 0.8f, 0.4f); t.colors = cb;
            t.onValueChanged.AddListener(x => set(x));
            return t;
        }
    }
}
