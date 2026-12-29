using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti.Gameplay
{
    /// <summary>بوابة الساقية: بترفعها فبتمشي المي بالساقية الفرعية وبيتبلّل التراب.</summary>
    public class WaterGate : Interactable
    {
        public Transform gate;
        public Transform water;          // بتكبر على طول الساقية
        public PlantSpot[] irrigates;
        public float raise = 1.1f;
        bool open;
        public override string Prompt => open ? null : "E  ارفع بوابة الساقية";
        public override bool CanInteract => !open;

        void Start() { if (water) water.localScale = new Vector3(water.localScale.x, water.localScale.y, 0.001f); }

        public override void Interact() { open = true; radius = 0; StartCoroutine(Open()); }

        IEnumerator Open()
        {
            PlayAudio.I?.Play("gate", 0.9f, 0);
            Vector3 g0 = gate.localPosition;
            float fullZ = water ? water.GetComponent<WaterFill>()?.fullLength ?? 1f : 1f;
            for (float t = 0; t < 1; t += Time.deltaTime / 1.6f)
            {
                gate.localPosition = g0 + Vector3.up * raise * Mathf.SmoothStep(0, 1, Mathf.Clamp01(t * 2f));
                if (water) water.localScale = new Vector3(water.localScale.x, water.localScale.y, Mathf.Lerp(0.001f, fullZ, Mathf.Clamp01(t * 1.3f - 0.2f)));
                yield return null;
            }
            if (water) { water.localScale = new Vector3(water.localScale.x, water.localScale.y, fullZ); PlayAudio.Bed(null, water.position + water.forward * fullZ * 0.5f, "water", 0.5f, 9f); }
            foreach (var s in irrigates) { s.SetWet(true); yield return new WaitForSeconds(0.25f); PlayAudio.I?.Play("seed", 0.3f); }
        }
    }
}
