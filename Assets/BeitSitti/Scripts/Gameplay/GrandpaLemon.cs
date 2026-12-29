using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// جدّو الليمون: أقدم شجرة ليمون بالبستان. غبرة النسيان غطّته فنسي حاله وصار معصّب ورمادي
    /// وعم يرمي نوى مغبّرة. ما منقاتله: منوصل لتلات عقد ضو بجذعه ومنضوّيهن، وكل عقدة بترجّعله شوي من ذاكرته.
    /// المرحلة 1: نوى بطيئة. المرحلة 2: أسرع + أرانب غبرة. المرحلة 3: رشقات. بالآخر بيزهّر وبيبتسم.
    /// </summary>
    public class GrandpaLemon : MonoBehaviour
    {
        public GlowKnot[] knots;
        public GameObject[] phaseReveal;          // منصّات/بقع زرع بتبيّن مع كل مرحلة
        public Renderer[] barkAndLeaves;          // بترجعلهم ألوانهم شوي شوي
        public Color[] healedColors;
        public Transform face, browL, browR, mouth;
        public GameObject blossoms;               // زهر أبيض وزهري بالآخر
        public Material pitMat, shadowMat;
        public Transform throwFrom;
        public float arenaRadius = 7f;
        public GameObject bunnyPrefab; public Transform[] bunnySpawns;
        public GameObject memoryGoal;             // بيبيّن بعد ما يزهّر
        public Transform wobble;                  // بس الجذع والغصن بيتهزّوا (مش منصّات الزرع)
        public int Phase => phase;
        public string[] lines = { "مين؟… مين عم يضوّي هون؟", "هالضو… بعرفه من زمان…", "إيه… تذكّرت! ستّك كانت تقطف ليموني… وإنت زغير تركض حواليها!" };
        int phase; bool active, done; float nextThrow;
        Color[] greyColors;

        void Start()
        {
            greyColors = new Color[barkAndLeaves.Length];
            for (int i = 0; i < barkAndLeaves.Length; i++) if (barkAndLeaves[i]) greyColors[i] = barkAndLeaves[i].sharedMaterial.GetColor("_BaseColor");
            for (int i = 0; i < knots.Length; i++) { int k = i; knots[i].onLit = () => KnotLit(k); knots[i].gameObject.SetActive(i == 0); }
            if (blossoms) blossoms.SetActive(false);
            if (memoryGoal) memoryGoal.SetActive(false);
            for (int i = 0; i < phaseReveal.Length; i++) if (phaseReveal[i]) phaseReveal[i].SetActive(i == 0);
        }

        void Update()
        {
            var p = SirajPlayer.I; if (!p || done) return;
            float d = Vector3.Distance(p.transform.position, transform.position);
            if (!active && d < arenaRadius) { active = true; MusicPlayer.I.Play("M_Grandpa", 1.5f, 0.42f); Hakawati.I.SayNow("H10_GrandpaLemon", "هاد جدّو الليمون... غبرة النسيان مرّضتو. ضوّي عُقدو التلاتة، ورجّعلو لونو."); PlayAudio.I?.Play("rumble", 0.9f); PlayHUD.I?.Say(lines[0], 3f); nextThrow = Time.time + 2f; }
            if (!active) return;
            // الوجه بيطلّع عسراج، والحواجب معصّبة (بتهدى مع كل مرحلة)
            if (face) { Vector3 look = p.transform.position - face.position; look.y = 0; if (look.sqrMagnitude > 0.01f) face.rotation = Quaternion.Slerp(face.rotation, Quaternion.LookRotation(look), Time.deltaTime * 2f); }
            float anger = 1f - phase / 3f;
            if (browL) browL.localRotation = Quaternion.Euler(0, 0, -25f * anger);
            if (browR) browR.localRotation = Quaternion.Euler(0, 0, 25f * anger);
            if (mouth) mouth.localScale = new Vector3(1f, Mathf.Lerp(0.35f, 1f, 1 - anger), 1f);
            if (wobble) wobble.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * 1.5f * anger, 0, 0);

            if (d < arenaRadius + 3f && Time.time > nextThrow)
            {
                int count = phase == 2 ? 3 : 1;
                for (int i = 0; i < count; i++)
                {
                    Vector3 aim = p.transform.position + (i == 0 ? new Vector3(p.Velocity.x, 0, p.Velocity.z) * 0.6f : Random.insideUnitSphere * 1.5f);
                    aim.y = p.transform.position.y + 0.6f;
                    MudBall.Launch(this, throwFrom ? throwFrom.position : transform.position + Vector3.up * 3f, aim, phase == 0 ? 1.3f : 1.05f, new Color(0.55f, 0.5f, 0.42f), 7f);   // كرة غبرة بقوس، بتدفش
                }
                nextThrow = Time.time + (phase == 0 ? 2.6f : phase == 1 ? 1.9f : 2.2f);
            }
        }

        void Throw(Vector3 to, float flight)
        {
            PlayAudio.I?.Play("throw", 0.6f);
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(g.GetComponent<Collider>());
            g.name = "DustPit"; g.transform.localScale = new Vector3(0.18f, 0.24f, 0.18f);
            if (pitMat) g.GetComponent<Renderer>().sharedMaterial = pitMat;
            var s = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(s.GetComponent<Collider>());
            s.name = "PitShadow"; s.transform.localScale = new Vector3(0.2f, 0.005f, 0.2f);
            if (shadowMat) s.GetComponent<Renderer>().sharedMaterial = shadowMat;
            s.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var dp = g.AddComponent<DustPit>(); dp.from = throwFrom ? throwFrom.position : transform.position + Vector3.up * 3f; dp.to = to; dp.flight = flight; dp.shadow = s.transform;
        }

        void KnotLit(int k)
        {
            phase = k + 1;
            PlayAudio.I?.Play("rumble", 0.7f);
            float heal = phase / 3f;
            for (int i = 0; i < barkAndLeaves.Length; i++)
                if (barkAndLeaves[i] && i < healedColors.Length) barkAndLeaves[i].material.SetColor("_BaseColor", Color.Lerp(greyColors[i], healedColors[i], heal));
            if (phase < 3)
            {
                PlayHUD.I?.Say(lines[Mathf.Min(phase, lines.Length - 1)], 3.5f);
                knots[phase].gameObject.SetActive(true);
                if (phase < phaseReveal.Length && phaseReveal[phase]) phaseReveal[phase].SetActive(true);
                if (phase == 1 && bunnyPrefab && bunnySpawns != null) foreach (var sp in bunnySpawns) { var b = Instantiate(bunnyPrefab, sp.position, Quaternion.identity); b.SetActive(true); }
                nextThrow = Time.time + 3f;
            }
            else StartCoroutine(Bloom());
        }

        IEnumerator Bloom()
        {
            done = true;
            PlayHUD.I?.Say(lines[2], 4.5f);
            PlayAudio.I?.Play("bloom", 1f, 0);
            if (blossoms)
            {
                blossoms.SetActive(true);
                var tr = blossoms.transform; var s = tr.localScale;
                for (float t = 0; t < 1; t += Time.deltaTime / 1.6f) { tr.localScale = s * (1 - Mathf.Pow(1 - t, 3)) * (1 + 0.1f * Mathf.Sin(t * Mathf.PI)); yield return null; }
                tr.localScale = s;
            }
            if (browL) browL.localRotation = Quaternion.Euler(0, 0, 12f);
            if (browR) browR.localRotation = Quaternion.Euler(0, 0, -12f);
            if (mouth) mouth.localScale = Vector3.one * 1.2f;
            yield return new WaitForSeconds(1.5f);
            if (memoryGoal) memoryGoal.SetActive(true);
            MusicPlayer.I.Play("M_Ghouta", 3f, 0.4f);
        }
    }
}
