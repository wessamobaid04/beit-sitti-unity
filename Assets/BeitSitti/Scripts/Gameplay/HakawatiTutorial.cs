using System.Collections;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// تعليم بيت ستي بصوت الحكواتي: امشي ← نُطّ ← نطّة مزدوجة ← هدف اللعبة (جمع ذكريات ستي) ← روح عالليمونة واكبس E.
    /// كل خطوة بتستنى اللاعب يعملها فعلاً، والتلميح (زر بمربّع) بيضل ظاهر لحتى يعملها.
    /// إذا رجع من الغوطة: الحكواتي بيحكي إنو الذكرى رجعت للبيت.
    /// </summary>
    public class HakawatiTutorial : MonoBehaviour
    {
        public Transform lemonTree;
        bool jumped, doubleJumped;

        void OnEnable() { SirajPlayer.OnJump += J; SirajPlayer.OnDoubleJump += DJ; }
        void OnDisable() { SirajPlayer.OnJump -= J; SirajPlayer.OnDoubleJump -= DJ; }
        void J(Vector3 _) => jumped = true;
        void DJ(Vector3 _) => doubleJumped = true;

        IEnumerator Start()
        {
            MusicPlayer.I.Play("M_Hub_Night", 3f, 0.38f);
            yield return new WaitForSeconds(1.2f);
            var hk = Hakawati.I;

            // رجعة من بردى: ذكرى تانية بحارات الشام القديمة (الليوان)
            if (GameProgress.Has("memory_barada") && !GameProgress.Has("memory_barada_told"))
            {
                GameProgress.Set("memory_barada_told"); GameProgress.Set("tutorial_done");
                yield return new WaitForSeconds(1.5f);
                yield return hk.Say("H14_GoLiwan", "وهيك خلّصنا عالم نهر بردى... بس عنّا ذكرى تانية، بعالم حارات الشام القديمة. روح عالليوان يا سراج، هونيك الذكرى.");
                yield break;
            }
            // اللاعب رجع من أي عالم: التعليم ما بيرجع من الأول
            foreach (var f in GameProgress.All) if (f.StartsWith("memory_")) { GameProgress.Set("tutorial_done"); break; }
            // رجعة من عالم: الذكرى رجعت
            if (GameProgress.Has("memory_ghouta") && !GameProgress.Has("memory_ghouta_told"))
            {
                GameProgress.Set("memory_ghouta_told");
                yield return new WaitForSeconds(1.5f);
                yield return hk.Say("H13_GoBahra", "ذكرى الغوطة رجعت لبيت ستّي... بس لسّا في غيرها. روح لعند البحرة يا سراج، هونيك الذكرى اللي بعدها.");
                yield break;
            }
            if (GameProgress.Has("tutorial_done") && !AutoPilot.Running) yield break;

            var p = SirajPlayer.I; if (!p) yield break;

            // 1) امشي
            Vector3 start = p.transform.position;
            PlayHUD.I?.Hint("WASD  امشي لقدّام");
            yield return hk.Say("H01_Start", "وهيك... صار سراج شعلة صغيرة، أخفّ من الريشة. يلّا يا سراج... امشي لقدّام.");
            while (Flat(p.transform.position - start) < 2.2f) yield return null;
            PlayHUD.I?.Hint(null); PlayAudio.I?.Play("prompt", 0.4f, 0);
            yield return new WaitForSeconds(0.4f);

            // 2) نطّة
            jumped = false;
            PlayHUD.I?.Hint("Space  نُطّ");
            yield return hk.Say("H02_Jump", "شايف هالحجرة؟ الشعلة بتنطّ! اكبس مرّة... ونُطّ.");
            while (!jumped) yield return null;
            PlayHUD.I?.Hint(null);
            yield return new WaitForSeconds(0.7f);

            // 3) نطّة مزدوجة
            doubleJumped = false;
            PlayHUD.I?.Hint("Space ×2  نُطّ، وبالهوا نُطّ كمان مرّة");
            yield return hk.Say("H03_DoubleJump", "وإذا العالي ما بينطال بنطّة وحدة؟ نُطّ... وبقلب النطّة، نُطّ كمان مرّة!");
            while (!doubleJumped) yield return null;
            PlayHUD.I?.Hint(null); PlayAudio.I?.Play("light", 0.5f, 0);
            yield return new WaitForSeconds(0.9f);

            // 4) هدف اللعبة
            yield return hk.Say("H04_Memories", "ذكريات ستّي يا سراج... تفرّقت. بكل عالم من عوالم البيت، في ذكرى مخبّاية. وإنت يا شعلة... رح ترجّعها.");
            if (PlayHUD.I) StartCoroutine(PlayHUD.I.ShowTitle("اجمع ذكريات ستّي", "بكل عالم في ذكرى مخبّاية… من تلات قطع", 3.2f));

            // 5) روح عالليمونة
            PlayHUD.I?.Hint("روح لعند شجرة الليمون");
            yield return hk.Say("H05_GoLemon", "روح لعند شجرة الليمون... واكبس E. بقلب ورقاتها، في باب.");
            while (lemonTree && Flat(p.transform.position - lemonTree.position) > 3f) yield return null;
            PlayHUD.I?.Hint(null);
        }

        static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }
    }
}
