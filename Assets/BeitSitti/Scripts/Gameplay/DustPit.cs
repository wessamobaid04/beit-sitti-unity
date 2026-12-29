using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>نواية مغبّرة بيرميها جدّو المشمش: بتطير بقوس، ظلّها بيبيّن عالأرض قبل ما توصل.</summary>
    public class DustPit : MonoBehaviour
    {
        public Vector3 from, to; public float flight = 1.4f, arc = 3f;
        public Transform shadow;
        float t;
        void Update()
        {
            t += Time.deltaTime / flight;
            Vector3 p = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * arc;
            transform.position = p; transform.Rotate(400 * Time.deltaTime, 250 * Time.deltaTime, 0);
            if (shadow) { shadow.position = to + Vector3.up * 0.03f; shadow.localScale = Vector3.one * Mathf.Lerp(0.2f, 0.9f, t); }
            if (t >= 1f)
            {
                var pl = SirajPlayer.I;
                if (pl && Vector3.Distance(pl.transform.position, to) < 0.85f) pl.Knock(to, 5f);
                PlayAudio.I?.Play("land", 0.5f);
                if (shadow) Destroy(shadow.gameObject);
                Destroy(gameObject);
            }
        }
    }
}
