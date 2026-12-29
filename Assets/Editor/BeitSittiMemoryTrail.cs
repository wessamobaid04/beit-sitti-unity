using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeitSitti;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// أول لغز: نبضة الضو بتكشف خطوات ستّي (مع العكازة) لعند الليمونة، والياسمين بيفتّح ورا الموجة
public static class BeitSittiMemoryTrail
{
    const string Root = "Assets/BeitSitti";
    const string SNAP = Root + "/Snapshots";
    const string TEXM = Root + "/Textures/Memory";
    const int GLOW_LAYER = 30;
    static readonly Vector3 PuzzleSpot = new Vector3(-2.4f, 0f, 0.9f);

    public static void Run()
    {
        SetupLayer();
        SetupRenderer();
        var mats = SetupMaterials();
        var scene = EditorSceneManager.OpenScene(Root + "/Scenes/01_Courtyard.unity", OpenSceneMode.Single);
        var reveal = BuildScene(mats);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("TRAIL scene OK");
        Render(reveal);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("TRAIL DONE");
    }

    // ------------------------------------------------------------ project setup
    static void SetupLayer()
    {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tm.FindProperty("layers");
        var l = layers.GetArrayElementAtIndex(GLOW_LAYER);
        if (l.stringValue != "MemoryGlow") { l.stringValue = "MemoryGlow"; tm.ApplyModifiedPropertiesWithoutUndo(); }
    }

    static void SetupRenderer()
    {
        var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
        int mask = ~(1 << GLOW_LAYER);
        data.opaqueLayerMask = data.opaqueLayerMask & mask;
        data.transparentLayerMask = data.transparentLayerMask & mask;
        var ro = data.rendererFeatures.OfType<RenderObjects>().FirstOrDefault(f => f && f.name == "MemoryGlowAfterGrey");
        if (!ro)
        {
            ro = ScriptableObject.CreateInstance<RenderObjects>();
            ro.name = "MemoryGlowAfterGrey";
            AssetDatabase.AddObjectToAsset(ro, data);
            AssetDatabase.SaveAssets();
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ro, out string guid, out long id);
            var so = new SerializedObject(data);
            var fp = so.FindProperty("m_RendererFeatures"); var mp = so.FindProperty("m_RendererFeatureMap");
            fp.arraySize++; fp.GetArrayElementAtIndex(fp.arraySize - 1).objectReferenceValue = ro;
            mp.arraySize++; mp.GetArrayElementAtIndex(mp.arraySize - 1).longValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        ro.settings.Event = RenderPassEvent.BeforeRenderingPostProcessing;
        ro.settings.filterSettings.RenderQueueType = RenderQueueType.Transparent;
        ro.settings.filterSettings.LayerMask = 1 << GLOW_LAYER;
        ro.SetActive(true);
        EditorUtility.SetDirty(ro); EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        Debug.Log("TRAIL renderer: features " + string.Join(", ", data.rendererFeatures.Select(f => f ? f.name : "null")));
    }

    static Material Mat(string name, Shader sh)
    {
        string p = $"{Root}/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); } else m.shader = sh;
        return m;
    }

