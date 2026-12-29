using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeitSitti;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// يبني شخصية شعلة سراج: مواد، تجميع، أنيميشن، Prefab، مشهد استوديو، تبديل بالحوش، صور وفيديو
public static class BeitSittiSirajBuilder
{
    const string Root = "Assets/BeitSitti";
    const string FBX = Root + "/Meshes/Characters/Siraj_Flame.fbx";
    const string TEX = Root + "/Textures/Siraj";
    const string MATS = Root + "/Materials/Siraj";
    const string SNAP = Root + "/Snapshots";
    const string PREFAB = Root + "/Prefabs/Siraj_Flame.prefab";
    const string ANIM = Root + "/Animations/Siraj";

    public static void Run()
    {
        Directory.CreateDirectory(MATS); Directory.CreateDirectory(ANIM); Directory.CreateDirectory(SNAP);
        SetupTextures();
        SetupModel();
        var mats = BuildMaterials();
        var root = Assemble(mats);
        var ctrl = BuildAnimator(root);
        root.GetComponentInChildren<Animator>().runtimeAnimatorController = ctrl;
        if (File.Exists(PREFAB)) AssetDatabase.DeleteAsset(PREFAB);
        PrefabUtility.SaveAsPrefabAsset(root, PREFAB);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("SIRAJ PREFAB OK");
        StudioScene();
        CourtyardScene();
        Debug.Log("SIRAJ BUILD DONE");
    }

