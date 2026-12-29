using System.Collections;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>ورق ونباتات بتتمايل مع الهوا (حركة خفيفة بتعطي حياة للبستان).</summary>
    public class Sway : MonoBehaviour
    {
        public float amount = 2f, speed = 1.2f;
        Quaternion rest; float ph;
        void Start() { rest = transform.localRotation; ph = transform.position.x * 0.37f + transform.position.z * 0.21f; }
        void Update() { transform.localRotation = rest * Quaternion.Euler(Mathf.Sin(Time.time * speed + ph) * amount, 0, Mathf.Cos(Time.time * speed * 0.8f + ph) * amount * 0.6f); }
    }
}
