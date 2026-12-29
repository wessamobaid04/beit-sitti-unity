using System.Collections;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>كرة طين/غبرة بتنرمى بقوس على سراج. إذا صابته بتدفشه لورا (ما في موت).</summary>
    public static class MudBall
    {
        static Material mat;
        public static void Launch(MonoBehaviour host, Vector3 from, Vector3 target, float time, Color col, float knock = 7f)
        { host.StartCoroutine(Fly(host, from, target, time, col, knock)); }

        static IEnumerator Fly(MonoBehaviour host, Vector3 a, Vector3 target, float time, Color col, float knock)
        {
            var p = SirajPlayer.I; if (!p) yield break;
            if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")); }
            var b = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(b.GetComponent<Collider>());
            b.name = "MudBall"; b.transform.localScale = Vector3.one * 0.55f;
            var r = b.GetComponent<Renderer>(); r.sharedMaterial = mat; r.material.color = col; if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", col);
            PlayAudio.I?.Play("throw", 0.6f);
            for (float t = 0; t < 1f; t += Time.deltaTime / time)
            {
                Vector3 pos = Vector3.Lerp(a, target, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 2.2f;
                b.transform.position = pos; b.transform.Rotate(300 * Time.deltaTime, 0, 0);
                if (p && Vector3.Distance(pos, p.transform.position + Vector3.up * 0.6f) < 0.85f) { host.StartCoroutine(Knock(p, pos, knock)); break; }
                yield return null;
            }
            Object.Destroy(b);
        }

        public static IEnumerator Knock(SirajPlayer p, Vector3 from, float knock)
        {
            var cc = p ? p.GetComponent<CharacterController>() : null; if (!cc) yield break;
            PlayHUD.I?.Say("آخ!", 1.2f); PlayAudio.I?.Play("hurt", 0.6f);
            Vector3 dir = p.transform.position - from; dir.y = 0; dir = dir.sqrMagnitude < 0.01f ? Vector3.back : dir.normalized;
            for (float t = 0; t < 0.35f; t += Time.deltaTime)
            { if (cc.enabled) cc.Move((dir * knock + Vector3.up * 2.5f) * (1f - t / 0.35f) * Time.deltaTime); yield return null; }
        }
    }
}
