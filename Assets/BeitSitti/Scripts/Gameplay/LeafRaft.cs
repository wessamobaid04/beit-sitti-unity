using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>ورقة تين عايمة عالتيار: بتحمل سراج من نقطة لنقطة وبترجع.</summary>
    public class LeafRaft : MonoBehaviour
    {
        public Vector3 from, to;
        public float speed = 1.6f, wait = 1.4f, carryRadius = 1.1f;
        float t, pause; int dir = 1; Vector3 last;
        CharacterController cc;

        void Start() { transform.position = from; last = from; pause = wait; }

        void Update()
        {
            var p = SirajPlayer.I;
            bool riding = false;
            if (p)
            {
                if (!cc) cc = p.GetComponent<CharacterController>();
                Vector3 d = p.transform.position - transform.position;
                riding = new Vector2(d.x, d.z).magnitude < carryRadius && d.y > -0.15f && d.y < 0.7f;
            }
            // بتستنّى سراج يطلع عليها قبل ما تمشي من أول نقطة
            if (pause > 0) { pause -= Time.deltaTime; if (dir == 1 && t <= 0f && !riding) pause = Mathf.Max(pause, 0.2f); }
            else
            {
                float len = Mathf.Max(0.1f, Vector3.Distance(from, to));
                t = Mathf.Clamp01(t + dir * speed * Time.deltaTime / len);
                if (t >= 1f || t <= 0f) { dir = -dir; pause = wait; }
            }
            float e = t * t * (3f - 2f * t);
            Vector3 pos = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(Time.time * 2.1f) * 0.04f;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.7f) * 3f, transform.eulerAngles.y + Mathf.Sin(Time.time * 0.8f) * 0.05f, Mathf.Cos(Time.time * 1.3f) * 3f);
            Vector3 delta = pos - last; last = pos;
            if (riding && cc && cc.enabled && !p.frozen) cc.Move(new Vector3(delta.x, 0, delta.z));
        }
    }
}
