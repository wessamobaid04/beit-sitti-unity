using System.Collections;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>وحش الطحلب: ما بيرمي، بيتدحرج وبيهجم! زيح بآخر لحظة، فبيدوخ، وقتها بتبيّن عقدة بوجّه: قرّب واكبس F. تلات مرات (كل مرة أسرع).</summary>
    public class MossMonster : MonoBehaviour
    {
        public GlowKnot[] knots;
        public Renderer[] body;
        public Color healed = new Color(0.35f, 0.8f, 0.55f);
        public Transform dam, riverFill, browL, browR, face;
        public GameObject memoryGoal, flowers;
        public float arenaRadius = 8f, roam = 6.5f, chargeSpeed = 7f, speedUp = 2.2f, dizzyTime = 3.8f, hitKnock = 10f;
        public string[] lines = { "مين؟… مين عم يضوّي هون؟", "النهر… عم يدغدغني!", "شكراً يا سراج! هلّق بردى رجع يغنّي." };

        enum S { Sleep, Intro, Aim, Charge, Dizzy, Recover, Done }
        S st = S.Sleep; float t0; int lit; Color[] start; Vector3 home, target, chargeFrom; Transform stars;

        void Start()
        {
            home = transform.position;
            start = new Color[body.Length];
            for (int i = 0; i < body.Length; i++) start[i] = body[i].material.color;
            foreach (var k in knots) if (k) { k.onLit += OnKnot; k.gameObject.SetActive(false); }
            if (memoryGoal) memoryGoal.SetActive(false);
            if (flowers) flowers.SetActive(false);
            if (riverFill) riverFill.localScale = new Vector3(riverFill.localScale.x, riverFill.localScale.y, 0.001f);
            stars = new GameObject("DizzyStars").transform; stars.SetParent(transform, false); stars.localPosition = Vector3.up * 4.1f;
            for (int i = 0; i < 4; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(s.GetComponent<Collider>());
                s.transform.SetParent(stars, false); s.transform.localScale = Vector3.one * 0.28f;
                float a = i * Mathf.PI / 2f; s.transform.localPosition = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.1f;
                var r = s.GetComponent<Renderer>(); r.material.color = new Color(1f, 0.85f, 0.3f); if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", new Color(1f, 0.85f, 0.3f));
            }
            stars.gameObject.SetActive(false);
        }

        void Set(S s) { st = s; t0 = Time.time; }
        float T => Time.time - t0;

        void Update()
        {
            var p = SirajPlayer.I; Brows();
            if (!p || st == S.Done) return;
            float d = Flat(p.transform.position - transform.position).magnitude;
            switch (st)
            {
                case S.Sleep:
                    if (d < arenaRadius) { Set(S.Intro); StartCoroutine(Intro()); }
                    break;
                case S.Aim:   // بيلفّ عليك وبيرجف: رح يهجم
                    Face(p.transform.position, 6f);
                    transform.position = new Vector3(transform.position.x, home.y, transform.position.z) + Random.insideUnitSphere * 0.06f * T;
                    if (T > Mathf.Max(0.55f, 1.1f - lit * 0.2f)) { target = p.transform.position; chargeFrom = transform.position; Set(S.Charge); PlayAudio.I?.Play("rumble", 0.8f); }
                    break;
                case S.Charge:
                {
                    Vector3 dir = Flat(target - chargeFrom).normalized;
                    Vector3 next = transform.position + dir * (chargeSpeed + lit * speedUp) * Time.deltaTime;
                    Vector3 off = Flat(next - home); bool edge = off.magnitude > roam; if (edge) next = home + off.normalized * roam;
                    next.y = home.y + Mathf.Abs(Mathf.Sin(T * 12f)) * 0.25f;   // بيتنطنط وهوي يتدحرج
                    transform.position = next;
                    if (d < 2.4f) { StartCoroutine(MudBall.Knock(p, transform.position, hitKnock)); PlayHUD.I?.Say("دعسك! زيح بآخر لحظة…", 2f); Set(S.Recover); break; }
                    if (edge || Vector3.Dot(Flat(target - transform.position), dir) <= 0f) Dizzy();
                    break;
                }
                case S.Recover:
                    if (T > 1.2f) Set(S.Aim);
                    break;
                case S.Dizzy:
                    stars.Rotate(0, 220 * Time.deltaTime, 0);
                    transform.position = new Vector3(transform.position.x, home.y, transform.position.z);
                    if (T > dizzyTime) { stars.gameObject.SetActive(false); if (lit < knots.Length && knots[lit]) knots[lit].gameObject.SetActive(false); PlayHUD.I?.Say("صحي! انتبه…", 1.5f); Set(S.Aim); }
                    break;
            }
        }

        IEnumerator Intro()
        {
            MusicPlayer.I.Play("M_Grandpa", 1.5f, 0.42f); PlayAudio.I?.Play("rumble", 0.7f);
            if (PlayHUD.I) StartCoroutine(PlayHUD.I.ShowTitle("وحش الطحلب", "حارس بردى… الغبرة سدّت عليه النهر", 3f));
            PlayHUD.I?.Say(lines[0], 3f);
            yield return Hakawati.I.Say("HB5_Moss", "هاد وحش الطحلب... الغبرة سدّت عليه النهر وزعّلته. ضوّي عُقده التلاتة، وخلّي المي ترجع تمشي.");
            PlayHUD.I?.Say("رح يهجم عليك متدحرج! زيح بآخر لحظة… لما يدوخ، قرّب من العقدة اللي بتبيّن واكبس F", 5f);
            Objective(); Set(S.Aim);
        }

        void Dizzy()
        {
            Set(S.Dizzy); stars.gameObject.SetActive(true); PlayAudio.I?.Play("light", 0.4f);
            if (lit < knots.Length && knots[lit]) knots[lit].gameObject.SetActive(true);
            PlayHUD.I?.Say("دايخ! هلّق… قرّب من العقدة الضاوية واكبس F", 2.5f);
        }

        void Objective() => PlayHUD.I?.Hint(st == S.Done ? null : "ضوّي عُقد وحش الطحلب بـ F:  " + lit + " / " + knots.Length);

        void OnKnot()
        {
            lit++;
            float k = lit / (float)Mathf.Max(1, knots.Length);
            for (int i = 0; i < body.Length; i++) body[i].material.color = Color.Lerp(start[i], healed, k);
            PlayAudio.I?.Play("light", 0.7f, 0);
            stars.gameObject.SetActive(false);
            if (lit < knots.Length) { PlayHUD.I?.Say(lines[1] + "  (كل مرة بصير أسرع!)", 3f); Objective(); Set(S.Recover); }
            else StartCoroutine(Heal());
        }

        IEnumerator Heal()
        {
            Set(S.Done); PlayHUD.I?.Hint(null);
            PlayHUD.I?.Say(lines[lines.Length - 1], 4.5f);
            PlayAudio.I?.Play("memory", 0.6f, 0);
            Vector3 from = transform.position;
            for (float t = 0; t < 1; t += Time.deltaTime / 1.2f) { transform.position = Vector3.Lerp(from, home, Mathf.SmoothStep(0, 1, t)); yield return null; }
            transform.rotation = Quaternion.identity;
            if (flowers) flowers.SetActive(true);
            Vector3 d0 = dam ? dam.position : Vector3.zero;
            float full = riverFill && riverFill.GetComponent<WaterFill>() ? riverFill.GetComponent<WaterFill>().fullLength : 1f;
            for (float t = 0; t < 1; t += Time.deltaTime / 2.5f)
            {
                float e = Mathf.SmoothStep(0, 1, t);
                if (dam) dam.position = d0 + Vector3.down * 2.2f * e;
                if (riverFill) riverFill.localScale = new Vector3(riverFill.localScale.x, riverFill.localScale.y, Mathf.Max(0.001f, full * e));
                yield return null;
            }
            if (dam) dam.gameObject.SetActive(false);
            if (memoryGoal) memoryGoal.SetActive(true);
        }

        void Face(Vector3 pt, float speed)
        {
            Vector3 look = Flat(transform.position - pt);   // الوجه عالـ -z: فالـ forward لازم يكون عكس سراج
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * speed);
        }

        void Brows()
        {
            if (face) face.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 1.6f) * 0.03f);
            float a = st == S.Done ? -12f : st == S.Dizzy ? 0f : st == S.Aim || st == S.Charge ? 28f : 18f;
            if (browL) browL.localRotation = Quaternion.Euler(0, 0, a);
            if (browR) browR.localRotation = Quaternion.Euler(0, 0, -a);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }
}
