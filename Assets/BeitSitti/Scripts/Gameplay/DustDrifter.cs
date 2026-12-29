using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti.Gameplay
{
    /// <summary>غبرة النسيان: بتسرح رايحة جاية. إذا لمستك بترجعك لآخر قنديل (بدون موت).</summary>
    public class DustDrifter : MonoBehaviour
    {
        public Vector3 a, b; public float speed = 0.25f, touchRadius = 1.4f; float t;
        void Update()
        {
            t += Time.deltaTime * speed;
            transform.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0, 1, Mathf.PingPong(t, 1)));
            transform.Rotate(0, 20f * Time.deltaTime, 0);
            var p = SirajPlayer.I;
            if (p && !p.frozen && Vector3.Distance(p.transform.position, transform.position) < touchRadius) p.Respawn();
        }
    }
}
