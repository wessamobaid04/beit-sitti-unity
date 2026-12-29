using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using BeitSitti;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// بيت ستي (المحور): كل ما تقرّب الشعلة من الليمونة، البيت بيرجعلو لونه شوي شوي
    /// وخطوط الحجر الملوّن بتنبض بالضو لتدلّك على الطريق (بدل الأسهم والكتابة).
    /// </summary>
    public class HubGuide : MonoBehaviour
    {
        public CourtyardMood mood;
        public Transform lemonTree;
        public Renderer[] inlay;
        public Color glow = new Color(1f, 0.62f, 0.25f);
        public float startRestore = 0.25f, nearRestore = 0.8f;
        [HideInInspector] public float forced = -1;
        MaterialPropertyBlock mpb;

        void Start()
        {
            mpb = new MaterialPropertyBlock();
            foreach (var r in inlay) if (r) r.sharedMaterial.EnableKeyword("_EMISSION");
        }

        void Update()
        {
            var p = SirajPlayer.I; if (!p) return;
            float d = Vector3.Distance(p.transform.position, lemonTree.position);
            float k = Mathf.InverseLerp(9f, 1.5f, d);
            float target = forced >= 0 ? forced : Mathf.Lerp(startRestore, nearRestore, k);
            if (mood) mood.SetRestored(Mathf.MoveTowards(mood.memoryRestored, target, Time.deltaTime * 0.6f));

            // نبضة ضو بتمشي على الخطوط باتجاه الليمونة
            for (int i = 0; i < inlay.Length; i++)
            {
                var r = inlay[i]; if (!r) continue;
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f - i * 0.9f);
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_EmissionColor", glow * (0.4f + wave * 1.6f));
                r.SetPropertyBlock(mpb);
            }
        }
    }
}
