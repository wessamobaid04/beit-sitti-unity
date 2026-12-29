using System.Collections;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// الموسيقى (Resources/Music): لحن لكل مكان، بيتبدّل بنعومة (crossfade)،
    /// وبيوطّى صوته لما الحكواتي يحكي. بيضل عايش بين المشاهد.
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        static MusicPlayer inst;
        public static MusicPlayer I { get { if (!inst) inst = new GameObject("Music (موسيقى)").AddComponent<MusicPlayer>(); return inst; } }

        AudioSource a, b; AudioSource cur;
        string curId; float baseVol = 0.42f, duck = 1f, duckTarget = 1f;

        void Awake()
        {
            inst = this; DontDestroyOnLoad(gameObject);
            a = Make(); b = Make(); cur = a;
            Hakawati.OnSpeaking += s => duckTarget = s ? 0.4f : 1f;
        }
        AudioSource Make() { var s = gameObject.AddComponent<AudioSource>(); s.loop = true; s.playOnAwake = false; s.spatialBlend = 0; s.volume = 0; s.priority = 10; return s; }

        /// <summary>بيشغّل لحن (بالاسم بدون امتداد). إذا هو نفسو شغّال ما بيعمل شي.</summary>
        public void Play(string id, float fade = 2f, float volume = 0.42f)
        {
            if (id == curId) return;
            var clip = Resources.Load<AudioClip>("Music/" + id); if (!clip) return;
            curId = id; baseVol = volume;
            var next = cur == a ? b : a;
            next.clip = clip; next.volume = 0; next.Play();
            StopAllCoroutines(); StartCoroutine(Cross(cur, next, fade));
            cur = next;
        }
        IEnumerator Cross(AudioSource from, AudioSource to, float t)
        {
            float v0 = from.volume;
            for (float k = 0; k < 1; k += Time.unscaledDeltaTime / Mathf.Max(0.05f, t))
            {
                from.volume = v0 * (1 - k); to.volume = baseVol * duck * k;
                yield return null;
            }
            from.Stop(); from.volume = 0; to.volume = baseVol * duck;
        }
        void Update()
        {
            duck = Mathf.MoveTowards(duck, duckTarget, Time.unscaledDeltaTime * 1.5f);
            if (cur && cur.isPlaying && cur.volume > 0.01f) cur.volume = Mathf.MoveTowards(cur.volume, baseVol * duck, Time.unscaledDeltaTime);
        }
    }

}
