// مشهد حكاية خيال الظل (06_Intro_Video): بيبلش من الضو الدهبي تبع القائمة، ترجمة عربية متزامنة، تخطّي بالضغط المطوّل.
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.InputSystem;

namespace BeitSitti
{
    [System.Serializable] public class SubCue { public Sprite sprite; public float start, end; public bool teta; }

    public class IntroVideoPlayer : MonoBehaviour
    {
        public VideoPlayer video;
        public RawImage screen;
        public Image fade;                  // الضو الدهبي/الأسود فوق كل شي
        public Image subtitle;              // صورة سطر الترجمة
        public SubCue[] cues;
        public CanvasGroup skipGroup;       // «اضغط مطوّلاً للتخطّي»
        public Image skipRing;              // دائرة بتتعبى
        public string nextScene = "05_Intro_Door";
        public float holdToSkip = 1.1f;
        public Color startColor = new Color(1f, 0.8f, 0.48f);

        [Header("Preview (editor render)")]
        public bool externalTime; public float time; public float videoTime;

        float skipShow = -10f, hold, endAt = -1f, startT = -1f; bool loaded, started;

        static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void Start()
        {
            if (!Application.isPlaying) return;
            if (fade) fade.color = startColor;
            if (video)
            {
                video.prepareCompleted += v => { v.Play(); started = true; startT = time; };
                video.loopPointReached += v => { if (endAt < 0) endAt = time; };
                video.Prepare();
            }
        }

        void Update()
        {
            if (externalTime || !Application.isPlaying) return;
            bool any = (Keyboard.current != null && Keyboard.current.anyKey.isPressed) ||
                       (Mouse.current != null && (Mouse.current.leftButton.isPressed || Mouse.current.delta.ReadValue().sqrMagnitude > 4f)) ||
                       (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed);
            bool holding = (Keyboard.current != null && (Keyboard.current.spaceKey.isPressed || Keyboard.current.enterKey.isPressed || Keyboard.current.escapeKey.isPressed)) ||
                           (Mouse.current != null && Mouse.current.leftButton.isPressed) ||
                           (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed);
            float vt = video && video.isPlaying ? (float)video.time : (started ? (float)video.length : 0f);
            Step(Time.deltaTime, vt, any, holding);
        }

        public void Step(float dt, float vt, bool anyInput, bool holding)
        {
            time += dt; videoTime = vt;
            if (anyInput) skipShow = time;
            float since = time - skipShow;
            if (skipGroup) skipGroup.alpha = Mathf.MoveTowards(skipGroup.alpha, since < 2.5f || hold > 0 ? 1f : 0f, dt * 3f);
            hold = holding && endAt < 0 ? hold + dt : Mathf.MoveTowards(hold, 0, dt * 3f);
            if (skipRing) skipRing.fillAmount = Mathf.Clamp01(hold / holdToSkip);
            if (hold >= holdToSkip && endAt < 0) endAt = time;

            // ---- الترجمة ----
            if (subtitle)
            {
                SubCue cur = null; foreach (var c in cues) if (vt >= c.start - 0.15f && vt <= c.end + 0.25f) { cur = c; break; }
                if (cur != null)
                {
                    if (subtitle.sprite != cur.sprite) { subtitle.sprite = cur.sprite; subtitle.SetNativeSize(); }
                    float a = S((vt - (cur.start - 0.15f)) / 0.25f) * (1f - S((vt - cur.end) / 0.25f));
                    subtitle.color = new Color(1, 1, 1, a);
                    subtitle.rectTransform.anchoredPosition = new Vector2(0, 90f + 6f * (1f - a));
                }
                else subtitle.color = new Color(1, 1, 1, 0);
            }

            // ---- فيد: من الدهبي للفيديو، وبالآخر للأسود ----
            if (fade)
            {
                float inA = started || externalTime ? 1f - S((time - (externalTime ? 0f : startT)) / 1.4f) : 1f;
                float outA = endAt >= 0 ? S((time - endAt) / 0.7f) : 0f;
                Color c = outA > 0 ? Color.black : startColor;
                c.a = Mathf.Max(inA, outA); fade.color = c;
            }
            if (video && endAt >= 0) video.SetDirectAudioVolume(0, 1f - S((time - endAt) / 0.7f));
            if (Application.isPlaying && !loaded && endAt >= 0 && time - endAt > 0.8f) { loaded = true; SceneManager.LoadScene(nextScene); }
        }
    }
}
