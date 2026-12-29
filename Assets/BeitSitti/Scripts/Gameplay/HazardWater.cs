using System.Collections;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>المي: إذا فاتت فيها الشعلة بترجع بلطف لآخر قنديل (بدون موت).</summary>
    public class HazardWater : MonoBehaviour
    {
        public bool active = true;
        Bounds b;
        Renderer r;
        void Start() { r = GetComponent<Renderer>(); Calc(); }
        void Calc() { b = r ? r.bounds : new Bounds(transform.position, transform.lossyScale); b.Expand(new Vector3(-0.1f, 0.1f, -0.1f)); }
        void Update()
        {
            Calc();
            var p = SirajPlayer.I; if (!active || p == null || p.frozen) return;
            Vector3 pos = p.transform.position + Vector3.up * 0.1f;
            if (b.Contains(pos)) p.Respawn();
        }
    }
}
