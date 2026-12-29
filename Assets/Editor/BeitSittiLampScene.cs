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

// المقدّمة: "السراج بالليل" — امسح الغبرة → ستّي بتدندن وبتوقف → اضغط E → الشعلة بتولع → العنوان «بيت ستّي»
public static class BeitSittiLampScene
{
    const string Root = "Assets/BeitSitti";
    const string TEX = Root + "/Textures/Lamp";
    const string FBX = Root + "/Meshes/Kit/Hero_OilLamp.fbx";
    const string SNAP = Root + "/Snapshots";
    const int TEXT_LAYER = 31;

    public static void Run()
    {
        var mats = Materials();
        var scene = EditorSceneManager.OpenScene(Root + "/Scenes/01_Courtyard.unity", OpenSceneMode.Single);
        var wipe = BuildLamp(mats);
        // الحوش: السراج نضيف ومولّع (هيك بيضل بباقي اللعبة)
        SetCleanLit(wipe, true);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Debug.Log("LAMP courtyard OK");
        // مشهد الليل التفاعلي (نسخة)
        var night = SetupNight(wipe);
        EditorSceneManager.SaveScene(scene, Root + "/Scenes/03_Intro_LampNight.unity", true);
        Debug.Log("LAMP night scene saved");
        if (!System.Environment.GetCommandLineArgs().Contains("-noVideo")) Render(wipe, night);
        Debug.Log("LAMP DONE");
    }

    // ------------------------------------------------------------ materials
    static Material Mat(string name, Shader sh)
    {
        string p = $"{Root}/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); } else m.shader = sh;
        return m;
    }

    static Dictionary<string, Material> Materials()
    {
        AssetDatabase.Refresh();
        void Imp(string n, bool normal, bool srgb, int max = 4096)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath($"{TEX}/{n}.png");
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = srgb; ti.maxTextureSize = max; ti.anisoLevel = 8; ti.mipmapEnabled = true;
            ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport();
        }
        Imp("Lamp_Brass_Albedo", false, true); Imp("Lamp_Brass_Normal", true, false); Imp("Lamp_Brass_MS", false, false); Imp("Lamp_Brass_AO", false, false);
        Imp("Lamp_Dust", false, true, 1024);
        var mi = (ModelImporter)AssetImporter.GetAtPath(FBX);
        mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.isReadable = true;
        mi.importNormals = ModelImporterNormals.Import; mi.meshCompression = ModelImporterMeshCompression.Off; mi.SaveAndReimport();

