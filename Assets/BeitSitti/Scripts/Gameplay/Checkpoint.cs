using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti.Gameplay
{
    /// <summary>قنديل: أول ما يقرّب سراج بيضوي وبيصير نقطة الرجعة.</summary>
    public class Checkpoint : MonoBehaviour
    {
        public Light lamp; public Renderer glass; public Color on = new Color(1f, 0.7f, 0.3f);
        bool lit;
        void Update()
        {
            var p = SirajPlayer.I; if (!p || lit) return;
            if (Vector3.Distance(p.transform.position, transform.position) < 1.3f)
            {
                lit = true; p.SetCheckpoint(transform.position + transform.forward * 0.8f, transform.rotation);
                PlayAudio.I?.Play("lantern", 0.6f, 0);
                StartCoroutine(Glow());
            }
        }
        IEnumerator Glow()
        {
            for (float t = 0; t < 1; t += Time.deltaTime / 0.8f)
            {
                if (lamp) lamp.intensity = Mathf.Lerp(0, 3f, t);
                if (glass) glass.material.SetColor("_EmissionColor", on * (t * 4f));
                yield return null;
            }
        }
    }
}
