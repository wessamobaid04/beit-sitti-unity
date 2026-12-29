// مشهد الباب (المقدّمة، اللحظة 4): سراج بيمشي بالزاروب ← بيدق 3 دقّات ← ستّي بتفتح وما بتعرفه
// الشخصيات حالياً مؤقتة (سراج متريّغ + ستّي شكل طين)؛ نفس السكربت بيعيد كل شي لما تجي الموديلات الجديدة.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BeitSitti;
using RTLTMPro;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BeitSittiDoorScene
{
    const string Root = "Assets/BeitSitti";
    const string SirajFbx = Root + "/Meshes/Characters/Human/Siraj_Rigged.fbx";
    const string TetaFbx = Root + "/Meshes/Characters/Human/Teta_ShapeTemp.fbx";
    const string SNAP = Root + "/Snapshots";
    const int TEXT_LAYER = 31;

    // ---- التوقيت (ثواني) — نفسه بيستعمله Tools/mix_door_audio.py من events.txt
    const float T_WALK0 = 0.4f, WALK_SPEED = 1.12f;
    const float T_KNOCK_SFX = 6.0f;                                  // ملف الدق: ضربات عند 1.66 2.14 3.86 4.40
    static readonly float[] HITS = { 7.66f, 8.14f, 9.86f, 10.40f };
    const float T_CREAK = 11.6f, T_OPEN0 = 12.15f, T_OPEN1 = 14.4f;
    const float T_TETA1 = 15.0f, T_SIRAJ = 18.3f, T_TETA2 = 22.0f, T_END = 31.0f;

    static readonly Quaternion TetaRot = Quaternion.Euler(-90, 0, 0);   // FBX الشكل جاي Z-up
    class Rig { public GameObject go; public Transform[] bones; public Dictionary<string, AnimationClip> clips; }

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(Root + "/Scenes/01_Courtyard.unity", OpenSceneMode.Single);
        // الحاضر الرمادي
        var mood = Object.FindAnyObjectByType<CourtyardMood>();
        if (mood) { mood.SetRestored(0f); mood.enabled = false; }
        var hero = Object.FindAnyObjectByType<SirajFlame>(); if (hero) hero.transform.parent.gameObject.SetActive(false);
        var ph = GameObject.Find("CHARACTERS (placeholders, real scale)"); if (ph) ph.SetActive(false);

        // الباب: مفصلة بعكس جهة الدقّاقة
        var door = GameObject.Find("StreetDoor (باب البيت — الدقّة)");
        var ring = door.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("Knocker_Ring"));
        var kbase = door.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("Knocker_Base"));
        var db = Bounds(door);
        Vector3 ringC = ring ? Bounds(ring.gameObject).center : new Vector3(4.3f, 1.49f, -11.27f);
        Vector3 basePos = kbase ? Bounds(kbase.gameObject).center : ringC + Vector3.up * 0.06f;
        float hingeX = ringC.x > db.center.x ? db.min.x : db.max.x;
        float openSign = ringC.x > db.center.x ? -1f : 1f;      // الفتحة لجوّا (+z)
        var hinge = new GameObject("StreetDoor_Hinge").transform; hinge.position = new Vector3(hingeX, 0, db.center.z);
        door.transform.SetParent(hinge, true);
        Debug.Log($"DOOR bounds {db.min}..{db.max} ring {ringC} hingeX {hingeX}");

        DressAlley(db);

        // سراج
        var siraj = MakeRig(SirajFbx, "Siraj (human, temp)");
        foreach (var r in siraj.go.GetComponentsInChildren<SkinnedMeshRenderer>())
        { r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Characters/MAT_SirajHuman.mat"); r.updateWhenOffscreen = true; }
        var ml = siraj.go.AddComponent<MemoryLight>(); ml.fixedRadius = 0.95f; ml.offset = new Vector3(0, 1.05f, 0); ml.breathe = 0.03f; ml.externalTime = true;
        var anim = siraj.go.GetComponent<Animator>();
        anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Root + "/Animations/Siraj_Human.controller");

        // ستّي (مؤقتة: طين، بالعتمة جوّا الدهليز)
        var tetaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TetaFbx);
        var teta = (GameObject)Object.Instantiate(tetaPrefab); teta.name = "Teta (temp clay)";
        var clay = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "MAT_TetaClayTemp" };
        clay.SetColor("_BaseColor", new Color(0.62f, 0.57f, 0.58f)); clay.SetFloat("_Smoothness", 0.15f);
        AssetDatabase.CreateAsset(clay, Root + "/Materials/Characters/MAT_TetaClayTemp.mat");
        foreach (var r in teta.GetComponentsInChildren<Renderer>()) r.sharedMaterial = clay;
        Vector3 tetaPos = new Vector3(db.center.x + 0.1f, 0f, db.center.z + 0.85f);
        teta.transform.position = tetaPos; teta.transform.rotation = TetaRot; var tb = Bounds(teta); Debug.Log($"DOOR teta bounds {tb.min}..{tb.max} renderers {teta.GetComponentsInChildren<Renderer>().Length}");

        // ضو: شوية fill عستّي من الزاروب (بارد) + ضو الحوش من وراها
        var fill = new GameObject("DOOR_TetaFill").AddComponent<Light>(); fill.type = LightType.Spot; fill.color = new Color(0.78f, 0.84f, 0.95f);
        fill.intensity = 1.6f; fill.range = 6f; fill.spotAngle = 40f; fill.shadows = LightShadows.Soft;
        fill.transform.position = new Vector3(db.center.x + 0.6f, 1.9f, db.center.z - 2.2f); fill.transform.LookAt(tetaPos + Vector3.up * 1.35f);
        var back = new GameObject("DOOR_CourtyardBounce").AddComponent<Light>(); back.type = LightType.Point; back.color = new Color(0.9f, 0.9f, 0.92f);
        back.intensity = 2.2f; back.range = 3.2f; back.transform.position = tetaPos + new Vector3(0, 1.7f, 1.3f);

        // فوليوم سينمائي
        var vgo = new GameObject("DOOR_CinematicVolume"); var vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 50;
        string vp = Root + "/Volumes/VP_Door.asset"; if (File.Exists(vp)) AssetDatabase.DeleteAsset(vp);
        var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, vp);
        var dof = prof.Add<DepthOfField>(true); dof.mode.Override(DepthOfFieldMode.Bokeh); dof.focusDistance.Override(3f);
        dof.focalLength.Override(50f); dof.aperture.Override(2.8f); dof.bladeCount.Override(7);
        var vg = prof.Add<Vignette>(true); vg.intensity.Override(0.32f); vg.smoothness.Override(0.5f);
        var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
        var ca = prof.Add<ColorAdjustments>(true); ca.postExposure.Override(0.95f); ca.contrast.Override(8f);
        var fg = prof.Add<FilmGrain>(true); fg.type.Override(FilmGrainLookup.Thin1); fg.intensity.Override(0.14f);
        foreach (var c in prof.components) AssetDatabase.AddObjectToAsset(c, prof);
        EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets(); vol.sharedProfile = prof;

        // كاميرا
        var cam = Camera.main; if (!cam) { var cg = new GameObject("Main Camera"); cg.tag = "MainCamera"; cam = cg.AddComponent<Camera>(); cg.AddComponent<UniversalAdditionalCameraData>(); }
        var cad = cam.GetComponent<UniversalAdditionalCameraData>(); cad.renderPostProcessing = true; cad.requiresDepthOption = CameraOverrideOption.On;
        cam.nearClipPlane = 0.03f;

        // نقاط المسار
        float rx = ringC.x;
        Vector3 p0 = new Vector3(-1.7f, 0, -12.55f), p1 = new Vector3(rx - 0.75f, 0, -12.3f), p2 = new Vector3(rx - 0.02f, 0, db.center.z - 0.6f);
        var setup = new Setup { siraj = siraj, teta = teta, hinge = hinge, ring = ring, ringPivot = basePos, openSign = openSign, cam = cam, dof = dof, ml = ml,
            p0 = p0, p1 = p1, p2 = p2, doorC = db.center, tetaPos = tetaPos };
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, Root + "/Scenes/05_Intro_Door.unity", true);
        Debug.Log("DOOR scene saved");
        if (!System.Environment.GetCommandLineArgs().Contains("-noVideo")) Render(setup);
        Debug.Log("DOOR DONE");
    }

    // ---- تلبيسة الزاروب: طينة بدل الحجر الأملس، زنّار أبلق، شريطة كهربا مدلدلة، أصايص، شبّاك بقضبان، عتبة بازلت، فانوس فوق الباب
    static Material M(string n) => AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/{n}.mat");
    static GameObject Box(string n, Transform p, Vector3 size, Vector3 pos, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetParent(p, false);
        g.transform.localScale = size; g.transform.position = pos; g.GetComponent<Renderer>().sharedMaterial = m; Object.DestroyImmediate(g.GetComponent<Collider>()); return g;
    }
    // تكرار الخامة حسب حجم الصندوق (المكعب الافتراضي بيمطّ الخامة كلها عالوجه)
    static void Tile(GameObject g, float meters)
    {
        var r = g.GetComponent<Renderer>(); var s = g.transform.lossyScale;
        float w = Mathf.Max(s.x, s.z), h = s.y;
        // إزاحة حسب مكان الصندوق بالعالم، مشان ما يبلّش كل حيط بنفس النقشة (كانت مبيّنة ألواح)
        var p = g.transform.position; float ox = Mathf.Repeat((p.x + p.z * 0.73f) / meters, 1f), oy = Mathf.Repeat(p.y / meters + 0.37f, 1f);
        var mpb = new MaterialPropertyBlock(); r.GetPropertyBlock(mpb);
        mpb.SetVector("_BaseMap_ST", new Vector4(w / meters, h / meters, ox, oy)); r.SetPropertyBlock(mpb);
    }
    // طينة شامية حقيقية (Poly Haven CC0): كلس مقشّر + طين بحجارة. plastered_wall_02 كانت ألواح عمودية جاهزة
    static Texture2D PTex(string path, bool normal, bool srgb)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter; if (imp == null) { Debug.LogWarning("missing " + path); return null; }
        bool d = false;
        if (normal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; d = true; }
        if (!normal && imp.sRGBTexture != srgb) { imp.sRGBTexture = srgb; d = true; }
        if (imp.anisoLevel != 8) { imp.anisoLevel = 8; d = true; }
        if (d) imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Material Plaster(string id, Color tint, float smooth, float bump)
    {
        string d = $"{Root}/External/PolyHaven/Textures/{id}/{id}", path = $"{Root}/Materials/PBR_{id}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", tint); m.SetTexture("_BaseMap", PTex($"{d}_diff_2k.jpg", false, true));
        var n = PTex($"{d}_nor_gl_2k.jpg", true, false); if (n) { m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); }
        var ms = PTex($"{d}_MS_2k.png", false, false); if (ms) { m.SetTexture("_MetallicGlossMap", ms); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_SmoothnessTextureChannel", 0); }
        var ao = PTex($"{d}_ao_2k.jpg", false, false); if (ao) { m.SetTexture("_OcclusionMap", ao); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_OCCLUSIONMAP"); }
        m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f); EditorUtility.SetDirty(m); return m;
    }
    static void Cable(Transform p, Vector3 a, Vector3 b, float sag, Material m, float r = 0.012f)
    {
        const int N = 14; Vector3 prev = a;
        for (int i = 1; i <= N; i++)
        {
            float u = i / (float)N; Vector3 q = Vector3.Lerp(a, b, u) + Vector3.down * sag * 4f * u * (1 - u);
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); c.name = "Cable_seg"; c.transform.SetParent(p, false);
            c.transform.position = (prev + q) * 0.5f; c.transform.up = (q - prev).normalized; c.transform.localScale = new Vector3(r, (q - prev).magnitude * 0.5f, r);
            c.GetComponent<Renderer>().sharedMaterial = m; Object.DestroyImmediate(c.GetComponent<Collider>()); prev = q;
        }
    }
    static GameObject Prop(string fbx, Transform p, Vector3 pos, float yaw, float scale = 1f)
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/External/PolyHaven/Models/{fbx}/{fbx}_2k.fbx"); if (!a) return null;
        var g = (GameObject)Object.Instantiate(a, p); g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, yaw, 0); g.transform.localScale *= scale; return g;
    }
    static void DressAlley(Bounds door)
    {
        var root = new GameObject("ALLEY_DRESSING (مشهد الباب)").transform;
        var plaster = M("PBR_plastered_wall_02"); var ablaq = M("PBR_Wall_Ablaq"); var basalt = M("M_Basalt") ?? M("Kit_Basalt");
        var iron = M("Kit_Iron") ?? M("M_Basalt"); var wood = M("M_WoodDark"); var brass = M("Kit_Brass");
        // حيطان بيت ستي: كلس بيج مقشّر؛ الحيط المقابل وآخر الزاروب: طين بحجارة مبيّنة
        var lime = Plaster("cracked_concrete_wall", new Color(0.95f, 0.87f, 0.74f), 0.32f, 1.1f);
        var mud = Plaster("plaster_stone_wall_01", new Color(1.0f, 0.95f, 0.88f), 1.0f, 1.2f);
        if (lime) plaster = lime;
        foreach (var n in new[] { "Alley_HouseWall_W", "Alley_HouseWall_E", "Alley_HouseWall_Above", "Dihliz_Wall_W", "Dihliz_Wall_E" })
        { var g = GameObject.Find(n); if (g && plaster) { g.GetComponent<Renderer>().sharedMaterial = plaster; Tile(g, 2.6f); } }
        { var g = GameObject.Find("Alley_OppositeWall"); if (g) { g.GetComponent<Renderer>().sharedMaterial = mud ?? plaster; Tile(g, 3.0f); } }
        // سكّر آخر الزاروب من الجهتين (كان مبيّن حقل مفتوح) — حيط طينة مع قنطرة معتمة
        foreach (var x in new[] { -10.9f, 12.9f })
        {
            var e = Box("Alley_EndWall", root, new Vector3(0.5f, 6.5f, 3.4f), new Vector3(x, 3.25f, -12.6f), mud ?? plaster); Tile(e, 3.0f);
            Box("Alley_EndArch_Dark", root, new Vector3(0.06f, 2.4f, 1.3f), new Vector3(x + (x < 0 ? 0.27f : -0.27f), 1.2f, -12.6f), basalt);
        }
        // زنّار أبلق بأسفل الحيط المقابل (حجر بازلت/كلسي متل البيوت الشامية)
        if (ablaq) Tile(Box("Opposite_AblaqBase", root, new Vector3(22f, 1.1f, 0.06f), new Vector3(1f, 0.55f, -13.78f), ablaq), 1.6f);
        // عتبة بازلت قدّام الباب + حجرة الركن
        Box("Door_Threshold_Basalt", root, new Vector3(1.6f, 0.12f, 0.42f), new Vector3(door.center.x, 0.04f, door.min.z - 0.2f), basalt);
        // شبّاك صغير بقضبان حديد عالحيط المقابل
        var wpos = new Vector3(door.center.x - 2.6f, 1.9f, -13.76f);
        Box("Window_Frame", root, new Vector3(0.9f, 1.1f, 0.1f), wpos, wood);
        Box("Window_Dark", root, new Vector3(0.76f, 0.96f, 0.02f), wpos + new Vector3(0, 0, 0.06f), basalt);
        for (int i = 0; i < 6; i++) Box("Window_Bar", root, new Vector3(0.02f, 0.98f, 0.02f), wpos + new Vector3(-0.3f + i * 0.12f, 0, 0.09f), iron);
        // شريطة كهربا مدلدلة بين الحيطان (زواريب الشام القديمة)
        var cab = iron;
        Cable(root, new Vector3(-6f, 4.6f, -11.45f), new Vector3(9f, 4.4f, -11.45f), 0.35f, cab);
        Cable(root, new Vector3(-2f, 4.9f, -11.45f), new Vector3(1.5f, 4.5f, -13.8f), 0.25f, cab);
        Cable(root, new Vector3(5.5f, 4.2f, -11.45f), new Vector3(7.5f, 4.7f, -13.8f), 0.3f, cab, 0.01f);
        Cable(root, new Vector3(-7f, 5.2f, -13.8f), new Vector3(8f, 5.0f, -13.8f), 0.45f, cab, 0.014f);
        // فانوس حديد فوق الباب (مطفي بالنهار)
        var lp = new Vector3(door.center.x + 0.95f, 2.75f, door.min.z - 0.22f);
        Box("Lantern_Arm", root, new Vector3(0.03f, 0.03f, 0.36f), lp + new Vector3(0, 0.22f, 0.14f), iron);
        Box("Lantern_Body", root, new Vector3(0.18f, 0.28f, 0.18f), lp, iron);
        Box("Lantern_Glass", root, new Vector3(0.15f, 0.22f, 0.15f), lp, M("M_Marble") ?? plaster);
        // أصايص: زرعة جنب الباب + فخّارة عالحيط المقابل
        Prop("potted_plant_02", root, new Vector3(door.max.x + 0.55f, 0f, door.min.z - 0.35f), 30f);
        Prop("planter_pot_clay", root, new Vector3(door.center.x - 1.3f, 0f, -13.45f), 0f);
        Prop("jug_01", root, new Vector3(door.center.x - 1.0f, 0f, -13.55f), 60f);
        Prop("planter_pot_clay", root, new Vector3(door.center.x - 4.2f, 0f, -13.45f), 140f, 0.8f);
        Debug.Log("DOOR alley dressed");
    }

    class Setup
    {
        public Rig siraj; public GameObject teta; public Transform hinge, ring; public Vector3 ringPivot; public float openSign;
        public Camera cam; public DepthOfField dof; public MemoryLight ml;
        public Vector3 p0, p1, p2, doorC, tetaPos;
        public Quaternion ringRest; public bool ringInit;
    }

    static Bounds Bounds(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    static Rig MakeRig(string fbx, string name)
    {
        var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(fbx)); go.name = name;
        var an = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
        an.avatar = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault(); an.applyRootMotion = false;
        var clips = new Dictionary<string, AnimationClip>();
        foreach (var p in new[] { Root + "/Animations/UAL/UAL1_Standard.fbx", Root + "/Animations/UAL/UAL2_Standard.fbx" })
            foreach (var c in AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>())
                if (!c.name.StartsWith("__preview") && !clips.ContainsKey(c.name)) clips[c.name] = c;
        return new Rig { go = go, bones = go.GetComponentsInChildren<Transform>().Where(t => t != go.transform).ToArray(), clips = clips };
    }

    // ---- أخذ عيّنة من حركة (مع مزج بين حركتين)
    struct Snap { public Quaternion[] r; public Vector3[] p; }
    static Snap Sample(Rig k, string clip, float t)
    {
        var c = k.clips[clip]; float tt = c.isLooping ? Mathf.Repeat(t, c.length) : Mathf.Clamp(t, 0, c.length);
        if (!AnimationMode.InAnimationMode()) AnimationMode.StartAnimationMode(); AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(k.go, c, tt); AnimationMode.EndSampling();
        return new Snap { r = k.bones.Select(b => b.localRotation).ToArray(), p = k.bones.Select(b => b.localPosition).ToArray() };
    }
    static void Apply(Rig k, Snap a, Snap b, float w)
    {
        for (int i = 0; i < k.bones.Length; i++)
        { k.bones[i].localRotation = Quaternion.Slerp(a.r[i], b.r[i], w); k.bones[i].localPosition = Vector3.Lerp(a.p[i], b.p[i], w); }
    }

    static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static float Win(float t, float a, float b, float r) => S((t - a + r) / r) * (1f - S((t - b) / r));

    static Vector3 Bez(Setup s, float u) { float v = 1 - u; return v * v * s.p0 + 2 * v * u * s.p1 + u * u * s.p2; }
    static float PathLen(Setup s) { float L = 0; Vector3 a = s.p0; for (int i = 1; i <= 200; i++) { var b = Bez(s, i / 200f); L += Vector3.Distance(a, b); a = b; } return L; }
    static float UAt(Setup s, float d) { float L = 0; Vector3 a = s.p0; for (int i = 1; i <= 200; i++) { var b = Bez(s, i / 200f); float seg = Vector3.Distance(a, b); if (L + seg >= d) return (i - 1 + (d - L) / seg) / 200f; L += seg; a = b; } return 1f; }

    // ---- كل شي بالمشهد كدالة من الوقت (نفس الشي باللعب وبالريندر)
    static void Pose(Setup s, float t)
    {
        var k = s.siraj; var c = k.clips;
        float L = PathLen(s), tArrive = T_WALK0 + L / WALK_SPEED;
        float interLen = c["Interact"].length, tc = 0.45f * interLen;
        float reach0 = HITS[0] - tc, retract0 = HITS[HITS.Length - 1] + 0.3f, retract1 = retract0 + (interLen - tc);

        // الحركة
        if (t < tArrive)
        {
            var w = Sample(k, "Walk_Loop", (t - T_WALK0) * 1.0f);
            var i = Sample(k, "Idle_Loop", t);
            Apply(k, i, w, S((t - T_WALK0 + 0.25f) / 0.35f));
        }
        else if (t < reach0 - 0.25f || t > retract1 + 0.35f)
        {
            var w = Sample(k, "Walk_Loop", (tArrive - T_WALK0));
            var i = Sample(k, "Idle_Loop", t);
            Apply(k, w, i, S((t - tArrive) / 0.4f));
        }
        else
        {
            float ct;
            if (t < HITS[0]) ct = Mathf.Lerp(0, tc, S((t - reach0) / (HITS[0] - reach0)));
            else if (t < retract0)
            {
                ct = tc;
                for (int h = 0; h < HITS.Length - 1; h++)
                    if (t >= HITS[h] && t < HITS[h + 1]) { float ph = (t - HITS[h]) / (HITS[h + 1] - HITS[h]); ct = tc - 0.14f * interLen * Mathf.Pow(Mathf.Sin(ph * Mathf.PI), 2) * (HITS[h + 1] - HITS[h] > 1f ? 1.3f : 0.6f); }
            }
            else ct = Mathf.Lerp(tc, interLen, (t - retract0) / (retract1 - retract0));
            var a = Sample(k, "Interact", ct);
            var i = Sample(k, "Idle_Loop", t);
            float wi = Mathf.Min(S((t - (reach0 - 0.25f)) / 0.3f), 1f - S((t - retract1) / 0.35f));
            Apply(k, i, a, wi);
        }
        // المكان والاتجاه (الموديل وشّه لـ -Z)
        float d = Mathf.Clamp((t - T_WALK0) * WALK_SPEED, 0, L);
        float u = UAt(s, d); Vector3 pos = Bez(s, u);
        Vector3 dir = (Bez(s, Mathf.Min(1, u + 0.01f)) - Bez(s, Mathf.Max(0, u - 0.01f))); dir.y = 0;
        float yawWalk = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
        float yaw = Mathf.LerpAngle(yawWalk, 180f, S((t - (tArrive - 0.5f)) / 0.9f));
        if (t < T_WALK0) yaw = yawWalk;
        k.go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));

        // الباب والدقّاقة
        float open = S((t - T_OPEN0) / (T_OPEN1 - T_OPEN0));
        open = open * (1f + 0.04f * Mathf.Sin(open * Mathf.PI));                     // رجّة خفيفة بآخر الفتحة
        s.hinge.rotation = Quaternion.Euler(0, s.openSign * 74f * open, 0);
        if (s.ring)
        {
            if (!s.ringInit) { s.ringRest = s.ring.localRotation; s.ringInit = true; }
            s.ring.localRotation = s.ringRest;
            float lift = 0;
            foreach (var h in HITS) { float x = (t - (h - 0.16f)) / 0.09f; lift = Mathf.Max(lift, t < h ? Mathf.Exp(-x * x) : 0); }
            Vector3 axis = s.hinge.rotation * Vector3.right;
            s.ring.RotateAround(s.hinge.rotation * Quaternion.Inverse(Quaternion.identity) * (s.ringPivot - s.hinge.position) + s.hinge.position, axis, -32f * lift);
        }
        // ستّي: تنفّس بسيط وميلة راس صغيرة لما تحكي
        float talk = Win(t, T_TETA1, T_TETA1 + 2.4f, 0.3f) + Win(t, T_TETA2, T_TETA2 + 5.2f, 0.3f);
        s.teta.transform.position = s.tetaPos + Vector3.up * (0.004f * Mathf.Sin(t * 1.6f));
        s.teta.transform.rotation = Quaternion.Euler(1.5f * talk, 3f * Mathf.Sin(t * 0.4f) * talk, 2f * talk) * TetaRot;
        s.ml.time = t; s.ml.Step(0f); MemoryLight.PushGlobals();
    }

    struct Shot { public float t0, t1; public Vector3 pA, lA, pB, lB; public float fovA, fovB; }
    static List<Shot> Shots(Setup s)
    {
        Vector3 D = s.doorC; float rx = s.p2.x;
        Vector3 head = new Vector3(rx, 1.41f, s.p2.z);
        return new List<Shot> {
            new Shot { t0 = 0f, t1 = 5.6f, pA = new Vector3(rx + 1.35f, 1.55f, -13.3f), lA = new Vector3(-1.2f, 1.25f, -12.5f), pB = new Vector3(rx + 1.2f, 1.5f, -13.35f), lB = new Vector3(rx - 0.2f, 1.3f, -11.9f), fovA = 36, fovB = 40 },
            new Shot { t0 = 5.6f, t1 = 11.6f, pA = new Vector3(rx - 0.75f, 1.62f, -13.95f), lA = new Vector3(rx + 0.05f, 1.3f, D.z), pB = new Vector3(rx - 0.55f, 1.58f, -13.45f), lB = new Vector3(rx + 0.08f, 1.32f, D.z), fovA = 34, fovB = 32 },
            new Shot { t0 = 11.6f, t1 = 14.8f, pA = new Vector3(rx + 0.62f, 1.42f, -13.05f), lA = new Vector3(D.x - 0.1f, 1.38f, D.z + 0.8f), pB = new Vector3(rx + 0.55f, 1.44f, -12.85f), lB = new Vector3(D.x - 0.08f, 1.4f, D.z + 0.8f), fovA = 34, fovB = 33 },
            new Shot { t0 = 14.8f, t1 = 17.95f, pA = new Vector3(rx - 0.5f, 1.62f, -12.75f), lA = s.tetaPos + new Vector3(0, 1.36f, 0), pB = new Vector3(rx - 0.46f, 1.62f, -12.6f), lB = s.tetaPos + new Vector3(0, 1.37f, 0), fovA = 27, fovB = 25 },
            new Shot { t0 = 17.95f, t1 = 21.7f, pA = new Vector3(rx + 0.28f, 1.5f, D.z + 0.3f), lA = head, pB = new Vector3(rx + 0.24f, 1.5f, D.z + 0.18f), lB = head + Vector3.up * 0.01f, fovA = 30, fovB = 28 },
            new Shot { t0 = 21.7f, t1 = 27.6f, pA = new Vector3(rx + 0.8f, 1.5f, -13.6f), lA = new Vector3(D.x - 0.15f, 1.38f, D.z + 0.25f), pB = new Vector3(rx + 0.72f, 1.5f, -13.4f), lB = new Vector3(D.x - 0.15f, 1.4f, D.z + 0.25f), fovA = 33, fovB = 31 },
            new Shot { t0 = 27.6f, t1 = 99f, pA = new Vector3(rx + 0.26f, 1.52f, D.z + 0.12f), lA = head, pB = new Vector3(rx + 0.2f, 1.52f, D.z - 0.12f), lB = head, fovA = 26, fovB = 24 },
        };
    }

    static void Render(Setup s)
    {
        string dir = Path.GetFullPath("Renders/DoorScene"); if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir);
        const int W = 1920, H = 1080, FPS = 30;
        var rtBig = new RenderTexture(W * 2, H * 2, 24, RenderTextureFormat.ARGBHalf) { antiAliasing = 4 };
        var rt = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32); var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        var cam = s.cam; cam.targetTexture = rtBig; cam.cullingMask = ~(1 << TEXT_LAYER);
        var subCam = new GameObject("SubCam").AddComponent<Camera>(); subCam.transform.SetParent(cam.transform, false);
        subCam.cullingMask = 1 << TEXT_LAYER; subCam.clearFlags = CameraClearFlags.SolidColor; subCam.backgroundColor = new Color(0, 0, 0, 0); subCam.nearClipPlane = 0.01f;
        subCam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
        var rtSub = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; var texSub = new Texture2D(W, H, TextureFormat.RGBA32, false); subCam.targetTexture = rtSub;
        var cream = new Color(1f, 0.93f, 0.8f);
        var t1 = Text(cam.transform, "Sub_Teta1", 0.118f, cream, "ستّي: مـ… مين انت يا تقبرني؟");
        var t2 = Text(cam.transform, "Sub_Siraj", 0.118f, cream, "سراج: أنا سراج يا ستّي… حفيدك.");
        var t3 = Text(cam.transform, "Sub_Teta2", 0.118f, cream, "ستّي: يا أهلا وسهلا… تفضّل يا ابني، البيت بيتك.");
        var shots = Shots(s);
        int fr = 0; const float dt = 1f / FPS; var stills = new HashSet<string>();
        for (float t = 0; t < T_END; t += dt, fr++)
        {
            Pose(s, t);
            var sh = shots.First(x => t >= x.t0 && t < x.t1);
            float u = S((t - sh.t0) / Mathf.Max(0.01f, Mathf.Min(sh.t1, T_END) - sh.t0));
            cam.transform.position = Vector3.Lerp(sh.pA, sh.pB, u); var look = Vector3.Lerp(sh.lA, sh.lB, u);
            cam.transform.LookAt(look); cam.fieldOfView = Mathf.Lerp(sh.fovA, sh.fovB, u);
            s.dof.focusDistance.Override(Vector3.Distance(cam.transform.position, look));
            float halfH = 0.29f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            foreach (var x in new[] { t1, t2, t3 }) x.transform.localPosition = new Vector3(0, -halfH * 0.8f, 0.29f);
            float a1 = Win(t, T_TETA1 - 0.1f, T_TETA1 + 2.6f, 0.25f), a2 = Win(t, T_SIRAJ - 0.1f, T_SIRAJ + 3.0f, 0.25f), a3 = Win(t, T_TETA2 - 0.1f, T_TETA2 + 5.4f, 0.25f);
            Alpha(t1, a1); Alpha(t2, a2); Alpha(t3, a3);
            Shader.SetGlobalFloat("_MemGrey", 1f);
            cam.Render(); Graphics.Blit(rtBig, rt);
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = null;
            float fade = Mathf.Min(S(t / 0.9f), 1f - S((t - (T_END - 1.2f)) / 1.1f));
            bool any = a1 + a2 + a3 > 0.001f;
            if (any || fade < 0.999f)
            {
                var fp = tex.GetPixels32();
                if (any)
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
                if (fade < 0.999f) for (int i = 0; i < fp.Length; i++) fp[i] = Color32.Lerp(new Color32(0, 0, 0, 255), fp[i], fade);
                tex.SetPixels32(fp); tex.Apply();
            }
            File.WriteAllBytes(Path.Combine(dir, $"f_{fr:0000}.jpg"), tex.EncodeToJPG(94));
            void Still(string n, float at) { if (t >= at && stills.Add(n)) File.WriteAllBytes($"{SNAP}/{n}.png", tex.EncodeToPNG()); }
            Still("Door_01_Alley", 2.6f); Still("Door_02_Knock", 8.0f); Still("Door_03_Opens", 13.9f);
            Still("Door_04_Teta", 16.2f); Still("Door_05_Siraj", 19.6f); Still("Door_06_TwoShot", 24.5f); Still("Door_07_Hold", 29.0f);
        }
        AnimationMode.StopAnimationMode();
        var ev = new StringBuilder();
        ev.AppendLine($"knock_sfx {T_KNOCK_SFX}"); ev.AppendLine($"creak {T_CREAK}"); ev.AppendLine($"teta1 {T_TETA1}"); ev.AppendLine($"siraj {T_SIRAJ}");
        ev.AppendLine($"teta2 {T_TETA2}"); ev.AppendLine($"end {T_END}");
        float L = PathLen(s); ev.AppendLine($"walk {T_WALK0} {T_WALK0 + L / WALK_SPEED} {s.siraj.clips["Walk_Loop"].length}");
        File.WriteAllText(Path.Combine(dir, "events.txt"), ev.ToString());
        cam.targetTexture = null; rtBig.Release(); rt.Release(); rtSub.Release();
        Debug.Log($"DOOR video frames {fr} -> {dir}");
    }

    static RTLTextMeshPro3D Text(Transform cam, string name, float size, Color c, string txt)
    {
        var go = new GameObject(name); go.layer = TEXT_LAYER; go.transform.SetParent(cam, false); go.transform.localPosition = new Vector3(0, -0.09f, 0.29f);
        var t = go.AddComponent<RTLTextMeshPro3D>(); t.Farsi = false;
        t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{Root}/Fonts/Amiri-Bold SDF.asset");
        t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = new Vector2(0.8f, 0.1f); t.outlineWidth = 0.2f; t.outlineColor = new Color32(14, 9, 5, 255);
        t.color = new Color(c.r, c.g, c.b, 0); t.text = txt; t.ForceMeshUpdate(); return t;
    }
    static void Alpha(RTLTextMeshPro3D t, float a) { var c = t.color; c.a = a; t.color = c; t.ForceMeshUpdate(); }
}
