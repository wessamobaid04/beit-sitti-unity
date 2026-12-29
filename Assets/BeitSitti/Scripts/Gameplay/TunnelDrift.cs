using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>حركة خفيفة للورق والزهر بالنفق.</summary>
    public class TunnelDrift : MonoBehaviour
    {
        float phase, spin; Vector3 vel; Vector3 basePos;
        public void Init(float ph, float spinDeg, Vector3 v) { phase = ph; spin = spinDeg; vel = v; basePos = transform.position; }
        void Update()
        {
            float t = Time.time + phase;
            basePos += vel * Time.deltaTime;
            transform.position = basePos + new Vector3(Mathf.Sin(t * 1.3f), Mathf.Sin(t * 1.7f), Mathf.Cos(t * 1.1f)) * 0.04f;
            transform.Rotate(Vector3.forward, spin * Time.deltaTime, Space.Self);
        }
    }
}
