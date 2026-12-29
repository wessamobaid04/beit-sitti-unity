using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>عقدة ضو بجذع جدّو المشمش: لازم توصلها (بالنباتات اللي بتزرعها) وتضوّي عليها.</summary>
    public class GlowKnot : MonoBehaviour
    {
        public bool lit; public System.Action onLit;
        public Renderer rend; public Light lamp;
        void Start() { SirajLight.OnBurst += Burst; }
        void OnDestroy() { SirajLight.OnBurst -= Burst; }
        void Update()
        {
            if (lit || !rend) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
            rend.material.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.2f) * (0.3f + pulse * 1.2f));
        }
        void Burst(Vector3 c, float r)
        {
            if (lit || !gameObject.activeInHierarchy) return;
            float d = Vector3.Distance(c, transform.position);
            if (d > r * 0.8f) return;
            foreach (var k in FindObjectsByType<GlowKnot>(FindObjectsSortMode.None))   // بس الأقرب بيضوي، كل وحدة لحالها
                if (k != this && !k.lit && k.gameObject.activeInHierarchy && Vector3.Distance(c, k.transform.position) < d) return;
            lit = true;
            if (rend) rend.material.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.45f) * 6f);
            if (lamp) lamp.intensity = 4f;
            PlayAudio.I?.Play("memory", 0.8f, 0);
            onLit?.Invoke();
        }
    }
}