        T L<T>(string n) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"{TEX}/{n}.png");
        var d = new Dictionary<string, Material>();
        var brass = Mat("MAT_HeroBrass", Shader.Find("Universal Render Pipeline/Lit"));
        brass.SetTexture("_BaseMap", L<Texture2D>("Lamp_Brass_Albedo")); brass.SetColor("_BaseColor", Color.white);
        brass.SetTexture("_BumpMap", L<Texture2D>("Lamp_Brass_Normal")); brass.EnableKeyword("_NORMALMAP"); brass.SetFloat("_BumpScale", 1f);
        brass.SetTexture("_MetallicGlossMap", L<Texture2D>("Lamp_Brass_MS")); brass.EnableKeyword("_METALLICSPECGLOSSMAP");
        brass.SetFloat("_Smoothness", 0.8f); brass.SetFloat("_Metallic", 1f);
        brass.SetTexture("_OcclusionMap", L<Texture2D>("Lamp_Brass_AO")); brass.EnableKeyword("_OCCLUSIONMAP"); brass.SetFloat("_OcclusionStrength", 1f);
        d["brass"] = brass;
        var wick = Mat("MAT_LampWick", Shader.Find("Universal Render Pipeline/Lit"));
        wick.SetColor("_BaseColor", new Color(0.86f, 0.8f, 0.7f)); wick.SetFloat("_Smoothness", 0.1f); d["wick"] = wick;
        var dust = Mat("MAT_LampDust", Shader.Find("BeitSitti/LampDust"));
        dust.SetTexture("_DustTex", L<Texture2D>("Lamp_Dust")); dust.renderQueue = 3001; d["dust"] = dust;
        var fb = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Siraj/MAT_Siraj_FlameBody.mat");
        var fs = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Siraj/MAT_Siraj_FlameShell.mat");
        var lb = Mat("MAT_LampFlame_Body", fb.shader); lb.CopyPropertiesFromMaterial(fb); lb.SetFloat("_FaceCalm", 0); lb.SetFloat("_Blush", 0);
        lb.SetFloat("_ObjScale", 0.075f); lb.SetFloat("_Heat", 0.08f); lb.renderQueue = fb.renderQueue; d["fbody"] = lb;
        var ls = Mat("MAT_LampFlame_Shell", fs.shader); ls.CopyPropertiesFromMaterial(fs); ls.SetFloat("_ObjScale", 0.15f); ls.renderQueue = fs.renderQueue;
        ls.SetShaderPassEnabled("DepthOnly", false); ls.SetShaderPassEnabled("DepthNormals", false); d["fshell"] = ls;
        var puff = Mat("MAT_LampDustPuff", Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        puff.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Siraj/Ember_Dot.png"));
        puff.SetFloat("_Surface", 1); puff.SetFloat("_Blend", 0); puff.SetFloat("_ZWrite", 0);
        puff.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); puff.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        puff.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); puff.renderQueue = 3010; puff.SetColor("_BaseColor", new Color(0.75f, 0.73f, 0.7f, 0.55f));
        d["puff"] = puff;
        foreach (var m in d.Values) EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return d;
    }

    // ------------------------------------------------------------ the hero lamp
    static Transform Find(Transform r, string n) => r.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n);

    static LampWipe BuildLamp(Dictionary<string, Material> M)
    {
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        var lampRoot = all.First(t => t.name == "OilLamp (السراج)");
        var old = lampRoot.Find("HeroLamp"); if (old) Object.DestroyImmediate(old.gameObject);
        foreach (Transform c in lampRoot) if (c.name != "Lamp_Light") c.gameObject.SetActive(false);
        var oldLight = lampRoot.Find("Lamp_Light");
        if (oldLight) { var oml = oldLight.GetComponent<MemoryLight>(); if (oml) Object.DestroyImmediate(oml); oldLight.gameObject.SetActive(false); }

        var hero = new GameObject("HeroLamp").transform; hero.SetParent(lampRoot, false);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FBX));
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Model"; model.transform.SetParent(hero, false);
        Renderer R(string n) => Find(model.transform, n).GetComponent<Renderer>();
        foreach (var n in new[] { "Lamp_Body", "Lamp_Spout", "Lamp_Handle" }) R(n).sharedMaterial = M["brass"];
        R("Lamp_Wick").sharedMaterial = M["wick"];
        // قاعدة السراج عالرف + البزبوز لجهة يمين الكاميرا ولقدّام شوي
        var body = R("Lamp_Body"); var spoutR = R("Lamp_Spout");
        Vector3 sd = spoutR.bounds.center - body.bounds.center; sd.y = 0;
        Vector3 want = new Vector3(1f, 0f, -0.55f).normalized;
        hero.rotation = Quaternion.FromToRotation(sd.normalized, want) * hero.rotation;
        Bounds b = body.bounds;
        hero.position += lampRoot.position - new Vector3(b.center.x, b.min.y, b.center.z);
        foreach (var r in model.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = true; }

        // طبقات الغبرة + كولايدر للماوس
        var cols = new List<Collider>();
        foreach (var n in new[] { "Lamp_Body", "Lamp_Spout", "Lamp_Handle" })
        {
            var src = Find(model.transform, n);
            var mf = src.GetComponent<MeshFilter>();
            var dgo = new GameObject("Dust"); dgo.transform.SetParent(src, false);
            dgo.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            var dr = dgo.AddComponent<MeshRenderer>(); dr.sharedMaterial = M["dust"]; dr.shadowCastingMode = ShadowCastingMode.Off;
            var mc = src.gameObject.GetComponent<MeshCollider>(); if (!mc) mc = src.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh; cols.Add(mc);
        }

        // الشعلة: نفس شكل شعلة سراج (لفّتها) بس صغيرة وبلا وجه — تلميح إنو سراج رح يصير هي
        var tipT = Find(model.transform, "WickTip");
        var fscale = new GameObject("LampFlame").transform; fscale.SetParent(hero, false); fscale.position = tipT.position;
        var bodyMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Meshes/Characters/Siraj_Body_Baked.asset");
        var fm = new GameObject("FlameMesh"); fm.transform.SetParent(fscale, false);
        fm.transform.localScale = Vector3.one * 0.075f; fm.transform.localPosition = new Vector3(0, -0.07f * 0.075f, 0);
        fm.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
        var fr = fm.AddComponent<MeshRenderer>(); fr.sharedMaterial = M["fbody"]; fr.shadowCastingMode = ShadowCastingMode.Off;
        var fsh = new GameObject("Shell"); fsh.transform.SetParent(fm.transform, false);
        fsh.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
        var fsr = fsh.AddComponent<MeshRenderer>(); fsr.sharedMaterial = M["fshell"]; fsr.shadowCastingMode = ShadowCastingMode.Off; fsr.enabled = false;
        var lgo = new GameObject("FlameLight"); lgo.transform.SetParent(fscale, false); lgo.transform.localPosition = new Vector3(0, 0.035f, -0.02f);
        var fl = lgo.AddComponent<Light>(); fl.type = LightType.Point; fl.color = new Color(1f, 0.6f, 0.28f); fl.range = 2.2f;
        fl.shadows = LightShadows.Soft; fl.shadowNearPlane = 0.06f; fl.intensity = 0f;

        // غبرة بتطير وقت المسح
        var pgo = new GameObject("DustPuff"); pgo.transform.SetParent(hero, false);
        var ps = pgo.AddComponent<ParticleSystem>();
        var mn = ps.main; mn.playOnAwake = false; mn.loop = false; mn.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
        mn.startSpeed = 0f; mn.startSize = new ParticleSystem.MinMaxCurve(0.002f, 0.007f); mn.maxParticles = 1500;
        mn.simulationSpace = ParticleSystemSimulationSpace.World; mn.gravityModifier = 0.004f;
        var em = ps.emission; em.rateOverTime = 0;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.008f;
        var nz = ps.noise; nz.enabled = true; nz.strength = 0.02f; nz.frequency = 3f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                                         new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.1f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0, 1) });
        col.color = g;
        var pr = pgo.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = M["puff"]; pr.shadowCastingMode = ShadowCastingMode.Off;

        // كمشة الشال الأحمر + طرفو لإيد سراج
        var knit = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Siraj/MAT_Siraj_Knit.mat");
        var cl = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(cl.GetComponent<Collider>());
        cl.name = "ScarfCloth"; cl.transform.SetParent(hero, false); cl.transform.localScale = new Vector3(0.03f, 0.025f, 0.015f);
        cl.GetComponent<Renderer>().sharedMaterial = knit;
        var tail = new GameObject("ScarfTail").AddComponent<LineRenderer>(); tail.transform.SetParent(hero, false);
        tail.positionCount = 14; tail.useWorldSpace = true; tail.sharedMaterial = knit; tail.textureMode = LineTextureMode.Tile;
        tail.widthCurve = new AnimationCurve(new Keyframe(0, 0.014f), new Keyframe(1, 0.024f)); tail.shadowCastingMode = ShadowCastingMode.On;
        tail.alignment = LineAlignment.View;

        // جزيرة الألوان حول السراج
        var isl = new GameObject("LampColourIsland"); isl.transform.SetParent(hero, false); isl.transform.position = body.bounds.center;
        var ml = isl.AddComponent<MemoryLight>(); ml.fixedRadius = 1.2f; ml.presence = 0; ml.offset = Vector3.zero; ml.breathe = 0.02f;

        // عيّنات التقدّم: رؤوس جسم السراج والبزبوز يلي بتطلّع لجهة الكاميرا
        var samples = new List<Vector3>();
        Vector3 camDir = new Vector3(-0.3f, 0.2f, -1f).normalized;
        foreach (var n in new[] { "Lamp_Body", "Lamp_Spout" })
        {
            var t = Find(model.transform, n); var m = t.GetComponent<MeshFilter>().sharedMesh;
            var v = m.vertices; var nn = m.normals;
            for (int i = 0; i < v.Length; i += 7)
            {
                Vector3 wp = t.TransformPoint(v[i]); Vector3 wn = t.TransformDirection(nn[i]).normalized;
                if (Vector3.Dot(wn, camDir) > 0.3f) samples.Add(lampRoot.InverseTransformPoint(wp));
            }
        }

        var wipe = hero.gameObject.AddComponent<LampWipe>();
        wipe.lampRoot = lampRoot; wipe.hitColliders = cols.ToArray(); wipe.samplesLocal = samples.ToArray();
        wipe.puff = ps; wipe.cloth = cl.transform; Object.DestroyImmediate(tail.gameObject); wipe.colourIsland = ml;
        wipe.flame = fscale; wipe.flameLight = fl; wipe.wickTip = tipT;
        Debug.Log($"LAMP samples {samples.Count}, bounds {body.bounds}");
        return wipe;
    }

    static void SetCleanLit(LampWipe w, bool cleanLit)
    {
        w.ResetLamp();
        foreach (var r in w.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Dust")) r.gameObject.SetActive(!cleanLit);
        if (cleanLit)
        {
            w.flame.localScale = Vector3.one; w.flameLight.intensity = 1.9f;
            w.colourIsland.presence = 1f; w.colourIsland.fixedRadius = 1.0f;
            w.enabled = false;
        }
        else w.enabled = true;
    }

    // ------------------------------------------------------------ night
    class Night { public ColorAdjustments ca; public Camera cam; public Volume vol; public DepthOfField dof; public Light door; }

    static Night SetupNight(LampWipe w)
    {
        var N = new Night();
        SetCleanLit(w, false);
        var mood = Object.FindAnyObjectByType<CourtyardMood>();
        mood.SetRestored(0f); mood.enabled = false;
        if (mood.sun) { mood.sun.color = new Color(0.5f, 0.6f, 0.92f); mood.sun.intensity = 0.42f; mood.sun.transform.rotation = Quaternion.Euler(38f, 160f, 0f); }
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.12f, 0.14f, 0.2f);
        RenderSettings.ambientEquatorColor = new Color(0.08f, 0.085f, 0.11f);
        RenderSettings.ambientGroundColor = new Color(0.035f, 0.03f, 0.03f);
        if (mood.presentVolume) mood.presentVolume.weight = 1f; if (mood.memoryVolume) mood.memoryVolume.weight = 0f;
        foreach (var p in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude))
            if (p.name.ToLower().Contains("dust") && p.transform.root.name.StartsWith("ENV")) p.gameObject.SetActive(false);
        var hero = Object.FindAnyObjectByType<SirajFlame>(); if (hero) hero.transform.parent.gameObject.SetActive(false);
        w.setPresentGrey = true;

        // ضو أوضة ستّي: باب نص مفتوح على يمين الليوان (دافي)
        var dgo = new GameObject("NIGHT_TetaDoorLight (أوضة ستّي)");
        var dl = dgo.AddComponent<Light>(); dl.type = LightType.Spot; dl.color = new Color(1f, 0.68f, 0.42f); dl.intensity = 4.5f;
        dl.range = 7f; dl.spotAngle = 48f; dl.innerSpotAngle = 20f; dl.shadows = LightShadows.Soft;
        dgo.transform.position = new Vector3(2.35f, 1.95f, 11.6f); dgo.transform.LookAt(new Vector3(-0.2f, 1.55f, 13.85f));
        N.door = dl;

        // فوليوم سينمائي: عمق ميدان (Bokeh) + bloom + vignette
        var vgo = new GameObject("NIGHT_CinematicVolume"); var vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 50;
        string vp = Root + "/Volumes/VP_LampNight.asset"; if (File.Exists(vp)) AssetDatabase.DeleteAsset(vp);
        var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, vp);
        var dof = prof.Add<DepthOfField>(true); dof.mode.Override(DepthOfFieldMode.Bokeh); dof.focusDistance.Override(0.6f);
        dof.focalLength.Override(58f); dof.aperture.Override(2.4f); dof.bladeCount.Override(7); dof.bladeCurvature.Override(0.9f);
        var bl = prof.Add<Bloom>(true); bl.intensity.Override(0.6f); bl.threshold.Override(1.15f); bl.scatter.Override(0.75f); bl.tint.Override(new Color(1f, 0.85f, 0.7f));
        var vg = prof.Add<Vignette>(true); vg.intensity.Override(0.38f); vg.smoothness.Override(0.55f);
        var ca = prof.Add<ColorAdjustments>(true); ca.postExposure.Override(0.9f); N.ca = ca; ca.contrast.Override(12f);
        var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
        var fg = prof.Add<FilmGrain>(true); fg.type.Override(FilmGrainLookup.Thin1); fg.intensity.Override(0.12f);
        foreach (var c in prof.components) AssetDatabase.AddObjectToAsset(c, prof);
        EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
        vol.sharedProfile = prof; N.vol = vol; N.dof = dof;

        // كاميرا اللعب: عين سراج قدّام الكوّة
        var mc = Camera.main; if (!mc) { var cg = new GameObject("Main Camera"); cg.tag = "MainCamera"; mc = cg.AddComponent<Camera>(); cg.AddComponent<UniversalAdditionalCameraData>(); }
        Vector3 C = LampCenter(w);
        mc.transform.position = C + new Vector3(-0.28f, 0.16f, -0.8f); mc.transform.LookAt(C + new Vector3(0.02f, 0f, 0f));
        mc.fieldOfView = 30f; mc.nearClipPlane = 0.02f;
        var ad = mc.GetComponent<UniversalAdditionalCameraData>(); ad.renderPostProcessing = true; ad.requiresDepthOption = CameraOverrideOption.On;
        w.cam = mc; w.interactive = true;
        N.cam = mc;
        return N;
    }

    static Vector3 LampCenter(LampWipe w) { var b = Find(w.transform, "Lamp_Body").GetComponent<Renderer>().bounds; return b.center + Vector3.up * 0.01f; }

    // ------------------------------------------------------------ text overlay (subtitles / prompts / title)
    static RTLTextMeshPro3D Text(Transform cam, string name, Vector3 lp, float size, Color c, string txt, string font = "Amiri-Bold SDF")
    {
        var go = new GameObject(name); go.layer = TEXT_LAYER; go.transform.SetParent(cam, false); go.transform.localPosition = lp;
        var t = go.AddComponent<RTLTextMeshPro3D>(); t.Farsi = false;
        t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{Root}/Fonts/{font}.asset");
        t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = new Vector2(0.8f, 0.1f);
        t.outlineWidth = 0.2f; t.outlineColor = new Color32(14, 9, 5, 255);
        t.color = new Color(c.r, c.g, c.b, 0); t.text = txt; t.ForceMeshUpdate();
        return t;
    }

    static void Alpha(RTLTextMeshPro3D t, float a) { var c = t.color; c.a = a; t.color = c; t.ForceMeshUpdate(); }

    static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static float Win(float t, float a, float b, float r) => S((t - a + r) / r) * (1f - S((t - b) / r));

    // ------------------------------------------------------------ cinematic + simulated play-through
    static void Render(LampWipe w, Night N)
    {
        string dir = Path.GetFullPath("Renders/LampNight");
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        const int W = 1920, H = 1080, FPS = 30;
        var rtBig = new RenderTexture(W * 2, H * 2, 24, RenderTextureFormat.ARGBHalf) { antiAliasing = 4 };   // SSAA 2x
        var rt = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32);
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        var cam = N.cam; cam.targetTexture = rtBig; cam.cullingMask = ~(1 << TEXT_LAYER);
        var subCam = new GameObject("SubCam").AddComponent<Camera>(); subCam.transform.SetParent(cam.transform, false);
        subCam.cullingMask = 1 << TEXT_LAYER; subCam.clearFlags = CameraClearFlags.SolidColor; subCam.backgroundColor = new Color(0, 0, 0, 0);
        subCam.nearClipPlane = 0.01f; var sad = subCam.gameObject.AddComponent<UniversalAdditionalCameraData>(); sad.renderPostProcessing = false;
        var rtSub = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; var texSub = new Texture2D(W, H, TextureFormat.RGBA32, false); subCam.targetTexture = rtSub;
        var txSub = Text(cam.transform, "Sub", new Vector3(0, -0.0905f, 0.29f), 0.118f, new Color(1f, 0.93f, 0.8f), "وبالليل… لقى سراج قديم، عليه غبرة سنين.");
        var txHum = Text(cam.transform, "Hum", new Vector3(0, -0.0905f, 0.29f), 0.105f, new Color(0.86f, 0.84f, 0.8f), "~ ستّي عم تدندن من أوضتها… وبتوقف بالنص ~");
        var txSiraj = Text(cam.transform, "Siraj", new Vector3(0, -0.0905f, 0.29f), 0.118f, new Color(1f, 0.93f, 0.8f), "سراج: إذا هي نسيت… أنا رح ذكّرها.");
        var txP1 = Text(cam.transform, "Prompt1", new Vector3(0, -0.067f, 0.29f), 0.092f, new Color(1f, 0.82f, 0.5f), "اسحب بالماوس لتمسح الغبرة", "NotoSansArabic SDF");
        var txP2 = Text(cam.transform, "Prompt2", new Vector3(0, -0.067f, 0.29f), 0.092f, new Color(1f, 0.82f, 0.5f), "[ E ]  المس الفتيل", "NotoSansArabic SDF");
        var txTitle = Text(cam.transform, "Title", new Vector3(0, 0.004f, 0.29f), 0.34f, new Color(0.72f, 0.45f, 0.12f), "بيت ستّي");
        txTitle.outlineWidth = 0f;

        // تحضير
        w.externalTime = true; w.time = 0; w.interactive = false; w.ResetLamp(); w.cam = cam;
        var islands = Object.FindObjectsByType<MemoryLight>(FindObjectsInactive.Exclude);
        foreach (var l in islands) { l.externalTime = true; }
        Vector3 C = LampCenter(w);
        Vector3 cam0 = C + new Vector3(-0.28f, 0.16f, -0.8f);
        Vector3 tip = w.wickTip.position;
        var colliders = w.hitColliders;

        // مسار المسح: خطوط زيكزاك على عرض السراج بالشاشة (متل إيد عم تمسح)
        Bounds bb = Find(w.transform, "Lamp_Body").GetComponent<Renderer>().bounds;
        bb.Encapsulate(Find(w.transform, "Lamp_Spout").GetComponent<Renderer>().bounds);
        cam.transform.position = cam0; cam.transform.LookAt(C + new Vector3(0.02f, 0, 0));
        Vector3 smin = new Vector3(1e9f, 1e9f), smax = new Vector3(-1e9f, -1e9f);
        foreach (var x in new[] { 0, 1 }) foreach (var y in new[] { 0, 1 }) foreach (var z in new[] { 0, 1 })
                {
                    var sp = cam.WorldToViewportPoint(new Vector3(x == 0 ? bb.min.x : bb.max.x, y == 0 ? bb.min.y : bb.max.y, z == 0 ? bb.min.z : bb.max.z));
                    smin = Vector3.Min(smin, sp); smax = Vector3.Max(smax, sp);
                }
        Vector2 WipePath(float u)   // u 0..1 → viewport
        {
            const int ROWS = 9;
            float r = u * ROWS; int row = Mathf.Min((int)r, ROWS - 1); float f = r - row;
            float fx = (row % 2 == 0) ? f : 1 - f;
            fx = Mathf.SmoothStep(0, 1, fx);
            float y = Mathf.Lerp(smax.y - 0.03f, smin.y + 0.05f, (row + 0.5f + 0.25f * Mathf.Sin(f * Mathf.PI)) / ROWS);
            float x = Mathf.Lerp(smin.x + 0.02f, smax.x - 0.02f, fx);
            return new Vector2(x, y);
        }

        float T_WIPE0 = 7.4f, WIPE_DUR = 7.2f, tClean = -1f, tIgnite = -1f, tEnd = 99f;
        int fr = 0; float t = 0f; const float dt = 1f / FPS;
        var stills = new Dictionary<string, bool>();
        while (t < tEnd && fr < 1500)
        {
            // ---- اللعب المحاكى
            if (!w.clean && t >= T_WIPE0)
            {
                float u0 = (t - dt - T_WIPE0) / WIPE_DUR, u1 = (t - T_WIPE0) / WIPE_DUR;
                for (int k = 0; k < 6; k++)
                {
                    float u = Mathf.Lerp(u0, u1, k / 5f); if (u > 1f) break;
                    var vp = WipePath(Mathf.Clamp01(u));
                    var ray = cam.ViewportPointToRay(new Vector3(vp.x, vp.y, 0));
                    foreach (var c in colliders) if (c.Raycast(ray, out var hit, 3f)) { w.WipeAt(hit.point, hit.normal); break; }
                }
                if (u1 > 1.05f) w.Finish();
            }
            if (w.clean && tClean < 0) { tClean = t; w.ReleaseCloth(); }
            if (tClean > 0 && tIgnite < 0 && t >= tClean + 9.4f) { tIgnite = t; w.Ignite(); tEnd = tIgnite + 7.6f; }
            w.Step(dt);
            foreach (var l in islands) l.Step(dt);
            MemoryLight.PushGlobals();
            w.puff.Simulate(dt, true, false, false);
            Shader.SetGlobalFloat("_MemGrey", 1f);

            // ---- ضو باب ستّي: بيرجف شوي (حدا ماشي بالأوضة) وبيخفت لما توقف الدندنة
            float hum = tClean > 0 ? Win(t, tClean + 0.6f, tClean + 3.4f, 0.6f) : 0f;
            N.door.intensity = 2.4f * (0.94f + 0.06f * Mathf.PerlinNoise(t * 1.3f, 0.2f)) * (1f - 0.25f * (tClean > 0 ? S((t - tClean - 3.4f) / 1.5f) : 0f));

            // ---- الكاميرا: تنفّس هادي، ولما تولع: دخلة بطيئة على الشعلة
            Vector3 pos = cam0 + new Vector3(Mathf.Sin(t * 0.37f) * 0.006f, Mathf.Sin(t * 0.53f) * 0.004f, 0);
            Vector3 look = C + new Vector3(0.02f, 0, 0);
            pos += (C - cam0).normalized * 0.06f * S(t / 4f);          // دفشة خفيفة بالبداية
            float push = tIgnite > 0 ? S((t - tIgnite - 0.6f) / 3.0f) : 0f;
            Vector3 pEnd = tip + new Vector3(-0.05f, 0.03f, -0.16f);
            pos = Vector3.Lerp(pos, pEnd, push * push);
            look = Vector3.Lerp(look, tip + Vector3.up * 0.03f, S(push * 1.4f));
            cam.transform.position = pos; cam.transform.LookAt(look);
            cam.fieldOfView = Mathf.Lerp(30f, 26f, push);
            N.ca.postExposure.Override(Mathf.Lerp(0.9f, -0.15f, tIgnite > 0 ? S((t - tIgnite) / 1.2f) : 0f));
            float halfH = 0.29f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            foreach (var tt in new[] { txSub, txHum, txSiraj }) tt.transform.localPosition = new Vector3(0, -halfH * 0.8f, 0.29f);
            foreach (var tt in new[] { txP1, txP2 }) tt.transform.localPosition = new Vector3(0, -halfH * 0.58f, 0.29f);
            N.dof.focusDistance.Override(Vector3.Distance(pos, look));

            // ---- النصوص
            float aSub = Win(t, 0.6f, 7.2f, 0.45f);
            float aP1 = tClean < 0 ? Win(t, 6.4f, T_WIPE0 + 1.6f, 0.4f) : 0f;
            float aHum = tClean > 0 ? Win(t, tClean + 0.7f, tClean + 3.5f, 0.45f) : 0f;
            float aSir = tClean > 0 ? Win(t, tClean + 4.2f, tClean + 8.1f, 0.4f) : 0f;
            float aP2 = tClean > 0 && tIgnite < 0 ? Win(t, tClean + 8.4f, tClean + 30f, 0.3f) : (tIgnite > 0 ? 1f - S((t - tIgnite) / 0.25f) : 0f);
            float flash = tIgnite > 0 ? Win(t, tIgnite + 3.05f, tIgnite + 3.5f, 0.45f) : 0f;
            float aTitle = tIgnite > 0 ? Win(t, tIgnite + 3.7f, tIgnite + 6.6f, 0.6f) : 0f;
            float warm = tIgnite > 0 ? S((t - tIgnite - 3.05f) / 0.4f) : 0f;   // بعد الومضة: الشاشة دافية والعنوان عليها
            Alpha(txSub, aSub); Alpha(txP1, aP1); Alpha(txHum, aHum); Alpha(txSiraj, aSir); Alpha(txP2, aP2); Alpha(txTitle, aTitle);

            // ---- ريندر SSAA
            cam.Render();
            Graphics.Blit(rtBig, rt);
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = null;
            bool anyText = aSub + aP1 + aHum + aSir + aP2 + aTitle > 0.001f;
            if (anyText || flash > 0.001f || warm > 0.001f)
            {
                var fp = tex.GetPixels32();
                if (warm > 0.001f || flash > 0.001f)
                {
                    float wk = Mathf.Max(flash, warm * (1f - S((t - tIgnite - 6.8f) / 0.8f)));
                    var bg = new Color32(255, 244, 222, 255);
                    for (int i = 0; i < fp.Length; i++)
                        fp[i] = Color32.Lerp(fp[i], bg, wk);
                    if (t > tIgnite + 6.8f) { float fo = S((t - tIgnite - 6.8f) / 0.8f); for (int i = 0; i < fp.Length; i++) fp[i] = Color32.Lerp(fp[i], new Color32(8, 6, 5, 255), fo); }
                }
                if (anyText)
                {
                    subCam.fieldOfView = cam.fieldOfView; Shader.SetGlobalFloat("_MemGrey", 0f); subCam.Render(); Shader.SetGlobalFloat("_MemGrey", 1f);
                    RenderTexture.active = rtSub; texSub.ReadPixels(new Rect(0, 0, W, H), 0, 0); texSub.Apply(); RenderTexture.active = null;
                    var sp = texSub.GetPixels32();
                    for (int i = 0; i < fp.Length; i++)
                    {
                        byte a = sp[i].a; if (a == 0) continue; float k = a / 255f;
                        fp[i] = new Color32((byte)Mathf.Min(255, fp[i].r * (1 - k) + sp[i].r), (byte)Mathf.Min(255, fp[i].g * (1 - k) + sp[i].g), (byte)Mathf.Min(255, fp[i].b * (1 - k) + sp[i].b), 255);
                    }
                }
                tex.SetPixels32(fp); tex.Apply();
            }
            File.WriteAllBytes(Path.Combine(dir, $"f_{fr:0000}.jpg"), tex.EncodeToJPG(95));
            void Still(string n, bool cond) { if (cond && !stills.ContainsKey(n)) { stills[n] = true; File.WriteAllBytes($"{SNAP}/{n}.png", tex.EncodeToPNG()); } }
            Still("LampNight_01_Dusty", t >= 2.0f);
            Still("LampNight_02_Wiping", t >= T_WIPE0 + WIPE_DUR * 0.5f);
            Still("LampNight_03_Clean", tClean > 0 && t >= tClean + 1.5f);
            Still("LampNight_04_Lit", tIgnite > 0 && t >= tIgnite + 1.3f);
            Still("LampNight_05_IntoFlame", tIgnite > 0 && t >= tIgnite + 2.9f);
            Still("LampNight_06_Title", tIgnite > 0 && t >= tIgnite + 5.2f);
            t += dt; fr++;
        }
        cam.targetTexture = null; rtBig.Release(); rt.Release(); rtSub.Release();
        Debug.Log($"LAMP video frames {fr} clean@{tClean:F2} ignite@{tIgnite:F2} -> {dir}");
    }
}
