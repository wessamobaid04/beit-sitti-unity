using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti.Gameplay
{
    // ───────────────────────── زراعة النوى ─────────────────────────
    /// <summary>
    /// تراب جنب الساقية: إذا كان مبلول ومعك نواة، اضغط E فبتطلع نبتة مشمش سحرية.
    /// Step = عمود ورقة (درجة لفوق). Bridge = ورقة عريضة بتنمد فوق الساقية.
    /// </summary>
    public class PlantSpot : Interactable
    {
        public enum Kind { Step, Bridge }
        public Kind kind = Kind.Step;
        public float height = 1f;
        public float bridgeLength = 2.4f;
        public bool wet = true;
        public Renderer soil;
        public Material stemMat, leafMat, blossomMat;
        bool planted;

        public override string Prompt => planted ? null
            : !wet ? "التراب ناشف… لازم توصله المي أول"
            : (PlayHUD.I && PlayHUD.I.Seeds > 0) ? "E  ازرع بزرة ليمون"
            : "بدك بزرة ليمون لتزرع هون";
        public override bool CanInteract => !planted && wet && PlayHUD.I && PlayHUD.I.Seeds > 0;

        public void SetWet(bool w)
        {
            wet = w;
            if (soil) soil.material.color = w ? new Color(0.28f, 0.19f, 0.12f) : new Color(0.66f, 0.55f, 0.4f);
        }

        void Start() { SetWet(wet); }

        public override void Interact()
        {
            if (!PlayHUD.I.UseSeed()) return;
            planted = true; radius = 0;
            PlayAudio.I?.Play("sprout", 0.8f, 0);
            StartCoroutine(Grow());
        }

        IEnumerator Grow()
        {
            var plant = new GameObject("Sprout").transform; plant.SetParent(transform, false);
            GameObject top;
            if (kind == Kind.Step)
            {
                var stem = Prim(PrimitiveType.Cylinder, plant, new Vector3(0, height / 2f, 0), new Vector3(0.18f, height / 2f, 0.18f), stemMat);
                top = Prim(PrimitiveType.Cylinder, plant, new Vector3(0, height, 0), new Vector3(1.1f, 0.06f, 1.1f), leafMat);
                Prim(PrimitiveType.Sphere, plant, new Vector3(0.35f, height + 0.12f, 0.2f), Vector3.one * 0.22f, blossomMat, false);
                Prim(PrimitiveType.Sphere, plant, new Vector3(-0.3f, height + 0.1f, -0.25f), Vector3.one * 0.18f, blossomMat, false);
            }
            else
            {
                top = Prim(PrimitiveType.Cube, plant, new Vector3(0, 0.14f, bridgeLength / 2f), new Vector3(0.9f, 0.08f, bridgeLength), leafMat);
                Prim(PrimitiveType.Cylinder, plant, new Vector3(0, 0.1f, 0), new Vector3(0.22f, 0.1f, 0.22f), stemMat);
                for (int i = 1; i < 4; i++) Prim(PrimitiveType.Sphere, plant, new Vector3((i % 2 == 0 ? 0.35f : -0.35f), 0.22f, bridgeLength * i / 4f), Vector3.one * 0.16f, blossomMat, false);
            }
            // نمو مع نطّة زغيرة بالآخر (overshoot) حتى يحس اللاعب إنو صار شي حلو
            for (float t = 0; t < 1; t += Time.deltaTime / 0.9f)
            {
                float k = 1f + 0.15f * Mathf.Sin(t * Mathf.PI) * (1 - t);
                float s = Mathf.SmoothStep(0, 1, t) * k;
                plant.localScale = kind == Kind.Step ? new Vector3(s, Mathf.Max(0.01f, s), s) : new Vector3(Mathf.Max(0.01f, s), 1, Mathf.Max(0.01f, s));
                yield return null;
            }
            plant.localScale = Vector3.one;
        }

        static GameObject Prim(PrimitiveType t, Transform p, Vector3 pos, Vector3 scale, Material m, bool col = true)
        {
            var g = GameObject.CreatePrimitive(t); g.transform.SetParent(p, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            if (m) g.GetComponent<Renderer>().sharedMaterial = m;
            if (!col) Object.Destroy(g.GetComponent<Collider>());
            else if (t == PrimitiveType.Cylinder) { Object.DestroyImmediate(g.GetComponent<Collider>()); g.AddComponent<MeshCollider>().sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; }   // الكبسولة كانت تعمل فراغ فوق الورقة
            return g;
        }

        void OnDrawGizmos() { Gizmos.color = wet ? Color.cyan : Color.yellow; Gizmos.DrawWireSphere(transform.position, 0.5f); }
    }
}
