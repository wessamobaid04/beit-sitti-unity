using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeitSitti;
using RTLTMPro;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// المقدّمة خطوة 6: أول غبار نسيان بيطلع من البحرة الناشفة وبيلحق سراج لجذر الليمونة (مدخل العالم الأول)
public static class BeitSittiDustChase
{
    const string Root = "Assets/BeitSitti";
    const string SNAP = Root + "/Snapshots";
    const int GLOW_LAYER = 30;

    static readonly Vector3[] Path = {
        new Vector3(0.9f, 0, 2.6f), new Vector3(-1.0f, 0, 2.75f), new Vector3(-2.6f, 0, 1.4f),
        new Vector3(-3.0f, 0, -0.6f), new Vector3(-2.35f, 0, -2.5f), new Vector3(-2.05f, 0, -3.55f) };
    static readonly Vector3 FountainDust = new Vector3(0f, 0.45f, 0f);
    static readonly Vector3 Opening = new Vector3(-2.695f, 0f, -4.2f);

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(Root + "/Scenes/01_Courtyard.unity", OpenSceneMode.Single);
        var parts = BuildScene();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Debug.Log("DUST scene OK");
        Render(parts);
        Reset(parts);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("DUST DONE");
    }

    class Parts { public DustOfForgetting dust; public MemoryLight rootLight; public Light rootLamp; public ParticleSystem rootMotes; public Transform root; }

    static Material Mat(string name, Shader sh)
    {
        string p = $"{Root}/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); } else m.shader = sh;
        return m;
    }

    static void SaveMesh(Mesh m, string name)
    {
        Directory.CreateDirectory(Root + "/Meshes/Generated");
        string p = $"{Root}/Meshes/Generated/{name}.asset";
        if (File.Exists(p)) AssetDatabase.DeleteAsset(p);
        AssetDatabase.CreateAsset(m, p);
    }

    // ------------------------------------------------------------ meshes
    static Vector3 CR(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3);
    }

    static List<Vector3> Spline(Vector3[] c, int per)
    {
        var o = new List<Vector3>();
        for (int i = 0; i < c.Length - 1; i++)
        {
            var p0 = c[Mathf.Max(i - 1, 0)]; var p1 = c[i]; var p2 = c[i + 1]; var p3 = c[Mathf.Min(i + 2, c.Length - 1)];
            for (int k = 0; k < per; k++) o.Add(CR(p0, p1, p2, p3, k / (float)per));
        }
        o.Add(c[c.Length - 1]); return o;
    }

    static void Tube(List<Vector3> pts, float r0, float r1, List<Vector3> V, List<Vector3> N, List<int> T)
    {
        const int SEG = 7; int start = V.Count;
        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 t = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
            Vector3 a = Mathf.Abs(t.y) < 0.9f ? Vector3.up : Vector3.right;
            Vector3 n = Vector3.Cross(t, a).normalized, b = Vector3.Cross(t, n);
            float r = Mathf.Lerp(r0, r1, i / (float)(pts.Count - 1));
            for (int k = 0; k < SEG; k++)
            {
                float ang = k * Mathf.PI * 2 / SEG; Vector3 d = Mathf.Cos(ang) * n + Mathf.Sin(ang) * b;
                V.Add(pts[i] + d * r); N.Add(d);
            }
        }
        for (int i = 0; i < pts.Count - 1; i++)
            for (int k = 0; k < SEG; k++)
            {
                int a0 = start + i * SEG + k, a1 = start + i * SEG + (k + 1) % SEG, b0 = a0 + SEG, b1 = a1 + SEG;
                T.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
            }
    }

    // ------------------------------------------------------------ scene
    static Parts BuildScene()
    {
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        foreach (var t in all.Where(t => t && (t.name.StartsWith("DUST_") || t.name.StartsWith("WORLD1_Entry"))).ToArray())
            if (t) Object.DestroyImmediate(t.gameObject);
        var P = new Parts();

        // --- مدخل العالم الأول: فتحة دافية بحجر الحوض بين جذور الليمونة
        var entry = new GameObject("WORLD1_Entry (جذر الليمونة → الغوطة)").transform; P.root = entry;
        var V = new List<Vector3>(); var Nn = new List<Vector3>(); var T = new List<int>();
        float w = 0.36f, h = 0.4f, rr = w / 2f;
        V.Add(new Vector3(0, h * 0.45f, 0)); Nn.Add(Vector3.right);
        var ring = new List<Vector3> { new Vector3(0, 0.005f, rr), new Vector3(0, 0.005f, -rr) };
        for (int k = 0; k <= 16; k++) { float a = Mathf.PI * k / 16f; ring.Insert(ring.Count - 1, Vector3.zero); }
        ring.Clear();
        ring.Add(new Vector3(0, 0.005f, -rr));
        for (int k = 0; k <= 16; k++) { float a = Mathf.PI * k / 16f; ring.Add(new Vector3(0, (h - rr) + Mathf.Sin(a) * rr, -Mathf.Cos(a) * rr)); }
        ring.Add(new Vector3(0, 0.005f, rr));
        foreach (var p in ring) { V.Add(p); Nn.Add(Vector3.right); }
        for (int i = 1; i < ring.Count; i++) T.AddRange(new[] { 0, i, i + 1 });
        T.AddRange(new[] { 0, ring.Count, 1 });
        var am = new Mesh { name = "World1_Opening" }; am.SetVertices(V); am.SetNormals(Nn); am.SetTriangles(T, 0); am.RecalculateBounds();
        SaveMesh(am, "World1_Opening");
        var og = new GameObject("Opening_Glow"); og.transform.SetParent(entry, false); og.transform.position = Opening;
        og.AddComponent<MeshFilter>().sharedMesh = am;
        var glowMat = Mat("MAT_World1_OpeningGlow", Shader.Find("Universal Render Pipeline/Unlit"));
        glowMat.SetColor("_BaseColor", new Color(2.3f, 1.15f, 0.42f)); glowMat.SetFloat("_Cull", 0f); EditorUtility.SetDirty(glowMat);
        var ogr = og.AddComponent<MeshRenderer>(); ogr.sharedMaterial = glowMat; ogr.shadowCastingMode = ShadowCastingMode.Off;

        // جذور بتلفّ حوالين الفتحة (نازلة من التربة فوق الحوض)
        V.Clear(); Nn.Clear(); T.Clear();
        var rnd = new System.Random(5);
        float R() => (float)rnd.NextDouble();
        for (int i = 0; i < 6; i++)
        {
            float z0 = -4.2f + (i - 2.5f) * 0.17f;
            float side = i < 3 ? -1f : 1f;
            var ctrl = new[] {
                new Vector3(-2.95f, 0.5f, z0),
                new Vector3(-2.69f, 0.47f, z0 + side * 0.03f),
                new Vector3(-2.64f, 0.33f + R() * 0.06f, -4.2f + side * (0.2f + R() * 0.08f)),
                new Vector3(-2.6f, 0.12f, -4.2f + side * (0.24f + R() * 0.1f)),
                new Vector3(-2.45f - R() * 0.2f, 0.015f, -4.2f + side * (0.32f + R() * 0.25f)) };
            Tube(Spline(ctrl, 8), 0.032f - i % 3 * 0.006f, 0.008f, V, Nn, T);
        }
        var rm = new Mesh { name = "LemonRoots" }; rm.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        rm.SetVertices(V); rm.SetNormals(Nn); rm.SetTriangles(T, 0); rm.RecalculateBounds();
        SaveMesh(rm, "LemonRoots");
        var rg = new GameObject("LemonRoots"); rg.transform.SetParent(entry, false);
        rg.AddComponent<MeshFilter>().sharedMesh = rm;
        var bark = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Kit_Bark.mat") ?? AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/M_Bark.mat");
        rg.AddComponent<MeshRenderer>().sharedMaterial = bark;

        var lgo = new GameObject("Opening_Light"); lgo.transform.SetParent(entry, false); lgo.transform.position = Opening + new Vector3(0.45f, 0.2f, 0);
        var L = lgo.AddComponent<Light>(); L.type = LightType.Point; L.color = new Color(1f, 0.62f, 0.3f); L.range = 1.7f; L.intensity = 0f; L.shadows = LightShadows.None;
        P.rootLamp = L;
        var mlg = new GameObject("Opening_MemoryLight"); mlg.transform.SetParent(entry, false); mlg.transform.position = Opening + new Vector3(0.3f, 0.2f, 0);
        var rml = mlg.AddComponent<MemoryLight>(); rml.fixedRadius = 1.55f; rml.presence = 0f; rml.offset = Vector3.zero; rml.breathe = 0.03f;
        P.rootLight = rml;
        var spark = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Siraj/MAT_Siraj_Sparks.mat");
        var mg = new GameObject("Opening_Motes"); mg.transform.SetParent(entry, false); mg.transform.position = Opening + new Vector3(0.05f, 0.15f, 0);
        var ps = mg.AddComponent<ParticleSystem>();
        var main = ps.main; main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.18f); main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.016f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.5f), new Color(1f, 0.6f, 0.25f));
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = -0.03f; main.maxParticles = 200;
        var em = ps.emission; em.rateOverTime = 0f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(0.02f, 0.25f, 0.28f);
        var nz = ps.noise; nz.enabled = true; nz.strength = 0.1f; nz.frequency = 2f;
        var pr = mg.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = spark; pr.shadowCastingMode = ShadowCastingMode.Off;
        P.rootMotes = ps;

        // --- غبار النسيان
        var dgo = new GameObject("DUST_OfForgetting (غبار النسيان)");
        var dust = dgo.AddComponent<DustOfForgetting>();
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere); dust.blobMesh = tmp.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(tmp);
        var dm = Mat("MAT_DustOfForgetting", Shader.Find("BeitSitti/DustBlob")); dm.renderQueue = 3020; EditorUtility.SetDirty(dm);
        dust.blobMaterial = dm;
        var ash = new GameObject("Ash"); ash.transform.SetParent(dgo.transform, false);
        var aps = ash.AddComponent<ParticleSystem>();
        var am2 = aps.main; am2.loop = true; am2.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f);
        am2.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.15f); am2.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.026f);
        am2.startColor = new ParticleSystem.MinMaxGradient(new Color(0.62f, 0.62f, 0.68f, 0.7f), new Color(0.45f, 0.45f, 0.5f, 0.5f));
        am2.simulationSpace = ParticleSystemSimulationSpace.World; am2.maxParticles = 400; am2.gravityModifier = 0.01f;
        var aem = aps.emission; aem.rateOverTime = 0;
        var ash2 = aps.shape; ash2.shapeType = ParticleSystemShapeType.Sphere; ash2.radius = 0.45f;
        var anz = aps.noise; anz.enabled = true; anz.strength = 0.25f; anz.frequency = 1.4f;
        var ashMat = Mat("MAT_DustAsh", Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        ashMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Siraj/Ember_Dot.png"));
        ashMat.SetFloat("_Surface", 1); ashMat.SetFloat("_Blend", 0);
        ashMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); ashMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); ashMat.SetFloat("_ZWrite", 0);
        ashMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); ashMat.renderQueue = 3025; ashMat.SetColor("_BaseColor", new Color(0.7f, 0.7f, 0.76f, 0.8f));
        EditorUtility.SetDirty(ashMat);
        var apr = ash.GetComponent<ParticleSystemRenderer>(); apr.sharedMaterial = ashMat; apr.shadowCastingMode = ShadowCastingMode.Off;
        dust.ash = aps;
        dust.head = FountainDust; dust.scale = 0f; dust.fade = 0f;
        dust.Build(); dust.SnapTo(FountainDust);
        P.dust = dust;

        // لقطة عرض
        var shots = all.First(t => t && t.name.StartsWith("PRESENTATION_SHOTS"));
        var s16 = shots.Find("16_Dust_Chase"); if (s16) Object.DestroyImmediate(s16.gameObject);
        s16 = new GameObject("16_Dust_Chase").transform; s16.SetParent(shots, false);
        s16.position = new Vector3(2.4f, 0.45f, 3.6f); s16.LookAt(new Vector3(0.2f, 0.5f, 0.6f));
        AssetDatabase.SaveAssets();
        return P;
    }

    // ------------------------------------------------------------ path helpers
    static List<Vector3> dense; static List<float> acc; static float total;
    static void PreparePath()
    {
        dense = Spline(Path, 30); acc = new List<float> { 0 }; total = 0;
        for (int i = 1; i < dense.Count; i++) { total += Vector3.Distance(dense[i], dense[i - 1]); acc.Add(total); }
    }
    static Vector3 At(float s, out Vector3 tan)
    {
        s = Mathf.Clamp(s, 0, total);
        int i = acc.FindIndex(a => a >= s); i = Mathf.Clamp(i, 1, dense.Count - 1);
        float t = Mathf.InverseLerp(acc[i - 1], acc[i], s);
        tan = (dense[i] - dense[i - 1]); tan.y = 0; tan.Normalize();
        return Vector3.Lerp(dense[i - 1], dense[i], t);
    }
    static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static float Win(float t, float a, float b, float r) => S((t - a + r) / r) * (1f - S((t - b) / r));

    // ------------------------------------------------------------ render
    static Camera MakeCam()
    {
        var go = new GameObject("Cam_Dust"); var cam = go.AddComponent<Camera>();
        cam.nearClipPlane = 0.03f; cam.farClipPlane = 250f; cam.allowHDR = true;
        var ad = go.AddComponent<UniversalAdditionalCameraData>(); ad.renderPostProcessing = true;
        ad.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; ad.requiresDepthOption = CameraOverrideOption.On;
        return cam;
    }

    // شرائط سينما + ترجمة فوقها (بتنركّب على الـ CPU مشان تكون فوق كل شي ومقروءة)
    static void Composite(Texture2D tex, Texture2D texSub, Camera subCam, RenderTexture rtSub, float lb, float subA, float fov)
    {
        int W = tex.width, H = tex.height;
        var fp = tex.GetPixels32();
        int bar = Mathf.RoundToInt(132f * lb);
        var black = new Color32(4, 3, 3, 255);
        for (int y = 0; y < bar; y++) for (int x = 0; x < W; x++) { fp[y * W + x] = black; fp[(H - 1 - y) * W + x] = black; }
        if (subA > 0.001f)
        {
            subCam.fieldOfView = fov;
            float g = Shader.GetGlobalFloat("_MemGrey"); Shader.SetGlobalFloat("_MemGrey", 0f);
            subCam.Render();
            Shader.SetGlobalFloat("_MemGrey", g);
            RenderTexture.active = rtSub; texSub.ReadPixels(new Rect(0, 0, W, H), 0, 0); texSub.Apply(); RenderTexture.active = null;
            var sp = texSub.GetPixels32();
            for (int i = 0; i < fp.Length; i++)
            {
                byte a = sp[i].a; if (a == 0) continue;
                float k = a / 255f;
                fp[i] = new Color32((byte)Mathf.Min(255, fp[i].r * (1 - k) + sp[i].r), (byte)Mathf.Min(255, fp[i].g * (1 - k) + sp[i].g), (byte)Mathf.Min(255, fp[i].b * (1 - k) + sp[i].b), 255);
            }
        }
        tex.SetPixels32(fp); tex.Apply();
    }

    static Transform[] Letterbox(Camera cam)
    {
        var m = Mat("MAT_Letterbox", Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", new Color(0.012f, 0.009f, 0.007f)); m.SetFloat("_Cull", 0f);
        // شفّاف (طابور 3000) مشان طبقة MemoryGlow ترسمو بعد الرمادي؛ الترتيب من بعيد لقريب بيخلّي الترجمة فوقو
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_ZWrite", 0);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; EditorUtility.SetDirty(m);
        var res = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = i == 0 ? "Letterbox_Top" : "Letterbox_Bottom"; q.layer = GLOW_LAYER;
            q.transform.SetParent(cam.transform, false); q.transform.localScale = new Vector3(0.5f, 0.04f, 1f);
            var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
            res[i] = q.transform;
        }
        return res;
    }

    static RTLTextMeshPro3D Subtitle(Camera cam)
    {
        var go = new GameObject("Subtitle"); go.layer = 31;
        go.transform.SetParent(cam.transform, false); go.transform.localPosition = new Vector3(0, -0.0905f, 0.29f);
        var t = go.AddComponent<RTLTextMeshPro3D>();
        t.Farsi = false;
        t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "/Fonts/Amiri-Bold SDF.asset");
        t.fontSize = 0.125f; t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap;
        t.color = new Color(1f, 0.93f, 0.8f, 0f);
        t.outlineWidth = 0.22f; t.outlineColor = new Color32(20, 12, 6, 255);
        t.rectTransform.sizeDelta = new Vector2(0.6f, 0.05f);
        t.text = "ومن هون يا سادة… بلّشت الحكاية.";
        t.ForceMeshUpdate();
        return t;
    }

    static void Render(Parts P)
    {
        PreparePath();
        var mood = Object.FindAnyObjectByType<CourtyardMood>();
        var hero = Object.FindAnyObjectByType<SirajFlame>();
        var hml = hero.GetComponent<MemoryLight>();
        var lights = Object.FindObjectsByType<MemoryLight>(FindObjectsInactive.Exclude);
        var reveal = Object.FindAnyObjectByType<MemoryReveal>();
        var dust = P.dust;
        mood.SetRestored(0f);
        foreach (var p in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude))
            if (p != hero.embers && p != dust.ash && p != P.rootMotes && (!reveal || p != reveal.motes)) p.Simulate(10f, true, true);

        // الخطوات والياسمين من اللغز السابق: مكشوفين (استمرارية القصة)
        foreach (var l in lights) { l.externalTime = true; l.time = 50f; }
        if (reveal) { reveal.externalTime = true; reveal.now = 0f; reveal.ResetReveal(); reveal.Trigger(); reveal.Tick(30f); if (hml) hml.Step(30f); }

        var heroRoot = hero.transform.parent; var vis = hero.transform;
        hero.externalTime = true; hero.autoBlink = false; hero.simTime = 60f; hero.energy = 8;
        hero.brave = hero.sad = hero.scared = hero.happy = 0;
        heroRoot.position = Path[0];
        heroRoot.rotation = Quaternion.LookRotation((FountainDust - Path[0]).WithY0());
        for (int i = 0; i < 90; i++) { hero.Tick(1f / 60f); foreach (var l in lights) l.Step(1f / 60f); }
        hero.embers.Simulate(2f, true, true);
        dust.externalTime = true; dust.time = 0f; dust.head = FountainDust; dust.scale = 0f; dust.fade = 0f; dust.reach = 0f; dust.SnapTo(FountainDust);

        string dir = Path_("Renders/DustChase");
        const int W = 1920, H = 1080, FPS = 30; const float DUR = 15f;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        var cam = MakeCam(); cam.targetTexture = rt; cam.fieldOfView = 44f;
        var sub = Subtitle(cam);
        cam.cullingMask = ~(1 << 31);
        var subCam = MakeCam(); subCam.transform.SetParent(cam.transform, false); subCam.cullingMask = 1 << 31;
        subCam.clearFlags = CameraClearFlags.SolidColor; subCam.backgroundColor = new Color(0, 0, 0, 0); subCam.allowHDR = false;
        subCam.GetComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
        var rtSub = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        var texSub = new Texture2D(W, H, TextureFormat.RGBA32, false); subCam.targetTexture = rtSub;
        int frames = Mathf.RoundToInt(DUR * FPS);
        var stillAt = new Dictionary<int, string> {
            { 75, "DustChase_01_Rises" }, { 174, "DustChase_02_Chase" }, { 193, "DustChase_03_Touch" },
            { 300, "DustChase_04_Roots" }, { 400, "DustChase_05_Subtitle" } };

        float s = 0f, energy = 8f; bool touched = false, dashFired = false;
        Vector3 camPos = new Vector3(2.4f, 0.45f, 3.6f), camLook = new Vector3(0.2f, 0.5f, 0.6f);
        Vector3 fwdSm = heroRoot.forward; float runPhase = 0f;
        const float RUN0 = 3.25f, TOUCH = 6.45f, ARRIVE_T = 9.35f;
        float dt = 1f / FPS;
        for (int fr = 0; fr < frames; fr++)
        {
            float t = fr * dt;

            // ---------------- سراج
            float speed = 0f;
            if (t >= RUN0 && s < total)
            {
                speed = 1.55f * S((t - RUN0) / 0.35f);
                if (t > TOUCH && t < TOUCH + 0.55f) speed = 3.3f;                // dash بعد اللمسة
                speed *= 1f - S((s - (total - 0.6f)) / 0.6f) * 0.8f;
                s = Mathf.Min(total, s + speed * dt);
            }
            Vector3 tan; Vector3 pos = At(s, out tan);
            if (t < RUN0) pos = Path[0] + (Path[0] - FountainDust).WithY0().normalized * 0.12f * S((t - 1.2f) / 1.2f);   // بيرجع لورا خطوة
            heroRoot.position = pos;
            Vector3 wantFwd;
            if (t < 2.85f) wantFwd = (FountainDust - Path[0]).WithY0().normalized;
            else if (s < total - 0.02f) wantFwd = tan;
            else wantFwd = (new Vector3(-1.6f, 0, -2.6f) - pos).WithY0().normalized;        // وصل: بيلتفت يواجه الغبار
            fwdSm = Vector3.Slerp(fwdSm, wantFwd, 1f - Mathf.Exp(-9f * dt));
            heroRoot.rotation = Quaternion.LookRotation(fwdSm);
            // ركض قفّاز: squash/stretch كل خطوة + ميلان لقدّام
            float run01 = Mathf.Clamp01(speed / 1.55f);
            runPhase += dt * (3.4f + 1.2f * Mathf.Clamp01(speed - 1.55f)) * (run01 > 0.01f ? 1f : 0f);
            float hop = Mathf.Abs(Mathf.Sin(runPhase * Mathf.PI)) * 0.038f * run01;
            float contact = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(runPhase * Mathf.PI)), 6f) * run01;
            float ant = Win(t, 2.95f, 3.2f, 0.15f);                                       // تجمّع قبل الركض
            float land = t > ARRIVE_T ? Mathf.Exp(-(t - ARRIVE_T) * 7f) * Mathf.Cos((t - ARRIVE_T) * 20f) : 0f;
            float dashS = Win(t, TOUCH, TOUCH + 0.45f, 0.08f);
            float sy = 1f + 0.12f * (hop / 0.038f) - 0.14f * contact - 0.18f * ant - 0.16f * land + 0.22f * dashS;
            vis.localScale = new Vector3(1f / Mathf.Sqrt(sy), sy, 1f / Mathf.Sqrt(sy));
            vis.localPosition = new Vector3(0, hop, 0);
            vis.localRotation = Quaternion.Euler(14f * run01 + 10f * dashS, 0, 0);
            // تمثيل
            hero.scared = Mathf.Clamp01(S((t - 1.0f) / 0.9f) * (1f - S((t - 10.0f) / 0.8f)));
            hero.brave = S((t - 10.2f) / 0.6f) * (1f - S((t - 12.6f) / 1f));
            hero.happy = 0.55f * S((t - 12.4f) / 1f);
            hero.sad = 0f;
            hero.lookX = t < 3f ? 0.2f * Mathf.Sin(t * 5f) : (t > 5.0f && t < 5.9f ? -0.9f : 0f);   // بيتطلّع لورا مرة وهو راكض
            hero.lookY = t < 3f ? 0.25f : 0f;
            float bo = 0; foreach (var b in new[] { 0.6f, 4.2f, 9.6f, 13.4f }) { float bt = (t - b) / 0.17f; if (bt >= 0 && bt <= 1) bo = Mathf.Max(bo, 1 - Mathf.Abs(bt * 2 - 1)); }
            hero.blinkOverride = Mathf.Max(bo, 0.7f * ant);
            if (!touched && t >= TOUCH) { touched = true; }
            float targetE = touched ? 6f : 8f;
            energy = Mathf.MoveTowards(energy, targetE, dt * 5f);
            hero.energy = energy;
            hero.baseLight = 1f + 1.6f * Win(t, TOUCH, TOUCH + 0.3f, 0.05f) + 0.8f * S((t - 10.2f) / 0.5f) * (1f - S((t - 12.5f) / 1f));
            if (!dashFired && t >= TOUCH) { dashFired = true; hero.embers.Emit(70); }

            // ---------------- الغبار
            Vector3 dtan;
            float rise = S(t / 2.6f);
            if (t < RUN0)
            {
                dust.head = FountainDust + Vector3.up * 0.3f * rise + (Path[0] - FountainDust).WithY0() * 0.12f * S((t - 1.6f) / 1.5f);
                dust.scale = 1.05f * rise; dust.fade = rise;
            }
            else
            {
                float lag = Mathf.Lerp(2.2f, 1.0f, S((t - 4.4f) / 1.9f));
                lag = Mathf.Lerp(lag, 2.1f, S((t - TOUCH - 0.2f) / 1.2f));
                float sd = Mathf.Clamp(s - lag, 0, total - 1.75f);
                float recoil = S((t - ARRIVE_T - 0.4f) / 1.6f);
                sd = Mathf.Max(0, sd - 0.9f * recoil);
                Vector3 onPath = At(sd, out dtan) + Vector3.up * 0.32f;
                float join = S((t - RUN0) / 1.4f);
                Vector3 fromF = FountainDust + Vector3.up * 0.3f;
                dust.head = Vector3.Lerp(fromF, onPath, join);
                dust.scale = Mathf.Lerp(1.05f, 0.55f, recoil) * (1f + 0.08f * Mathf.Sin(t * 1.3f));
                dust.fade = Mathf.Lerp(1f, 0.28f, S((t - ARRIVE_T - 0.6f) / 3f));
            }
            dust.reachTarget = heroRoot.position + Vector3.up * 0.18f;
            dust.reach = Win(t, 5.7f, TOUCH + 0.05f, 0.7f) * (1f - 0.7f * S((t - TOUCH) / 0.25f));
            dust.Step(dt);

            // ---------------- الجذر: ملجأ اللون
            float rootOn = S((t - (ARRIVE_T - 0.7f)) / 1.1f);
            P.rootLight.presence = rootOn;
            P.rootLamp.intensity = 0.55f * rootOn * (0.92f + 0.08f * Mathf.Sin(t * 7f));
            var rem = P.rootMotes.emission; rem.rateOverTime = 24f * rootOn;
            P.rootMotes.Simulate(dt, true, false, false);

            hero.Tick(dt);
            foreach (var l in lights) l.Step(dt);
            hero.embers.Simulate(dt, true, false, false);
            dust.ash.Simulate(dt, true, false, false);
            MemoryLight.PushGlobals();

            // ---------------- الكاميرا
            Vector3 idealPos, idealLook; float lambda = 5f, fov;
            if (t < 3.0f)
            {   // A: فوق كتف سراج، الغبار طالع من البحرة
                idealPos = Vector3.Lerp(new Vector3(2.4f, 0.45f, 3.6f), new Vector3(2.05f, 0.42f, 3.25f), S(t / 3f));
                idealLook = new Vector3(0.25f, 0.5f, 0.7f); lambda = 30f; fov = 44f;
            }
            else if (t < ARRIVE_T - 0.1f)
            {   // B: "Bandicooting" — الكاميرا قدّام سراج وعم تطلّع عليه، والغبار وراه
                Vector3 ct; Vector3 ahead = At(Mathf.Min(s + 1.75f, total + 0.4f), out ct);
                Vector3 side = Vector3.Cross(Vector3.up, ct);
                idealPos = ahead + Vector3.up * 0.48f + side * 0.35f;
                idealLook = Vector3.Lerp(heroRoot.position + Vector3.up * 0.24f, dust.head, 0.28f);
                lambda = Mathf.Lerp(2.2f, 6f, S((t - 3f) / 1.2f)); fov = 50f;
            }
            else
            {   // C: لقطة بطل واطية عند الجذر، والفتحة الدافية وراه
                float k = S((t - ARRIVE_T) / 5f);
                idealPos = Vector3.Lerp(new Vector3(-0.55f, 0.55f, -2.75f), new Vector3(-0.85f, 0.46f, -3.05f), k);
                idealLook = Vector3.Lerp(new Vector3(-2.3f, 0.3f, -3.9f), new Vector3(-2.35f, 0.28f, -3.95f), k);
                lambda = 3.2f; fov = 40f;
            }
            float a = 1f - Mathf.Exp(-lambda * dt);
            camPos = Vector3.Lerp(camPos, idealPos, a); camLook = Vector3.Lerp(camLook, idealLook, a);
            cam.transform.position = camPos + new Vector3(0, 0.006f * Mathf.Sin(t * 9f) * run01, 0);   // هزّة خفيفة مع الركض
            cam.transform.LookAt(camLook);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, a);

            // ---------------- الترجمة (صوت الحكواتي)
            float subA = Win(t, 11.0f, 14.4f, 0.5f);
            sub.color = new Color(1f, 0.93f, 0.8f, subA); sub.ForceMeshUpdate();
            float lb = S((t - 10.3f) / 0.9f);   // شرائط سينما بتدخل مع صوت الحكواتي

            cam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            if (lb > 0.001f || subA > 0.001f) Composite(tex, texSub, subCam, rtSub, lb, subA, cam.fieldOfView);
            File.WriteAllBytes(System.IO.Path.Combine(dir, $"f_{fr:0000}.jpg"), tex.EncodeToJPG(94));
            if (stillAt.TryGetValue(fr, out var nm)) File.WriteAllBytes($"{SNAP}/{nm}.png", tex.EncodeToPNG());
        }
        RenderTexture.active = null; cam.targetTexture = null; rt.Release();
        Object.DestroyImmediate(cam.gameObject);
        Debug.Log($"DUST video frames {frames} -> {dir}");
    }

    static string Path_(string rel)
    {
        string dir = System.IO.Path.GetFullPath(rel);
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir); return dir;
    }

    static void Reset(Parts P)
    {
        var hero = Object.FindAnyObjectByType<SirajFlame>();
        var vis = hero.transform; vis.localScale = Vector3.one; vis.localPosition = Vector3.zero; vis.localRotation = Quaternion.identity;
        hero.externalTime = false; hero.autoBlink = true; hero.baseLight = 1f; hero.blinkOverride = 0; hero.lookX = hero.lookY = 0;
        hero.brave = hero.sad = hero.scared = hero.happy = 0; hero.energy = 8;
        hero.transform.parent.position = new Vector3(-2.4f, 0f, 0.9f);
        foreach (var l in Object.FindObjectsByType<MemoryLight>(FindObjectsInactive.Exclude)) l.externalTime = false;
        var rv = Object.FindAnyObjectByType<MemoryReveal>(); if (rv) { rv.externalTime = false; rv.ResetReveal(); }
        P.dust.externalTime = false; P.dust.scale = 0f; P.dust.fade = 0f; P.dust.reach = 0f; P.dust.head = FountainDust; P.dust.SnapTo(FountainDust);
        DustOfForgetting.ClearGlobals();
        P.rootLight.presence = 0f; P.rootLamp.intensity = 0f;
    }
}

static class V3Ext { public static Vector3 WithY0(this Vector3 v) { v.y = 0; return v; } }
