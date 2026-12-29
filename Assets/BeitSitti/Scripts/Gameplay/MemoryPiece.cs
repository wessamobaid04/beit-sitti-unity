using System.Collections;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// قطعة من ذكرى ستي: بلّورة دهبية بتلف وبتنبض، حواليها ضو ناعم. لما يلمسها سراج بتطير لعندو،
    /// بتنضاف للإطار فوق، والحكواتي بيحكي كم قطعة باقية.
    /// </summary>
    public class MemoryPiece : MonoBehaviour
    {
        public int index;                 // 0،1 (القطعة التالتة بتعطيها الذكرى نفسها)
        public float radius = 1.0f;
        public Transform visual; public Light glow;
        public string clipOverride, lineOverride;   // عالم تاني (بردى) بيحط جملته
        Vector3 basePos; bool taken;

        static readonly string[] Lines = { "قطعة من الذكرى! لسّا في تنتين.", "كمان وحدة... الذكرى عم ترجع تبيّن." };
        static readonly string[] Clips = { "H08_Piece1", "H09_Piece2" };

        void Start() { basePos = transform.position; }

        void Update()
        {
            if (taken) return;
            float t = Time.time;
            transform.position = basePos + Vector3.up * Mathf.Sin(t * 1.8f) * 0.12f;
            if (visual) { visual.Rotate(0, 70f * Time.deltaTime, 0, Space.World); visual.localScale = Vector3.one * (1f + Mathf.Sin(t * 3.2f) * 0.06f); }
            if (glow) glow.intensity = 2.2f + Mathf.Sin(t * 3.2f) * 0.6f;
            var p = SirajPlayer.I; if (!p) return;
            if (Vector3.Distance(p.transform.position + Vector3.up * 0.4f, transform.position) < radius) StartCoroutine(Take(p.transform));
        }

        IEnumerator Take(Transform to)
        {
            taken = true;
            PlayAudio.I?.Play("memory", 0.8f, 0);
            PlayAudio.I?.Play("light", 0.5f, 0);
            var hud = PlayHUD.I; hud?.AddMemoryPiece();
            int n = hud ? hud.MemoryPieces : index + 1;
            int li = Mathf.Clamp(n - 1, 0, 1);
            if (!string.IsNullOrEmpty(lineOverride)) Hakawati.I.SayNow(clipOverride, lineOverride); else Hakawati.I.SayNow(Clips[li], Lines[li]);
            Vector3 s0 = transform.localScale, p0 = transform.position;
            for (float t = 0; t < 1; t += Time.deltaTime / 0.6f)
            {
                float e = t * t;
                transform.position = Vector3.Lerp(p0, to.position + Vector3.up * 0.6f, e) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.8f;
                transform.localScale = s0 * (1f - e * 0.9f);
                if (glow) glow.intensity = 4f * (1 - t);
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
