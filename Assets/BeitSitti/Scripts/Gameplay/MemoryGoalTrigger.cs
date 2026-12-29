using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// آخر الغوطة: القطعة التالتة من ذكرى ستي (بتبيّن لما يزهّر جدّو الليمون).
    /// لما يلمسها سراج: الشاشة بتبيضّ، ومنشوف الذكرى نفسها — سراج الزغير وستو عم يركضو بين شجر الليمون
    /// والهوا عم يطيّر زهر الليمون، والحكواتي بيحكيها. بعدين بطاقة "الذكرى الأولى" ومنرجع لبيت ستي.
    /// </summary>
    public class MemoryGoalTrigger : MonoBehaviour
    {
        public string title = "الذكرى الأولى";
        public string subtitle = "ركض بين شجر الليمون… مع ستّي";
        public AudioClip voice;                       // صوت ستي بآخر الذكرى ("يا سراجي")
        public string returnScene = "40_Play_BeitSitti";
        public string memoryKey = "memory_ghouta";
        public string photoId = "Memory_Ghouta";      // Resources/Memories
        public string tetaLineId = "Siraj_GhoutaMemory"; // Resources/Teta (سراج بيحكي لستي)
        public string tetaLine = "بتتذكري يا ستّي لمّا كنّا نركض هون؟ كل ليمونة بهالغوطة بتعرف ضحكتِك يا ستّي.";

        [Header("مشهد الذكرى")]
        public GameObject vision;                     // المشهد (مطفي لحتى نحتاجه)
        public Transform camA, camB;                  // الكاميرا بتمشي من A لـ B
        public Transform kid, teta;                   // سراج الزغير وستي
        public Transform runFrom, runTo;              // طريق الركض

        public Transform visual; public Light glow;
        bool done;
        public static bool Playing;

        void Update()
        {
            if (visual && !done) visual.Rotate(0, 60f * Time.deltaTime, 0, Space.World);
            if (glow && !done) glow.intensity = 3f + Mathf.Sin(Time.time * 3f) * 0.8f;
            var p = SirajPlayer.I; if (done || !p) return;
            if (Vector3.Distance(p.transform.position, transform.position) < 1.6f) { done = true; StartCoroutine(Finish(p)); }
        }

        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        IEnumerator Finish(SirajPlayer p)
        {
            Playing = true;
            p.frozen = true;
            PlayHUD.I?.AddMemoryPiece();
            PlayAudio.I?.Play("bloom", 0.8f, 0);
            if (visual) visual.gameObject.SetActive(false);
            GameProgress.Set(memoryKey);
            var cream = new Color(1f, 0.95f, 0.8f);
            yield return new WaitForSeconds(0.6f);
            yield return ScreenFader.FadeTo(1f, 1.1f, cream);

            // ── الذكرى ──
            var pc = PlayCamera.I; Camera cam = pc ? pc.GetComponent<Camera>() : Camera.main;
            if (pc) pc.enabled = false;
            PlayHUD.I?.ShowMemoryFrame(false); PlayHUD.I?.ShowCounters(false);
            // وسام: بدل مشهد ركض بقلب اللعبة، صورة ذكرى حلوة لستي وسراج الزغير بين شجر الليمون، وستي بتحكي
            var photo = MemoryPhoto.Show(photoId);
            if (photo)
            {
                if (vision) vision.SetActive(false);
                PlayHUD.I?.NarrationLow(true); PlayHUD.I?.Hint(null);
                MusicPlayer.I.Play("M_Memory", 1.5f, 0.5f);
                StartCoroutine(ScreenFader.FadeTo(0f, 1.6f, cream));
                yield return new WaitForSeconds(1.4f);
                // الحكواتي بيقدّم الذكرى
                const string line = "ولمّا تجمّعت القطع... رجعت الذكرى. سراج الزغير، وستّو، عم يركضو بين شجر الليمون... والهوا العليل عم يحكي معهن.";
                yield return Hakawati.I.Say("H11_MemoryReturns", line, 6f);
                // ستي بتحكي (إذا في صوت إلها)
                var tv = Resources.Load<AudioClip>("Teta/" + tetaLineId);
                if (tv || voice)
                {
                    var clip = tv ? tv : voice;
                    var src = gameObject.AddComponent<AudioSource>(); src.spatialBlend = 0; src.clip = clip; src.volume = 1f; src.Play();
                    PlayHUD.I?.Narrate(tv ? tetaLine : "يا سراجي…", clip.length + 1f, tv ? "سراج" : "ستّي");
                    yield return new WaitForSeconds(clip.length + 1.2f);
                }
                else yield return new WaitForSeconds(2f);
                if (PlayHUD.I) yield return PlayHUD.I.ShowTitle(title, subtitle, 3.6f);
                yield return ScreenFader.FadeTo(1f, 1.2f, cream);
                photo.Hide();
            }
            else
            {
                if (voice) AudioSource.PlayClipAtPoint(voice, transform.position, 1f);
                yield return ScreenFader.FadeTo(0f, 0.8f, cream);
                if (PlayHUD.I) yield return PlayHUD.I.ShowTitle(title, subtitle, 4f);
            }
            yield return ScreenFader.FadeTo(1f, 1.2f, cream);
            Playing = false;
            SceneManager.LoadScene(returnScene);
        }
    }
}
