// بيت ستي الملوّن — متل الفيديوهات: حجر أبلق حقيقي، أرض حجر دافية، شمس عصرية، سما صافية،
// ليمون أصفر، ياسمين أبيض، أصص جيرانيوم حمرا، وبدون ولا ذرّة غبرة.
// القوام والسما من Poly Haven (CC0). كل شي بينعمل على نسخة اللعب 40_Play_BeitSitti بس.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeitSitti;
using BeitSitti.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BeitSittiHubBright
{
    const string PH = "Assets/BeitSitti/ThirdParty/PolyHaven/";
    const string MD = "Assets/BeitSitti/Materials/Play/Hub/";
    const string MeshDir = "Assets/BeitSitti/Meshes/Play/";
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

    // ───────────── قوام ─────────────
    static Texture2D Tex(string file, bool normal = false)
    {
        string path = PH + file;
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            bool dirty = false;
            if (normal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; dirty = true; }
            if (imp.maxTextureSize != 2048) { imp.maxTextureSize = 2048; dirty = true; }
            if (imp.anisoLevel != 8) { imp.anisoLevel = 8; dirty = true; }
            if (dirty) imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material NewMat(string name, string shader = "Universal Render Pipeline/Lit")
    {
        if (cache.TryGetValue(name, out var m)) return m;
        if (!AssetDatabase.IsValidFolder(MD.TrimEnd('/'))) { Directory.CreateDirectory(MD); AssetDatabase.Refresh(); }
        string path = MD + name + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        else m.shader = Shader.Find(shader);
        cache[name] = m;
        return m;
    }

    /// مادة بقوام حقيقي: tile = كم متر بيغطّي القوام الواحد
    static Material TexMat(string name, string texId, Color tint, float metres, float smooth, float bump = 1f, Texture2D baseOverride = null, float baseTile = 0f)
    {
        var m = NewMat(name);
        var diff = baseOverride ? baseOverride : Tex(texId + "_diff.jpg");
        var nor = Tex(texId + "_nor.jpg", true);
        m.SetTexture("_BaseMap", diff);
        float s = baseOverride ? baseTile : 1f / metres;
        m.SetTextureScale("_BaseMap", new Vector2(s, s));
        m.SetColor("_BaseColor", tint);
        if (nor) { m.SetTexture("_BumpMap", nor); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); }
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    internal static Material ColMat(string name, Color c, float smooth = 0.3f, Color? emit = null)
    {
        var m = NewMat(name);
        m.SetTexture("_BaseMap", null);
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        if (emit.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
        else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material GlassMat(string name, Color c)
    {
        var m = NewMat(name);
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0); m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.95f);
        BaseShaderGUI.SetMaterialKeywords(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ───────────── شبكات ─────────────
    static Mesh SaveMesh(Mesh mesh, string name)
    {
        if (!AssetDatabase.IsValidFolder(MeshDir.TrimEnd('/'))) { Directory.CreateDirectory(MeshDir); AssetDatabase.Refresh(); }
        string path = MeshDir + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    /// جسم دوراني (أصيص، مرطبان) من بروفايل (نصف قطر، ارتفاع)
    static Mesh Lathe(string name, Vector2[] prof, int seg = 40, bool capTop = false)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        float len = 0; var acc = new float[prof.Length];
        for (int i = 1; i < prof.Length; i++) { len += Vector2.Distance(prof[i], prof[i - 1]); acc[i] = len; }
        for (int i = 0; i < prof.Length; i++)
            for (int s = 0; s <= seg; s++)
            {
                float a = s / (float)seg * Mathf.PI * 2f;
                v.Add(new Vector3(Mathf.Cos(a) * prof[i].x, prof[i].y, Mathf.Sin(a) * prof[i].x));
                uv.Add(new Vector2(s / (float)seg * 2f, acc[i] / Mathf.Max(len, 0.001f)));
            }
        int row = seg + 1;
        for (int i = 0; i < prof.Length - 1; i++)
            for (int s = 0; s < seg; s++)
            {
                int a0 = i * row + s, a1 = a0 + 1, b0 = a0 + row, b1 = b0 + 1;
                tri.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
            }
        // غطا تحت
        int c = v.Count; v.Add(new Vector3(0, prof[0].y, 0)); uv.Add(new Vector2(0.5f, 0));
        for (int s = 0; s < seg; s++) tri.AddRange(new[] { c, s + 1, s });
        if (capTop)
        {
            int t = v.Count, last = (prof.Length - 1) * row; v.Add(new Vector3(0, prof[prof.Length - 1].y, 0)); uv.Add(new Vector2(0.5f, 1));
            for (int s = 0; s < seg; s++) tri.AddRange(new[] { t, last + s, last + s + 1 });
        }
        var m = new Mesh { name = name };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents();
        return SaveMesh(m, name);
    }

    static GameObject MeshObj(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Vector3 euler = default, bool shadows = true)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.position = pos; g.transform.localScale = scale; g.transform.rotation = Quaternion.Euler(euler);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return g;
    }

    static GameObject Ball(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool shadows = true)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.name = name; g.transform.SetParent(parent, false); g.transform.position = pos; g.transform.localScale = scale;
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return g;
    }

    // ───────────── 1) المواد: نبدّل مواد المشهد بمواد حقيقية دافية ─────────────
    public static void Restyle()
    {
        // ستايل كرتون ناعم (طلب وسام): ألوان مرسومة بضجيج ناعم بدل الحجر الواقعي، والأبلق بيضل بخطوطه
        var lime = BeitSittiPlayable.SoftMat("Hub_Limestone", new Color(0.96f, 0.86f, 0.7f), new Color(1f, 0.93f, 0.8f), 5f, 0.05f);
        var ablaqTex = AssetDatabase.LoadAssetAtPath<Material>("Assets/BeitSitti/Materials/M_Ablaq.mat")?.GetTexture("_BaseMap") as Texture2D;
        var ablaqScale = AssetDatabase.LoadAssetAtPath<Material>("Assets/BeitSitti/Materials/M_Ablaq.mat")?.GetTextureScale("_BaseMap").x ?? 1f;
        var ablaq = ColMat("Hub_Ablaq", new Color(1.0f, 0.95f, 0.86f), 0.08f);
        if (ablaqTex) { ablaq.SetTexture("_BaseMap", ablaqTex); ablaq.SetTextureScale("_BaseMap", Vector2.one * ablaqScale); }
        ablaq.SetTexture("_BumpMap", null); ablaq.DisableKeyword("_NORMALMAP");
        var basalt = BeitSittiPlayable.SoftMat("Hub_Basalt", new Color(0.3f, 0.27f, 0.28f), new Color(0.4f, 0.36f, 0.36f), 5f, 0.2f);
        var floor = BeitSittiPlayable.SoftMat("Hub_FloorStone", new Color(0.95f, 0.84f, 0.68f), new Color(1f, 0.92f, 0.78f), 6f, 0.15f);
        var cobble = BeitSittiPlayable.SoftMat("Hub_Cobble", new Color(0.82f, 0.74f, 0.64f), new Color(0.9f, 0.83f, 0.72f), 7f, 0.1f);
        var wood = BeitSittiPlayable.SoftMat("Hub_Wood", new Color(0.66f, 0.42f, 0.25f), new Color(0.78f, 0.52f, 0.32f), 9f, 0.2f);
        var woodDark = BeitSittiPlayable.SoftMat("Hub_WoodDark", new Color(0.42f, 0.27f, 0.17f), new Color(0.52f, 0.34f, 0.22f), 9f, 0.2f);
        var soil = BeitSittiPlayable.SoftMat("Hub_Soil", new Color(0.5f, 0.34f, 0.22f), new Color(0.6f, 0.42f, 0.28f), 7f, 0.05f);
        var plaster = BeitSittiPlayable.SoftMat("Hub_Plaster", new Color(1f, 0.9f, 0.76f), new Color(1f, 0.96f, 0.86f), 4f, 0.05f);

        var map = new Dictionary<string, Material>
        {
            { "M_Limestone", lime }, { "M_Ablaq", ablaq }, { "M_Basalt", basalt }, { "M_Marble", floor },
            { "M_Cobble", cobble }, { "M_Wood", wood }, { "M_WoodDark", woodDark }, { "M_Soil", soil },
            { "M_Canvas", plaster },
            { "M_LemonLeaf", ColMat("Hub_LemonLeaf", new Color(0.24f, 0.52f, 0.16f), 0.5f) },
            { "M_Lemon", ColMat("Hub_Lemon", new Color(1f, 0.84f, 0.08f), 0.55f, new Color(0.25f, 0.18f, 0.0f)) },
            { "M_JasmineLeaf", ColMat("Hub_JasmineLeaf", new Color(0.22f, 0.48f, 0.18f), 0.4f) },
            { "M_JasmineFlower", ColMat("Hub_JasmineFlower", new Color(1f, 1f, 0.97f), 0.3f, new Color(0.35f, 0.35f, 0.33f)) },
            { "M_Bark", ColMat("Hub_Bark", new Color(0.36f, 0.25f, 0.16f), 0.15f) },
            { "M_Terracotta", ColMat("Hub_Terracotta", new Color(0.78f, 0.38f, 0.22f), 0.25f) },
            { "M_FountainRim", BeitSittiPlayable.SoftMat("Hub_FountainRim", new Color(0.97f, 0.92f, 0.84f), new Color(1f, 0.98f, 0.93f), 4f, 0.3f) },
            { "M_Water", ColMat("Hub_Water", new Color(0.2f, 0.58f, 0.66f), 0.96f) },
        };
        int swapped = 0;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r is ParticleSystemRenderer) continue;
            var mats = r.sharedMaterials; bool ch = false;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] && map.TryGetValue(mats[i].name, out var nm)) { mats[i] = nm; ch = true; swapped++; }
            if (ch) r.sharedMaterials = mats;
        }
        Debug.Log("[Bright] swapped materials: " + swapped);

        // ولا ذرّة غبرة ببيت ستي
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!t) continue;
            string n = t.name.ToLowerInvariant();
            var r = t.GetComponent<Renderer>();
            bool dusty = n.Contains("dust") || n.Contains("smoke") || n.Contains("cloud") || n.Contains("cobweb") || n.Contains("drystain")
                         || (r && r.sharedMaterial && (r.sharedMaterial.name.Contains("Dust") || r.sharedMaterial.name.Contains("DryStain")));
            if (dusty && t.gameObject.activeSelf) { Debug.Log("[Bright] hide dusty " + t.name); t.gameObject.SetActive(false); }
        }
    }

    /// الليمونة: أكبر وأغنى، ومليانة ليمون أصفر متل الفيديو
    public static void LushLemon(GameObject lemonTree)
    {
        if (!lemonTree) return;
        lemonTree.transform.localScale *= 1.3f;   // ليمونة كبيرة متل الفيديو
        var canopy = lemonTree.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name.StartsWith("Canopy"));
        if (!canopy) { Debug.Log("[Bright] no canopy"); return; }
        canopy.gameObject.SetActive(true);
        var rends = canopy.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0) return;
        Bounds b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
        Debug.Log("[Bright] canopy bounds " + b);
        var lemonMat = cache.ContainsKey("Hub_Lemon") ? cache["Hub_Lemon"] : ColMat("Hub_Lemon", new Color(1f, 0.84f, 0.08f), 0.55f, new Color(0.25f, 0.18f, 0f));
        var leaf = cache.ContainsKey("Hub_LemonLeaf") ? cache["Hub_LemonLeaf"] : ColMat("Hub_LemonLeaf", new Color(0.24f, 0.52f, 0.16f), 0.5f);
        var holder = new GameObject("Lemons_Lush").transform; holder.SetParent(canopy, true);
        var rnd = new System.Random(11);
        Vector3 c = b.center, e = b.extents;
        int placed = 0;
        for (int i = 0; i < 70; i++)
        {
            // نقطة على سطح الغصن (إهليلج) — الليمون بيبيّن من برّا، أكتر شي بالنص والتحت
            float u = (float)rnd.NextDouble() * Mathf.PI * 2f, v = Mathf.Lerp(-0.75f, 0.55f, (float)rnd.NextDouble());
            float cv = Mathf.Sqrt(1 - v * v);
            Vector3 dir = new Vector3(Mathf.Cos(u) * cv, v, Mathf.Sin(u) * cv);
            Vector3 p = c + Vector3.Scale(dir, e) * (0.88f + 0.12f * (float)rnd.NextDouble());
            var l = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(l.GetComponent<Collider>());
            l.name = "Lemon"; l.transform.SetParent(holder, true); l.transform.position = p;
            l.transform.localScale = new Vector3(0.085f, 0.105f, 0.085f) * (0.85f + 0.3f * (float)rnd.NextDouble());
            l.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 40 - 20, 0, (float)rnd.NextDouble() * 40 - 20);
            l.GetComponent<Renderer>().sharedMaterial = lemonMat;
            placed++;
        }
        // ورق زيادة لتعبّي الفراغات (أقراص صغيرة خضرا)
        for (int i = 0; i < 90; i++)
        {
            float u = (float)rnd.NextDouble() * Mathf.PI * 2f, v = Mathf.Lerp(-0.6f, 0.9f, (float)rnd.NextDouble());
            float cv = Mathf.Sqrt(1 - v * v);
            Vector3 dir = new Vector3(Mathf.Cos(u) * cv, v, Mathf.Sin(u) * cv);
            Vector3 p = c + Vector3.Scale(dir, e) * (0.75f + 0.3f * (float)rnd.NextDouble());
            var l = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(l.GetComponent<Collider>());
            l.name = "LeafTuft"; l.transform.SetParent(holder, true); l.transform.position = p;
            l.transform.localScale = new Vector3(0.32f, 0.12f, 0.2f) * (0.7f + 0.6f * (float)rnd.NextDouble());
            l.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(90, (float)rnd.NextDouble() * 360, 0);
            l.GetComponent<Renderer>().sharedMaterial = leaf;
        }
        Debug.Log("[Bright] lemons " + placed);
    }

    // ───────────── 2) الضو والسما والجو ─────────────
    public static void Light(CourtyardMood mood, Camera cam)
    {
        // سما صافية حقيقية (HDRI)
        var hdr = AssetDatabase.LoadAssetAtPath<Texture>(PH + "kloofendal_48d_partly_cloudy_puresky_2k.hdr");
        var sky = NewMat("Hub_Sky", "Skybox/Panoramic");
        sky.SetTexture("_MainTex", hdr); sky.SetFloat("_Exposure", 1.15f); sky.SetFloat("_Rotation", 120f);
        sky.SetColor("_Tint", new Color(0.52f, 0.52f, 0.54f));
        EditorUtility.SetDirty(sky);

        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
        var ca = prof.Add<ColorAdjustments>(true); ca.postExposure.Override(0.35f); ca.contrast.Override(14f); ca.saturation.Override(20f);
        var wb = prof.Add<WhiteBalance>(true); wb.temperature.Override(10f); wb.tint.Override(2f);
        var bl = prof.Add<Bloom>(true); bl.threshold.Override(1.05f); bl.intensity.Override(0.55f); bl.scatter.Override(0.7f); bl.tint.Override(new Color(1f, 0.86f, 0.7f));
        var vg = prof.Add<Vignette>(true); vg.intensity.Override(0.18f); vg.smoothness.Override(0.5f);
        var lgg = prof.Add<LiftGammaGain>(true); lgg.lift.Override(new Vector4(1f, 0.97f, 0.93f, 0.02f)); lgg.gain.Override(new Vector4(1f, 0.98f, 0.94f, 0.04f));
        string pPath = MD + "Hub_Bright_Profile.asset";
        AssetDatabase.DeleteAsset(pPath); AssetDatabase.CreateAsset(prof, pPath);
        foreach (var c in prof.components) { c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(c, prof); }

        if (mood)
        {
            mood.memorySunColor = new Color(1f, 0.87f, 0.68f);
            mood.memorySunIntensity = 3.1f;
            mood.memorySunEuler = new Vector3(40f, -38f, 0f);
            mood.memoryAmbient = new Color(0.66f, 0.6f, 0.54f);
            mood.memorySky = sky; mood.presentSky = sky;
            mood.presentOnly = (mood.presentOnly ?? new GameObject[0]);
            if (mood.memoryVolume) { mood.memoryVolume.sharedProfile = prof; mood.memoryVolume.priority = 10; }
            if (mood.presentVolume) mood.presentVolume.gameObject.SetActive(false);
            mood.SetRestored(1f);
            if (mood.sun) { mood.sun.shadows = LightShadows.Soft; mood.sun.shadowStrength = 0.82f; }
        }
        RenderSettings.skybox = sky;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.0035f;
        RenderSettings.fogColor = new Color(1f, 0.9f, 0.78f);
        Shader.SetGlobalFloat("_MemGrey", 0f);

        // ضو مرتدّ دافي من الأرض الحجرية (ضو ثاني ناعم)
        var fill = new GameObject("WarmFill (bounce)").AddComponent<Light>();
        fill.type = LightType.Directional; fill.shadows = LightShadows.None;
        fill.color = new Color(1f, 0.78f, 0.55f); fill.intensity = 0.35f;
        fill.transform.rotation = Quaternion.Euler(-35f, 150f, 0f);

        // انعكاسات
        var probeGo = new GameObject("ReflectionProbe (courtyard)");
        probeGo.transform.position = new Vector3(0, 2f, 0);
        var probe = probeGo.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
        probe.size = new Vector3(16, 10, 20); probe.resolution = 256; probe.intensity = 1f;

        if (cam)
        {
            var data = cam.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            cam.allowHDR = true;
        }
    }

    // ───────────── 3) أصص جيرانيوم حمرا ومربى ستي ─────────────
    static Mesh potMesh, jarMesh, jamMesh, rimMesh;

    static void Pot(Transform parent, Vector3 pos, float size, Material terra, Material soil, Material leaf, Material[] petals, int seed)
    {
        var rnd = new System.Random(seed);
        float R() => (float)rnd.NextDouble();
        var g = new GameObject("GeraniumPot"); g.transform.SetParent(parent, false); g.transform.position = pos;
        MeshObj(g.transform, "Pot", potMesh, terra, pos, Vector3.one * size, new Vector3(0, R() * 360, 0));
        MeshObj(g.transform, "Rim", rimMesh, terra, pos + Vector3.up * 0.28f * size, Vector3.one * size);
        Ball(g.transform, "Soil", pos + Vector3.up * 0.27f * size, new Vector3(0.36f, 0.04f, 0.36f) * size, soil, false);
        // ورق: أقراص خضرا عريضة مايلة
        for (int i = 0; i < 14; i++)
        {
            float a = R() * Mathf.PI * 2, d = 0.05f + R() * 0.17f;
            var lp = pos + new Vector3(Mathf.Cos(a) * d, 0.32f + R() * 0.12f, Mathf.Sin(a) * d) * size;
            var l = Ball(g.transform, "Leaf", lp, new Vector3(0.13f, 0.035f, 0.13f) * size, leaf);
            l.transform.rotation = Quaternion.Euler(R() * 30 - 15, R() * 360, R() * 30 - 15);
        }
        // عناقيد زهر: كل عنقود كرة من زهرات زغيرة
        int clusters = 3 + rnd.Next(3);
        var pm = petals[rnd.Next(petals.Length)];
        for (int c = 0; c < clusters; c++)
        {
            float a = R() * Mathf.PI * 2, d = R() * 0.13f;
            var cp = pos + new Vector3(Mathf.Cos(a) * d, 0.5f + R() * 0.14f, Mathf.Sin(a) * d) * size;
            for (int k = 0; k < 11; k++)
            {
                var o = Random.onUnitSphere; o.y = Mathf.Abs(o.y) * 0.8f + 0.2f;
                Ball(g.transform, "Petal", cp + o * 0.055f * size, Vector3.one * (0.045f + R() * 0.02f) * size, pm, false);
            }
        }
    }

    public static MemoryDoor Props(Vector3 lemonPos, Vector3 fPos, AudioClip voice)
    {
        Random.InitState(7);
        Physics.SyncTransforms();
        var root = new GameObject("BRIGHT_PROPS").transform;
        potMesh = Lathe("Pot", new[] { new Vector2(0.12f, 0f), new Vector2(0.15f, 0.02f), new Vector2(0.19f, 0.26f), new Vector2(0.2f, 0.27f) });
        rimMesh = Lathe("PotRim", new[] { new Vector2(0.2f, 0f), new Vector2(0.225f, 0.005f), new Vector2(0.225f, 0.045f), new Vector2(0.18f, 0.05f) });
        var terra = ColMat("Hub_PotTerracotta", new Color(0.8f, 0.4f, 0.24f), 0.2f);
        var soil = cache.ContainsKey("Hub_Soil") ? cache["Hub_Soil"] : ColMat("Hub_SoilPlain", new Color(0.3f, 0.2f, 0.12f), 0.05f);
        var leaf = ColMat("Hub_GeraniumLeaf", new Color(0.2f, 0.5f, 0.17f), 0.35f);
        var petals = new[]
        {
            ColMat("Hub_GeraniumRed", new Color(0.92f, 0.08f, 0.1f), 0.3f, new Color(0.12f, 0.0f, 0.0f)),
            ColMat("Hub_GeraniumPink", new Color(0.98f, 0.35f, 0.55f), 0.3f, new Color(0.1f, 0.02f, 0.05f)),
            ColMat("Hub_GeraniumCoral", new Color(1f, 0.32f, 0.2f), 0.3f, new Color(0.1f, 0.02f, 0.0f)),
        };

        // أصص على طول الحيطان وحوالين البحرة (متل الفيديو)
        var spots = new List<Vector3>();
        for (float x = -5f; x <= 5f; x += 1.25f) { spots.Add(new Vector3(x, 0, 7.35f)); }
        for (float z = -6f; z <= 6f; z += 1.5f) { spots.Add(new Vector3(5.45f, 0, z)); }
        for (int i = 0; i < 8; i++) { float a = i / 8f * Mathf.PI * 2 + 0.2f; spots.Add(fPos + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 2.25f); }
        int n = 0;
        foreach (var s in spots)
        {
            var p = s; p.y = 0;
            if (Vector3.Distance(p, lemonPos) < 1.9f) continue;
            // ما منسكّر الطريق بين البحرة والليمونة
            Vector3 ab = lemonPos - fPos; ab.y = 0; float t = Mathf.Clamp01(Vector3.Dot(p - fPos, ab) / ab.sqrMagnitude);
            if (Vector3.Distance(p, fPos + ab * t) < 1.0f && t > 0 && t < 1) continue;
            if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hit, 6f)) continue;
            if (hit.point.y > 0.3f) continue; // فوق شي تاني
            Pot(root, hit.point, 0.9f + Random.value * 0.5f, terra, soil, leaf, petals, n * 31 + 5);
            n++;
        }
        Debug.Log("[Bright] pots " + n);

        // ── مرطبان مربى المشمش (باب الغوطة) تحت الليمونة ──
        Vector3 toLemon = lemonPos - fPos; toLemon.y = 0; toLemon.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, toLemon);
        Vector3 jarPos = lemonPos - toLemon * 1.45f + side * 0.55f; jarPos.y = 0;
        if (Physics.Raycast(jarPos + Vector3.up * 3, Vector3.down, out var jh, 6f)) jarPos.y = jh.point.y;

        var door = new GameObject("ApricotJamJar (باب الغوطة)");
        door.transform.position = jarPos; door.transform.rotation = Quaternion.LookRotation(-toLemon);
        var jr = door.transform;
        // حصيرة قش تحت المرطبان
        Ball(jr, "StrawMat", jarPos + Vector3.up * 0.005f, new Vector3(0.9f, 0.01f, 0.9f), BeitSittiPlayable.SoftMat("Hub_Straw", new Color(0.92f, 0.74f, 0.42f), new Color(1f, 0.86f, 0.55f), 14f, 0.1f), false);
        jarMesh = Lathe("JamJarGlass", new[] {
            new Vector2(0.15f, 0f), new Vector2(0.185f, 0.02f), new Vector2(0.2f, 0.08f), new Vector2(0.2f, 0.34f),
            new Vector2(0.17f, 0.4f), new Vector2(0.125f, 0.43f), new Vector2(0.12f, 0.47f), new Vector2(0.135f, 0.48f), new Vector2(0.13f, 0.5f) }, 48);
        jamMesh = Lathe("JamFill", new[] { new Vector2(0.14f, 0.01f), new Vector2(0.18f, 0.03f), new Vector2(0.188f, 0.08f), new Vector2(0.188f, 0.3f), new Vector2(0.15f, 0.36f) }, 48, true);
        var jam = ColMat("Hub_ApricotJam", new Color(1f, 0.5f, 0.08f), 0.85f, new Color(0.9f, 0.32f, 0.02f));
        MeshObj(jr, "Jam (مربى المشمش)", jamMesh, jam, jarPos, Vector3.one);
        MeshObj(jr, "Glass", jarMesh, GlassMat("Hub_JarGlass", new Color(0.85f, 0.95f, 0.92f, 0.28f)), jarPos, Vector3.one);
        // حبات مشمش ظاهرة بالمربى
        var apricot = ColMat("Hub_ApricotHalf", new Color(1f, 0.6f, 0.15f), 0.7f, new Color(0.5f, 0.18f, 0f));
        for (int i = 0; i < 9; i++)
        {
            float a = i / 9f * Mathf.PI * 2, y = 0.08f + (i % 3) * 0.09f;
            Ball(jr, "ApricotPiece", jarPos + new Vector3(Mathf.Cos(a) * 0.17f, y, Mathf.Sin(a) * 0.17f), new Vector3(0.07f, 0.055f, 0.07f), apricot, false);
        }
        // غطا قماش مقلّم (كاروهات أحمر وأبيض) مربوط بخيط
        var lid = new GameObject("ClothLid").transform; lid.SetParent(jr, false); lid.position = jarPos + Vector3.up * 0.5f;
        var gingham = NewMat("Hub_Gingham"); gingham.SetTexture("_BaseMap", Gingham()); gingham.SetTextureScale("_BaseMap", new Vector2(3, 3)); gingham.SetColor("_BaseColor", Color.white); gingham.SetFloat("_Smoothness", 0.15f);
        var clothMesh = Lathe("ClothLid", new[] { new Vector2(0.001f, 0.035f), new Vector2(0.12f, 0.03f), new Vector2(0.17f, 0.005f), new Vector2(0.2f, -0.05f), new Vector2(0.205f, -0.075f) }, 48);
        MeshObj(lid, "Cloth", clothMesh, gingham, lid.position, Vector3.one);
        MeshObj(lid, "String", Lathe("String", new[] { new Vector2(0.138f, -0.03f), new Vector2(0.142f, -0.026f), new Vector2(0.142f, -0.018f), new Vector2(0.138f, -0.014f) }, 32), ColMat("Hub_String", new Color(0.85f, 0.75f, 0.5f), 0.2f), lid.position, Vector3.one);
        // تنين زغار جنبو
        for (int i = 0; i < 2; i++)
        {
            var sp = jarPos + side * (i == 0 ? 0.42f : -0.38f) + toLemon * 0.12f;
            MeshObj(jr, "SmallJam", jamMesh, jam, sp, Vector3.one * 0.55f);
            MeshObj(jr, "SmallGlass", jarMesh, GlassMat("Hub_JarGlass", new Color(0.85f, 0.95f, 0.92f, 0.28f)), sp, Vector3.one * 0.55f);
            MeshObj(jr, "SmallLid", clothMesh, gingham, sp + Vector3.up * 0.275f, Vector3.one * 0.55f);
        }
        // ضو مشمشي جوّا المرطبان
        var gl = new GameObject("JarGlow").AddComponent<Light>(); gl.transform.SetParent(jr, false); gl.transform.position = jarPos + Vector3.up * 0.3f;
        gl.type = LightType.Point; gl.color = new Color(1f, 0.6f, 0.22f); gl.range = 1.6f; gl.intensity = 0.25f; gl.shadows = LightShadows.None;
        // شرار مشمشي
        var ps = new GameObject("ApricotSparks").AddComponent<ParticleSystem>(); ps.transform.SetParent(jr, false); ps.transform.position = jarPos + Vector3.up * 0.48f;
        ps.transform.rotation = Quaternion.Euler(-90, 0, 0);
        var main = ps.main; main.playOnAwake = false; main.loop = false; main.duration = 2.5f; main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f); main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.3f), new Color(1f, 0.5f, 0.1f)); main.gravityModifier = -0.05f; main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 40; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 25; sh.radius = 0.1f;
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.orbitalY = 2.5f; vel.space = ParticleSystemSimulationSpace.Local;
        var col = ps.colorOverLifetime; col.enabled = true; var grad = new Gradient(); grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) }); col.color = grad;
        var pr = ps.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = SparkMat();

        var dmb = door.AddComponent<MemoryDoor>();
        dmb.radius = 1.3f; dmb.lid = lid; dmb.glow = gl; dmb.sparks = ps; dmb.tetaVoice = voice;
        var mouth = new GameObject("Mouth").transform; mouth.SetParent(jr, false); mouth.position = jarPos + Vector3.up * 0.42f; dmb.mouth = mouth;
        var close = new GameObject("CloseShot").transform; close.SetParent(jr, false);
        close.position = jarPos - toLemon * 1.35f + side * 0.55f + Vector3.up * 0.6f; close.LookAt(jarPos + Vector3.up * 0.32f); dmb.closeShot = close;
        var dive = new GameObject("DiveShot").transform; dive.SetParent(jr, false);
        dive.position = jarPos - toLemon * 0.5f + Vector3.up * 1.2f; dive.LookAt(jarPos + Vector3.up * 0.4f); dmb.diveShot = dive;
        return dmb;
    }

    static Texture2D Gingham()
    {
        string path = MD + "Gingham.png";
        var t = new Texture2D(64, 64);
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                bool a = (x / 16) % 2 == 0, b = (y / 16) % 2 == 0;
                Color red = new Color(0.82f, 0.12f, 0.12f), white = new Color(0.97f, 0.95f, 0.9f);
                t.SetPixel(x, y, a && b ? red : (a || b ? Color.Lerp(red, white, 0.55f) : white));
            }
        File.WriteAllBytes(path, t.EncodeToPNG()); AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material SparkMat()
    {
        string tp = MD + "SoftDot.png";
        var t = new Texture2D(64, 64);
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 32f;
                float a = Mathf.Clamp01(1 - d); a *= a;
                t.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        File.WriteAllBytes(tp, t.EncodeToPNG()); AssetDatabase.ImportAsset(tp);
        var imp = (TextureImporter)AssetImporter.GetAtPath(tp); imp.alphaIsTransparency = true; imp.SaveAndReimport();
        var m = NewMat("Hub_Spark", "Universal Render Pipeline/Particles/Unlit");
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tp));
        m.SetColor("_BaseColor", new Color(1f, 0.75f, 0.35f) * 3f);
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 2); // additive
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One); m.SetFloat("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_BLENDMODE_ADD"); m.renderQueue = 3100;
        EditorUtility.SetDirty(m);
        return m;
    }
}
