using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>فراشة مشمشية: بتطير بلولب لفوق وبتختفي بين الشجر.</summary>
    public class Butterfly : MonoBehaviour
    {
        Transform wl, wr; float t; Vector3 start;
        public static void Spawn(Vector3 at, Material wing)
        {
            var g = new GameObject("Butterfly"); g.transform.position = at;
            var b = g.AddComponent<Butterfly>(); b.start = at;
            for (int i = 0; i < 2; i++)
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(w.GetComponent<Collider>());
                w.transform.SetParent(g.transform, false); w.transform.localScale = new Vector3(0.12f, 0.1f, 1);
                if (wing) w.GetComponent<Renderer>().sharedMaterial = wing;
                var pivot = new GameObject(i == 0 ? "L" : "R").transform; pivot.SetParent(g.transform, false);
                w.transform.SetParent(pivot, false); w.transform.localPosition = new Vector3(i == 0 ? -0.06f : 0.06f, 0, 0);
                if (i == 0) b.wl = pivot; else b.wr = pivot;
            }
        }
        void Update()
        {
            t += Time.deltaTime;
            float flap = Mathf.Sin(t * 28f) * 60f;
            if (wl) wl.localRotation = Quaternion.Euler(90, 0, flap);
            if (wr) wr.localRotation = Quaternion.Euler(90, 0, -flap);
            transform.position = start + new Vector3(Mathf.Sin(t * 2.2f) * 0.6f, t * 1.1f, Mathf.Cos(t * 1.7f) * 0.6f);
            transform.rotation = Quaternion.Euler(0, t * 90f, 0);
            if (t > 6f) Destroy(gameObject);
        }
    }
}