    // ------------------------------------------------------------------ textures / model
    static void SetupTextures()
    {
        AssetDatabase.Refresh();
        foreach (var n in new[] { "Coal_Normal", "Knit_Normal" })
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath($"{TEX}/{n}.png");
            if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
        }
        foreach (var n in new[] { "Coal_Emission", "Ember_Emission" })
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath($"{TEX}/{n}.png");
            ti.sRGBTexture = true; ti.SaveAndReimport();
        }
        var dot = (TextureImporter)AssetImporter.GetAtPath($"{TEX}/Ember_Dot.png");
        dot.alphaIsTransparency = true; dot.wrapMode = TextureWrapMode.Clamp; dot.SaveAndReimport();
    }

    static void SetupModel()
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(FBX);
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.importCameras = false; imp.importLights = false; imp.importAnimation = false;
        imp.importBlendShapes = true; imp.isReadable = true;
        imp.meshCompression = ModelImporterMeshCompression.Off;
        imp.importNormals = ModelImporterNormals.Import;
        imp.SaveAndReimport();
    }

    static T Tex<T>(string n) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"{TEX}/{n}.png");

    static Material Mat(string name, Shader sh)
    {
        string p = $"{MATS}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
        else m.shader = sh;
        return m;
    }

    static Material Lit(string name, Color col, float smooth, string albedo = null, string normal = null, string emisMap = null, Color? emis = null)
    {
        var m = Mat(name, Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", col); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0);
        if (albedo != null) m.SetTexture("_BaseMap", Tex<Texture2D>(albedo));
        if (normal != null) { m.SetTexture("_BumpMap", Tex<Texture2D>(normal)); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f); }
        if (emis.HasValue)
        {
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emis.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (emisMap != null) m.SetTexture("_EmissionMap", Tex<Texture2D>(emisMap));
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Dictionary<string, Material> BuildMaterials()
    {
        var d = new Dictionary<string, Material>();
        var fs = Shader.Find("BeitSitti/SirajFlame");
        // ألوان النار (v2): أقل HDR مشان ما تحترق لأبيض، وطبقات Cel واضحة
        void FireCols(Material m)
        {
            m.SetColor("_ColCore", new Color(1.55f, 1.15f, 0.5f)); m.SetColor("_ColHot", new Color(1.45f, 0.64f, 0.1f));
            m.SetColor("_ColMid", new Color(1.2f, 0.28f, 0.04f)); m.SetColor("_ColEdge", new Color(0.75f, 0.07f, 0.02f));
            m.SetColor("_ColRoot", new Color(0.25f, 0.22f, 0.95f));
            m.SetFloat("_Bands", 0.022f); m.SetFloat("_FresPow", 1.6f); m.SetFloat("_NoiseScale", 16f); m.SetFloat("_FaceCalm", 0.85f);
        }
        var body = Mat("MAT_Siraj_FlameBody", fs);
        FireCols(body);
        body.SetFloat("_Shell", 0); body.SetFloat("_SrcBlend", 1); body.SetFloat("_DstBlend", 0); body.SetFloat("_ZWrite", 1);
        body.renderQueue = 2000; body.SetFloat("_Blush", 1f);
        d["body"] = body;
        var hand = Mat("MAT_Siraj_FlameHand", fs);
        FireCols(hand);
        hand.SetFloat("_Shell", 0); hand.SetFloat("_SrcBlend", 1); hand.SetFloat("_DstBlend", 0); hand.SetFloat("_ZWrite", 1);
        hand.SetFloat("_FaceCalm", 0f); hand.SetFloat("_Heat", -0.02f); hand.SetFloat("_NoiseScale", 34f);
        hand.SetFloat("_WobbleAmp", 0.004f); hand.SetFloat("_WobbleSpeed", 3.2f); hand.SetFloat("_Seed", 11f); hand.SetFloat("_FresPow", 1.3f);
        hand.renderQueue = 2000; hand.SetFloat("_RootAmt", 0f); d["hand"] = hand;
        var footF = Mat("MAT_Siraj_FlameFoot", fs); footF.CopyPropertiesFromMaterial(hand); footF.SetFloat("_Heat", -0.22f); footF.SetFloat("_NoiseScale", 40f); footF.SetFloat("_Seed", 23f); footF.renderQueue = 2000; d["foot"] = footF;
        var shell = Mat("MAT_Siraj_FlameShell", fs);
        FireCols(shell);
        shell.SetFloat("_Shell", 1); shell.SetFloat("_SrcBlend", 1); shell.SetFloat("_DstBlend", 1); shell.SetFloat("_ZWrite", 0);
        shell.SetFloat("_Inflate", 0.013f); shell.SetFloat("_Erode", 0.40f); shell.SetFloat("_Seed", 3.7f);
        shell.renderQueue = 3050;
        shell.SetShaderPassEnabled("DepthOnly", false); shell.SetShaderPassEnabled("DepthNormals", false);
        d["shell"] = shell;
        d["coal"] = Lit("MAT_Siraj_CoalEye", Color.white, 0.88f, "Coal_Albedo", "Coal_Normal", "Coal_Emission", new Color(0.7f, 0.2f, 0.04f));
        d["brow"] = Lit("MAT_Siraj_Brow", new Color(0.8f, 0.7f, 0.65f), 0.55f, "Coal_Albedo", "Coal_Normal", "Coal_Emission", new Color(0.6f, 0.13f, 0.02f));
        d["mouth"] = Lit("MAT_Siraj_Mouth", new Color(0.09f, 0.02f, 0.012f), 0.6f, null, null, null, new Color(0.55f, 0.07f, 0.015f));
        var catchM = Mat("MAT_Siraj_Catchlight", Shader.Find("Universal Render Pipeline/Unlit"));
        catchM.SetColor("_BaseColor", new Color(1.5f, 1.45f, 1.35f)); d["catch"] = catchM;
        // الصوف بيلتقط ضو النار من جوّا: إشعاع خفيف بنفس رسمة الحياكة (متل fuzz/subsurface)
        var knit = Lit("MAT_Siraj_Knit", Color.white, 0.16f, "Knit_Albedo", "Knit_Normal", "Knit_Albedo", new Color(0.6f, 0.38f, 0.3f));
        knit.SetFloat("_Cull", 0f); knit.doubleSidedGI = true; d["knit"] = knit;
        d["coalFoot"] = Lit("MAT_Siraj_CoalFoot", new Color(1f, 1f, 1f), 0.6f, "Coal_Albedo", "Coal_Normal", "Coal_Emission", new Color(6f, 2f, 0.3f));
        d["stitch"] = Lit("MAT_Siraj_Stitch", new Color(0.95f, 0.84f, 0.6f), 0.35f, null, null, null, new Color(3.4f, 1.9f, 0.55f));
        d["ember"] = Lit("MAT_Siraj_Ember", new Color(1f, 0.7f, 0.5f), 0.45f, "Coal_Albedo", "Coal_Normal", "Ember_Emission", new Color(4.2f, 1.25f, 0.22f));
        var pm = Mat("MAT_Siraj_Sparks", Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        pm.SetTexture("_BaseMap", Tex<Texture2D>("Ember_Dot"));
        pm.SetFloat("_Surface", 1); pm.SetFloat("_Blend", 2);
        pm.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); pm.SetFloat("_DstBlend", (float)BlendMode.One); pm.SetFloat("_ZWrite", 0);
        pm.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); pm.renderQueue = 3100;
        pm.SetColor("_BaseColor", new Color(3.2f, 1.6f, 0.5f, 1f));
        d["sparks"] = pm;
        AssetDatabase.SaveAssets();
        return d;
    }

    // ------------------------------------------------------------------ assemble
    static Transform F(Transform r, string n) => r.GetComponentsInChildren<Transform>(true).First(t => t.name == n);

    static void NoShadow(Transform t)
    {
        foreach (var r in t.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; }
    }

    static GameObject Assemble(Dictionary<string, Material> mats)
    {
        var root = new GameObject("Siraj_Flame");
        var visual = new GameObject("Visual"); visual.transform.SetParent(root.transform, false);
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(FBX);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Model";
        model.transform.SetParent(visual.transform, false);
        var M = model.transform;
        foreach (Transform c in M) Debug.Log($"SIRAJ child {c.name} pos {c.localPosition.ToString("F3")} rot {c.localEulerAngles.ToString("F1")} scl {c.localScale.ToString("F3")}");

        // --- خبز الجسم بفضاء الموديل (Y فوق، متر) مشان الشيدر يشتغل صح
        var bodyT = F(M, "Siraj_Body");
        var mf = bodyT.GetComponent<MeshFilter>();
        var bm = Object.Instantiate(mf.sharedMesh); bm.name = "Siraj_Body_Baked";
        var mtx = Matrix4x4.TRS(bodyT.localPosition, bodyT.localRotation, bodyT.localScale);
        var nm = mtx.inverse.transpose;
        var v = bm.vertices; var n = bm.normals;
        for (int i = 0; i < v.Length; i++) { v[i] = mtx.MultiplyPoint3x4(v[i]); n[i] = nm.MultiplyVector(n[i]).normalized; }
        bm.vertices = v; bm.normals = n; bm.RecalculateBounds();
        string bmPath = Root + "/Meshes/Characters/Siraj_Body_Baked.asset";
        if (File.Exists(bmPath)) AssetDatabase.DeleteAsset(bmPath);
        AssetDatabase.CreateAsset(bm, bmPath);
        mf.sharedMesh = bm;
        bodyT.localPosition = Vector3.zero; bodyT.localRotation = Quaternion.identity; bodyT.localScale = Vector3.one;
        var uv2 = new List<Vector2>(); bm.GetUVs(1, uv2);
        Vector3 tipAvg = Vector3.zero; int tipN = 0; Bounds bulb = new Bounds(); bool bInit = false;
        for (int i = 0; i < v.Length; i++)
        {
            if (uv2[i].x > 0.85f) { tipAvg += v[i]; tipN++; }
            if (uv2[i].x < 0.33f) { if (!bInit) { bulb = new Bounds(v[i], Vector3.zero); bInit = true; } else bulb.Encapsulate(v[i]); }
        }
        tipAvg /= Mathf.Max(1, tipN);
        Vector3 bulbC = bulb.center;
        Debug.Log($"SIRAJ body bounds {bm.bounds} bulb {bulbC.ToString("F3")} tip {tipAvg.ToString("F3")}");
        var bodyR = bodyT.GetComponent<MeshRenderer>();
        bodyR.sharedMaterial = mats["body"]; bodyR.shadowCastingMode = ShadowCastingMode.Off; bodyR.receiveShadows = false;
        mats["body"].SetFloat("_CurlSide", Mathf.Sign(tipAvg.x)); mats["shell"].SetFloat("_CurlSide", Mathf.Sign(tipAvg.x));
        var shellGo = new GameObject("Shell"); shellGo.transform.SetParent(bodyT, false);
        shellGo.AddComponent<MeshFilter>().sharedMesh = bm;
        var shellR = shellGo.AddComponent<MeshRenderer>(); shellR.sharedMaterial = mats["shell"];
        shellR.shadowCastingMode = ShadowCastingMode.Off; shellR.receiveShadows = false;

        // --- المواد
        void SetMat(string name, string key) { var r = F(M, name).GetComponent<Renderer>(); r.sharedMaterial = mats[key]; }
        foreach (var s in new[] { "L", "R" })
        {
            SetMat("Eye_" + s, "coal"); SetMat("Catch_" + s, "catch"); SetMat("Brow_" + s, "brow");
            SetMat("Hand_" + s, "hand"); SetMat("Foot_" + s, "foot");
            F(M, "Hand_" + s).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        SetMat("Mouth", "mouth"); SetMat("Scarf_Band", "knit"); SetMat("Scarf_Knot", "knit");
        for (int i = 1; i <= 8; i++) SetMat("Stitch_" + i, "stitch");

        // --- اتجاه الوجه
        Vector3 eyeMid = (F(M, "Eye_L").localPosition + F(M, "Eye_R").localPosition) * 0.5f;
        Vector3 fwd = eyeMid - bulbC; fwd.y = 0; fwd.Normalize();
        M.localRotation = Quaternion.FromToRotation(fwd, Vector3.forward);
        // قناع الوجه بالشيدر: اتجاه الوجه + ارتفاعه على العمود الفقري (s)
        int near = 0; float best = 1e9f;
        for (int i = 0; i < v.Length; i++) { float dd = (v[i] - eyeMid).sqrMagnitude; if (dd < best) { best = dd; near = i; } }
        float faceS = uv2[near].x - 0.02f;
        foreach (var k in new[] { "body", "shell" }) { mats[k].SetVector("_FaceDir", fwd); mats[k].SetFloat("_FaceS", faceS); }
        Debug.Log($"SIRAJ face forward {fwd.ToString("F3")} curlSide {Mathf.Sign(tipAvg.x)} faceS {faceS:F3}");

        // --- محاور العيون (Pivot بدون دوران) مشان الرمش عمودي
        Transform EyePivot(string s)
        {
            var e = F(M, "Eye_" + s); var c = F(M, "Catch_" + s);
            var p = new GameObject("EyePivot_" + s).transform; p.SetParent(M, false);
            p.localPosition = e.localPosition; p.localRotation = Quaternion.identity;
            e.SetParent(p, true); c.SetParent(p, true);
            NoShadow(p);
            return p;
        }
        var eyeL = EyePivot("L"); var eyeR = EyePivot("R");
        foreach (var nmx in new[] { "Brow_L", "Brow_R", "Mouth" }) NoShadow(F(M, nmx));
        for (int i = 1; i <= 8; i++) F(M, "Stitch_" + i).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // --- الضو
        Vector3 bulbWorld = M.TransformPoint(bulbC);
        var lgo = new GameObject("FlameLight"); lgo.transform.SetParent(visual.transform, false);
        lgo.transform.position = bulbWorld + Vector3.up * 0.03f;
        var L = lgo.AddComponent<Light>();
        L.type = LightType.Point; L.range = 2.8f; L.intensity = 1.6f; L.color = new Color(1f, 0.6f, 0.26f);
        L.shadows = LightShadows.Soft; L.shadowStrength = 0.85f; L.shadowNearPlane = 0.14f; L.renderMode = LightRenderMode.ForcePixel;

        // --- الشرار
        var pgo = new GameObject("Embers"); pgo.transform.SetParent(visual.transform, false);
        pgo.transform.position = bulbWorld + Vector3.up * 0.07f;
        var ps = pgo.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.16f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.015f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.45f), new Color(1f, 0.5f, 0.15f));
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 90; main.gravityModifier = -0.04f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.08f;
        var em = ps.emission; em.rateOverTime = 6f;
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.y = new ParticleSystem.MinMaxCurve(0.1f, 0.26f);
        var nz = ps.noise; nz.enabled = true; nz.strength = 0.22f; nz.frequency = 2.6f; nz.scrollSpeed = 0.7f; nz.quality = ParticleSystemNoiseQuality.Medium;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.7f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.15f), 0.45f), new GradientColorKey(new Color(0.8f, 0.15f, 0.03f), 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.25f));
        var pr = pgo.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = mats["sparks"]; pr.renderMode = ParticleSystemRenderMode.Billboard;
        pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false;

        // --- طرف الشال
        var tgo = new GameObject("Scarf_Tail"); tgo.transform.SetParent(M, false);
        tgo.AddComponent<MeshFilter>();
        var tr = tgo.AddComponent<MeshRenderer>(); tr.sharedMaterial = mats["knit"];
        var tail = tgo.AddComponent<SirajScarfTail>();
        tail.anchor = F(M, "Scarf_TailAnchor"); tail.frameRoot = M; tail.bodyCenterLocal = bulbC; tail.bodyRadius = 0.146f;
        tail.faceForwardLocal = fwd;

        // --- المخ
        var sf = visual.AddComponent<SirajFlame>();
        sf.body = bodyR; sf.shell = shellR; sf.model = M;
        sf.eyeL = eyeL; sf.eyeR = eyeR; sf.browL = F(M, "Brow_L"); sf.browR = F(M, "Brow_R");
        sf.handL = F(M, "Hand_L"); sf.handR = F(M, "Hand_R"); sf.footL = F(M, "Foot_L"); sf.footR = F(M, "Foot_R");
        sf.mouth = F(M, "Mouth").GetComponent<SkinnedMeshRenderer>();
        sf.stitches = Enumerable.Range(1, 8).Select(i => F(M, "Stitch_" + i).GetComponent<Renderer>()).ToArray();
        sf.flameLight = L; sf.baseLight = 1.0f; sf.embers = ps; sf.scarf = tail; sf.faceForward = fwd;
        sf.CaptureRest();
        Debug.Log($"SIRAJ mouth shapes {sf.mouth.sharedMesh.blendShapeCount}");
        var mlc = visual.AddComponent<MemoryLight>(); mlc.flame = sf;
        visual.AddComponent<Animator>();
        return root;
    }

    // ------------------------------------------------------------------ animation
    static readonly string[] Moods = { "brave", "sad", "scared", "happy" };

    static AnimationClip SaveClip(AnimationClip c, bool loop)
    {
        var st = AnimationUtility.GetAnimationClipSettings(c); st.loopTime = loop; AnimationUtility.SetAnimationClipSettings(c, st);
        string p = $"{ANIM}/{c.name}.anim";
        if (File.Exists(p)) AssetDatabase.DeleteAsset(p);
        AssetDatabase.CreateAsset(c, p);
        return c;
    }

    static AnimationClip MoodClip(string name, string mood, float len)
    {
        var c = new AnimationClip { name = name, frameRate = 30 };
        foreach (var m in Moods)
            c.SetCurve("", typeof(SirajFlame), m, AnimationCurve.Constant(0, len, m == mood ? 1f : 0f));
        return c;
    }

    // قفزة الفرح: anticipation → stretch → apex → stretch → landing squash → settle (مبادئ ديزني)
    public static AnimationClip HopClip()
    {
        var c = MoodClip("Siraj_Happy_Hop", "happy", 1.1f);
        var y = new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.14f, -0.004f), new Keyframe(0.24f, 0.05f), new Keyframe(0.42f, 0.15f),
                                   new Keyframe(0.62f, 0.03f), new Keyframe(0.68f, 0f), new Keyframe(0.86f, 0f), new Keyframe(1.1f, 0f));
        var sy = new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.14f, 0.8f), new Keyframe(0.24f, 1.2f), new Keyframe(0.42f, 1.0f),
                                    new Keyframe(0.62f, 1.12f), new Keyframe(0.69f, 0.78f), new Keyframe(0.84f, 1.06f), new Keyframe(1.1f, 1f));
        var sxz = new AnimationCurve(sy.keys.Select(k => new Keyframe(k.time, 1f / Mathf.Sqrt(k.value))).ToArray());
        for (int i = 0; i < y.length; i++) { y.SmoothTangents(i, 0); sy.SmoothTangents(i, 0); sxz.SmoothTangents(i, 0); }
        c.SetCurve("", typeof(Transform), "m_LocalPosition.x", AnimationCurve.Constant(0, 1.1f, 0));
        c.SetCurve("", typeof(Transform), "m_LocalPosition.y", y);
        c.SetCurve("", typeof(Transform), "m_LocalPosition.z", AnimationCurve.Constant(0, 1.1f, 0));
        c.SetCurve("", typeof(Transform), "m_LocalScale.x", sxz);
        c.SetCurve("", typeof(Transform), "m_LocalScale.y", sy);
        c.SetCurve("", typeof(Transform), "m_LocalScale.z", sxz);
        return c;
    }

    static AnimatorController BuildAnimator(GameObject root)
    {
        var idle = MoodClip("Siraj_Idle", "", 6f);
        var look = new AnimationCurve(new Keyframe(0, 0), new Keyframe(1.5f, 0.35f), new Keyframe(3f, -0.3f), new Keyframe(4.5f, 0.1f), new Keyframe(6f, 0));
        for (int i = 0; i < look.length; i++) look.SmoothTangents(i, 0);
        idle.SetCurve("", typeof(SirajFlame), "lookX", look);
        SaveClip(idle, true);
        var brave = SaveClip(MoodClip("Siraj_Brave", "brave", 2f), true);
        var sad = SaveClip(MoodClip("Siraj_Sad", "sad", 2f), true);
        var scared = SaveClip(MoodClip("Siraj_Scared", "scared", 2f), true);
        var hop = SaveClip(HopClip(), false);

        string p = $"{ANIM}/Siraj_Flame.controller";
        if (File.Exists(p)) AssetDatabase.DeleteAsset(p);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(p);
        var sm = ctrl.layers[0].stateMachine;
        AnimatorState Add(string n, AnimationClip c) { var s = sm.AddState(n); s.motion = c; s.writeDefaultValues = true; return s; }
        var sIdle = Add("Idle", idle); sm.defaultState = sIdle;
        var states = new Dictionary<string, AnimatorState> { { "Brave", Add("Brave", brave) }, { "Sad", Add("Sad", sad) }, { "Scared", Add("Scared", scared) }, { "Happy", Add("Happy", hop) }, { "Idle", sIdle } };
        foreach (var kv in states)
        {
            ctrl.AddParameter(kv.Key, AnimatorControllerParameterType.Trigger);
            var t = sm.AddAnyStateTransition(kv.Value);
            t.AddCondition(AnimatorConditionMode.If, 0, kv.Key); t.duration = 0.3f; t.hasExitTime = false; t.canTransitionToSelf = false;
        }
        var back = states["Happy"].AddTransition(sIdle); back.hasExitTime = true; back.exitTime = 1f; back.duration = 0.25f;
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    // ------------------------------------------------------------------ render helpers
    static void Snap(Camera cam, string path, int W = 1600, int H = 900)
    {
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        cam.targetTexture = rt;
        cam.Render(); cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null; rt.Release();
        Object.DestroyImmediate(tex);
    }

    static void Warm(SirajFlame f, float seconds, float t0)
    {
        f.externalTime = true; f.simTime = t0; f.autoBlink = false; f.blinkOverride = 0;
        int n = Mathf.RoundToInt(seconds * 60);
        for (int i = 0; i < n; i++) f.Tick(1f / 60f);
        f.embers.Simulate(2.5f, true, true);
    }

    static Camera MakeCam(Vector3 pos, Vector3 look, float fov)
    {
        var cgo = new GameObject("Cam_Siraj");
        var cam = cgo.AddComponent<Camera>();
        cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 200f; cam.allowHDR = true;
        var ad = cgo.AddComponent<UniversalAdditionalCameraData>(); ad.renderPostProcessing = true; ad.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        cgo.transform.position = pos; cgo.transform.LookAt(look);
        return cam;
    }

    // ------------------------------------------------------------------ studio
    static VolumeProfile StudioProfile()
    {
        string p = Root + "/Volumes/VP_SirajStudio.asset";
        if (File.Exists(p)) AssetDatabase.DeleteAsset(p);
        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(prof, p);
        var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
        var bl = prof.Add<Bloom>(true); bl.threshold.Override(0.95f); bl.intensity.Override(0.9f); bl.scatter.Override(0.72f);
        var vg = prof.Add<Vignette>(true); vg.intensity.Override(0.32f); vg.smoothness.Override(0.5f);
        var ca = prof.Add<ColorAdjustments>(true); ca.postExposure.Override(0.25f); ca.contrast.Override(10f); ca.saturation.Override(6f);
        foreach (var c in prof.components) AssetDatabase.AddObjectToAsset(c, prof);
        EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
        return prof;
    }

    static SirajFlame Place(GameObject prefab, Vector3 pos, float yaw)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        return go.GetComponentInChildren<SirajFlame>();
    }

    static void SetMood(SirajFlame f, float brave, float sad, float scared, float happy, float energy)
    {
        f.brave = brave; f.sad = sad; f.scared = scared; f.happy = happy; f.energy = energy;
    }

    static void StudioScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.10f, 0.095f, 0.12f);
        RenderSettings.ambientEquatorColor = new Color(0.07f, 0.05f, 0.045f);
        RenderSettings.ambientGroundColor = new Color(0.03f, 0.02f, 0.015f);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.name = "Floor_Diyar";
        floor.transform.localScale = new Vector3(1.2f, 1, 1.2f);
        var fm = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/PBR_Floor_Diyar.mat");
        if (fm) floor.GetComponent<Renderer>().sharedMaterial = fm;
        var moon = new GameObject("Moon").AddComponent<Light>();
        moon.type = LightType.Directional; moon.color = new Color(0.55f, 0.63f, 0.9f); moon.intensity = 0.32f; moon.shadows = LightShadows.Soft;
        moon.transform.rotation = Quaternion.Euler(38, 150, 0);
        var vgo = new GameObject("Volume_Studio"); var vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = StudioProfile();

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
        var f0 = Place(prefab, new Vector3(-0.78f, 0, 0), 180); SetMood(f0, 0, 0, 0, 0.55f, 8);
        var f1 = Place(prefab, new Vector3(-0.26f, 0, 0), 180); SetMood(f1, 1, 0, 0, 0, 8);
        var f2 = Place(prefab, new Vector3(0.26f, 0, 0), 180); SetMood(f2, 0, 1, 0, 0, 3);
        var f3 = Place(prefab, new Vector3(0.78f, 0, 0), 180); SetMood(f3, 0, 0, 1, 0, 5);
        var all = new[] { f0, f1, f2, f3 };
        for (int i = 0; i < 4; i++) { Warm(all[i], 2.5f, 10f + i * 3.3f); }
        f3.lookX = 0.5f;
        foreach (var f in all) f.Tick(1f / 60f);

        // (الصور والفيديو صاروا جوّا الحوش نفسو — CourtyardScene)
        var mc = MakeCam(new Vector3(0, 0.40f, -1.95f), new Vector3(0, 0.22f, 0), 31f); mc.name = "Main Camera"; mc.tag = "MainCamera";
        mc.clearFlags = CameraClearFlags.SolidColor; mc.backgroundColor = new Color(0.02f, 0.015f, 0.012f);
        foreach (var f in all) f.externalTime = false;
        EditorSceneManager.SaveScene(scene, Root + "/Scenes/02_SirajFlame_Studio.unity");
    }

    static float Win(float t, float a, float b, float r = 0.45f)
    {
        float up = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a - r, a, t));
        float dn = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(b, b + r, t));
        return up * dn;
    }

    static void RenderVideo(SirajFlame f, Camera cam)
    {
        string dir = Path.GetFullPath("Renders/SirajFlame");
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        var hop = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ANIM}/Siraj_Happy_Hop.anim");
        var vis = f.transform;
        const int W = 1920, H = 1080, FPS = 30; const float DUR = 13.5f;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        cam.targetTexture = rt; cam.fieldOfView = 30f;
        f.externalTime = true; f.autoBlink = false; f.simTime = 40f;
        SetMood(f, 0, 0, 0, 0, 8);
        for (int i = 0; i < 90; i++) f.Tick(1f / 60f);
        f.embers.Simulate(2f, true, true);
        float[] blinks = { 1.2f, 4.0f, 6.3f, 10.95f, 12.7f };
        int frames = Mathf.RoundToInt(DUR * FPS);
        for (int fr = 0; fr < frames; fr++)
        {
            float t = fr / (float)FPS;
            // الحركة: هدوء ← فرح وقفزة ← شجاعة ← حزن (الطاقة بتنزل) ← خوف ← رجعة الطاقة قطبة قطبة
            vis.localPosition = Vector3.zero; vis.localScale = Vector3.one;
            if (t >= 2.6f && t <= 3.7f) hop.SampleAnimation(vis.gameObject, t - 2.6f);
            f.happy = Win(t, 2.4f, 4.2f) + 0.65f * Win(t, 11.2f, 14f);
            f.brave = Win(t, 4.8f, 6.6f);
            f.sad = Win(t, 7.2f, 9.0f);
            f.scared = Win(t, 9.5f, 10.8f, 0.3f);
            f.energy = t < 7.4f ? 8f : t < 9f ? Mathf.Lerp(8f, 3f, Mathf.SmoothStep(0, 1, (t - 7.4f) / 1.6f)) : t < 11.2f ? 3f : Mathf.Lerp(3f, 8f, Mathf.Clamp01((t - 11.2f) / 1.6f));
            f.lookX = 0.45f * Mathf.Sin(t * 1.1f) * (1 - f.scared) + f.scared * 0.7f * Mathf.Sin(t * 6f);
            f.lookY = 0.3f * f.brave;
            float bo = 0; foreach (var b in blinks) { float bt = (t - b) / 0.17f; if (bt >= 0 && bt <= 1) bo = Mathf.Max(bo, 1 - Mathf.Abs(bt * 2 - 1)); }
            f.blinkOverride = bo;
            f.Tick(1f / FPS);
            f.embers.Simulate(1f / FPS, true, false, false);

            float k = Mathf.SmoothStep(0, 1, t / DUR);
            float ang = Mathf.Lerp(-30f, 24f, k) * Mathf.Deg2Rad;
            float dist = Mathf.Lerp(1.15f, 0.78f, k);
            Vector3 c = f.transform.position + Vector3.up * (0.22f + 0.4f * vis.localPosition.y);
            Vector3 face = f.transform.forward;
            Vector3 dirv = Quaternion.AngleAxis(ang * Mathf.Rad2Deg, Vector3.up) * face;
            cam.transform.position = c + dirv * dist + Vector3.up * (0.1f + 0.03f * Mathf.Sin(t * 0.7f));
            cam.transform.LookAt(c);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, $"f_{fr:0000}.jpg"), tex.EncodeToJPG(94));
        }
        cam.targetTexture = null; RenderTexture.active = null; rt.Release();
        vis.localPosition = Vector3.zero; vis.localScale = Vector3.one;
        Debug.Log($"SIRAJ video frames {frames} -> {dir}");
    }

    // ------------------------------------------------------------------ courtyard
    static readonly Vector3 HeroPos = new Vector3(0.9f, 0f, -2.7f);

    static void CourtyardScene()
    {
        var scene = EditorSceneManager.OpenScene(Root + "/Scenes/01_Courtyard.unity", OpenSceneMode.Single);
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Transform parent = null;
        foreach (var t in all.Where(t => t && (t.name.StartsWith("Siraj_Flame (") || t.name == "Siraj_Flame")).ToArray())
        {
            if (!t) continue;
            if (!parent) parent = t.parent;
            Object.DestroyImmediate(t.gameObject);
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        if (parent) go.transform.SetParent(parent, true);
        go.transform.position = HeroPos;
        Vector3 camPos = HeroPos + new Vector3(-0.42f, 0.30f, -0.78f);
        Vector3 d = camPos - HeroPos; d.y = 0; d.Normalize();
        go.transform.rotation = Quaternion.LookRotation(d);
        var hero = go.GetComponentInChildren<SirajFlame>();
        Vector3 face = HeroPos + Vector3.up * 0.23f;

        all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var shots = all.FirstOrDefault(t => t && t.name.StartsWith("PRESENTATION_SHOTS"));
        if (shots)
        {
            var old14 = shots.Find("14_Siraj_Hero"); if (old14) Object.DestroyImmediate(old14.gameObject);
            var s = new GameObject("14_Siraj_Hero").transform; s.SetParent(shots, false);
            s.position = camPos; s.LookAt(face);
        }
        var mood = Object.FindFirstObjectByType<CourtyardMood>();
        if (mood) mood.SetRestored(1f);
        var cam = MakeCam(camPos, face, 34f);

        // 1) البطل بالذكرى الدافية
        SetMood(hero, 0, 0, 0, 0.5f, 8); Warm(hero, 2f, 5f); hero.Tick(1f / 60f);
        Snap(cam, $"{SNAP}/SirajV2_Hero_Memory.png");
        // 2) كلوز أب عالوجه
        cam.transform.position = HeroPos + d * 0.52f + Vector3.up * 0.27f; cam.transform.LookAt(HeroPos + Vector3.up * 0.235f); cam.fieldOfView = 30f;
        Snap(cam, $"{SNAP}/SirajV2_Closeup.png", 1600, 1600);
        // 3) الحاضر الرمادي: حزين وطاقتو 3
        if (mood) mood.SetRestored(0f);
        cam.transform.position = camPos; cam.transform.LookAt(face); cam.fieldOfView = 34f;
        SetMood(hero, 0, 0.8f, 0, 0, 3); Warm(hero, 2f, 9f); hero.Tick(1f / 60f);
        Snap(cam, $"{SNAP}/SirajV2_Hero_Present.png");
        if (mood) mood.SetRestored(1f);

        // 4) ورقة المزاجات + 5) دورة كاملة (Turnaround) — نسخ مؤقتة جنب البحرة
        go.SetActive(false);
        Vector3 L0 = new Vector3(0f, 0f, -3.0f);
        Vector3 camL = L0 + new Vector3(0f, 0.42f, -2.35f);
        var temps = new List<GameObject>();
        SirajFlame Tmp(float x)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            g.transform.position = L0 + new Vector3(x, 0, 0);
            Vector3 dd = camL - g.transform.position; dd.y = 0;
            g.transform.rotation = Quaternion.LookRotation(dd.normalized);
            temps.Add(g); return g.GetComponentInChildren<SirajFlame>();
        }
        var fa = Tmp(-0.78f); SetMood(fa, 0, 0, 0, 0.6f, 8);
        var fb = Tmp(-0.26f); SetMood(fb, 1, 0, 0, 0, 8);
        var fc = Tmp(0.26f); SetMood(fc, 0, 1, 0, 0, 3);
        var fd = Tmp(0.78f); SetMood(fd, 0, 0, 1, 0, 5);
        var four = new[] { fa, fb, fc, fd };
        for (int i = 0; i < 4; i++) Warm(four[i], 2.5f, 10f + i * 3.3f);
        fd.lookX = 0.5f; foreach (var f in four) f.Tick(1f / 60f);
        cam.transform.position = camL; cam.transform.LookAt(L0 + Vector3.up * 0.21f); cam.fieldOfView = 30f;
        Snap(cam, $"{SNAP}/SirajV2_MoodSheet.png", 1920, 1080);
        float[] yaws = { 0f, 45f, 90f, 180f };
        for (int i = 0; i < 4; i++)
        {
            var g = temps[i]; Vector3 dd = camL - g.transform.position; dd.y = 0;
            g.transform.rotation = Quaternion.LookRotation(dd.normalized) * Quaternion.Euler(0, yaws[i], 0);
            SetMood(four[i], 0, 0, 0, 0.3f, 8); four[i].lookX = 0; Warm(four[i], 2f, 20f + i); four[i].Tick(1f / 60f);
        }
        Snap(cam, $"{SNAP}/SirajV2_Turnaround.png", 1920, 1080);
        foreach (var g in temps) Object.DestroyImmediate(g);
        go.SetActive(true);
        Debug.Log("SIRAJ courtyard snaps OK");

        // 6) فيديو أنيميشن قصير جوّا الحوش
        if (!System.Environment.GetCommandLineArgs().Contains("-noVideo")) RenderVideo(hero, cam);

        if (mood) mood.SetRestored(0f);
        SetMood(hero, 0, 0, 0, 0, 8); hero.lookX = 0; hero.lookY = 0; hero.blinkOverride = 0;
        hero.externalTime = false; hero.autoBlink = true;
        Object.DestroyImmediate(cam.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("SIRAJ courtyard OK");
    }
}
