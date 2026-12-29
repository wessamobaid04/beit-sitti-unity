using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using BeitSitti;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// قلب الليمونة: اضغط E، الجذور بتضوي، صوت ستي "يا سراجي"، الكاميرا بتغطس بالجذع،
    /// الشاشة بتصير ذهبية، وبنفوت على عالم الغوطة.
    /// </summary>
    public class LemonTreePortal : Interactable
    {
        public string nextScene = "41_Play_Ghouta";
        public Light rootLight;
        public Renderer[] roots;
        public Transform diveShot;
        public HubGuide guide;
        public AudioClip tetaVoice;
        bool going;

        public override string Prompt => going ? null : "E  فوت لقلب الليمونة";
        public override bool CanInteract => !going;

        public override void Interact() { going = true; StartCoroutine(Go()); }

        IEnumerator Go()
        {
            var p = SirajPlayer.I; if (p) p.frozen = true;
            if (guide) guide.forced = 1f;
            PlayAudio.I?.Play("portal", 0.9f, 0);
            if (tetaVoice) AudioSource.PlayClipAtPoint(tetaVoice, transform.position + Vector3.up, 1f);
            var cam = PlayCamera.I;
            if (cam && diveShot) cam.overrideShot = diveShot;
            for (float t = 0; t < 1; t += Time.deltaTime / 2.6f)
            {
                if (rootLight) rootLight.intensity = Mathf.Lerp(0, 9f, t);
                foreach (var r in roots) if (r) r.material.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.3f) * (t * 6f));
                if (cam) cam.overrideBlend = Mathf.SmoothStep(0, 1, t);
                if (p) p.transform.position = Vector3.Lerp(p.transform.position, transform.position + Vector3.up * 0.6f, t * 0.05f);
                yield return null;
            }
            yield return ScreenFader.FadeTo(1f, 1.0f, new Color(1f, 0.85f, 0.55f));
            SceneManager.LoadScene(nextScene);
        }
    }
}
