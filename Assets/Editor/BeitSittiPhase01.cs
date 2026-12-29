// Phase 01 deliverables: showcase scene with all actors + 3 world blockout levels + snapshots.
// Run: Unity -batchmode -projectPath . -executeMethod BeitSittiPhase01.BuildAll -quit
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BeitSittiPhase01
{
    const string Root = "Assets/BeitSitti/";
    const string Scenes = Root + "Scenes/";
    const string MatDir = Root + "Materials/Phase01/";
    const string Snap = "Renders/Phase01/";
    static Vector3 camPos;
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    [MenuItem("Beit Sitti/Phase 01/Build All")]
    public static void BuildAll()
    {
        Directory.CreateDirectory(Snap);
        if (!AssetDatabase.IsValidFolder(Root + "Materials")) AssetDatabase.CreateFolder("Assets/BeitSitti", "Materials");
        if (!AssetDatabase.IsValidFolder(MatDir.TrimEnd('/'))) AssetDatabase.CreateFolder(Root + "Materials", "Phase01");
        BuildShowcase();
        BuildGhouta();
        BuildBarada();
        BuildOldDamascus();
        var list = EditorBuildSettings.scenes.ToList();
        foreach (var s in new[] { "06_Phase01_Showcase", "10_World1_Ghouta", "20_World2_Barada", "30_World3_OldDamascus" })
        {
            string p = Scenes + s + ".unity";
            if (!list.Any(x => x.path == p)) list.Add(new EditorBuildSettingsScene(p, true));
        }
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("PHASE01_DONE");
    }

    // ---------------- helpers ----------------
    static Material Mat(string name, Color c, float emit = 0f, float smooth = 0.3f)
    {
        if (mats.TryGetValue(name, out var m)) return m;
        string path = MatDir + name + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        if (emit > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emit); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
        EditorUtility.SetDirty(m);
        mats[name] = m;
        return m;
    }

    static GameObject Prim(PrimitiveType t, Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, float rotY = 0)
    {
        var g = GameObject.CreatePrimitive(t);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.transform.localRotation = Quaternion.Euler(0, rotY, 0);
        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g;
    }
    static GameObject Box(Transform p, string n, Vector3 pos, Vector3 s, Material m, float r = 0) => Prim(PrimitiveType.Cube, p, n, pos, s, m, r);
    static GameObject Cyl(Transform p, string n, Vector3 pos, Vector3 s, Material m) => Prim(PrimitiveType.Cylinder, p, n, pos, s, m);
    static GameObject Ball(Transform p, string n, Vector3 pos, Vector3 s, Material m) => Prim(PrimitiveType.Sphere, p, n, pos, s, m);

    static Transform Group(string name, Transform parent = null)
    {
        var g = new GameObject(name);
        if (parent) g.transform.SetParent(parent, false);
        return g.transform;
    }

    static void Label(Transform parent, string text, Vector3 pos, float size, Color col)
    {
        var g = new GameObject("Label_" + text.Split('\n')[0]);
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        var t = g.AddComponent<TextMeshPro>();
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = col;
        t.fontStyle = FontStyles.Bold;
        t.rectTransform.sizeDelta = new Vector2(size * 3f, size * 0.6f);
        Vector3 dir = pos - camPos; dir.y = 0;
        if (dir.sqrMagnitude > 0.01f) g.transform.rotation = Quaternion.LookRotation(dir.normalized);
    }

    static void Light(Transform p, Vector3 pos, Color c, float intensity, float range)
    {
        var g = new GameObject("PointLight");
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        var l = g.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range;
    }

    static GameObject SirajFlame(Transform p, Vector3 pos, float rotY)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Siraj_Flame.prefab");
        if (prefab == null) return null;
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        g.name = "Siraj_Flame (PLAYER)";
        g.transform.SetParent(p, true);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0, rotY, 0);
        return g;
    }

    static void MemoryGoal(Transform p, Vector3 pos, string text)
    {
        var g = Group("MemoryGoal", p);
        g.position = pos;
        Ball(g, "MemoryOrb", new Vector3(0, 1.6f, 0), Vector3.one * 1.2f, Mat("MemoryGold", new Color(1f, 0.72f, 0.3f), 4f, 0.8f));
        Cyl(g, "Pedestal", new Vector3(0, 0.4f, 0), new Vector3(1.6f, 0.4f, 1.6f), Mat("Basalt", new Color(0.22f, 0.21f, 0.2f)));
        Light(g, new Vector3(0, 1.8f, 0), new Color(1f, 0.75f, 0.4f), 6f, 10f);
        Label(p, text, pos + Vector3.up * 4f, 9, new Color(1f, 0.85f, 0.5f));
    }

    static void DustCloud(Transform p, Vector3 c, int n, float spread, int seed)
    {
        var g = Group("DustOfForgetting (placeholder)", p);
        var rnd = new System.Random(seed);
        var m = Mat("Dust", new Color(0.62f, 0.64f, 0.68f), 0.15f, 0.05f);
        for (int i = 0; i < n; i++)
        {
            float s = 0.8f + (float)rnd.NextDouble() * 1.6f;
            var o = new Vector3(((float)rnd.NextDouble() - 0.5f) * spread, 0.6f + (float)rnd.NextDouble() * spread * 0.4f, ((float)rnd.NextDouble() - 0.5f) * spread);
            var b = Ball(g, "Blob", c + o, Vector3.one * s, m);
            Object.DestroyImmediate(b.GetComponent<Collider>());
        }
    }

    static void Tree(Transform p, Vector3 pos, Material canopy, Material fruit, float h, int seed)
    {
        var g = Group("Tree", p); g.position = pos;
        Cyl(g, "Trunk", new Vector3(0, h * 0.3f, 0), new Vector3(0.35f, h * 0.3f, 0.35f), Mat("Bark", new Color(0.36f, 0.25f, 0.17f)));
        var rnd = new System.Random(seed);
        for (int i = 0; i < 4; i++)
        {
            var o = new Vector3(((float)rnd.NextDouble() - 0.5f) * 1.6f, h * 0.65f + (float)rnd.NextDouble() * 0.8f, ((float)rnd.NextDouble() - 0.5f) * 1.6f);
            Ball(g, "Canopy", o, Vector3.one * (1.8f + (float)rnd.NextDouble()), canopy);
        }
        if (fruit != null)
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Ball(g, "Fruit", new Vector3(Mathf.Cos(a) * 1.3f, h * 0.55f + (i % 2) * 0.7f, Mathf.Sin(a) * 1.3f), Vector3.one * 0.25f, fruit);
            }
    }

    static UnityEngine.SceneManagement.Scene NewWorld(string file, Color sun, Vector3 sunRot, Color ambient, Color fog, float fogDensity, Vector3 cam, Vector3 lookAt)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        camPos = cam;
        var lg = new GameObject("Sun"); var l = lg.AddComponent<Light>();
        l.type = LightType.Directional; l.color = sun; l.intensity = 1.4f; l.shadows = LightShadows.Soft;
        lg.transform.rotation = Quaternion.Euler(sunRot);
        RenderSettings.sun = l;
        RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fog; RenderSettings.fogDensity = fogDensity;
        var cg = new GameObject("Main Camera"); cg.tag = "MainCamera";
        var c = cg.AddComponent<Camera>(); c.fieldOfView = 50; c.farClipPlane = 400;
        cg.AddComponent<AudioListener>();
        cg.transform.position = cam; cg.transform.LookAt(lookAt);
        return scene;
    }

    static void Shot(string file)
    {
        Shader.SetGlobalFloat("_MemGrey", 0f);
        var cam = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
        const int W = 1920, H = 1080;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        File.WriteAllBytes(Snap + file + ".png", tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
        Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
    }

    static void FitHeight(GameObject g, float h)
    {
        var rs = g.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        if (b.size.y < Mathf.Max(b.size.x, b.size.z) * 0.8f) { g.transform.rotation = Quaternion.Euler(-90, 0, 0) ; b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); }
        if (b.size.y > 0.01f) g.transform.localScale *= h / b.size.y;
        b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        g.transform.position += Vector3.up * (0f - b.min.y);
    }

    // ---------------- Showcase (all actors in one scene) ----------------
    static void BuildShowcase()
    {
        string dst = Scenes + "06_Phase01_Showcase.unity";
        AssetDatabase.DeleteAsset(dst);
        AssetDatabase.CopyAsset(Scenes + "01_Courtyard.unity", dst);
        var scene = EditorSceneManager.OpenScene(dst, OpenSceneMode.Single);
        camPos = new Vector3(0, 1.5f, -7.7f);

        // try the warm "memory restored" look
        var moodType = System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } }).FirstOrDefault(t => t.Name == "CourtyardMood");
        if (moodType != null)
        {
            var mood = Object.FindAnyObjectByType(moodType);
            var f = moodType.GetField("memoryRestored");
            if (mood != null && f != null)
            {
                f.SetValue(mood, 1f);
                foreach (var mn in new[] { "Apply", "ApplyMood", "OnValidate" })
                {
                    var mi = moodType.GetMethod(mn, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                    if (mi != null && mi.GetParameters().Length == 0) { try { mi.Invoke(mood, null); } catch { } break; }
                }
            }
        }

        foreach (var n in new[] { "Siraj_Human (16y, 1.75m)", "Teta (1.56m, cane)" })
        { var g = GameObject.Find(n); if (g) g.SetActive(false); }

        var root = Group("PHASE01_ACTORS");
        const float z = -4.2f;
        // 1. Hakawati (placeholder from primitives; real model in Phase 02)
        var hk = Group("Hakawati (narrator, placeholder)", root); hk.position = new Vector3(-2.4f, 0, z);
        Cyl(hk, "Sirwal", new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.45f, 0.45f), Mat("Sirwal", new Color(0.18f, 0.2f, 0.28f)));
        Cyl(hk, "Vest", new Vector3(0, 1.15f, 0), new Vector3(0.5f, 0.3f, 0.42f), Mat("HakVest", new Color(0.35f, 0.12f, 0.12f)));
        Cyl(hk, "Sash", new Vector3(0, 0.88f, 0), new Vector3(0.52f, 0.06f, 0.44f), Mat("Brocade", new Color(0.8f, 0.6f, 0.2f), 0.2f, 0.6f));
        Ball(hk, "Head", new Vector3(0, 1.58f, 0), Vector3.one * 0.28f, Mat("Skin", new Color(0.85f, 0.64f, 0.5f)));
        Ball(hk, "Beard", new Vector3(0, 1.48f, -0.1f), new Vector3(0.24f, 0.22f, 0.14f), Mat("Beard", new Color(0.93f, 0.93f, 0.9f)));
        Cyl(hk, "Tarboush", new Vector3(0, 1.76f, 0), new Vector3(0.22f, 0.09f, 0.22f), Mat("Tarboush", new Color(0.7f, 0.08f, 0.08f)));
        Box(hk, "StoryBook", new Vector3(0.25f, 1.1f, -0.3f), new Vector3(0.26f, 0.34f, 0.06f), Mat("Leather", new Color(0.42f, 0.12f, 0.1f)));
        hk.rotation = Quaternion.Euler(0, 180, 0);

        // 2. Teta (3D shape from Hunyuan3D, clay until textured)
        var tetaFbx = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Meshes/Characters/Human/Teta_ShapeTemp.fbx");
        if (tetaFbx)
        {
            var t = (GameObject)PrefabUtility.InstantiatePrefab(tetaFbx); t.name = "Teta (grandmother)";
            t.transform.SetParent(root, true); t.transform.position = new Vector3(-1.2f, 0, z); t.transform.rotation = Quaternion.Euler(0, 180, 0);
            foreach (var r in t.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Mat("TetaClay", new Color(0.74f, 0.66f, 0.62f));
            FitHeight(t, 1.56f);
        }
        // 3. Siraj human (rigged, idle animation)
        var sirajFbx = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Meshes/Characters/Human/Siraj_Rigged.fbx");
        if (sirajFbx)
        {
            var s = (GameObject)PrefabUtility.InstantiatePrefab(sirajFbx); s.name = "Siraj (16, human - intro)";
            s.transform.SetParent(root, true); s.transform.position = new Vector3(0f, 0, z); s.transform.rotation = Quaternion.Euler(0, 180, 0);
            var guid = AssetDatabase.FindAssets("MAT_SirajHuman t:Material").FirstOrDefault();
            if (guid != null) { var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)); foreach (var r in s.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m; }
            var an = s.GetComponent<Animator>() ?? s.AddComponent<Animator>();
            an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Root + "Animations/Siraj_Human.controller");
            an.applyRootMotion = false;
            FitHeight(s, 1.72f);
        }
        // 4. Siraj flame (the playable hero) - reuse the courtyard instance if present
        var flame = GameObject.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .FirstOrDefault(t => t.name.StartsWith("Siraj_Flame") && PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject));
        if (flame) { flame.position = new Vector3(1.2f, 0, z); flame.rotation = Quaternion.Euler(0, 180, 0); flame.name = "Siraj_Flame (PLAYER)"; }
        else SirajFlame(root, new Vector3(1.2f, 0, z), 180);
        // 5. Dust of Forgetting (enemy force)
        DustCloud(root, new Vector3(2.6f, 0, z - 0.3f), 9, 1.4f, 7); root.Find("DustOfForgetting (placeholder)").localScale = Vector3.one * 0.35f; root.Find("DustOfForgetting (placeholder)").position = new Vector3(2.4f, 0, z);
        Light(root, new Vector3(-1f, 2.8f, z - 2.5f), new Color(1f, 0.9f, 0.78f), 35f, 10f); Light(root, new Vector3(1.5f, 2.2f, z - 2f), new Color(1f, 0.85f, 0.7f), 20f, 8f);

        var lab = Group("PHASE01_LABELS", root);
        Color w = new Color(1f, 0.95f, 0.85f);
        Label(lab, "Hakawati\n(narrator)", new Vector3(-2.4f, 2.25f, z), 1.1f, w);
        Label(lab, "Teta\n(grandmother)", new Vector3(-1.2f, 2.05f, z), 1.1f, w);
        Label(lab, "Siraj (16)\nintro only", new Vector3(0f, 2.2f, z), 1.1f, w);
        Label(lab, "Siraj Flame\nPLAYER", new Vector3(1.2f, 1.1f, z), 1.1f, new Color(1f, 0.75f, 0.35f));
        Label(lab, "Dust of\nForgetting", new Vector3(2.4f, 1.5f, z), 1.1f, new Color(0.8f, 0.85f, 0.95f));

        var cam = GameObject.FindWithTag("MainCamera");
        if (cam == null) { cam = new GameObject("Main Camera"); cam.tag = "MainCamera"; cam.AddComponent<Camera>(); }
        cam.transform.position = camPos; cam.transform.LookAt(new Vector3(0, 1.0f, z));
        cam.GetComponent<Camera>().fieldOfView = 55;
        EditorSceneManager.SaveScene(scene);
        cam.transform.position = new Vector3(5.5f, 7.5f, -9f); cam.transform.LookAt(new Vector3(0, 0.5f, 0));
        Shot("P01_Showcase_Overview");
        cam.transform.position = camPos; cam.transform.LookAt(new Vector3(0, 1.0f, z));
        EditorSceneManager.SaveScene(scene);
        var copy = Object.Instantiate(GameObject.Find("PHASE01_ACTORS")); copy.name = "PHASE01_ACTORS";
        var s2 = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(copy, s2);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(s2);
        EditorSceneManager.CloseScene(scene, true);
        foreach (var pl in copy.GetComponentsInChildren<Light>()) if (pl.transform.parent == copy.transform) Object.DestroyImmediate(pl.gameObject);
        copy.transform.position = new Vector3(0, 0, -z); SirajFlame(copy.transform, new Vector3(1.2f, 0, 0), 180); var dd = copy.transform.Find("DustOfForgetting (placeholder)"); if (dd) dd.position = new Vector3(1.69f, 0, 1.58f);
        var sun = new GameObject("KeyLight").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.3f; sun.color = new Color(1f, 0.93f, 0.82f); sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(30, 160, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.5f, 0.46f, 0.42f); RenderSettings.skybox = null;
        Cyl(null, "Stage", new Vector3(0, -0.05f, 0), new Vector3(8f, 0.05f, 4f), Mat("StageFloor", new Color(0.78f, 0.7f, 0.58f)));
        var c2 = new GameObject("Main Camera"); c2.tag = "MainCamera"; var cc = c2.AddComponent<Camera>(); cc.clearFlags = CameraClearFlags.SolidColor; cc.backgroundColor = new Color(0.16f, 0.12f, 0.1f); cc.fieldOfView = 40;
        c2.transform.position = new Vector3(0, 1.4f, -6.2f); c2.transform.LookAt(new Vector3(0, 0.9f, 0));
        EditorSceneManager.SaveScene(s2, Scenes + "07_Phase01_CharacterLineup.unity");
        Shot("P01_Showcase_Actors");
    }

    // ---------------- World 1: Ghouta orchards ----------------
    static void BuildGhouta()
    {
        var scene = NewWorld("10_World1_Ghouta", new Color(1f, 0.86f, 0.62f), new Vector3(38, 35, 0), new Color(0.45f, 0.42f, 0.36f),
            new Color(0.95f, 0.83f, 0.62f), 0.006f, new Vector3(-26, 24, -10), new Vector3(0, 0, 32));
        var r = Group("WORLD1_GHOUTA");
        Box(r, "Ground", new Vector3(0, -0.1f, 35), new Vector3(50, 0.2f, 95), Mat("Grass", new Color(0.42f, 0.55f, 0.26f)));
        Box(r, "DirtPath", new Vector3(0, 0.01f, 35), new Vector3(3.2f, 0.05f, 75), Mat("Dirt", new Color(0.62f, 0.48f, 0.32f)));
        var canopy = Mat("LeavesApricot", new Color(0.32f, 0.5f, 0.2f));
        var apricot = Mat("Apricot", new Color(1f, 0.55f, 0.15f), 0.3f, 0.5f);
        int seed = 1;
        for (float zz = 8; zz <= 62; zz += 9)
            foreach (float x in new[] { -11f, -6f, 8f, 13f }) Tree(r, new Vector3(x + (seed % 3) * 0.7f, 0, zz + (seed % 2) * 2f), canopy, apricot, 4.5f, seed++);
        // giant scale: Siraj is a small flame, so grass blades are huge
        var grass = Mat("GrassBlade", new Color(0.36f, 0.6f, 0.22f));
        for (int i = 0; i < 40; i++) Box(r, "GiantGrassBlade", new Vector3(-3.5f - (i % 5), 0.9f, 4 + i * 1.6f), new Vector3(0.15f, 1.8f + (i % 3) * 0.5f, 0.4f), grass, i * 23);
        // irrigation channel + water gate puzzle
        Box(r, "IrrigationChannel_Water", new Vector3(3.5f, 0.02f, 32), new Vector3(1.2f, 0.12f, 50), Mat("Water", new Color(0.25f, 0.55f, 0.75f), 0.4f, 0.95f));
        Box(r, "WaterGate (puzzle)", new Vector3(3.5f, 0.8f, 18), new Vector3(1.8f, 1.6f, 0.3f), Mat("Wood", new Color(0.5f, 0.33f, 0.18f)));
        for (int i = 0; i < 6; i++) Ball(r, "SeedSprout", new Vector3(5.2f, 0.25f, 22 + i * 3), new Vector3(0.4f, 0.5f, 0.4f), Mat("Sprout", new Color(0.5f, 0.8f, 0.3f), 0.3f));
        // jump platforms (crates / baskets)
        for (int i = 0; i < 5; i++) Box(r, "Basket_Platform", new Vector3(-1.5f + (i % 2) * 3f, 0.4f + i * 0.5f, 38 + i * 2.5f), new Vector3(1.6f, 0.8f, 1.6f), Mat("Wicker", new Color(0.75f, 0.58f, 0.32f)));
        DustCloud(r, new Vector3(0, 0, 52), 14, 6f, 11);
        // start: root entrance from the lemon tree
        Box(r, "RootEntrance_Start", new Vector3(0, 1.2f, -1.5f), new Vector3(3f, 2.4f, 0.5f), Mat("RootGlow", new Color(1f, 0.7f, 0.35f), 2f));
        SirajFlame(r, new Vector3(0, 0, 2), 0);
        // goal: apricot jam memory
        Cyl(r, "CopperJamPot", new Vector3(0, 0.7f, 66), new Vector3(1.6f, 0.6f, 1.6f), Mat("Copper", new Color(0.78f, 0.42f, 0.22f), 0.1f, 0.75f));
        MemoryGoal(r, new Vector3(0, 0, 70), "MEMORY 1: Apricot jam");
        Label(r, "WORLD 1 - GHOUTA ORCHARDS", new Vector3(0, 9, 30), 22, Color.white);
        Label(r, "START", new Vector3(0, 4.5f, -1.5f), 10, Color.white);
        Label(r, "Water gate puzzle\n(apricot-seed gadget)", new Vector3(3.5f, 4f, 18), 9, Color.white);
        Label(r, "Jump on baskets", new Vector3(0, 6f, 42), 9, Color.white);
        Label(r, "Dust chase", new Vector3(0, 6f, 52), 9, new Color(0.85f, 0.9f, 1f));
        EditorSceneManager.SaveScene(scene, Scenes + "10_World1_Ghouta.unity");
        Shot("P01_World1_Ghouta");
    }

    // ---------------- World 2: Barada river ----------------
    static void BuildBarada()
    {
        var scene = NewWorld("20_World2_Barada", new Color(0.92f, 0.95f, 1f), new Vector3(45, -30, 0), new Color(0.4f, 0.45f, 0.5f),
            new Color(0.7f, 0.8f, 0.88f), 0.006f, new Vector3(22, 24, -12), new Vector3(0, 0, 38));
        var r = Group("WORLD2_BARADA");
        Box(r, "RiverBed", new Vector3(0, -0.8f, 40), new Vector3(8, 0.2f, 95), Mat("RiverBed", new Color(0.3f, 0.32f, 0.3f)));
        Box(r, "Barada_Water", new Vector3(0, -0.35f, 40), new Vector3(8, 0.1f, 95), Mat("RiverWater", new Color(0.2f, 0.5f, 0.7f), 0.35f, 0.95f));
        var bank = Mat("Bank", new Color(0.55f, 0.5f, 0.38f));
        Box(r, "Bank_L", new Vector3(-8, 0, 40), new Vector3(8, 0.6f, 95), bank);
        Box(r, "Bank_R", new Vector3(8, 0, 40), new Vector3(8, 0.6f, 95), bank);
        var cliff = Mat("Sandstone", new Color(0.78f, 0.66f, 0.48f));
        for (int i = 0; i < 9; i++)
        {
            Box(r, "Cliff_L", new Vector3(-14, 5 + (i % 3), 4 + i * 10), new Vector3(5, 10 + (i % 3) * 2, 10), cliff);
            Box(r, "Cliff_R", new Vector3(14, 5 + ((i + 1) % 3), 4 + i * 10), new Vector3(5, 10 + ((i + 1) % 3) * 2, 10), cliff);
        }
        // Ain al-Fijeh spring arch at the start
        var stone = Mat("Limestone", new Color(0.85f, 0.8f, 0.7f));
        Box(r, "FijehArch_PillarL", new Vector3(-3, 2, -3), new Vector3(1, 4, 1), stone);
        Box(r, "FijehArch_PillarR", new Vector3(3, 2, -3), new Vector3(1, 4, 1), stone);
        Box(r, "FijehArch_Lintel", new Vector3(0, 4.3f, -3), new Vector3(7, 0.8f, 1.2f), stone);
        Box(r, "SpringPool_Glow", new Vector3(0, -0.2f, -4.5f), new Vector3(5, 0.2f, 3), Mat("SpringGlow", new Color(0.45f, 0.85f, 1f), 2f, 0.95f));
        SirajFlame(r, new Vector3(5, 0.3f, 2), 0);
        Cyl(r, "GlassLantern_Gadget", new Vector3(6, 0.9f, 8), new Vector3(0.5f, 0.45f, 0.5f), Mat("LanternGlass", new Color(1f, 0.85f, 0.45f), 3f, 0.9f));
        Light(r, new Vector3(6, 1.2f, 8), new Color(1f, 0.8f, 0.45f), 4f, 7f);
        var rock = Mat("WetStone", new Color(0.42f, 0.43f, 0.42f), 0, 0.7f);
        for (int i = 0; i < 7; i++) Cyl(r, "SteppingStone", new Vector3((i % 2 == 0 ? -2f : 2f), -0.2f, 12 + i * 3f), new Vector3(1.6f, 0.25f, 1.6f), rock);
        var shell = Mat("WalnutShell", new Color(0.45f, 0.3f, 0.17f));
        for (int i = 0; i < 4; i++) Ball(r, "WalnutShell_Boat", new Vector3(Mathf.Sin(i) * 2f, -0.2f, 36 + i * 4f), new Vector3(1.8f, 0.6f, 2.4f), shell);
        var moss = Mat("Moss", new Color(0.2f, 0.42f, 0.2f));
        Box(r, "MossBlock_Branch", new Vector3(0, 0.3f, 56), new Vector3(8, 1.4f, 2.5f), moss);
        DustCloud(r, new Vector3(-1, 0.3f, 64), 10, 5f, 21);
        // goal: family picnic at al-Rabweh
        Box(r, "PicnicRug", new Vector3(8, 0.32f, 76), new Vector3(4, 0.04f, 3), Mat("Rug", new Color(0.7f, 0.15f, 0.12f)));
        Cyl(r, "Samovar", new Vector3(8.5f, 0.9f, 76), new Vector3(0.5f, 0.6f, 0.5f), Mat("Brass", new Color(0.85f, 0.65f, 0.3f), 0.1f, 0.8f));
        Tree(r, new Vector3(11, 0.3f, 79), Mat("Willow", new Color(0.35f, 0.55f, 0.3f)), null, 5f, 77);
        MemoryGoal(r, new Vector3(6, 0.3f, 80), "MEMORY 2: Picnic at al-Rabweh");
        Label(r, "WORLD 2 - BARADA RIVER", new Vector3(0, 12, 35), 22, Color.white);
        Label(r, "Ain al-Fijeh spring (START)", new Vector3(0, 6.5f, -3), 9, Color.white);
        Label(r, "Glass lantern gadget", new Vector3(6, 3f, 8), 8, Color.white);
        Label(r, "Stepping stones", new Vector3(0, 3.5f, 20), 8, Color.white);
        Label(r, "Ride walnut shells", new Vector3(0, 3.5f, 42), 8, Color.white);
        Label(r, "Moss blocks the branch", new Vector3(0, 4f, 56), 8, Color.white);
        EditorSceneManager.SaveScene(scene, Scenes + "20_World2_Barada.unity");
        Shot("P01_World2_Barada");
    }

    // ---------------- World 3: Old Damascus ----------------
    static void BuildOldDamascus()
    {
        var scene = NewWorld("30_World3_OldDamascus", new Color(0.55f, 0.6f, 0.9f), new Vector3(25, 160, 0), new Color(0.22f, 0.22f, 0.32f),
            new Color(0.25f, 0.25f, 0.38f), 0.008f, new Vector3(-20, 22, -10), new Vector3(0, 3, 42));
        var r = Group("WORLD3_OLD_DAMASCUS");
        Box(r, "BasaltStreet", new Vector3(0, -0.1f, 40), new Vector3(9, 0.2f, 100), Mat("BasaltFloor", new Color(0.25f, 0.24f, 0.24f), 0, 0.5f));
        var wall = Mat("Plaster", new Color(0.78f, 0.7f, 0.58f));
        var ablaq = Mat("AblaqDark", new Color(0.2f, 0.2f, 0.22f));
        for (int i = 0; i < 10; i++)
        {
            float h = 7 + (i % 3) * 1.5f;
            Box(r, "AlleyWall_L", new Vector3(-3.5f, h / 2, 3 + i * 5), new Vector3(2, h, 5), wall);
            Box(r, "AlleyWall_R", new Vector3(3.5f, h / 2, 3 + i * 5), new Vector3(2, h, 5), wall);
            Box(r, "AblaqBand", new Vector3(-2.45f, 1.2f, 3 + i * 5), new Vector3(0.1f, 0.4f, 5), ablaq);
            if (i % 2 == 0) Light(r, new Vector3(-2.3f, 3.2f, 3 + i * 5), new Color(1f, 0.7f, 0.4f), 3f, 7f);
        }
        Box(r, "Sabat_Bridge1", new Vector3(0, 5.5f, 15), new Vector3(5, 2, 3), wall);
        Box(r, "Sabat_Bridge2", new Vector3(0, 6f, 35), new Vector3(5, 2, 3), wall);
        SirajFlame(r, new Vector3(0, 0, 1), 0);
        // shadow-play screen puzzle
        Box(r, "ShadowScreen (puzzle)", new Vector3(-2.4f, 3, 24), new Vector3(0.1f, 3.5f, 5), Mat("ShadowScreen", new Color(1f, 0.92f, 0.75f), 1.5f));
        Box(r, "Gap_Pit", new Vector3(0, -0.15f, 26), new Vector3(4.8f, 0.25f, 3), Mat("Pit", new Color(0.02f, 0.02f, 0.03f)));
        // Al-Nawfara cafe
        Box(r, "NawfaraCafe", new Vector3(8, 3, 46), new Vector3(8, 6, 10), Mat("CafeWall", new Color(0.7f, 0.6f, 0.45f)));
        Box(r, "CafeDoor_Glow", new Vector3(3.95f, 1.4f, 46), new Vector3(0.1f, 2.6f, 1.8f), Mat("DoorGlow", new Color(1f, 0.65f, 0.3f), 3f));
        Box(r, "HakawatiChair", new Vector3(2.5f, 1f, 48), new Vector3(0.9f, 2f, 0.9f), Mat("Wood", new Color(0.5f, 0.33f, 0.18f)));
        // climb to the Umayyad Mosque
        var step = Mat("Limestone", new Color(0.85f, 0.8f, 0.7f));
        for (int i = 0; i < 8; i++) Box(r, "ClimbStep", new Vector3((i % 2 == 0 ? -1f : 1f), 0.4f + i * 0.55f, 54 + i * 2.2f), new Vector3(2.5f, 0.8f, 2f), step);
        DustCloud(r, new Vector3(0, 1, 60), 12, 6f, 31);
        var m = Group("UmayyadMosque", r); m.position = new Vector3(0, 0, 80);
        Box(m, "Courtyard", new Vector3(0, 4.2f, 0), new Vector3(30, 0.6f, 20), step);
        Cyl(m, "Drum", new Vector3(0, 7.5f, 4), new Vector3(7, 3, 7), step);
        Ball(m, "Dome_Nasr", new Vector3(0, 10.5f, 4), new Vector3(8, 7, 8), Mat("Dome", new Color(0.55f, 0.6f, 0.62f), 0, 0.6f));
        Cyl(m, "Minaret_Bride", new Vector3(-12, 14, -6), new Vector3(2, 10, 2), step);
        Cyl(m, "Minaret_Jesus", new Vector3(12, 14, -6), new Vector3(2, 10, 2), step);
        Box(m, "BaradaMosaic_Goal", new Vector3(0, 7.5f, -2.6f), new Vector3(10, 4, 0.2f), Mat("Mosaic", new Color(0.3f, 0.65f, 0.35f), 1.2f, 0.8f));
        MemoryGoal(r, new Vector3(0, 4.5f, 72), "MEMORY 3: The hakawati evening");
        Label(r, "WORLD 3 - OLD DAMASCUS", new Vector3(0, 16, 40), 22, Color.white);
        Label(r, "Shadow screen: shadows become bridges", new Vector3(0, 6.5f, 24), 8, Color.white);
        Label(r, "Al-Nawfara cafe (hakawati twist)", new Vector3(8, 8f, 46), 8, new Color(1f, 0.85f, 0.5f));
        Label(r, "Forgetting storm climb", new Vector3(0, 8f, 60), 8, new Color(0.85f, 0.9f, 1f));
        Label(r, "Umayyad Mosque - Barada mosaic", new Vector3(0, 22f, 80), 10, new Color(1f, 0.85f, 0.5f));
        EditorSceneManager.SaveScene(scene, Scenes + "30_World3_OldDamascus.unity");
        Shot("P01_World3_OldDamascus");
    }
}



