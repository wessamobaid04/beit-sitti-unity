using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// أرنب الغبرة: كبّة غبرة رمادية زغيرة بعيون كبار، بتنط حوالين البستان وبتسرق النوى.
    /// إذا لمستك: بتوقّعلك نواية (بتنط جنبك وبترجع تلقطها) وبتدفشك شوي. ما في موت.
    /// إذا ضوّيت عليها بنفخة الضو: بتعطس "بوف!" وبتصير فراشة مشمشية بتطير.
    /// </summary>
    public class DustBunny : MonoBehaviour
    {
        static float nextHint;
        public Vector3 home; public float roam = 2.5f, speed = 1.6f, chaseRange = 3.5f;
        public Material butterflyWing;
        Vector3 target; float hopT; bool healed; float hitCooldown;
        Transform body;

        void Start()
        {
            home = transform.position; Pick();
            body = transform.childCount > 0 ? transform.GetChild(0) : transform;
            SirajLight.OnBurst += Burst;
        }
        void OnDestroy() { SirajLight.OnBurst -= Burst; }

        void Pick() { var c = Random.insideUnitCircle * roam; target = home + new Vector3(c.x, 0, c.y); }

        void Update()
        {
            if (healed) return;
            var p = SirajPlayer.I;
            Vector3 goal = target;
            if (p && Vector3.Distance(p.transform.position, home) < roam + chaseRange) goal = p.transform.position;
            if (p && Time.time > nextHint && Vector3.Distance(p.transform.position, transform.position) < chaseRange) { nextHint = Time.time + 12f; PlayHUD.I?.Say("F  نفخة ضو بتبعد الغبرة… وبتضوّي", 3f); }
            goal.y = home.y;
            Vector3 d = goal - transform.position; d.y = 0;
            if (d.magnitude < 0.2f && goal == target) Pick();
            // حركة نطّ نطّ
            hopT += Time.deltaTime * 5f;
            float hop = Mathf.Abs(Mathf.Sin(hopT)) * 0.18f;
            transform.position = new Vector3(transform.position.x, home.y + hop, transform.position.z) + Vector3.ClampMagnitude(d.normalized * speed * Time.deltaTime, d.magnitude);
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 6f);
            if (body) body.localScale = new Vector3(1f + hop, 1f - hop * 1.2f, 1f + hop);

            hitCooldown -= Time.deltaTime;
            if (p && hitCooldown <= 0 && Vector3.Distance(p.transform.position + Vector3.up * 0.2f, transform.position + Vector3.up * 0.15f) < 0.45f)
            {
                hitCooldown = 1.5f;
                p.Knock(transform.position, 4.5f);
                if (PlayHUD.I && PlayHUD.I.UseSeed()) DropSeed(p.transform.position);
            }
        }

        public Material seedMat;
        void DropSeed(Vector3 at)
        {
            // النواية بتنط جنبك وبتقدر ترجع تلقطها
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(g.GetComponent<Collider>());
            g.name = "DroppedSeed"; g.transform.localScale = new Vector3(0.12f, 0.16f, 0.12f);
            if (seedMat) g.GetComponent<Renderer>().sharedMaterial = seedMat;
            var off = Random.insideUnitCircle.normalized * 1.1f;
            g.transform.position = new Vector3(at.x + off.x, home.y + 0.3f, at.z + off.y);
            g.AddComponent<Pickup>().kind = Pickup.Kind.Seed;
        }

        void Burst(Vector3 c, float r)
        {
            if (healed) return;
            if (Vector3.Distance(c, transform.position) > r) return;
            healed = true;
            StartCoroutine(Heal());
        }

        IEnumerator Heal()
        {
            PlayAudio.I?.Play("poof", 0.7f);
            // بوف: بتنفخ وبتختفي
            for (float t = 0; t < 1; t += Time.deltaTime / 0.25f) { transform.localScale = Vector3.one * (1 + t * 0.6f); yield return null; }
            foreach (var rr in GetComponentsInChildren<Renderer>()) rr.enabled = false;
            PlayAudio.I?.Play("butterfly", 0.6f);
            Butterfly.Spawn(transform.position + Vector3.up * 0.2f, butterflyWing);
            yield return new WaitForSeconds(0.2f);
            Destroy(gameObject);
        }
    }
}
