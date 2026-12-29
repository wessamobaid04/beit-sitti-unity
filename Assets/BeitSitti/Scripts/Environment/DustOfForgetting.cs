using System.Collections.Generic;
using UnityEngine;

namespace BeitSitti
{
    /// <summary>
    /// غبار النسيان (رمز المرض — مش عدو): غيمة من كتل دخان ناعمة بتلحق "رأس" بتأخير (follow-through)،
    /// وفيها "إيد" (tendril) بتمدّ لعند سراج. وين ما يمرق بياكل اللون (شيدر MemoryColorBubble عبر _MemDust).
    /// متل GRIS: الظلمة بتعيق وبتخوّف، بس ما بتقتل.
    /// </summary>
    [ExecuteAlways]
    public class DustOfForgetting : MonoBehaviour
    {
        [Header("التحكّم (بيتحرّكوا من المشهد/التايملاين)")]
        public Vector3 head;
        [Range(0, 1.5f)] public float scale = 1f;
        [Range(0, 1)] public float reach;          // الإيد
        public Vector3 reachTarget;
        [Range(0, 1)] public float fade = 1f;
        public float colourEatRadius = 1.15f;

        [Header("البنا")]
        public Mesh blobMesh;
        public Material blobMaterial;
        public int bodyBlobs = 22, reachBlobs = 7;
        public ParticleSystem ash;

        public bool externalTime; public float time;

        readonly List<Transform> blobs = new List<Transform>();
        readonly List<Vector3> offs = new List<Vector3>(), pos = new List<Vector3>();
        readonly List<float> rad = new List<float>(), lagK = new List<float>(), seed = new List<float>();
        MaterialPropertyBlock mpb;
        static readonly int ID_T = Shader.PropertyToID("_DustTime"), ID_D = Shader.PropertyToID("_MemDust"),
                            ID_F = Shader.PropertyToID("_Fade"), ID_S = Shader.PropertyToID("_Seed");
        static readonly Vector4[] DustBuf = new Vector4[4];

        public void Build()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                if (transform.GetChild(i).name.StartsWith("Blob_")) DestroyImmediate(transform.GetChild(i).gameObject);
            blobs.Clear(); offs.Clear(); pos.Clear(); rad.Clear(); lagK.Clear(); seed.Clear();
            var rnd = new System.Random(11);
            float R() => (float)rnd.NextDouble();
            int n = bodyBlobs + reachBlobs;
            for (int i = 0; i < n; i++)
            {
                var g = new GameObject($"Blob_{i:00}");
                g.transform.SetParent(transform, false);
                g.AddComponent<MeshFilter>().sharedMesh = blobMesh;
                var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = blobMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
                blobs.Add(g.transform);
                bool body = i < bodyBlobs;
                Vector3 o = Random.insideUnitSphere;
                o = new Vector3((R() - 0.5f) * 1.3f, R() * 0.75f, (R() - 0.5f) * 1.3f);
                if (body && i < 4) o *= 0.3f;                      // قلب الغيمة
                offs.Add(o);
                rad.Add(body ? Mathf.Lerp(0.26f, 0.5f, R()) : Mathf.Lerp(0.16f, 0.07f, (i - bodyBlobs) / (float)reachBlobs));
                lagK.Add(body ? Mathf.Lerp(7f, 2.2f, i / (float)bodyBlobs) : 10f);   // الأخيرة بتتأخّر = ذيل
                seed.Add(R() * 50f);
                pos.Add(head);
            }
        }

        public void SnapTo(Vector3 p) { head = p; for (int i = 0; i < pos.Count; i++) pos[i] = p + offs[i] * 0.3f; }

        public void Step(float dt)
        {
            time += dt;
            Shader.SetGlobalFloat(ID_T, time);
            if (blobs.Count == 0 || blobs[0] == null) { Build(); SnapTo(head); }
            mpb ??= new MaterialPropertyBlock();
            Vector3 toT = reachTarget - head; toT.y = 0;
            float tdist = toT.magnitude; Vector3 tdir = tdist > 1e-3f ? toT / tdist : Vector3.forward;
            for (int i = 0; i < blobs.Count; i++)
            {
                bool body = i < bodyBlobs;
                Vector3 target; float r;
                if (body)
                {
                    float s = scale * (1f + 0.12f * Mathf.Sin(time * 1.7f + seed[i]));
                    Vector3 o = offs[i] * 0.85f * s;
                    o += new Vector3(Mathf.Sin(time * 0.9f + seed[i]), Mathf.Sin(time * 1.3f + seed[i] * 2f) * 0.6f, Mathf.Cos(time * 0.8f + seed[i])) * 0.1f * s;
                    // الكتل الأخيرة بتنمسح لورا (عكس اتجاه الإيد) = ذيل طويل
                    o -= tdir * (i / (float)bodyBlobs) * 0.55f * s;
                    target = head + o; r = rad[i] * s;
                }
                else
                {
                    float f = (i - bodyBlobs + 1) / (float)reachBlobs;
                    float along = f * Mathf.Max(0f, tdist - 0.12f) * reach;
                    Vector3 side = Vector3.Cross(Vector3.up, tdir);
                    target = head + tdir * along + Vector3.up * (0.18f + 0.12f * Mathf.Sin(f * 3.1f))
                           + side * Mathf.Sin(f * 5f + time * 3f) * 0.08f * reach;
                    r = rad[i] * Mathf.Clamp01(reach * 1.6f) * Mathf.Max(0.3f, scale);
                }
                float k = 1f - Mathf.Exp(-lagK[i] * dt);
                pos[i] = Vector3.Lerp(pos[i], target, k);
                Vector3 p = pos[i]; p.y = Mathf.Max(p.y, r * 0.35f);
                blobs[i].position = p;
                blobs[i].localScale = Vector3.one * Mathf.Max(0.0001f, r * 2f);
                var mr = blobs[i].GetComponent<MeshRenderer>();
                mr.GetPropertyBlock(mpb); mpb.SetFloat(ID_F, fade); mpb.SetFloat(ID_S, seed[i]); mr.SetPropertyBlock(mpb);
                mr.enabled = r > 0.004f && fade > 0.003f;
            }
            if (ash)
            {
                ash.transform.position = head + Vector3.up * 0.3f * scale;
                var em = ash.emission; em.rateOverTime = 28f * scale * fade;
            }
            // اللون اللي بياكلو
            DustBuf[0] = new Vector4(head.x, head.y + 0.2f, head.z, colourEatRadius * scale * fade);
            Vector3 tip = blobs.Count > 0 ? blobs[blobs.Count - 1].position : head;
            DustBuf[1] = new Vector4(tip.x, tip.y, tip.z, 0.45f * reach * fade);
            Vector3 tail = blobs.Count > bodyBlobs - 1 ? blobs[bodyBlobs - 1].position : head;
            DustBuf[2] = new Vector4(tail.x, tail.y, tail.z, 0.8f * scale * fade);
            DustBuf[3] = Vector4.zero;
            Shader.SetGlobalVectorArray(ID_D, DustBuf);
        }

        public static void ClearGlobals()
        {
            for (int i = 0; i < 4; i++) DustBuf[i] = Vector4.zero;
            Shader.SetGlobalVectorArray(ID_D, DustBuf);
        }

        public Vector3 TipPosition => blobs.Count > 0 ? blobs[blobs.Count - 1].position : head;

        void OnDisable() { ClearGlobals(); }
        void Update() { if (!externalTime) Step(Application.isPlaying ? Time.deltaTime : 1f / 60f); }
    }
}
