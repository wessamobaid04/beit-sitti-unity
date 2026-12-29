using System.Collections;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// الحكواتي: صوت الراوي (نفس صوت فيديو البداية). بيحكي جمل من Resources/Hakawati
    /// وبيطلع كلامو كترجمة تحت الشاشة. جملة وحدة بالمرة، والجديدة بتستنى القديمة تخلص.
    /// </summary>
    public class Hakawati : MonoBehaviour
    {
        static Hakawati inst;
        public static Hakawati I
        {
            get
            {
                if (!inst) inst = new GameObject("Hakawati (الحكواتي)").AddComponent<Hakawati>();
                return inst;
            }
        }

        AudioSource src;
        public bool Busy { get; private set; }
        public static System.Action<bool> OnSpeaking;   // للموسيقى: بتوطّي صوتها وقت الحكي

        void Awake()
        {
            inst = this; DontDestroyOnLoad(gameObject);
            src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 0; src.volume = 1f; src.priority = 0;
        }

        /// <summary>بيحكي الجملة وبيرجع لما تخلص (استعمله بـ yield return).</summary>
        public IEnumerator Say(string clipId, string subtitle, float minSeconds = 2.5f)
        {
            while (Busy) yield return null;
            Busy = true; OnSpeaking?.Invoke(true);
            var clip = string.IsNullOrEmpty(clipId) ? null : Resources.Load<AudioClip>("Hakawati/" + clipId);
            float len = clip ? clip.length : Mathf.Max(minSeconds, subtitle.Length * 0.08f);
            if (clip) src.PlayOneShot(clip);
            PlayHUD.I?.Narrate(subtitle, len + 0.6f);
            float t = 0;
            while (t < len + 0.25f) { if (!PlayHUD.Paused) t += Time.unscaledDeltaTime; yield return null; }
            Busy = false; OnSpeaking?.Invoke(false);
        }

        /// <summary>بيحكي بدون ما يستنّى (لما ما بدنا نوقّف شي).</summary>
        public void SayNow(string clipId, string subtitle) => StartCoroutine(Say(clipId, subtitle));

        void Update() { src.pitch = 1f; if (PlayHUD.Paused && src.isPlaying) src.Pause(); else if (!PlayHUD.Paused) src.UnPause(); }
    }
}
