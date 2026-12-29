// بيت ستي — أول نسخة بتتلعب: بيت ستي (المحور) → قلب الليمونة → عالم الغوطة الشرقية.
// Run: Unity -batchmode -projectPath . -executeMethod BeitSittiPlayable.BuildAll -quit
// المشاهد الأصلية ما بتتغيّر: منعمل نسخ جديدة 40_Play_BeitSitti و 41_Play_Ghouta.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeitSitti;
using BeitSitti.Gameplay;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class BeitSittiPlayable
{
    const string Root = "Assets/BeitSitti/";
    const string Scenes = Root + "Scenes/";
    const string MatDir = Root + "Materials/Play/";
    const string HubScene = Scenes + "40_Play_BeitSitti.unity";
    const string GhoutaScene = Scenes + "41_Play_Ghouta.unity";
    const string Snap = "Renders/Play/";
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    [MenuItem("Beit Sitti/Play/Build Playable (Hub + Ghouta)")]
    public static void BuildAll()
    {
        Directory.CreateDirectory(Snap);
        if (!AssetDatabase.IsValidFolder(MatDir.TrimEnd('/'))) AssetDatabase.CreateFolder(Root + "Materials", "Play");
        BuildHub();
        BuildGhoutaV2();
        var list = EditorBuildSettings.scenes.Where(s => s.path != HubScene && s.path != GhoutaScene).ToList();
        list.Insert(0, new EditorBuildSettingsScene(GhoutaScene, true));
        list.Insert(0, new EditorBuildSettingsScene(HubScene, true));
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("PLAYABLE_DONE");
    }

    public static void BuildHubOnly()
    {
        Directory.CreateDirectory(Snap);
        BuildHub();
        AssetDatabase.SaveAssets();
        Debug.Log("PLAYABLE_DONE");
    }

    // ───────────────────────── مساعدات ─────────────────────────
    static Material Mat(string name, Color c, float emit = 0f, float smooth = 0.3f)
    {
        if (mats.TryGetValue(name, out var m)) return m;
        string path = MatDir + name + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * emit);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        mats[name] = m;
        return m;
    }

    static GameObject Prim(PrimitiveType t, Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, float rotY = 0, bool col = true)
    {
        var g = GameObject.CreatePrimitive(t);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = scale;
        g.transform.rotation = Quaternion.Euler(0, rotY, 0);
        g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!col) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static GameObject Box(Transform p, string n, Vector3 pos, Vector3 s, Material m, float r = 0, bool col = true) => Prim(PrimitiveType.Cube, p, n, pos, s, m, r, col);

    static Transform Group(string name, Transform parent = null)
    {
        var g = new GameObject(name);
        if (parent) g.transform.SetParent(parent, false);
        return g.transform;
    }

    static T Load<T>(string nameFilter) where T : Object
    {
        var guid = AssetDatabase.FindAssets(nameFilter).FirstOrDefault();
        return guid == null ? null : AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
    }

    static GameObject Find(string startsWith) =>
        Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
              .FirstOrDefault(t => t.name.StartsWith(startsWith))?.gameObject;

    static void CopyScene(string src, string dst)
    {
        if (File.Exists(dst)) AssetDatabase.DeleteAsset(dst);
        if (!AssetDatabase.CopyAsset(src, dst)) throw new System.Exception("copy failed " + src);
        AssetDatabase.Refresh();
    }

    /// <summary>الشعلة القابلة للعب: prefab سراج + CharacterController مقاس عليه + سكربتات اللعب.</summary>
    static GameObject MakePlayer(Vector3 pos, float rotY)
    {
        // امسح أي سراج قديم بالمشهد
        foreach (var f in Object.FindObjectsByType<SirajFlame>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!f) continue;
            var root = PrefabUtility.GetOutermostPrefabInstanceRoot(f.gameObject) ?? f.gameObject;
            Debug.Log("[Play] removing old flame " + root.name);
            Object.DestroyImmediate(root);
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Siraj_Flame.prefab");
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        g.name = "Siraj (PLAYER)";
        g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, rotY, 0));
        foreach (var c in g.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (var a in g.GetComponentsInChildren<Animator>(true)) a.enabled = false; // الحركة من الكود

        var rends = g.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
        Bounds b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
        var cc = g.AddComponent<CharacterController>();
        float h = Mathf.Clamp(b.size.y, 0.35f, 0.9f);
        cc.height = h; cc.radius = Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.z), 0.12f, h / 2f - 0.01f);
        cc.center = new Vector3(0, b.min.y - pos.y + h / 2f, 0);
        cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
        Debug.Log($"[Play] player bounds {b.size} center {cc.center} r {cc.radius}");
        g.AddComponent<SirajPlayer>();
        g.AddComponent<SirajInteractor>();
        return g;
    }

    static Camera SetupCamera(GameObject player)
    {
        var cg = GameObject.FindWithTag("MainCamera");
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.gameObject != cg) c.gameObject.SetActive(false);
        var cam = cg.GetComponent<Camera>();
        cam.nearClipPlane = 0.03f; cam.fieldOfView = 58;
        var pc = cg.GetComponent<PlayCamera>(); if (pc == null) pc = cg.AddComponent<PlayCamera>();
        pc.target = player.transform; pc.yaw = player.transform.eulerAngles.y;
        if (!cg.GetComponent<AudioListener>()) cg.AddComponent<AudioListener>();
        // كاميرا مبدئية ورا سراج (للصورة كمان)
        cg.transform.position = player.transform.position + Quaternion.Euler(16, pc.yaw, 0) * Vector3.back * pc.distance + Vector3.up * pc.height;
        cg.transform.LookAt(player.transform.position + Vector3.up * pc.height);
        return cam;
    }

    static PlayHUD SetupSystems(string title, string sub)
    {
        var sys = new GameObject("PLAY_SYSTEMS");
        sys.AddComponent<PlayAudio>();
        var hud = sys.AddComponent<PlayHUD>();
        hud.arabicFont = Load<TMP_FontAsset>("NotoSansArabic SDF t:TMP_FontAsset");
        hud.titleCard = title; hud.subtitleCard = sub;
        return hud;
    }

    static void Shot(Camera cam, string file)
    {
        const int W = 1600, H = 900;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        cam.targetTexture = rt; cam.Render(); cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        File.WriteAllBytes(Snap + file + ".png", tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null; rt.Release();
    }

    // ───────────────────────── بيت ستي ─────────────────────────
    static void BuildHub()
    {
        CopyScene(Scenes + "01_Courtyard.unity", HubScene);
        var scene = EditorSceneManager.OpenScene(HubScene, OpenSceneMode.Single);

        // وقّف سكربتات المقاطع السينمائية القديمة (مقدمة، ملاحقة الغبرة، أثر ستي...)
        var keep = new HashSet<string> { "CourtyardMood", "SirajFlame", "SirajScarfTail", "MemoryLight", "MemoryReveal" };
        foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var t = mb.GetType();
            if (t.Namespace != null && t.Namespace.StartsWith("BeitSitti") && !keep.Contains(t.Name)) { Debug.Log("[Play] disable " + t.Name + " on " + mb.name); mb.enabled = false; }
        }
        foreach (var d in Object.FindObjectsByType<UnityEngine.Playables.PlayableDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { Debug.Log("[Play] disable director " + d.name); d.enabled = false; d.playOnAwake = false; }
        foreach (var n in new[] { "Siraj_Human", "Teta (", "TetaTrail", "TrailMotes", "CHARACTERS", "PRESENTATION_SHOTS", "DustOfForgetting" })
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x.name.StartsWith(n)).ToArray())
                if (t) { Debug.Log("[Play] hide " + t.name); t.gameObject.SetActive(false); }

        var lemon = Find("LemonTree");
        Vector3 lemonPos = lemon ? lemon.transform.position : new Vector3(-3.6f, 0, -4.2f);
        var fountain = Find("Fountain");
        Vector3 fPos = fountain ? fountain.transform.position : Vector3.zero;
        Debug.Log($"[Play] lemon {lemonPos} fountain {fPos}");

        // سراج بيصحى بقلب البيت: جنب البحرة، وجهه للّيمونة (لازم يمشي على خطوط الضو)
        Vector3 toLemon = (lemonPos - fPos); toLemon.y = 0; toLemon.Normalize();
        Vector3 spawn = fPos - toLemon * 2.4f + Vector3.Cross(Vector3.up, toLemon) * 0.6f;
        spawn.y = fPos.y + 0.02f;
        var player = MakePlayer(spawn, Quaternion.LookRotation(toLemon).eulerAngles.y);
        var cam = SetupCamera(player);
        SetupSystems("بيت ستي", "شجرة ليمون ستي عم تناديك…");

        // المزاج + خطوط الحجر الملوّن
        var mood = Object.FindFirstObjectByType<CourtyardMood>(FindObjectsInactive.Include);
        var guide = new GameObject("HubGuide").AddComponent<HubGuide>();
        guide.mood = mood;
        guide.lemonTree = lemon ? lemon.transform : null;
        var inlayRoot = Find("Floor_Inlay");
        guide.inlay = inlayRoot ? inlayRoot.GetComponentsInChildren<Renderer>().OrderBy(r => Vector3.Distance(r.bounds.center, spawn)).ToArray() : new Renderer[0];

        // بيت ستي الملوّن متل الفيديو + باب الغوطة (مرطبان مربى المشمش)
        BeitSittiHubBright.Restyle();
        BeitSittiHubBright.Light(mood, cam);
        BeitSittiHubBright.LushLemon(lemon);
        guide.mood = null; guide.startRestore = 1f;
        var door = BeitSittiHubBright.Props(lemonPos, fPos, Load<AudioClip>("Teta_YaSiraji"));
        // باب الغوطة صار شجرة الليمون نفسها؛ المرطبان بيضل زينة (بعدين بيصير قطعة ذكرى)
        Object.DestroyImmediate(door);
        var lemonDoor = BeitSittiLemonDoor.Add(lemon);
        var tut = new GameObject("HakawatiTutorial (تعليم الحكواتي)").AddComponent<HakawatiTutorial>();
        tut.lemonTree = lemon ? lemon.transform : null;

        // بيت ستي بالليل متل فيديو السراج، وسراج بيبلّش قدّام المحراب يلي طلع منّو
        BeitSittiNightHub.Apply(mood, cam, guide);
        AddBaradaDoor(Find("Fountain"));
        player.transform.SetPositionAndRotation(BeitSittiNightHub.LampSpawn, Quaternion.Euler(0, BeitSittiNightHub.LampSpawnYaw, 0));
        { var f = player.transform.forward; cam.transform.position = player.transform.position - f * 3.2f + Vector3.up * 1.5f; cam.transform.LookAt(player.transform.position + f * 2f + Vector3.up * 0.6f); }

        // صوت البحرة
        Bed(null, fPos + Vector3.up * 0.5f, 0.35f, 8f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Shot(cam, "Hub_Start");
        var camPos = cam.transform.position; var camRot = cam.transform.rotation;
        cam.transform.position = fPos - toLemon * 5.5f + Vector3.up * 2.2f; cam.transform.LookAt(lemonPos + Vector3.up * 1.2f); Shot(cam, "Hub_Wide");
        var ls = BeitSittiNightHub.LampSpawn;
        cam.transform.position = ls + new Vector3(-1.2f, 1.3f, -0.9f); cam.transform.LookAt(ls + new Vector3(1.2f, 1.0f, 0.3f)); Shot(cam, "Hub_LampNiche");
        cam.transform.position = new Vector3(-4.5f, 2.2f, -6.5f); cam.transform.LookAt(new Vector3(2.5f, 1.4f, 4f)); Shot(cam, "Hub_NightWide");
        cam.transform.position = new Vector3(0, 1.6f, 2f); cam.transform.LookAt(new Vector3(0, 1.8f, 12f)); Shot(cam, "Hub_Iwan");
        cam.transform.position = lemonPos - toLemon * 3.2f + Vector3.up * 1.4f; cam.transform.LookAt(lemonPos + Vector3.up * 1.6f); Shot(cam, "Hub_Lemon");
        cam.transform.SetPositionAndRotation(camPos, camRot);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Play] HUB DONE");
    }

    // ───────────────────────── الغوطة الشرقية ─────────────────────────
    static void BuildGhouta()
    {
        CopyScene(Scenes + "10_World1_Ghouta.unity", GhoutaScene);
        var scene = EditorSceneManager.OpenScene(GhoutaScene, OpenSceneMode.Single);

        foreach (var t in Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.DestroyImmediate(t.gameObject);
        foreach (var n in new[] { "WaterGate (puzzle)", "SeedSprout", "Basket_Platform", "DustOfForgetting (placeholder)" })
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x && x.name.StartsWith(n)).ToArray())
                if (t) Object.DestroyImmediate(t.gameObject);

        var W = Group("PLAY_GHOUTA").transform;
        // ── مواد: ألوان فرحانة (حزيران بالغوطة) ──
        var mLubn = Mat("Lubn_MudBrick", new Color(0.76f, 0.6f, 0.42f));
        var mLubnTop = Mat("Lubn_Top", new Color(0.68f, 0.52f, 0.36f));
        var mWet = Mat("WetSoil", new Color(0.28f, 0.19f, 0.12f));
        var mStem = Mat("SproutStem", new Color(0.42f, 0.66f, 0.25f));
        var mLeaf = Mat("SproutLeaf", new Color(0.46f, 0.78f, 0.3f), 0.15f);
        var mBlossom = Mat("ApricotBlossom", new Color(1f, 0.86f, 0.9f), 0.4f);
        var mSeed = Mat("ApricotSeed", new Color(0.62f, 0.38f, 0.2f), 0.5f);
        var mSpark = Mat("ApricotSpark", new Color(1f, 0.58f, 0.12f), 2.2f);
        var mWater = Mat("CanalWater", new Color(0.3f, 0.62f, 0.8f), 0.2f, 0.95f);
        var mTrench = Mat("DryTrench", new Color(0.5f, 0.4f, 0.3f));
        var mWood = Mat("GateWood", new Color(0.5f, 0.32f, 0.18f));
        var mQamar = Mat("QamarAlDin", new Color(1f, 0.55f, 0.12f), 0.35f, 0.75f);
        var mBoard = Mat("DryingBoard", new Color(0.55f, 0.38f, 0.22f));
        var mPoplar = Mat("PoplarLeaves", new Color(0.36f, 0.56f, 0.24f));
        var mPoplarBark = Mat("PoplarBark", new Color(0.78f, 0.76f, 0.7f));
        var mLantern = Mat("LanternGlass", new Color(1f, 0.75f, 0.4f), 0.2f);
        var mDust = Mat("DustPlay", new Color(0.66f, 0.67f, 0.7f), 0.1f, 0.05f);
        var mCopper = Mat("Copper", new Color(0.78f, 0.42f, 0.22f), 0.2f, 0.75f);

        // ── حدود العالم (حيطان ما بتنشاف) ──
        var bounds = Group("Bounds", W);
        foreach (var (p, s) in new[] { (new Vector3(-25.5f, 3, 35), new Vector3(1, 8, 96)), (new Vector3(25.5f, 3, 35), new Vector3(1, 8, 96)),
                                       (new Vector3(0, 3, -12.5f), new Vector3(52, 8, 1)), (new Vector3(0, 3, 82.5f), new Vector3(52, 8, 1)) })
            Box(bounds, "InvisibleWall", p, s, mLubn).GetComponent<Renderer>().enabled = false;

        // ── السواقي: المي بترجّعك بلطف ──
        var mainWater = Find("IrrigationChannel_Water");
        if (mainWater) { mainWater.GetComponent<Collider>().isTrigger = true; mainWater.AddComponent<HazardWater>(); mainWater.GetComponent<Renderer>().sharedMaterial = mWater; }
        for (int z = 10; z <= 55; z += 15) Bed(W, new Vector3(3.5f, 0.3f, z), 0.45f, 9f);

        // ===== المرحلة 1 — تعريف: ازرع أول نواة لتطلع على سياج الطين =====
        var s1 = Group("S1_Intro_PlantFirstSeed", W);
        Lantern(s1, new Vector3(-1.4f, 0, 3.2f), mLantern, mWood);
        Seed(s1, new Vector3(0, 0.35f, 5.5f), mSeed); Seed(s1, new Vector3(0.4f, 0.35f, 7.5f), mSeed);
        for (int i = 0; i < 4; i++) Spark(s1, new Vector3(-0.3f + i * 0.2f, 0.4f, 4.5f + i * 1.2f), mSpark);
        MudWall(s1, 12f, 1.8f, mLubn, mLubnTop);
        Spot(s1, new Vector3(-0.8f, 0, 10.7f), 0, PlantSpot.Kind.Step, 1.0f, true, mWet, mStem, mLeaf, mBlossom);
        for (int i = 0; i < 3; i++) Spark(s1, new Vector3(-0.8f + i * 0.5f, 2.3f, 12f), mSpark);

        // ===== المرحلة 2 — تطوير: جسر ورق فوق الساقية العريضة =====
        var s2 = Group("S2_Develop_LeafBridge", W);
        Lantern(s2, new Vector3(-1.4f, 0, 15.5f), mLantern, mWood);
        Seed(s2, new Vector3(0, 0.35f, 18f), mSeed); Seed(s2, new Vector3(-2.5f, 0.35f, 20.5f), mSeed);
        var cross = Box(s2, "CrossCanal_Water (hazard)", new Vector3(-11f, 0.04f, 27f), new Vector3(28f, 0.1f, 6f), mWater);
        cross.GetComponent<Collider>().isTrigger = true; cross.AddComponent<HazardWater>();
        Bed(W, new Vector3(-1, 0.3f, 27), 0.6f, 10f);
        Spot(s2, new Vector3(0, 0, 23.6f), 0, PlantSpot.Kind.Bridge, 0, true, mWet, mStem, mLeaf, mBlossom).bridgeLength = 6.8f;
        for (int i = 0; i < 5; i++) Spark(s2, new Vector3(0, 0.8f, 24.5f + i * 1.2f), mSpark);
        // بستان إضافي (اختياري) يمين الساقية الكبيرة: جسر صغير وجوايز
        Spot(s2, new Vector3(2.4f, 0, 17f), 90, PlantSpot.Kind.Bridge, 0, true, mWet, mStem, mLeaf, mBlossom).bridgeLength = 2.4f;
        Seed(s2, new Vector3(6.5f, 0.35f, 19f), mSeed);
        for (int i = 0; i < 6; i++) Spark(s2, new Vector3(6f + (i % 3) * 1.1f, 0.4f, 15f + (i / 3) * 2.5f), mSpark);

        // ===== المرحلة 3 — المفاجأة: التراب ناشف، افتح بوابة الساقية أول =====
        var s3 = Group("S3_Twist_WaterGate", W);
        Lantern(s3, new Vector3(-1.4f, 0, 31.5f), mLantern, mWood);
        Seed(s3, new Vector3(1.2f, 0.35f, 32.5f), mSeed); Seed(s3, new Vector3(-4.5f, 0.35f, 32.2f), mSeed);
        Box(s3, "SideCanal_DryTrench", new Vector3(-1.6f, 0.01f, 34f), new Vector3(9f, 0.04f, 1.0f), mTrench, 0, false);
        var wRoot = Group("SideCanal_Water", s3); wRoot.position = new Vector3(2.9f, 0.03f, 34f); wRoot.rotation = Quaternion.Euler(0, -90, 0);
        var wBox = Box(wRoot, "Water", Vector3.zero, Vector3.one, mWater, 0, false).transform; wBox.localPosition = new Vector3(0, 0, 0.5f); wBox.localRotation = Quaternion.identity; wBox.localScale = Vector3.one;
        wRoot.localScale = new Vector3(0.8f, 0.08f, 0.001f);
        wRoot.gameObject.AddComponent<WaterFill>().fullLength = 8.9f;
        var gateRoot = Group("WaterGate (E)", s3); gateRoot.position = new Vector3(2.6f, 0, 33.2f);
        var gate = Box(gateRoot, "GatePlank", new Vector3(3.0f, 0.45f, 34f), new Vector3(0.12f, 0.9f, 1.0f), mWood);
        Box(gateRoot, "GatePost_A", new Vector3(3.0f, 0.7f, 33.4f), new Vector3(0.14f, 1.4f, 0.14f), mWood);
        Box(gateRoot, "GatePost_B", new Vector3(3.0f, 0.7f, 34.6f), new Vector3(0.14f, 1.4f, 0.14f), mWood);
        var wg = gateRoot.gameObject.AddComponent<WaterGate>();
        wg.gate = gate.transform; wg.water = wRoot; wg.radius = 1.3f;
        MudWall(s3, 38f, 2.8f, mLubn, mLubnTop);
        wg.irrigates = new[]
        {
            Spot(s3, new Vector3(-3.4f, 0, 36.6f), 0, PlantSpot.Kind.Step, 0.85f, false, mWet, mStem, mLeaf, mBlossom),
            Spot(s3, new Vector3(-1.8f, 0, 36.9f), 0, PlantSpot.Kind.Step, 1.7f, false, mWet, mStem, mLeaf, mBlossom),
            Spot(s3, new Vector3(-0.2f, 0, 36.9f), 0, PlantSpot.Kind.Step, 2.5f, false, mWet, mStem, mLeaf, mBlossom),
        };
        for (int i = 0; i < 3; i++) Spark(s3, new Vector3(-3.4f + i * 1.6f, 1.3f + i * 0.85f, 36.7f), mSpark);

        // ===== المرحلة 4 — الختام: ساحة قمر الدين (لزقة!) + غبرة النسيان + ستي =====
        var s4 = Group("S4_Finale_QamarAlDin", W);
        Lantern(s4, new Vector3(-1.4f, 0, 40.5f), mLantern, mWood);
        for (int i = 0; i < 4; i++)
        {
            float z = 43f + i * 2.4f, x = (i % 2 == 0) ? -0.6f : 0.6f;
            Box(s4, "DryingBoard_Legs", new Vector3(x, 0.12f + i * 0.18f, z), new Vector3(2.6f, 0.24f + i * 0.36f, 1.9f), mBoard);
            var q = Box(s4, "QamarAlDin_Sheet (sticky)", new Vector3(x, 0.26f + i * 0.36f, z), new Vector3(2.4f, 0.04f, 1.7f), mQamar);
            q.AddComponent<StickyQamar>();
            Spark(s4, new Vector3(x, 0.65f + i * 0.36f, z), mSpark);
        }
        Lantern(s4, new Vector3(-1.4f, 0, 52f), mLantern, mWood);
        DustBlob(s4, new Vector3(-5f, 0.7f, 55.5f), new Vector3(5f, 0.7f, 55.5f), 0.22f, mDust);
        DustBlob(s4, new Vector3(5f, 0.7f, 59.5f), new Vector3(-5f, 0.7f, 59.5f), 0.3f, mDust);
        for (int i = 0; i < 5; i++) Spark(s4, new Vector3(0, 0.4f, 54f + i * 1.6f), mSpark);

        // بيت لِبن + طنجرة المربى + ستي
        var house = Group("MudBrickFarmhouse (بيت لبن)", s4);
        Box(house, "House_Body", new Vector3(-6f, 1.6f, 70f), new Vector3(7f, 3.2f, 5f), mLubn);
        Box(house, "House_Roof", new Vector3(-6f, 3.3f, 70f), new Vector3(7.4f, 0.25f, 5.4f), mLubnTop);
        Box(house, "House_Door", new Vector3(-4.2f, 1.0f, 67.45f), new Vector3(1.1f, 2.0f, 0.12f), mWood);
        var pot = Group("ApricotJamPot (goal)", s4); pot.position = new Vector3(0, 0, 67f);
        Prim(PrimitiveType.Cylinder, pot, "CopperPot", new Vector3(0, 0.45f, 67f), new Vector3(1.3f, 0.45f, 1.3f), mCopper);
        Prim(PrimitiveType.Cylinder, pot, "Jam", new Vector3(0, 0.91f, 67f), new Vector3(1.15f, 0.02f, 1.15f), mQamar, 0, false);
        var gl = new GameObject("JamGlow").AddComponent<Light>(); gl.transform.SetParent(pot, false); gl.transform.position = new Vector3(0, 1.6f, 67f);
        gl.type = LightType.Point; gl.color = new Color(1f, 0.7f, 0.35f); gl.intensity = 5f; gl.range = 9f;
        var goal = pot.gameObject.AddComponent<MemoryGoalTrigger>();
        goal.voice = Load<AudioClip>("Teta_AhlaWSahla");
        var tetaFbx = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Meshes/Characters/Human/Teta_ShapeTemp.fbx");
        if (tetaFbx)
        {
            var teta = (GameObject)PrefabUtility.InstantiatePrefab(tetaFbx); teta.name = "Teta (waiting by the pot)";
            teta.transform.SetParent(s4, true); teta.transform.position = new Vector3(1.6f, 0, 68.2f); teta.transform.rotation = Quaternion.Euler(0, 200, 0);
        }

        // صف حوَر طويل بآخر العالم: علامة بتشوفها من أول خطوة
        var pop = Group("Poplars_Landmark (حور)", W);
        for (int i = 0; i < 11; i++)
        {
            float x = -15f + i * 3f; float hgt = 13f + (i % 3) * 1.5f;
            Prim(PrimitiveType.Cylinder, pop, "PoplarTrunk", new Vector3(x, hgt * 0.35f, 77f), new Vector3(0.35f, hgt * 0.35f, 0.35f), mPoplarBark, 0, false);
            Prim(PrimitiveType.Capsule, pop, "PoplarCrown", new Vector3(x, hgt * 0.68f, 77f), new Vector3(1.8f, hgt * 0.36f, 1.8f), mPoplar, 0, false);
        }

        // ── سراج: بيطلع من جذر شجرة مشمش ──
        var player = MakePlayer(new Vector3(0, 0.02f, 1.2f), 0);
        var cam = SetupCamera(player);
        cam.farClipPlane = 400;
        var hud = SetupSystems("الغوطة الشرقية", "حزيران… موسم المشمش");
        hud.gameObject.AddComponent<FadeInOnStart>();
        hud.gameObject.AddComponent<GhoutaColour>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Shader.SetGlobalFloat("_MemGrey", 0f);
        Shot(cam, "Ghouta_Start");
        cam.transform.position = new Vector3(9, 9, 22); cam.transform.LookAt(new Vector3(-1, 0, 33)); Shot(cam, "Ghouta_Overview_Gate");
        cam.transform.position = new Vector3(6, 5, 38); cam.transform.LookAt(new Vector3(0, 0.5f, 52)); Shot(cam, "Ghouta_Qamar_Finale");
        cam.transform.position = player.transform.position + new Vector3(0, 1.1f, -3.2f); cam.transform.LookAt(player.transform.position + Vector3.up * 0.4f);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Play] GHOUTA DONE");
    }

    static void Bed(Transform p, Vector3 pos, float vol, float range)
    {
        var g = new GameObject("AmbientBed_Water"); if (p) g.transform.SetParent(p, false); g.transform.position = pos;
        var b = g.AddComponent<AmbientBed>(); b.kind = "water"; b.volume = vol; b.range = range;
    }

    // ── قطع الغوطة ──
    static void MudWall(Transform p, float z, float h, Material body, Material top)
    {
        Box(p, "MudWall_Lubn (سياج طين)", new Vector3(0, h / 2f, z), new Vector3(50f, h, 0.6f), body);
        Box(p, "MudWall_Cap", new Vector3(0, h + 0.05f, z), new Vector3(50f, 0.1f, 0.75f), top, 0, false);
    }

    static PlantSpot Spot(Transform p, Vector3 pos, float rotY, PlantSpot.Kind kind, float height, bool wet, Material soilMat, Material stem, Material leaf, Material blossom)
    {
        var g = new GameObject("PlantSpot_" + kind + (wet ? "" : "_Dry"));
        g.transform.SetParent(p, false); g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, rotY, 0);
        var soil = Prim(PrimitiveType.Cylinder, g.transform, "Soil", pos + Vector3.up * 0.01f, new Vector3(0.9f, 0.012f, 0.9f), soilMat, 0, false);
        var s = g.AddComponent<PlantSpot>();
        s.kind = kind; s.height = height; s.wet = wet; s.soil = soil.GetComponent<Renderer>();
        s.stemMat = stem; s.leafMat = leaf; s.blossomMat = blossom; s.radius = 1.0f;
        return s;
    }

    static void Seed(Transform p, Vector3 pos, Material m)
    {
        var g = Prim(PrimitiveType.Sphere, p, "ApricotSeed (نواة)", pos, new Vector3(0.16f, 0.1f, 0.22f), m, 0, false);
        g.AddComponent<Pickup>().kind = Pickup.Kind.Seed;
    }

    static void Spark(Transform p, Vector3 pos, Material m)
    {
        var g = Prim(PrimitiveType.Sphere, p, "Apricot (spark)", pos, Vector3.one * 0.2f, m, 0, false);
        g.AddComponent<Pickup>().kind = Pickup.Kind.Spark;
    }

    static void Lantern(Transform p, Vector3 pos, Material glass, Material wood)
    {
        var g = Group("Lantern_Checkpoint (قنديل)", p); g.position = pos;
        Prim(PrimitiveType.Cylinder, g, "Post", pos + Vector3.up * 0.5f, new Vector3(0.08f, 0.5f, 0.08f), wood);
        var gl = Prim(PrimitiveType.Sphere, g, "Glass", pos + Vector3.up * 1.1f, new Vector3(0.28f, 0.34f, 0.28f), glass, 0, false);
        var l = new GameObject("LanternLight").AddComponent<Light>(); l.transform.SetParent(g, false); l.transform.position = pos + Vector3.up * 1.1f;
        l.type = LightType.Point; l.color = new Color(1f, 0.7f, 0.35f); l.range = 4f; l.intensity = 0f;
        var c = g.gameObject.AddComponent<Checkpoint>(); c.lamp = l; c.glass = gl.GetComponent<Renderer>();
    }

    static void DustBlob(Transform p, Vector3 a, Vector3 b, float speed, Material m)
    {
        var g = Group("DustOfForgetting (drifting)", p); g.position = a;
        var rnd = new System.Random((int)(a.z * 10));
        for (int i = 0; i < 9; i++)
        {
            var o = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() * 0.6f - 0.2f, (float)rnd.NextDouble() - 0.5f) * 1.6f;
            Prim(PrimitiveType.Sphere, g, "Puff", a + o, Vector3.one * (0.5f + (float)rnd.NextDouble() * 0.6f), m, 0, false);
        }
        var d = g.gameObject.AddComponent<DustDrifter>(); d.a = a; d.b = b; d.speed = speed; d.touchRadius = 1.2f;
    }
}
