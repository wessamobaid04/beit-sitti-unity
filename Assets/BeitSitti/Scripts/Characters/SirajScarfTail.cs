using UnityEngine;

namespace BeitSitti
{
    /// <summary>
    /// طرف الشال: سلسلة Verlet ناعمة (secondary motion) مع "ذاكرة شكل" بترجّعها لوضعها،
    /// وهوا خفيف، وتصادم مع جسم الشعلة. بتبني شريط صوف (mesh) كل فريم.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SirajScarfTail : MonoBehaviour
    {
        public Transform anchor;            // عقدة الشال
        public Transform frameRoot;         // فضاء الموديل (فوق = Y)
        public Vector3 bodyCenterLocal = new Vector3(0, 0.2f, 0);
        public Vector3 faceForwardLocal = Vector3.forward;
        Vector3 Fwd() => frameRoot.TransformDirection(faceForwardLocal).normalized;
        public float bodyRadius = 0.142f;
        public int segments = 12;
        public float length = 0.115f;
        public float width = 0.038f;
        public float stiffness = 55f;       // قديش بيرجع لشكلو
        public float damping = 0.86f;
        public float wind = 0.35f;
        [HideInInspector] public float time;

        Vector3[] p, pp;
        Mesh mesh;

        Vector3 Out()
        {
            Vector3 c = frameRoot.TransformPoint(bodyCenterLocal);
            Vector3 o = anchor.position - c; o -= frameRoot.up * Vector3.Dot(o, frameRoot.up);
            return o.sqrMagnitude > 1e-8f ? o.normalized : Fwd();
        }

        // الشكل المرتاح: نازل لتحت وبيلفّ لورا شوي (منحني S خفيف)
        Vector3 Target(int i)
        {
            float u = (float)i / segments;
            Vector3 o = Out();
            Vector3 back = -Fwd();
            Vector3 dir = (-frameRoot.up * (0.6f - 0.3f * u) + o * (0.55f - 0.35f * u) + back * (0.7f + 0.4f * u) + Vector3.Cross(frameRoot.up, o) * 0.45f * Mathf.Sin(u * 5.5f)).normalized;
            Vector3 q = anchor.position;
            float seg = length / segments;
            for (int k = 1; k <= i; k++)
            {
                float uk = (float)k / segments;
                Vector3 dk = (-frameRoot.up * (0.6f - 0.3f * uk) + o * (0.55f - 0.35f * uk) + back * (0.7f + 0.4f * uk) + Vector3.Cross(frameRoot.up, o) * 0.45f * Mathf.Sin(uk * 5.5f)).normalized;
                q += dk * seg;
            }
            return q;
        }

        public void ResetChain()
        {
            p = new Vector3[segments + 1]; pp = new Vector3[segments + 1];
            for (int i = 0; i <= segments; i++) { p[i] = Target(i); pp[i] = p[i]; }
        }

        public void Step(float dt)
        {
            if (!anchor || !frameRoot) return;
            if (p == null || p.Length != segments + 1) ResetChain();
            dt = Mathf.Clamp(dt, 1e-4f, 0.05f);
            const int SUB = 3;
            float h = dt / SUB;
            float seg = length / segments;
            Vector3 c = frameRoot.TransformPoint(bodyCenterLocal);
            float sc = frameRoot.lossyScale.y;
            for (int s = 0; s < SUB; s++)
            {
                time += h;
                p[0] = anchor.position; pp[0] = p[0];
                for (int i = 1; i <= segments; i++)
                {
                    float u = (float)i / segments;
                    Vector3 v = (p[i] - pp[i]) * damping;
                    pp[i] = p[i];
                    Vector3 acc = (Target(i) - p[i]) * stiffness * (1.2f - 0.6f * u);
                    acc += Vector3.down * 2.2f + Vector3.up * 0.9f * (1f - u);
                    float w = wind * u;
                    acc += new Vector3(Mathf.PerlinNoise(time * 1.3f, i * 0.21f) - 0.5f, 0, Mathf.PerlinNoise(i * 0.17f, time * 1.1f) - 0.5f) * w * 6f;
                    p[i] += v + acc * h * h;
                }
                for (int it = 0; it < 5; it++)
                {
                    p[0] = anchor.position;
                    for (int i = 0; i < segments; i++)
                    {
                        Vector3 d = p[i + 1] - p[i];
                        float len = d.magnitude; if (len < 1e-6f) continue;
                        float diff = (len - seg * sc) / len;
                        if (i == 0) p[1] -= d * diff;
                        else { p[i] += d * diff * 0.5f; p[i + 1] -= d * diff * 0.5f; }
                    }
                    for (int i = 1; i <= segments; i++)
                    {
                        Vector3 d = p[i] - c; float r = bodyRadius * sc;
                        if (d.sqrMagnitude < r * r) p[i] = c + d.normalized * r;
                    }
                }
            }
            Build();
        }

        public float thickness = 0.0065f;
        public int tassels = 6;

        // شريط صوف إلو سماكة (وش، ضهر، حافتين كريمية) + شرّابات كريمية بالآخر
        void Build()
        {
            if (mesh == null)
            {
                mesh = new Mesh { name = "ScarfTail" };
                mesh.MarkDynamic();
                GetComponent<MeshFilter>().sharedMesh = mesh;
            }
            int n = segments + 1;
            float sc = frameRoot.lossyScale.x;
            var verts = new System.Collections.Generic.List<Vector3>(n * 8 + tassels * 8);
            var uvs = new System.Collections.Generic.List<Vector2>(verts.Capacity);
            var tris = new System.Collections.Generic.List<int>(segments * 24 + tassels * 6);
            Vector3 o = Out();
            float along = 0;
            var L = new Vector3[n]; var R = new Vector3[n]; var Nn = new Vector3[n]; var T = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 t = (i < segments ? p[i + 1] - p[i] : p[i] - p[i - 1]).normalized;
                Vector3 side = Vector3.Cross(t, o).normalized;
                Vector3 nrm = Vector3.Cross(side, t).normalized;
                float u = (float)i / segments;
                float w = width * (1f - 0.1f * u) * 0.5f * sc;
                L[i] = p[i] - side * w; R[i] = p[i] + side * w; Nn[i] = nrm * thickness * 0.5f * sc; T[i] = t;
            }
            // 4 شرائح: وش، ضهر، حافة يسار، حافة يمين
            void Strip(System.Func<int, Vector3> a, System.Func<int, Vector3> b, float va, float vb, bool flip)
            {
                int start = verts.Count; float al = 0;
                for (int i = 0; i < n; i++)
                {
                    if (i > 0) al += (p[i] - p[i - 1]).magnitude;
                    verts.Add(transform.InverseTransformPoint(a(i))); verts.Add(transform.InverseTransformPoint(b(i)));
                    float uu = al / (0.08f * sc);
                    uvs.Add(new Vector2(uu, va)); uvs.Add(new Vector2(uu, vb));
                }
                for (int i = 0; i < segments; i++)
                {
                    int k = start + i * 2;
                    if (!flip) { tris.Add(k); tris.Add(k + 2); tris.Add(k + 1); tris.Add(k + 1); tris.Add(k + 2); tris.Add(k + 3); }
                    else { tris.Add(k); tris.Add(k + 1); tris.Add(k + 2); tris.Add(k + 1); tris.Add(k + 3); tris.Add(k + 2); }
                }
            }
            Strip(i => L[i] + Nn[i], i => R[i] + Nn[i], 0.04f, 0.96f, false);
            Strip(i => L[i] - Nn[i], i => R[i] - Nn[i], 0.04f, 0.96f, true);
            Strip(i => L[i] - Nn[i], i => L[i] + Nn[i], 0.02f, 0.06f, false);
            Strip(i => R[i] - Nn[i], i => R[i] + Nn[i], 0.94f, 0.98f, true);
            // شرّابات
            Vector3 endT = T[n - 1];
            for (int k = 0; k < tassels; k++)
            {
                float f = (k + 0.5f) / tassels;
                Vector3 root = Vector3.Lerp(L[n - 1], R[n - 1], f);
                Vector3 sd = (R[n - 1] - L[n - 1]).normalized;
                float len = (0.016f + 0.004f * Mathf.Sin(k * 2.3f)) * sc;
                float sway = 0.25f * Mathf.Sin(time * 3.1f + k * 1.7f);
                Vector3 dir = (endT + sd * ((f - 0.5f) * 0.5f + sway * 0.3f)).normalized;
                float hw = 0.0022f * sc;
                int s0 = verts.Count;
                verts.Add(transform.InverseTransformPoint(root - sd * hw)); verts.Add(transform.InverseTransformPoint(root + sd * hw));
                Vector3 tip = root + dir * len;
                verts.Add(transform.InverseTransformPoint(tip - sd * hw * 0.6f)); verts.Add(transform.InverseTransformPoint(tip + sd * hw * 0.6f));
                uvs.Add(new Vector2(0.1f, 0.03f)); uvs.Add(new Vector2(0.12f, 0.03f)); uvs.Add(new Vector2(0.4f, 0.03f)); uvs.Add(new Vector2(0.42f, 0.03f));
                tris.Add(s0); tris.Add(s0 + 2); tris.Add(s0 + 1); tris.Add(s0 + 1); tris.Add(s0 + 2); tris.Add(s0 + 3);
            }
            mesh.Clear();
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        }

        void OnEnable() { p = null; }   // SirajFlame هو يلي بيحرّك الخطوات (Step)
    }
}
