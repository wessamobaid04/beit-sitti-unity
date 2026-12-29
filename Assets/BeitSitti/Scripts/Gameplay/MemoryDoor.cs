using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using BeitSitti;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// باب الذكرى (خيار ب): كل عالم بيفتح من غرض من أغراض ستي. للغوطة: مرطبان مربى المشمش.
    /// المشهد: الكاميرا بتقرّب عالمرطبان، الغطا القماش بيرجف وبيطير، ضو مشمشي بيطلع مع شرار،
    /// صوت ستي "يا سراجي"، سراج بينط بقوس لجوّا المرطبان وهو عم يزغر، الكاميرا بتغطس وراه،
    /// والشاشة بتصير لون المشمش وبعدين منفوت عالعالم.
    /// </summary>
    public class MemoryDoor : Interactable
    {
        public string nextScene = "41_Play_Ghouta";
        public string promptText = "E  شمّ ريحة مربى ستي";
        public Transform lid;            // الغطا (قماشة) بيطير
        public Transform mouth;          // فم المرطبان (نقطة الغطسة)
        public Light glow;
        public ParticleSystem sparks;
        public Transform closeShot, diveShot;
        public AudioClip tetaVoice;
        public Color fadeColor = new Color(1f, 0.62f, 0.22f);
        bool going;

        public override string Prompt => going ? null : promptText;
        public override bool CanInteract => !going;
        public override void Interact() { going = true; StartCoroutine(Go()); }

        static float Ease(float t) => t * t * (3f - 2f * t);

        IEnumerator Go()
        {
            var p = SirajPlayer.I; if (p) p.frozen = true;
            var cam = PlayCamera.I;
            var flame = p ? p.GetComponentInChildren<SirajFlame>() : null;

            // 1) الكاميرا بتقرّب بهدوء
            if (cam && closeShot) cam.overrideShot = closeShot;
            Vector3 lidStart = lid ? lid.localPosition : Vector3.zero;
            Quaternion lidRot = lid ? lid.localRotation : Quaternion.identity;
            for (float t = 0; t < 1; t += Time.deltaTime / 1.4f)
            {
                if (cam) cam.overrideBlend = Ease(t);
                if (glow) glow.intensity = Mathf.Lerp(0.4f, 2f, t);
                if (lid) lid.localRotation = lidRot * Quaternion.Euler(Mathf.Sin(t * 40f) * 3f * t, 0, Mathf.Cos(t * 33f) * 3f * t);
                yield return null;
            }
            PlayAudio.I?.Play("portal", 0.9f, 0);
            if (tetaVoice) AudioSource.PlayClipAtPoint(tetaVoice, transform.position + Vector3.up, 1f);
            if (sparks) sparks.Play();
            if (flame) { flame.happy = 1f; flame.brave = 1f; }

            // 2) الغطا بيطير لفوق وبيلف، والضو بيفيض
            for (float t = 0; t < 1; t += Time.deltaTime / 1.1f)
            {
                float e = Ease(t);
                if (lid) { lid.localPosition = lidStart + Vector3.up * (e * 0.5f) + Vector3.right * (e * 0.18f); lid.localRotation = lidRot * Quaternion.Euler(e * 70f, e * 220f, e * 25f); }
                if (glow) glow.intensity = Mathf.Lerp(2f, 7f, e);
                yield return null;
            }

            // 3) سراج بينط بقوس لجوّا المرطبان وهو عم يزغر، والكاميرا بتلحقه
            if (cam && diveShot) { cam.overrideShot = diveShot; cam.overrideBlend = 1f; }
            Vector3 a = p ? p.transform.position : transform.position;
            Vector3 b = mouth ? mouth.position : transform.position + Vector3.up * 0.4f;
            Vector3 s0 = p ? p.transform.localScale : Vector3.one;
            Vector3 camFrom = cam ? cam.transform.position : Vector3.zero;
            PlayAudio.I?.Play("jump", 0.7f);
            for (float t = 0; t < 1; t += Time.deltaTime / 1.3f)
            {
                float e = Ease(t);
                if (p)
                {
                    Vector3 pos = Vector3.Lerp(a, b, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.9f;
                    p.transform.position = pos;
                    p.transform.localScale = s0 * Mathf.Lerp(1f, 0.15f, e * e);
                }
                if (glow) glow.intensity = Mathf.Lerp(7f, 14f, e);
                yield return null;
            }
            PlayAudio.I?.Play("splash", 0.5f);

            // 4) ومضة مشمشية، وبنفوت عالعالم
            yield return ScreenFader.FadeTo(1f, 0.9f, fadeColor);
            SceneManager.LoadScene(nextScene);
        }
    }
}
