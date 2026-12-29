using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// باب الغوطة: شجرة ليمون ستي. لما سراج يكبس E:
    /// 1) الكاميرا بتنزل بهدوء ورا سراج وبتطلّع لفوق عالليمونة، والحكواتي بيحكي.
    /// 2) سراج بينط بقوس لقلب الورق، والكاميرا بتلحقه.
    /// 3) جوّا: نفق من ورق الليمون والليمون وزهر الليمون، الورق بيمرق جنب العدسة، وضو دهبي قدّام.
    /// 4) الضو بيغطي الشاشة، والغوطة (يلي تحمّلت بالخلفية من أول اللقطة) بتطلع بلا تعليقة.
    /// </summary>
    public class LemonDive : Interactable
    {
        public string nextScene = "41_Play_Ghouta";
        public string promptText = "E  فوت بقلب شجرة الليمون";
        public string narration = "وبقلب ورق ليمونة ستي... كان في باب لعالم تاني.";
        public Transform canopy;                     // قلب الشجرة (نقطة الغطسة)
        public Material leafA, leafB, lemonMat, petalMat, glowMat, tubeMat;
        public Renderer[] canopyRenderers;            // ورق الشجرة الحقيقي: بيختفي لما نفوت لجوّا (النفق بيكمّل مكانه)
        public Color flashColor = new Color(1f, 0.95f, 0.78f);
        public bool downward;                         // البحرة: الغطسة لتحت بالمي بدل لفوق بالورق
        public string hakawatiId = "H06_LemonDoor";
        public string progressFlag = "tutorial_done";
        public static bool Diving;
        bool going;

        public override string Prompt => going ? null : promptText;
        public override bool CanInteract => !going;
        public override void Interact() { going = true; StartCoroutine(Go()); }

        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        static float EaseIn(float t) { t = Mathf.Clamp01(t); return t * t * t; }

        IEnumerator Go()
        {
            Diving = true;
            var p = SirajPlayer.I; if (p) p.frozen = true;
            var pc = PlayCamera.I;
            Camera cam = pc ? pc.GetComponent<Camera>() : Camera.main;
            if (pc) pc.enabled = false;
            var flame = p ? p.GetComponentInChildren<SirajFlame>() : null;

            // الغوطة بتتحمّل بالخلفية من هلأ
            AsyncOperation op = null;
            if (!string.IsNullOrEmpty(nextScene) && Application.CanStreamedLevelBeLoaded(nextScene))
            { op = SceneManager.LoadSceneAsync(nextScene); op.allowSceneActivation = false; }

            Vector3 core = canopy ? canopy.position : transform.position + Vector3.up * 2.6f;
            Vector3 sp = p ? p.transform.position : transform.position - transform.forward * 1.5f;
            Vector3 toTree = core - sp; toTree.y = 0; if (toTree.sqrMagnitude < 0.01f) toTree = transform.forward; toTree.Normalize();
            Vector3 dir = (toTree * 0.35f + (downward ? Vector3.down : Vector3.up)).normalized;     // النفق طالع لفوق من قلب الشجرة (بعيد عن الحيطان)

            // ── 1) لقطة لتحت، ورا سراج، عم تطلّع لفوق عالليمونة ──
            PlayHUD.I?.Hint(null);
            Hakawati.I.SayNow(hakawatiId, narration);
            if (!string.IsNullOrEmpty(progressFlag)) GameProgress.Set(progressFlag);
            PlayAudio.I?.Play("poof", 0.35f, 0);
            Vector3 c0 = cam.transform.position; Quaternion r0 = cam.transform.rotation;
            Vector3 c1 = sp - toTree * 2.3f + Vector3.up * 0.85f - Vector3.Cross(Vector3.up, toTree) * 0.45f;
            Quaternion r1 = Quaternion.LookRotation(core + Vector3.up * 0.3f - c1);
            if (p) p.transform.rotation = Quaternion.LookRotation(toTree);
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.5f)
            {
                float e = Ease(t);
                cam.transform.SetPositionAndRotation(Vector3.Lerp(c0, c1, e), Quaternion.Slerp(r0, r1, e));
                if (p) p.transform.localScale = Vector3.one * (1f - Mathf.Sin(Mathf.Clamp01((t - 0.6f) / 0.4f) * Mathf.PI) * 0.15f); // تحضير النطّة
                yield return null;
            }

            // ── 2) سراج بينط بقوس لقلب الشجرة، والكاميرا بتلحقه ──
            var tunnel = BuildTunnel(core, dir); tunnel.SetActive(false);
            if (flame) { flame.happy = 1f; flame.brave = 1f; }
            PlayAudio.I?.Play("jump", 0.8f, 0);
            Vector3 a = sp, b = core;
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.1f)
            {
                float e = Ease(t);
                Vector3 pos = Vector3.Lerp(a, b, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.8f;
                if (p) { p.transform.position = pos; p.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.7f, e); }
                if (t > 0.9f && !tunnel.activeSelf) { tunnel.SetActive(true); if (canopyRenderers != null) foreach (var cr in canopyRenderers) if (cr) cr.enabled = false; }
                Vector3 want = Vector3.Lerp(c1, core - dir * 1.4f, EaseIn(t) * 0.9f + e * 0.1f);
                cam.transform.position = Vector3.Lerp(cam.transform.position, want, 1f - Mathf.Exp(-6f * Time.deltaTime));
                cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(pos + dir * 0.6f - cam.transform.position), 1f - Mathf.Exp(-7f * Time.deltaTime));
                yield return null;
            }
            PlayAudio.I?.Play("splash", 0.35f, 0);   // خشخشة الورق

            // ── 3) جوّا الورق: نفق ليمون لقدّام، بيسرّع ──
            PlayAudio.I?.Play("portal", 0.85f, 0);
            float L = 30f, dur = 3.0f;
            Vector3 camStart = cam.transform.position;
            Quaternion camRotStart = cam.transform.rotation;
            float fov0 = cam.fieldOfView;
            bool flashing = false;
            for (float t = 0; t < 1f; t += Time.deltaTime / dur)
            {
                float s = Mathf.Lerp(0f, L, t * t * (0.6f + 0.4f * t));             // تسارع ناعم
                Vector3 onPath = core + dir * s;
                float roll = Mathf.Sin(t * 5.5f) * 7f * (1f - t * 0.5f);
                Vector3 sway = Vector3.Cross(dir, Vector3.up).normalized * Mathf.Sin(t * 3.1f) * 0.25f;
                Vector3 want = onPath - dir * 1.3f + sway + Vector3.up * 0.15f;
                cam.transform.position = Vector3.Lerp(camStart, want, Ease(t * 4f));
                Quaternion look = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0, 0, roll);
                cam.transform.rotation = Quaternion.Slerp(camRotStart, look, Ease(t * 3f));
                cam.fieldOfView = Mathf.Lerp(fov0, fov0 + 14f, Ease(t));             // إحساس سرعة
                if (p)
                {
                    p.transform.position = onPath + Vector3.Cross(dir, Vector3.up).normalized * Mathf.Sin(t * 6f) * 0.2f + Vector3.up * Mathf.Sin(t * 9f) * 0.1f;
                    p.transform.rotation = Quaternion.LookRotation(dir);
                }
                if (!flashing && t > 0.78f) { flashing = true; StartCoroutine(ScreenFader.FadeTo(1f, 0.65f, flashColor)); }
                yield return null;
            }
            yield return new WaitForSeconds(0.25f);
            Diving = false;
            if (op != null) op.allowSceneActivation = true;
            else { cam.fieldOfView = fov0; if (tunnel) Destroy(tunnel); }
        }

        // نفق من ورق الليمون: كثيف بالأول (بيغطي الحوش)، وبيخف ويدهّب لقدّام
        GameObject BuildTunnel(Vector3 start, Vector3 dir)
        {
            var root = new GameObject("LemonTunnel");
            var rnd = new System.Random(7);
            float R() => (float)rnd.NextDouble();
            Vector3 side = Vector3.Cross(dir, Vector3.up).normalized, up = Vector3.Cross(side, dir).normalized;
            Mesh leaf = LeafMesh();
            float L = 34f;

            for (int i = 0; i < 520; i++)
            {
                float s = Mathf.Pow(R(), 1.35f) * L - 1.5f;
                float ang = R() * Mathf.PI * 2f;
                float near = s < 3.5f ? 0.55f : 0.45f;                        // بالأول الورق بيسكّر حتى العدسة
                float r = Mathf.Lerp(near, 2.3f, Mathf.Sqrt(R()));
                var g = new GameObject("leaf", typeof(MeshFilter), typeof(MeshRenderer));
                g.transform.SetParent(root.transform, false);
                g.transform.position = start + dir * s + (side * Mathf.Cos(ang) + up * Mathf.Sin(ang)) * r;
                g.transform.rotation = Quaternion.LookRotation(Random.onUnitSphere + dir * 0.3f) * Quaternion.Euler(0, 0, R() * 360f);
                g.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 0.36f, R());
                g.GetComponent<MeshFilter>().sharedMesh = leaf;
                var mr = g.GetComponent<MeshRenderer>(); mr.sharedMaterial = R() < 0.55f ? leafA : leafB;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                g.AddComponent<TunnelDrift>().Init(R() * 6f, 12f + R() * 30f, Vector3.zero);
            }
            for (int i = 0; i < 46; i++)
            {
                float s = 1.5f + R() * (L - 6f), ang = R() * Mathf.PI * 2f, r = 0.7f + R() * 1.5f;
                var l = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(l.GetComponent<Collider>());
                l.name = "lemon"; l.transform.SetParent(root.transform, false);
                l.transform.position = start + dir * s + (side * Mathf.Cos(ang) + up * Mathf.Sin(ang)) * r;
                l.transform.localScale = new Vector3(0.2f, 0.16f, 0.16f) * Mathf.Lerp(0.9f, 1.3f, R());
                l.transform.rotation = Random.rotation;
                l.GetComponent<Renderer>().sharedMaterial = lemonMat;
                l.AddComponent<TunnelDrift>().Init(R() * 6f, 20f, Vector3.zero);
            }
            for (int i = 0; i < 220; i++)                                    // زهر الليمون الطاير
            {
                float s = 3f + R() * (L - 2f), ang = R() * Mathf.PI * 2f, r = 0.3f + R() * 1.8f;
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>());
                q.name = "petal"; q.transform.SetParent(root.transform, false);
                q.transform.position = start + dir * s + (side * Mathf.Cos(ang) + up * Mathf.Sin(ang)) * r;
                q.transform.localScale = Vector3.one * Mathf.Lerp(0.05f, 0.1f, R());
                q.transform.rotation = Random.rotation;
                var mr = q.GetComponent<Renderer>(); mr.sharedMaterial = petalMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                q.AddComponent<TunnelDrift>().Init(R() * 6f, 90f, (Random.onUnitSphere - dir * 0.6f) * 0.5f);
            }
            // حيطان النفق: أنبوب ورق كثيف بيخبّي الحوش والسما، وبيضوي أكتر كل ما نقرّب من الضو
            var tube = new GameObject("LeafTube", typeof(MeshFilter), typeof(MeshRenderer));
            tube.transform.SetParent(root.transform, false);
            tube.transform.position = start - dir * 1.8f;
            tube.transform.rotation = Quaternion.LookRotation(dir);
            tube.GetComponent<MeshFilter>().sharedMesh = TubeMesh(3.2f, L + 2f);
            var tr = tube.GetComponent<MeshRenderer>(); tr.sharedMaterial = tubeMat ? tubeMat : leafA; tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < 1100; i++)
            {
                float s = R() * (L - 1f) - 1f, ang = R() * Mathf.PI * 2f, r = 2.35f + R() * 0.85f;
                var g = new GameObject("wallLeaf", typeof(MeshFilter), typeof(MeshRenderer));
                g.transform.SetParent(root.transform, false);
                g.transform.position = start + dir * s + (side * Mathf.Cos(ang) + up * Mathf.Sin(ang)) * r;
                g.transform.rotation = Quaternion.LookRotation(Random.onUnitSphere) * Quaternion.Euler(0, 0, R() * 360f);
                g.transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 0.65f, R());
                g.GetComponent<MeshFilter>().sharedMesh = leaf;
                var mr = g.GetComponent<MeshRenderer>(); mr.sharedMaterial = R() < 0.5f ? leafA : leafB; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // الضو الدهبي بآخر النفق
            var sun = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(sun.GetComponent<Collider>());
            sun.name = "GoldenLight"; sun.transform.SetParent(root.transform, false);
            sun.transform.position = start + dir * (L - 0.5f); sun.transform.localScale = new Vector3(5.6f, 5.6f, 1.2f); sun.transform.rotation = Quaternion.LookRotation(dir);
            sun.GetComponent<Renderer>().sharedMaterial = glowMat;
            var lg = new GameObject("TunnelLight").AddComponent<Light>(); lg.transform.SetParent(root.transform, false);
            lg.type = LightType.Point; lg.color = new Color(1f, 0.85f, 0.5f); lg.range = 22f; lg.intensity = 6f;
            lg.transform.position = start + dir * (L - 4f);
            var lg2 = new GameObject("CanopyLight").AddComponent<Light>(); lg2.transform.SetParent(root.transform, false);
            lg2.type = LightType.Point; lg2.color = new Color(1f, 0.92f, 0.6f); lg2.range = 10f; lg2.intensity = 5f;
            lg2.transform.position = start + dir * 1.2f;
            return root;
        }

        // أنبوب مفتوح من الطرفين (بلا غطيان)، وجهه لجوّا
        static Mesh TubeMesh(float r, float len)
        {
            const int seg = 32, rings = 12;
            var v = new System.Collections.Generic.List<Vector3>(); var tri = new System.Collections.Generic.List<int>();
            for (int k = 0; k <= rings; k++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, k / (float)rings * len));
                }
            for (int k = 0; k < rings; k++)
                for (int i = 0; i < seg; i++)
                {
                    int a = k * (seg + 1) + i, b = a + seg + 1;
                    tri.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            var m = new Mesh { name = "LeafTube" }; m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // ورقة ليمون: بيضوية ومدبّبة، مطوية شوي عالعرق
        static Mesh leafMesh;
        static Mesh LeafMesh()
        {
            if (leafMesh) return leafMesh;
            const int N = 10;
            var v = new System.Collections.Generic.List<Vector3>(); var tri = new System.Collections.Generic.List<int>();
            v.Add(new Vector3(0, 0, -0.5f)); v.Add(new Vector3(0, 0, 0.5f));
            for (int i = 1; i < N; i++)
            {
                float z = Mathf.Lerp(-0.5f, 0.5f, i / (float)N);
                float w = Mathf.Sin(i / (float)N * Mathf.PI) * 0.22f * (1f - 0.25f * (i / (float)N));
                v.Add(new Vector3(-w, w * 0.35f, z)); v.Add(new Vector3(w, w * 0.35f, z));
            }
            // مروحة من العرق
            int prevL = 0, prevR = 0;
            for (int i = 1; i < N; i++)
            {
                int li = 2 + (i - 1) * 2, ri = li + 1;
                int spineA = 0;
                if (i == 1) { tri.AddRange(new[] { spineA, li, ri }); }
                else { tri.AddRange(new[] { prevL, li, prevR }); tri.AddRange(new[] { prevR, li, ri }); }
                prevL = li; prevR = ri;
            }
            tri.AddRange(new[] { prevL, 1, prevR });
            var m = new Mesh { name = "LemonLeaf" };
            m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return leafMesh = m;
        }
    }
}