    static Dictionary<string, Material> SetupMaterials()
    {
        AssetDatabase.Refresh();
        foreach (var n in new[] { "Footprint_Slipper", "Cane_Dot" })
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath($"{TEXM}/{n}.png");
            ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.SaveAndReimport();
        }
        var d = new Dictionary<string, Material>();
        var fs = Shader.Find("BeitSitti/MemoryFootprint");
        var foot = Mat("MAT_TetaFootprint", fs); foot.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXM}/Footprint_Slipper.png"));
        foot.SetColor("_Color", new Color(3.4f, 1.45f, 0.28f)); foot.SetFloat("_Base", 1.0f); foot.renderQueue = 3010;
        var dot = Mat("MAT_TetaCaneDot", fs); dot.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXM}/Cane_Dot.png"));
        dot.SetColor("_Color", new Color(3.4f, 1.45f, 0.28f)); dot.SetFloat("_Base", 1.1f); dot.renderQueue = 3010;
        var halo = Mat("MAT_TetaTrailHalo", fs); halo.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Siraj/Ember_Dot.png"));
        halo.SetColor("_Color", new Color(2.1f, 0.85f, 0.15f)); halo.SetFloat("_Base", 1.0f); halo.renderQueue = 3005;
        d["foot"] = foot; d["dot"] = dot; d["halo"] = halo;
        var gb = Shader.Find("BeitSitti/GrowBloom");
        var leaf = Mat("MAT_Jasmine_GrowLeaf", gb);
        leaf.SetColor("_BaseColor", new Color(0.28f, 0.55f, 0.2f)); leaf.SetColor("_Emission", new Color(0.04f, 0.08f, 0.02f));
        leaf.SetFloat("_IsFlower", 0); leaf.SetFloat("_Dur", 0.8f); leaf.SetFloat("_Jitter", 0.55f);
        var flower = Mat("MAT_Jasmine_GrowFlower", gb);
        flower.SetColor("_BaseColor", new Color(0.98f, 0.97f, 0.93f)); flower.SetColor("_Emission", new Color(0.2f, 0.19f, 0.17f));
        flower.SetColor("_BudColor", new Color(0.93f, 0.48f, 0.64f));
        flower.SetFloat("_IsFlower", 1); flower.SetFloat("_Dur", 1.1f); flower.SetFloat("_Jitter", 0.9f);
        d["leaf"] = leaf; d["flower"] = flower;
        foreach (var m in d.Values) EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return d;
    }

    // ------------------------------------------------------------ jasmine pivots
    static int Find(int[] p, int i) { while (p[i] != i) { p[i] = p[p[i]]; i = p[i]; } return i; }

    static void MakeGrowMesh(Renderer r, bool flower, Material mat)
    {
        var mf = r.GetComponent<MeshFilter>();
        var src = mf.sharedMesh;
        if (src.name.EndsWith("_Grow")) { r.sharedMaterial = mat; return; }
        string path = AssetDatabase.GetAssetPath(src);
        if (!src.isReadable && path.EndsWith(".fbx"))
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            if (!imp.isReadable) { imp.isReadable = true; imp.SaveAndReimport(); }
            src = mf.sharedMesh;
        }
        var v = src.vertices; var tris = src.triangles;
        var par = Enumerable.Range(0, v.Length).ToArray();
        void U(int a, int b) { a = Find(par, a); b = Find(par, b); if (a != b) par[a] = b; }
        for (int i = 0; i < tris.Length; i += 3) { U(tris[i], tris[i + 1]); U(tris[i + 1], tris[i + 2]); }
        var weld = new Dictionary<Vector3Int, int>();
        for (int i = 0; i < v.Length; i++)
        {
            var k = new Vector3Int(Mathf.RoundToInt(v[i].x * 20000), Mathf.RoundToInt(v[i].y * 20000), Mathf.RoundToInt(v[i].z * 20000));
            if (weld.TryGetValue(k, out int j)) U(i, j); else weld[k] = i;
        }
        var groups = new Dictionary<int, List<int>>();
        for (int i = 0; i < v.Length; i++) { int g = Find(par, i); if (!groups.TryGetValue(g, out var lst)) groups[g] = lst = new List<int>(); lst.Add(i); }
        var piv = new Vector4[v.Length];
        var tr = r.transform;
        foreach (var kv in groups)
        {
            Vector3 p;
            if (flower) { p = Vector3.zero; foreach (int i in kv.Value) p += v[i]; p /= kv.Value.Count; }
            else
            {   // ورقة: بتكبر من الطرف القريب عالحيط (جهة الساق)
                p = v[kv.Value[0]]; float best = float.MaxValue;
                foreach (int i in kv.Value) { float wx = tr.TransformPoint(v[i]).x; if (wx < best) { best = wx; p = v[i]; } }
            }
            float rnd = Mathf.Abs(Mathf.Sin(kv.Key * 12.9898f + 78.233f) * 43758.5453f) % 1f;
            foreach (int i in kv.Value) piv[i] = new Vector4(p.x, p.y, p.z, rnd);
        }
        var m = Object.Instantiate(src); m.name = src.name + "_Grow";
        m.SetUVs(2, piv.ToList());
        var b = m.bounds; b.Expand(0.1f); m.bounds = b;
        Directory.CreateDirectory(Root + "/Meshes/Generated");
        string outp = $"{Root}/Meshes/Generated/Jasmine_{(flower ? "Flowers" : "Leaves")}_Grow.asset";
        if (File.Exists(outp)) AssetDatabase.DeleteAsset(outp);
        AssetDatabase.CreateAsset(m, outp);
        mf.sharedMesh = m; r.sharedMaterial = mat;
        Debug.Log($"TRAIL {(flower ? "flowers" : "leaves")}: {groups.Count} pieces from {v.Length} verts");
    }

    // ------------------------------------------------------------ the trail
    static Vector3 CR(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3);
    }

    static List<Vector3> Dense(Vector3[] c)
    {
        var o = new List<Vector3>();
        for (int i = 0; i < c.Length - 1; i++)
        {
            var p0 = c[Mathf.Max(i - 1, 0)]; var p1 = c[i]; var p2 = c[i + 1]; var p3 = c[Mathf.Min(i + 2, c.Length - 1)];
            for (int k = 0; k < 24; k++) o.Add(CR(p0, p1, p2, p3, k / 24f));
        }
        o.Add(c[c.Length - 1]);
        return o;
    }

    static float FloorY(Vector3 p)
    {
        float y = 0f; bool any = false;
        foreach (var h in Physics.RaycastAll(new Vector3(p.x, 1.2f, p.z), Vector3.down, 3f))
            if (h.point.y < 0.35f && (!any || h.point.y > y)) { y = h.point.y; any = true; }
        return any ? y : 0f;
    }

    struct Step { public Vector3 c, f; public bool left; public bool cane; }

    static void Walk(List<Vector3> d, List<Step> outSteps, ref bool left, float stride, Vector3? stopFace)
    {
        float len = 0; var acc = new List<float> { 0 };
        for (int i = 1; i < d.Count; i++) { len += Vector3.Distance(d[i], d[i - 1]); acc.Add(len); }
        int n = Mathf.Max(2, Mathf.RoundToInt(len / stride));
        for (int k = 0; k < n; k++)
        {
            float s = len * k / n;
            int i = acc.FindIndex(a => a >= s); i = Mathf.Clamp(i, 1, d.Count - 1);
            float t = Mathf.InverseLerp(acc[i - 1], acc[i], s);
            Vector3 c = Vector3.Lerp(d[i - 1], d[i], t);
            Vector3 f = (d[i] - d[i - 1]); f.y = 0; f.Normalize();
            outSteps.Add(new Step { c = c, f = f, left = left, cane = left });
            left = !left;
        }
        if (stopFace.HasValue)
        {   // وقفة: الرجلين جنب بعض، ووجّها للياسمين/الليمونة
            Vector3 c = d[d.Count - 1]; Vector3 f = stopFace.Value.normalized;
            outSteps.Add(new Step { c = c, f = f, left = true, cane = true });
            outSteps.Add(new Step { c = c, f = f, left = false, cane = false });
            left = true;
        }
    }

    static GameObject BuildTrailMesh(string name, Transform parent, List<Step> steps, bool dots, Material mat, List<Vector3> outPts, List<float> outS, bool halo = false)
    {
        var verts = new List<Vector3>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var tris = new List<int>();
        int total = steps.Count;
        for (int i = 0; i < total; i++)
        {
            var st = steps[i];
            if (dots && !st.cane) continue;
            Vector3 r = Vector3.Cross(Vector3.up, st.f).normalized;
            float s = i / (float)(total - 1);
            float rnd = Mathf.Abs(Mathf.Sin(i * 91.7f) * 437.5f) % 1f;
            Vector3 c, fw, side; float L, W;
            if (halo)
            {   // بقعة ضو ناعمة تحت كل خطوة: بتخلّي الطريق مقروء من بعيد
                c = st.c + r * (st.left ? -0.085f : 0.085f); fw = st.f; side = r; L = 0.62f; W = 0.62f;
            }
            else if (!dots)
            {
                c = st.c + r * (st.left ? -0.085f : 0.085f);
                float toe = st.left ? -7f : 7f;
                fw = Quaternion.AngleAxis(toe, Vector3.up) * st.f;
                Vector3 rr = Vector3.Cross(Vector3.up, fw).normalized;
                side = st.left ? rr : -rr;            // الطرف الداخلي من الرسمة (+u) لجهة نص الجسم
                L = 0.3f; W = 0.13f;
            }
            else
            {   // العكازة بإيدها اليمين: بتنزل مع الرجل الشمال (Cleveland Clinic / AAFP)
                c = st.c + r * 0.24f + st.f * 0.06f; fw = st.f; side = r; L = 0.055f; W = 0.055f;
            }
            c.y = FloorY(c) + 0.004f;
            int b = verts.Count;
            for (int k = 0; k < 4; k++)
            {
                float u = (k == 1 || k == 2) ? 1 : 0, vv = (k >= 2) ? 1 : 0;
                verts.Add(parent.InverseTransformPoint(c + fw * (vv - 0.5f) * L + side * (u - 0.5f) * W));
                uv.Add(new Vector2(u, vv)); uv2.Add(new Vector2(s, rnd));
            }
            tris.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            if (!dots && !halo) { outPts.Add(c); outS.Add(s); }
        }
        var m = new Mesh { name = name };
        m.SetVertices(verts); m.SetUVs(0, uv); m.SetUVs(1, uv2); m.SetTriangles(tris, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        string p = $"{Root}/Meshes/Generated/{name}.asset";
        if (File.Exists(p)) AssetDatabase.DeleteAsset(p);
        AssetDatabase.CreateAsset(m, p);
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.layer = GLOW_LAYER;
        go.AddComponent<MeshFilter>().sharedMesh = m;
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        return go;
    }

    static MemoryReveal BuildScene(Dictionary<string, Material> mats)
    {
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        var mood = Object.FindAnyObjectByType<CourtyardMood>();
        var hero = Object.FindAnyObjectByType<SirajFlame>();
        var heroLight = hero.GetComponent<MemoryLight>();
        Physics.SyncTransforms();

        // البطل بمكان اللغز (بين البحرة والياسمين)
        var heroRoot = hero.transform.parent;
        heroRoot.position = PuzzleSpot;

        // الياسمين: ورق وزهر بيكبروا (مش memory-only بعد اليوم)
        var jasRoot = all.First(t => t.name == "Jasmine (الياسمين)");
        var leaves = jasRoot.GetComponentsInChildren<Transform>(true).First(t => t.name == "Leaves");
        var flowers = jasRoot.GetComponentsInChildren<Transform>(true).First(t => t.name == "Flowers");
        MakeGrowMesh(leaves.GetComponent<Renderer>(), false, mats["leaf"]);
        MakeGrowMesh(flowers.GetComponent<Renderer>(), true, mats["flower"]);
        mood.memoryOnly = mood.memoryOnly.Where(g => g && g != leaves.gameObject && g != flowers.gameObject).ToArray();
        leaves.gameObject.SetActive(true); flowers.gameObject.SetActive(true);
        Bounds jb = flowers.GetComponent<Renderer>().bounds;

        // اللغز
        var old = all.FirstOrDefault(t => t && t.name.StartsWith("PUZZLE_TetaTrail")); if (old) Object.DestroyImmediate(old.gameObject);
        var root = new GameObject("PUZZLE_TetaTrail (خطوات ستّي)").transform;
        var envRoot = all.FirstOrDefault(t => t && t.name.StartsWith("ENVIRONMENT")); if (envRoot) root.SetParent(envRoot.parent, true);

        var A = new[] { new Vector3(-0.7f, 0, 7.4f), new Vector3(-2.0f, 0, 6.05f), new Vector3(-3.7f, 0, 4.6f), new Vector3(-5.0f, 0, 3.35f) };
        var B = new[] { new Vector3(-5.0f, 0, 3.35f), new Vector3(-4.8f, 0, 1.6f), new Vector3(-4.35f, 0, -0.4f), new Vector3(-3.65f, 0, -2.0f), new Vector3(-3.4f, 0, -2.9f) };
        var steps = new List<Step>(); bool left = true;
        Walk(Dense(A), steps, ref left, 0.37f, new Vector3(-1, 0, 0.15f));     // وقفت عند الياسمين تشمّو
        Walk(Dense(B), steps, ref left, 0.37f, new Vector3(0.1f, 0, -1));      // ووصلت للليمونة
        var pts = new List<Vector3>(); var ss = new List<float>();
        BuildTrailMesh("TetaTrail_Steps", root, steps, false, mats["foot"], pts, ss);
        BuildTrailMesh("TetaTrail_Cane", root, steps, true, mats["dot"], new List<Vector3>(), new List<float>());
        BuildTrailMesh("TetaTrail_Halo", root, steps, false, mats["halo"], new List<Vector3>(), new List<float>(), true);
        Debug.Log($"TRAIL steps {steps.Count}");

        // ذرّات دهب
        var mgo = new GameObject("TrailMotes"); mgo.transform.SetParent(root, false); mgo.layer = GLOW_LAYER;
        var ps = mgo.AddComponent<ParticleSystem>();
        var main = ps.main; main.playOnAwake = false; main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.3f, 2.4f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.12f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.02f); main.maxParticles = 900;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.5f), new Color(1f, 0.62f, 0.25f));
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = -0.035f;
        var em = ps.emission; em.rateOverTime = 0;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.09f;
        var nz = ps.noise; nz.enabled = true; nz.strength = 0.12f; nz.frequency = 2.2f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.75f), 0), new GradientColorKey(new Color(1f, 0.6f, 0.2f), 1) },
                  new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.1f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0, 1) });
        col.color = g;
        var pr = mgo.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Siraj/MAT_Siraj_Sparks.mat");
        pr.shadowCastingMode = ShadowCastingMode.Off;
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // جزيرة لون الياسمين (بتطلع بعد ما يفتّح)
        var jl = new GameObject("JasmineMemoryLight").transform; jl.SetParent(root, false);
        jl.position = new Vector3(jb.center.x + 0.5f, 1.2f, jb.center.z);
        var jml = jl.gameObject.AddComponent<MemoryLight>(); jml.fixedRadius = 2.6f; jml.presence = 0f; jml.offset = Vector3.zero; jml.breathe = 0.025f;

        var rv = root.gameObject.AddComponent<MemoryReveal>();
        rv.sirajLight = heroLight; rv.jasmineLight = jml; rv.jasmineCenter = jl; rv.motes = ps;
        rv.stepPoints = pts.ToArray(); rv.stepS = ss.ToArray();
        heroLight.pulseRadius = 9.5f; heroLight.pulseHold = 1.2f;

        // لقطة عرض جديدة
        var shots = all.First(t => t && t.name.StartsWith("PRESENTATION_SHOTS"));
        var s15 = shots.Find("15_Puzzle_TetaTrail"); if (s15) Object.DestroyImmediate(s15.gameObject);
        s15 = new GameObject("15_Puzzle_TetaTrail").transform; s15.SetParent(shots, false);
        s15.position = WidePos; s15.LookAt(WideLook);
        var s14 = shots.Find("14_Siraj_Hero");
        if (s14) { s14.position = PuzzleSpot + new Vector3(0.45f, 0.3f, -0.75f); s14.LookAt(PuzzleSpot + Vector3.up * 0.23f); }
        return rv;
    }

    static readonly Vector3 WidePos = new Vector3(2.6f, 3.3f, -7.6f);
    static readonly Vector3 WideLook = new Vector3(-2.9f, 0.2f, 1.6f);

    // ------------------------------------------------------------ rendering
    static Camera MakeCam(string n)
    {
        var go = new GameObject(n); var cam = go.AddComponent<Camera>();
        cam.nearClipPlane = 0.03f; cam.farClipPlane = 250f; cam.allowHDR = true;
        var ad = go.AddComponent<UniversalAdditionalCameraData>(); ad.renderPostProcessing = true;
        ad.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; ad.requiresDepthOption = CameraOverrideOption.On;
        return cam;
    }

    static void Save(Camera cam, RenderTexture rt, Texture2D tex, string path, bool png)
    {
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        File.WriteAllBytes(path, png ? tex.EncodeToPNG() : tex.EncodeToJPG(94));
        RenderTexture.active = null;
    }

    static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    static void Render(MemoryReveal rv)
    {
        var mood = Object.FindAnyObjectByType<CourtyardMood>();
        var hero = Object.FindAnyObjectByType<SirajFlame>();
        var ml = hero.GetComponent<MemoryLight>();
        var lamps = Object.FindObjectsByType<MemoryLight>(FindObjectsInactive.Exclude);
        mood.SetRestored(0f);
        foreach (var p in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude)) if (p != hero.embers && p != rv.motes) p.Simulate(10f, true, true);

        // تحضير
        hero.externalTime = true; hero.autoBlink = false; hero.simTime = 30f;
        foreach (var l in lamps) { l.externalTime = true; l.time = 30f; }
        rv.externalTime = true; rv.now = 30f; rv.ResetReveal();
        hero.brave = hero.sad = hero.scared = hero.happy = 0; hero.energy = 8;
        for (int i = 0; i < 90; i++) { hero.Tick(1f / 60f); foreach (var l in lamps) l.Step(1f / 60f); rv.Tick(1f / 60f); }
        hero.embers.Simulate(2f, true, true);

        string dir = Path.GetFullPath("Renders/TetaTrail");
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        const int W = 1920, H = 1080, FPS = 30; const float DUR = 13f, PULSE = 2.3f;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        var cam = MakeCam("Cam_Trail"); var cam2 = MakeCam("Cam_Trail_Stills");
        var vis = hero.transform;
        Vector3 H0 = hero.transform.parent.position;
        // الكاميرا: قريبة على سراج → بترتفع لورا لتكشف الطريق كلّو
        Vector3 c0 = H0 + new Vector3(-0.55f, 0.4f, -1.35f), l0 = H0 + Vector3.up * 0.24f;
        { var hr = hero.transform.parent; Vector3 fd = c0 - hr.position; fd.y = 0; hr.rotation = Quaternion.LookRotation(fd.normalized); }
        bool fired = false;
        int frames = Mathf.RoundToInt(DUR * FPS);
        var stills = new Dictionary<int, System.Action>
        {
            { Mathf.RoundToInt(1.0f * FPS), () => Still(cam2, rt, tex, "TetaTrail_01_Before", WidePos, WideLook, 52f) },
            { Mathf.RoundToInt(3.9f * FPS), () => Still(cam2, rt, tex, "TetaTrail_02_Wave", WidePos, WideLook, 52f) },
            { Mathf.RoundToInt(10.5f * FPS), () => {
                Still(cam2, rt, tex, "TetaTrail_03_After", WidePos, WideLook, 52f);
                Still(cam2, rt, tex, "TetaTrail_04_StepsAtJasmine", new Vector3(-3.55f, 1.05f, 2.05f), new Vector3(-5.1f, 0.25f, 3.45f), 48f);
                Still(cam2, rt, tex, "TetaTrail_05_JasmineBloom", new Vector3(-4.3f, 1.55f, 2.2f), new Vector3(-5.95f, 1.45f, 3.6f), 42f);
                Still(cam2, rt, tex, "TetaTrail_06_ToLemon", new Vector3(-1.6f, 0.9f, 0.4f), new Vector3(-3.5f, 0.15f, -2.7f), 50f);
            } },
        };
        cam.fieldOfView = 46f;
        for (int fr = 0; fr < frames; fr++)
        {
            float t = fr / (float)FPS;
            // التمثيل: بيتطلّع حواليه (الحاضر رمادي) → بيتجمّع → نبضة → شجاع → بيتطلّع عالطريق ويبتسم
            float ant = S((t - (PULSE - 0.45f)) / 0.45f) * (1f - S((t - PULSE) / 0.06f));
            float rel = t >= PULSE ? Mathf.Exp(-(t - PULSE) * 6f) : 0f;
            float sy = 1f - 0.16f * ant + 0.2f * rel * Mathf.Cos((t - PULSE) * 18f);
            vis.localScale = new Vector3(1f / Mathf.Sqrt(sy), sy, 1f / Mathf.Sqrt(sy));
            hero.sad = 0.35f * (1f - S((t - 1.4f) / 0.5f));
            hero.brave = S((t - 2.0f) / 0.4f) * (1f - S((t - 6.5f) / 1.0f));
            hero.happy = 0.75f * S((t - 6.8f) / 1.0f);
            hero.lookX = t < 1.6f ? 0.45f * Mathf.Sin(t * 2.2f) : Mathf.Lerp(0f, -0.65f, S((t - 3.2f) / 1.2f)) * (1f - 0.6f * S((t - 9f) / 1.5f));
            hero.lookY = 0.35f * hero.brave;
            float bo = 0; foreach (var b in new[] { 0.55f, 5.2f, 8.6f, 11.8f }) { float bt = (t - b) / 0.17f; if (bt >= 0 && bt <= 1) bo = Mathf.Max(bo, 1 - Mathf.Abs(bt * 2 - 1)); }
            hero.blinkOverride = Mathf.Max(bo, 0.85f * ant);
            hero.baseLight = 1f + 2.6f * rel;
            if (!fired && t >= PULSE) { fired = true; rv.Trigger(); hero.embers.Emit(60); }
            float dt = 1f / FPS;
            hero.Tick(dt); foreach (var l in lamps) l.Step(dt); rv.Tick(dt);
            hero.embers.Simulate(dt, true, false, false); rv.motes.Simulate(dt, true, false, false);
            MemoryLight.PushGlobals();

            float k = S((t - 2.5f) / 4.6f);
            Vector3 pos = Vector3.Lerp(c0, WidePos, k) + Vector3.up * 0.02f * Mathf.Sin(t * 0.7f);
            Vector3 look = Vector3.Lerp(l0, WideLook, S((t - 2.4f) / 4.2f));
            float drift = S((t - 7.5f) / 5.5f);                       // بالآخر: دفشة لقدّام خفيفة باتجاه الليمونة
            pos += (new Vector3(-3.4f, 0.3f, -2.9f) - WidePos).normalized * 0.9f * drift;
            cam.transform.position = pos; cam.transform.LookAt(look);
            cam.fieldOfView = Mathf.Lerp(46f, 52f, k);
            Save(cam, rt, tex, Path.Combine(dir, $"f_{fr:0000}.jpg"), false);
            if (stills.TryGetValue(fr, out var act)) act();
        }
        cam.targetTexture = null; rt.Release();
        vis.localScale = Vector3.one;
        Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(cam2.gameObject);
        // رجّع المشهد لحالتو الطبيعية
        hero.externalTime = false; hero.autoBlink = true; hero.baseLight = 1f; hero.blinkOverride = 0; hero.lookX = hero.lookY = 0;
        hero.brave = hero.sad = hero.scared = hero.happy = 0;
        foreach (var l in lamps) l.externalTime = false;
        rv.externalTime = false; rv.ResetReveal();
        Debug.Log($"TRAIL video frames {frames} -> {dir}");
    }

    static void Still(Camera cam, RenderTexture rt, Texture2D tex, string name, Vector3 pos, Vector3 look, float fov)
    {
        cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = fov;
        Save(cam, rt, tex, $"{SNAP}/{name}.png", true);
        cam.targetTexture = null;
    }
}
