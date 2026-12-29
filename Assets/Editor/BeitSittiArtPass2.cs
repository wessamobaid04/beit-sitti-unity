// بيت ستّي — المرحلة الفنية 2: طقم Blender الشامي (قوس الصنج، مشربيات، باب مسمّر، بحرة، سراج، ليمونة، ياسمين)
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeitSitti;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BeitSittiArtPass2
{
    const string Root = "Assets/BeitSitti";
    const string Kit = Root + "/Meshes/Kit";

    static Material Get(string n) => AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/{n}.mat");

    static Material Clone(string src, string name, Color tint, float smooth = -1, float metallic = 0, bool twoSided = false, Color? emission = null)
    {
        string path = $"{Root}/Materials/{name}.mat";
        AssetDatabase.DeleteAsset(path);
        Material m = src != null && Get(src) != null ? new Material(Get(src)) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name = name;
        m.SetColor("_BaseColor", tint);
        if (smooth >= 0) { m.SetFloat("_Smoothness", smooth); if (m.GetTexture("_MetallicGlossMap") == null) m.SetFloat("_Smoothness", smooth); }
        m.SetFloat("_Metallic", metallic);
        if (twoSided) { m.SetFloat("_Cull", 0); m.doubleSidedGI = true; }
        if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Dictionary<string, Material> BuildMaterials()
    {
        var d = new Dictionary<string, Material>();
        d["Kit_Limestone"] = Clone("PBR_marble_01", "Kit_Limestone", new Color(0.95f, 0.88f, 0.76f), 0.25f);
        d["Kit_Basalt"] = Clone("PBR_marble_01", "Kit_Basalt", new Color(0.20f, 0.19f, 0.18f), 0.4f);
        d["Kit_Ochre"] = Clone("PBR_marble_01", "Kit_Ochre", new Color(0.86f, 0.64f, 0.40f), 0.3f);
        d["Kit_Terracotta"] = Clone(null, "Kit_Terracotta", new Color(0.62f, 0.27f, 0.18f), 0.3f);
        d["Kit_Wood"] = Get("PBR_wood_planks");
        d["Kit_WoodDark"] = Get("PBR_oak_wood_planks");
        d["Kit_Iron"] = Clone(null, "Kit_Iron", new Color(0.12f, 0.11f, 0.10f), 0.45f, 0.7f);
        d["Kit_Brass"] = Clone(null, "Kit_Brass", new Color(0.85f, 0.62f, 0.28f), 0.72f, 1f);
        d["Kit_Marble"] = Get("PBR_marble_01");
        d["Kit_FountainTile"] = Get("PBR_Fountain_Tiles");
        d["Kit_Bark"] = Clone("PBR_oak_wood_planks", "Kit_Bark", new Color(0.55f, 0.42f, 0.32f), 0.1f);
        // ورق بستايل الأفلام: لون أفتح + توهّج أخضر خفيف (بيقلّد الضو العابر من الورق)
        d["Kit_LemonLeaf"] = Clone(null, "Kit_LemonLeaf", new Color(0.30f, 0.58f, 0.20f), 0.45f, 0, true, new Color(0.04f, 0.09f, 0.02f));
        d["Kit_LemonCanopy"] = Clone(null, "Kit_LemonCanopy", new Color(0.22f, 0.46f, 0.15f), 0.15f, 0, false, new Color(0.03f, 0.07f, 0.015f));
        d["Kit_Lemon"] = Clone(null, "Kit_Lemon", new Color(1f, 0.80f, 0.14f), 0.55f, 0, false, new Color(0.18f, 0.12f, 0f));
        d["Kit_JasmineStem"] = Clone(null, "Kit_JasmineStem", new Color(0.30f, 0.25f, 0.15f), 0.15f);
        d["Kit_JasmineLeaf"] = Clone(null, "Kit_JasmineLeaf", new Color(0.28f, 0.55f, 0.20f), 0.4f, 0, true, new Color(0.04f, 0.08f, 0.02f));
        d["Kit_JasmineFlower"] = Clone(null, "Kit_JasmineFlower", new Color(0.98f, 0.97f, 0.93f), 0.3f, 0, true, new Color(0.22f, 0.21f, 0.19f));
        return d;
    }

    static GameObject Import(string name, Dictionary<string, Material> mats)
    {
        string path = $"{Kit}/{name}.fbx";
        if (Imported.Add(name)) Reimport(path, mats);
        var prefab0 = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var go0 = (GameObject)PrefabUtility.InstantiatePrefab(prefab0);
        foreach (var r in go0.GetComponentsInChildren<MeshRenderer>())
            if (r.GetComponent<MeshCollider>() == null && !r.name.Contains("Leaves") && !r.name.Contains("Flowers") && !r.name.Contains("Canopy"))
                r.gameObject.AddComponent<MeshCollider>();
        return go0;
    }

    static readonly HashSet<string> Imported = new HashSet<string>();

    // إعادة الاستيراد مرة وحدة بس لكل موديل (إعادة الاستيراد بعد ما نحط نسخ بالمشهد بتخرّبها)
    static void Reimport(string path, Dictionary<string, Material> mats)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(path);
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        imp.importCameras = false; imp.importLights = false; imp.importAnimation = false;
        imp.isReadable = false; imp.meshCompression = ModelImporterMeshCompression.Off;
        foreach (var kv in mats)
            if (kv.Value) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
        imp.SaveAndReimport();
    }

    static Bounds B(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    static Transform Child(GameObject go, string startsWith) =>
        go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith(startsWith));

    // يخلّي الوجه الأمامي (الولد المعيّن) يطلّع باتجاه معيّن
    static void Face(GameObject go, string frontChild, Vector3 dir)
    {
        var c = Child(go, frontChild); if (c == null) return;
        var r = c.GetComponent<Renderer>();
        Vector3 v = (r ? r.bounds.center : c.position) - B(go).center; v.y = 0;
        if (v.sqrMagnitude < 1e-6) return;
        float ang = Vector3.SignedAngle(v.normalized, dir, Vector3.up);
        go.transform.Rotate(0, Mathf.Round(ang / 90f) * 90f, 0, Space.World);
    }

    static void Hide(params string[] names)
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (names.Any(n => t.name.StartsWith(n))) Object.DestroyImmediate(t.gameObject);
    }

    static void SetBase(GameObject go, Vector3 basePos)
    {
        var b = B(go);
        go.transform.position += new Vector3(basePos.x - b.center.x, basePos.y - b.min.y, basePos.z - b.center.z);
    }

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene($"{Root}/Scenes/01_Courtyard.unity", OpenSceneMode.Single);
        var mats = BuildMaterials();
        var old = GameObject.Find("KIT (Blender)"); if (old) Object.DestroyImmediate(old);
        var kit = new GameObject("KIT (Blender)").transform;
        var mood = Object.FindFirstObjectByType<CourtyardMood>();
        var memOnly = new List<GameObject>(mood.memoryOnly.Where(g => g));
        var presOnly = new List<GameObject>(mood.presentOnly.Where(g => g));

        // ── قوس الليوان ──
        var arch = Import("Kit_IwanArch", mats); arch.transform.SetParent(kit, true);
        var ab = B(arch);
        if (ab.size.x < ab.size.z) arch.transform.Rotate(0, 90, 0, Space.World);   // عرض القوس لازم يكون على X
        var ros = Child(arch, "Spandrel_Rosette");
        if (ros && ros.GetComponent<Renderer>().bounds.center.z > B(arch).center.z) arch.transform.Rotate(0, 180, 0, Space.World); // الوردات لقدّام (للحوش)
        ab = B(arch);
        Debug.Log($"[BeitSitti] arch size {ab.size}");
        arch.transform.position += new Vector3(0 - ab.center.x, 0 - ab.min.y, 8.3f - ab.center.z);

        // ── المشربيات مكان الشبابيك الخشب ──
        var winNames = new[] { "Win_W_", "Win_E_", "Win_S_", "Facade_Win_", "Window_Ground_E" };
        var wins = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(r => winNames.Any(n => r.name.StartsWith(n))).ToList();
        int wi = 0;
        foreach (var w in wins)
        {
            var wb = w.bounds;
            bool thinX = wb.size.x < wb.size.z;
            float width = thinX ? wb.size.z : wb.size.x, height = wb.size.y;
            var m = Import("Kit_Mashrabiya", mats); m.name = "Mashrabiya_" + (wi++); m.transform.SetParent(kit, true);
            var mb = B(m);
            bool mThinX = mb.size.x < mb.size.z;
            if (mThinX != thinX) m.transform.Rotate(0, 90, 0, Space.World);
            mb = B(m);
            float sw = width / (thinX ? mb.size.z : mb.size.x), sh = height / mb.size.y;
            m.transform.localScale = Vector3.Scale(m.transform.localScale, new Vector3(sw, sh, sw));
            // نطلّعها شوي لبرّا الحيط باتجاه الحوش
            Vector3 inward = thinX ? new Vector3(-Mathf.Sign(wb.center.x), 0, 0) : new Vector3(0, 0, -Mathf.Sign(wb.center.z));
            SetBase(m, new Vector3(wb.center.x, wb.min.y, wb.center.z) + inward * 0.06f);
            Debug.Log($"[BeitSitti] {m.name} from {w.name} wb={wb.center} -> {B(m).center} size {B(m).size}");
            Object.DestroyImmediate(w.gameObject);
        }

        // ── باب البيت ──
        var oldDoor = GameObject.Find("StreetDoor (باب البيت — الدقّة)");
        Vector3 doorBase = oldDoor ? new Vector3(oldDoor.transform.position.x, 0, oldDoor.transform.position.z) : new Vector3(4f, 0, -11.2f);
        if (oldDoor) Object.DestroyImmediate(oldDoor);
        var door = Import("Kit_StreetDoor", mats); door.name = "StreetDoor (باب البيت — الدقّة)"; door.transform.SetParent(kit, true);
        Face(door, "Studs", Vector3.back);
        SetBase(door, doorBase);

        // ── البحرة ──
        Hide("Basin_Wall_", "Basin_Rim_", "Jet_Column", "Jet_Bowl");
        var fountainRoot = GameObject.Find("Fountain (البحرة)").transform;
        var f = Import("Kit_Fountain", mats); f.transform.SetParent(fountainRoot, true);
        SetBase(f, fountainRoot.position);
        var bowlWater = GameObject.Find("BowlWater (memory)");
        if (bowlWater) { bowlWater.transform.position = fountainRoot.position + Vector3.up * 0.915f; bowlWater.transform.localScale = new Vector3(0.78f, 0.004f, 0.78f); }
        var water = GameObject.Find("Water (memory)");
        if (water) water.transform.localScale = new Vector3(2.75f, 0.01f, 2.75f);

        // ── السراج ──
        var lampRoot = GameObject.Find("OilLamp (السراج)").transform;
        Hide("Lamp_Base", "Lamp_Body");
        var lamp = Import("Kit_OilLamp", mats); lamp.transform.SetParent(lampRoot, true);
        lamp.transform.localScale *= 1.5f;
        SetBase(lamp, lampRoot.position);
        var spout = Child(lamp, "Lamp_Spout");
        var flame = lampRoot.Find("Lamp_Flame");
        if (spout && flame)
        {
            // رأس البزبوز = أبعد نقطة بالشبكة عن مركز البطن
            var body = Child(lamp, "Lamp_Body").GetComponent<Renderer>().bounds.center;
            var mf = spout.GetComponent<MeshFilter>(); Vector3 tip = spout.position; float best = -1;
            foreach (var v in mf.sharedMesh.vertices)
            {
                var wv = spout.TransformPoint(v); var dv = wv - body; dv.y = 0;
                if (dv.magnitude > best) { best = dv.magnitude; tip = wv; }
            }
            flame.position = tip + Vector3.up * 0.035f; flame.localScale = new Vector3(0.03f, 0.06f, 0.03f);
            var ll = lampRoot.Find("Lamp_Light"); if (ll) ll.position = tip + Vector3.up * 0.08f + Vector3.back * 0.1f;
        }

        // ── الليمونة: الجذع والفروع دايماً، والورق والليمون بالذكرى بس (بالحاضر بتضل فروع يابسة) ──
        var lemonRoot = GameObject.Find("LemonTree (الليمونة)").transform;
        foreach (var n in new[] { "Trunk", "Canopy (memory)", "BarePranches", "BareBranches (present)" })
        {
            var t = lemonRoot.Find(n); if (t) { memOnly.Remove(t.gameObject); presOnly.Remove(t.gameObject); Object.DestroyImmediate(t.gameObject); }
        }
        var tree = Import("Kit_LemonTree", mats); tree.transform.SetParent(lemonRoot, true);
        tree.transform.localScale *= 0.9f;
        SetBase(tree, lemonRoot.position + Vector3.up * 0.5f);
        foreach (var n in new[] { "Canopy", "Leaves", "Lemons" }) { var c = Child(tree, n); if (c) memOnly.Add(c.gameObject); }

        // ── الياسمين ──
        var jasRoot = GameObject.Find("Jasmine (الياسمين)").transform;
        foreach (var n in new[] { "Jasmine_Bloom (memory)", "Jasmine_Dry (present)" })
        {
            var t = jasRoot.Find(n); if (t) { memOnly.Remove(t.gameObject); presOnly.Remove(t.gameObject); Object.DestroyImmediate(t.gameObject); }
        }
        var jas = Import("Kit_Jasmine", mats); jas.transform.SetParent(jasRoot, true);
        var jb0 = B(jas);
        if (jb0.size.x > jb0.size.z) jas.transform.Rotate(0, 90, 0, Space.World);      // عرض الدالية على طول الحيط (Z)
        var fls = Child(jas, "Flowers"); var stm = Child(jas, "Stem_0");
        if (fls && stm && fls.GetComponent<Renderer>().bounds.center.x < stm.GetComponent<Renderer>().bounds.center.x)
            jas.transform.Rotate(0, 180, 0, Space.World);                               // الزهر لجهة الحوش (+X)
        SetBase(jas, new Vector3(-5.9f, 0f, 3.2f));
        var jb = B(jas); jas.transform.position += new Vector3(-5.98f - jb.min.x, 0, 0);
        Debug.Log($"[BeitSitti] jasmine bounds {B(jas).min} .. {B(jas).max}");
        foreach (var n in new[] { "Leaves", "Flowers" }) { var c = Child(jas, n); if (c) memOnly.Add(c.gameObject); }

        mood.memoryOnly = memOnly.ToArray(); mood.presentOnly = presOnly.ToArray();

        // ── لقطات قريبة جديدة للعرض ──
        var shots = GameObject.Find("PRESENTATION_SHOTS (اختار لقطة واضغط Align View to Selected)").transform;
        void Shot(string n, Vector3 p, Vector3 look)
        {
            var e = shots.Find(n); var g = e ? e.gameObject : new GameObject(n); g.transform.SetParent(shots, true);
            g.transform.position = p; g.transform.LookAt(look);
        }
        Shot("08_Arch_Memory", new Vector3(1.2f, 1.4f, 3.2f), new Vector3(0f, 4.2f, 8.3f));
        Shot("09_Door_Present", new Vector3(3.2f, 1.5f, -13.4f), new Vector3(4f, 1.3f, -11.2f));
        Shot("10_Fountain_Memory", new Vector3(1.9f, 1.25f, -2.0f), new Vector3(0f, 0.55f, 0f));
        Shot("11_Lemon_Memory", new Vector3(-0.8f, 1.7f, -1.3f), new Vector3(-3.6f, 2.6f, -4.2f));
        Shot("12_Jasmine_Memory", new Vector3(-3.6f, 1.5f, 1.4f), new Vector3(-6f, 1.4f, 3.4f));
        Shot("13_Lamp_Memory", new Vector3(0.35f, 1.95f, 12.9f), new Vector3(0f, 1.78f, 13.72f));

        mood.SetRestored(0f);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        var cam = Camera.main;
        var ps = Object.FindFirstObjectByType<ParticleSystem>(FindObjectsInactive.Include);
        foreach (Transform s in shots)
        {
            float mem = s.name.Contains("Present") ? 0f : 1f;
            mood.SetRestored(mem);
            if (mem < 0.5f && ps) ps.Simulate(12f, true, true);
            if (mood.reflectionProbe) mood.reflectionProbe.RenderProbe();
            cam.transform.SetPositionAndRotation(s.position, s.rotation);
            cam.fieldOfView = s.name.StartsWith("03") ? 48f : (s.name.StartsWith("13") ? 40f : 56f);
            Snap(cam, $"{Root}/Snapshots/Pass2_{s.name}.png");
        }
        mood.SetRestored(0f);
        var first = shots.GetChild(0); cam.transform.SetPositionAndRotation(first.position, first.rotation); cam.fieldOfView = 58f;
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BeitSitti] ART PASS 2 DONE");
    }

    static void Snap(Camera cam, string path)
    {
        int W = 1600, H = 900;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt; cam.Render(); cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null; rt.Release();
    }
}
