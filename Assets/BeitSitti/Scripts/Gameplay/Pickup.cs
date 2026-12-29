using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti.Gameplay
{
    // ───────────────────────── مجمّعات ─────────────────────────
    public class Pickup : MonoBehaviour
    {
        public enum Kind { Seed, Spark }
        public Kind kind;
        public float collectRadius = 0.6f;
        Vector3 basePos; bool taken; float phase;

        void Start() { basePos = transform.position; phase = Random.value * 6f; if (kind == Kind.Spark && PlayHUD.I) PlayHUD.I.SparksTotal++; }

        void Update()
        {
            if (taken) return;
            transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 2.2f + phase) * 0.08f;
            transform.Rotate(0, 90f * Time.deltaTime, 0, Space.World);
            var p = SirajPlayer.I; if (!p) return;
            if (Vector3.Distance(p.transform.position + Vector3.up * 0.25f, transform.position) < collectRadius) StartCoroutine(Collect(p.transform));
        }

        IEnumerator Collect(Transform to)
        {
            taken = true;
            if (kind == Kind.Seed) { PlayAudio.I?.Play("seed", 0.8f); PlayHUD.I?.AddSeed(); }
            else { PlayAudio.I?.PlaySpark(); PlayHUD.I?.AddSpark(); }
            Vector3 s0 = transform.localScale;
            for (float t = 0; t < 1; t += Time.deltaTime / 0.35f)
            {
                transform.position = Vector3.Lerp(transform.position, to.position + Vector3.up * 0.4f, t);
                transform.localScale = s0 * (1f - t);
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
