using System.Collections;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// الوصول للغوطة: الشاشة بتفتح من لون المشمش، وسراج بينزل من السما جوّا نقطة ضو مشمشية،
    /// بيوقع على كومة ورق مشمش، بيرتدّ شوي، وبيتطلّع حواليه. الكاميرا بتبلش عالية وبتنزل وراه.
    /// </summary>
    public class SirajArrival : MonoBehaviour
    {
        public float dropHeight = 7f, dropTime = 1.6f;
        public Light dropLight;
        public ParticleSystem landPuff;
        IEnumerator Start()
        {
            var p = SirajPlayer.I; if (!p) yield break;
            p.frozen = true;
            Vector3 land = p.transform.position, top = land + Vector3.up * dropHeight;
            var cc = p.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
            p.transform.position = top;
            yield return new WaitForSeconds(0.6f);
            for (float t = 0; t < 1; t += Time.deltaTime / dropTime)
            {
                float e = t * t * (3f - 2f * t);
                p.transform.position = Vector3.Lerp(top, land, e) + Vector3.right * Mathf.Sin(t * 6f) * 0.25f * (1 - t);
                if (dropLight) { dropLight.transform.position = p.transform.position + Vector3.up * 0.3f; dropLight.intensity = 3f; }
                yield return null;
            }
            p.transform.position = land;
            if (landPuff) { landPuff.transform.position = land; landPuff.Play(); }
            PlayAudio.I?.Play("land", 0.8f);
            // ارتداد (squash & stretch)
            Vector3 s = p.transform.localScale;
            for (float t = 0; t < 1; t += Time.deltaTime / 0.5f)
            {
                float k = Mathf.Sin(t * Mathf.PI * 2f) * (1 - t) * 0.25f;
                p.transform.localScale = new Vector3(s.x * (1 + k), s.y * (1 - k), s.z * (1 + k));
                if (dropLight) dropLight.intensity = Mathf.Lerp(3f, 0f, t);
                yield return null;
            }
            p.transform.localScale = s;
            if (cc) cc.enabled = true;
            p.frozen = false;
            PlayCamera.I?.SnapBehind();
        }
    }
}
