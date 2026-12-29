using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace BeitSitti.Intro
{
    /// <summary>بين لقطة ستي حاملة سراج الزغير ولقطة سراج الكبير بالحارات: شاشة سودا ناعمة و«بعد ١٢ سنة…»</summary>
    public class IntroTimeCard : MonoBehaviour
    {
        public VideoPlayer video;
        public TMP_FontAsset font;
        public float at = 50.8f, fadeIn = 0.7f, hold = 2.2f, fadeOut = 0.9f;
        public string text = "بعد اثنتي عشرة سنة…";
        Image black; RTLTextMeshPro label; float t = -1f; bool done;

        static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void Start()
        {
            var go = new GameObject("TimeCard"); go.transform.SetParent(transform, false);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 90;
            var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080);
            var b = new GameObject("Black", typeof(RectTransform)); b.transform.SetParent(go.transform, false);
            var br = b.GetComponent<RectTransform>(); br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;
            black = b.AddComponent<Image>(); black.color = new Color(0.04f, 0.03f, 0.02f, 0); black.raycastTarget = false;
            var l = new GameObject("Label", typeof(RectTransform)); l.transform.SetParent(go.transform, false);
            var lr = l.GetComponent<RectTransform>(); lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.5f); lr.sizeDelta = new Vector2(1400, 220);
            label = l.AddComponent<RTLTextMeshPro>(); if (font) label.font = font;
            label.fontSize = 96; label.alignment = TextAlignmentOptions.Center; label.color = new Color(1f, 0.86f, 0.6f, 0); label.raycastTarget = false;
            label.text = text.Replace("١٢", "اثنتي عشرة").Replace("12", "اثنتي عشرة");   // RTL كان يقلب الرقم (٢١)
        }

        void Update()
        {
            if (!video) video = GetComponent<VideoPlayer>();   // IntroCinematic بيضيفه وقت التشغيل
            if (done || !video) return;
            if (t < 0f) { if (video.isPlaying && video.time >= at) t = 0f; else return; }
            t += Time.unscaledDeltaTime;
            float a = S(t / fadeIn);                                   // الفيديو بيغمق
            if (t >= fadeIn && video.isPlaying) video.Pause();
            float tx = S((t - fadeIn) / 0.6f) * (1f - S((t - fadeIn - hold + 0.5f) / 0.5f));   // الكتابة بتطلع وبتختفي
            float end = fadeIn + hold;
            if (t >= end && !video.isPlaying) video.Play();
            if (t >= end) a = 1f - S((t - end) / fadeOut);
            black.color = new Color(0.04f, 0.03f, 0.02f, a);
            label.color = new Color(1f, 0.86f, 0.6f, tx);
            label.rectTransform.anchoredPosition = new Vector2(0, -8f * (1f - tx));
            if (t >= end + fadeOut) { done = true; black.color = Color.clear; label.color = Color.clear; }
        }
    }
}
