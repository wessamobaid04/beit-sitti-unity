using System.Collections;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>تلميح بيطلع مرة وحدة لما توصل لمكان (بدل شاشة شرح طويلة).</summary>
    public class TutorialZone : MonoBehaviour
    {
        public string text; public float radius = 2.5f, seconds = 4f;
        bool shown;
        void Update()
        {
            var p = SirajPlayer.I; if (shown || !p) return;
            if (Vector3.Distance(p.transform.position, transform.position) < radius) { shown = true; PlayHUD.I?.Say(text, seconds); PlayAudio.I?.Play("prompt", 0.5f); }
        }
    }
}
