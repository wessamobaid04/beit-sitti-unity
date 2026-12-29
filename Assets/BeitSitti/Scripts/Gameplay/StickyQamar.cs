using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti.Gameplay
{
    /// <summary>ألواح قمر الدين: لزقة شوي، بتبطّئ المشي وبتقصّر النطّة.</summary>
    public class StickyQamar : MonoBehaviour
    {
        Bounds b;
        void Start() { b = GetComponent<Collider>().bounds; b.Expand(new Vector3(0, 0.5f, 0)); }
        void Update()
        {
            var p = SirajPlayer.I; if (!p) return;
            Vector3 pos = p.transform.position;
            bool on = b.Contains(pos) && pos.y >= b.max.y - 0.75f;
            if (on) { p.speedMul = 0.55f; p.jumpMul = 0.7f; inside = true; }
            else if (inside) { p.speedMul = 1; p.jumpMul = 1; inside = false; }
        }
        bool inside;
    }
}
