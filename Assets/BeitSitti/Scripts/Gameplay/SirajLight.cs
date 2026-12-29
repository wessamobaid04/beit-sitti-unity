using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// نفخة ضو سراج (F / زر الماوس اليمين / R1): موجة ضو دافية حوالين الشعلة.
    /// هي القدرة الوحيدة الجديدة بالغوطة: بتشفي الأشيا اللي غطّتها غبرة النسيان (ما بتأذي حدا).
    /// </summary>
    public class SirajLight : MonoBehaviour
    {
        public float radius = 2.4f, cooldown = 0.55f;
        public static System.Action<Vector3, float> OnBurst;
        float last = -10f;
        Light burstLight; Transform ring; Material ringMat;

        void Start()
        {
            var lg = new GameObject("BurstLight"); lg.transform.SetParent(transform, false); lg.transform.localPosition = Vector3.up * 0.3f;
            burstLight = lg.AddComponent<Light>(); burstLight.type = LightType.Point; burstLight.color = new Color(1f, 0.72f, 0.35f);
            burstLight.range = radius * 1.6f; burstLight.intensity = 0; burstLight.shadows = LightShadows.None;
            var r = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(r.GetComponent<Collider>());
            r.name = "BurstRing"; ring = r.transform; ring.SetParent(transform, false); ring.localPosition = Vector3.up * 0.2f; ring.localScale = Vector3.zero;
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            ringMat = new Material(sh);
            ringMat.SetFloat("_Surface", 1); ringMat.SetFloat("_Blend", 2);
            ringMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); ringMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            ringMat.SetFloat("_ZWrite", 0); ringMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); ringMat.renderQueue = 3100;
            ringMat.SetColor("_BaseColor", new Color(1f, 0.7f, 0.3f, 0f));
            r.GetComponent<Renderer>().sharedMaterial = ringMat;
            r.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Update()
        {
            var p = SirajPlayer.I;
            if (p && p.frozen) return;
            if (PlayInput.LightDown && Time.time - last > cooldown) { last = Time.time; StartCoroutine(Burst()); }
        }

        IEnumerator Burst()
        {
            PlayAudio.I?.Play("light", 0.7f, 0.03f);
            var flame = GetComponentInChildren<SirajFlame>();
            if (flame) { flame.brave = 1f; flame.happy = 1f; }
            OnBurst?.Invoke(transform.position + Vector3.up * 0.25f, radius);
            for (float t = 0; t < 1; t += Time.deltaTime / 0.45f)
            {
                float e = 1 - (1 - t) * (1 - t);
                burstLight.intensity = Mathf.Lerp(6f, 0f, t);
                ring.localScale = Vector3.one * Mathf.Lerp(0.2f, radius * 2f, e) / Mathf.Max(transform.lossyScale.x, 0.01f);
                ringMat.SetColor("_BaseColor", new Color(1f, 0.7f, 0.3f, 0.35f * (1 - t)));
                yield return null;
            }
            ring.localScale = Vector3.zero; burstLight.intensity = 0;
        }
    }
}
