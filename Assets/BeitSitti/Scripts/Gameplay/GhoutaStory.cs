using System.Collections;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>أول ما يوصل سراج للغوطة: الحكواتي بيحكي الهدف (جمع قطع ذكرى ستي) وبيطلع إطار الذكرى فوق.</summary>
    public class GhoutaStory : MonoBehaviour
    {
        public float delay = 4.2f;
        public string music = "M_Ghouta", clip = "H07_GhoutaArrive";
        public string line = "هي الغوطة الشرقية... ريحة الليمون، والهوا العليل. هون تفرّقت ذكرى ستّي. جمّع قطعها يا سراج... قطعة، قطعة.";
        IEnumerator Start()
        {
            MusicPlayer.I.Play(music, 2.5f, 0.4f);
            yield return new WaitForSeconds(delay);
            PlayHUD.I?.ShowMemoryFrame(true);
            yield return Hakawati.I.Say(clip, line);
        }
    }
}
