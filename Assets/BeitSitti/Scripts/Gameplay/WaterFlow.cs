using System.Collections;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>مي بتجري: القوام بيمشي بالساقية.</summary>
    public class WaterFlow : MonoBehaviour
    {
        public Vector2 speed = new Vector2(0f, 0.25f);
        Material m; Vector2 off;
        void Start() { var r = GetComponent<Renderer>(); if (r) m = r.material; }
        void Update()
        {
            if (!m) return;
            off += speed * Time.deltaTime;
            m.SetTextureOffset("_BaseMap", off);
            m.SetTextureOffset("_BumpMap", off * 0.7f);
        }
    }
}
