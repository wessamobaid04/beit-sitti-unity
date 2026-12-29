// بيت ستّي — المرحلة الفنية 1+2: قوام PBR حقيقية، سما HDRI، انعكاسات، أغراض Poly Haven، صور قبل/بعد
using System.IO;
using System.Linq;
using BeitSitti;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BeitSittiArtPass1
{
    const string Root = "Assets/BeitSitti";
    const string Gen = Root + "/Textures/Generated";
    const string PH = Root + "/External/PolyHaven";

    static Texture2D Tex(string path, bool normal = false, bool srgb = true)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { Debug.LogWarning("[BeitSitti] missing " + path); return null; }
        bool dirty = false;
        if (normal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; dirty = true; }
        if (!normal && imp.sRGBTexture != srgb) { imp.sRGBTexture = srgb; dirty = true; }
        if (imp.maxTextureSize != 2048) { imp.maxTextureSize = 2048; dirty = true; }
        if (imp.anisoLevel != 8) { imp.anisoLevel = 8; dirty = true; }
        if (dirty) imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material Lit(string name, Texture2D albedo, Texture2D normal, Texture2D ms, Texture2D ao,
                        float tile, float smooth = 1f, float bump = 1f, Color? tint = null, float metallic = 0f)
    {
        string path = $"{Root}/Materials/PBR_{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", tint ?? Color.white);
        m.SetTexture("_BaseMap", albedo);
        m.SetTextureScale("_BaseMap", Vector2.one * tile);
        if (normal) { m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); }
        if (ms) { m.SetTexture("_MetallicGlossMap", ms); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_SmoothnessTextureChannel", 0); }
        if (ao) { m.SetTexture("_OcclusionMap", ao); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_OCCLUSIONMAP"); }
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material GenSet(string set, float tile, float smooth = 1f, float bump = 1f)
        => Lit(set, Tex($"{Gen}/{set}_Albedo.png"), Tex($"{Gen}/{set}_Normal.png", true),
               Tex($"{Gen}/{set}_MetallicSmooth.png", false, false), Tex($"{Gen}/{set}_AO.png", false, false), tile, smooth, bump);

    static Material PHSet(string id, float tile, float smooth = 1f, Color? tint = null)
    {
        string d = $"{PH}/Textures/{id}/{id}";
        return Lit(id, Tex($"{d}_diff_2k.jpg"), Tex($"{d}_nor_gl_2k.jpg", true) ?? Tex($"{d}_nor_gl_2k.png", true),
                   Tex($"{d}_MS_2k.png", false, false), null, tile, smooth, 1f, tint);
    }

    static Material Sky(string id, float exposure, float rotation)
    {
        string path = $"{Root}/Materials/Sky_{id}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>($"{PH}/HDRI/{id}_2k.hdr"));
        m.SetFloat("_Mapping", 1); m.SetFloat("_ImageType", 0);
        m.SetFloat("_Exposure", exposure); m.SetFloat("_Rotation", rotation);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Swap(string oldMatName, Material newMat)
    {
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var mats = r.sharedMaterials; bool ch = false;
            for (int i = 0; i < mats.Length; i++) if (mats[i] && mats[i].name == oldMatName) { mats[i] = newMat; ch = true; }
            if (ch) r.sharedMaterials = mats;
        }
    }

    // أغراض Poly Haven: مادة URP لكل موديل + تكبير/تصغير لطول حقيقي
    static GameObject Prop(string id, Transform parent, Vector3 pos, float height, float rotY, float metallic, float smooth)
    {
        string dir = $"{PH}/Models/{id}";
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/{id}_2k.fbx");
        if (fbx == null) { Debug.LogWarning("[BeitSitti] no model " + id); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        go.name = id; go.transform.SetParent(parent, false);
        string t = $"{dir}/textures/{id}";
        var diff = Tex($"{t}_diff_2k.jpg") ?? Tex($"{t}_diff_2k.png");
        var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>($"{t}_nor_gl_2k.exr") != null ? Tex($"{t}_nor_gl_2k.exr", true) : null;
        var mat = Lit("Prop_" + id, diff, nrm, null, null, 1f, smooth, 1f, null, metallic);
        Material leaves = null, pot = null;
        if (id == "potted_plant_02")
        {
            leaves = Lit("Prop_plant_leaves", Tex($"{t}_leaves_rgba_2k.png"), Tex($"{t}_leaves_nor_gl_2k.png", true), null, null, 1f, 0.35f);
            leaves.SetFloat("_AlphaClip", 1); leaves.SetFloat("_Cutoff", 0.45f); leaves.EnableKeyword("_ALPHATEST_ON"); leaves.SetFloat("_Cull", 0);
            pot = Lit("Prop_plant_pot", Tex($"{t}_pot_diff_2k.png"), Tex($"{t}_pot_nor_gl_2k.png", true), null, null, 1f, 0.3f);
        }
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = (mats[i] ? mats[i].name : "").ToLower() + r.name.ToLower();
                mats[i] = leaves != null ? (n.Contains("lea") ? leaves : pot) : mat;
            }
            r.sharedMaterials = mats;
        }
        // نحافظ على دوران الاستيراد (Blender بيصدّر بمحور Z لفوق)
        go.transform.localRotation = Quaternion.Euler(0, rotY, 0) * fbx.transform.localRotation;
        go.transform.localPosition = pos;
        var b = new Bounds(go.GetComponentInChildren<Renderer>().bounds.center, Vector3.zero);
        foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        if (b.size.y > 0.0001f) go.transform.localScale *= height / b.size.y;
        // نحطّو عالأرض بالضبط
        b = new Bounds(go.GetComponentInChildren<Renderer>().bounds.center, Vector3.zero);
        foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
        return go;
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

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene($"{Root}/Scenes/01_Courtyard.unity", OpenSceneMode.Single);

        // ── 1) قوام PBR ──
        var floor = GenSet("Floor_Diyar", 0.36f, 1f, 1.2f);          // بلاطة ≈ 70 سم
        var ablaq = GenSet("Wall_Ablaq", 1f, 1f, 1f);
        var lime = GenSet("Wall_Limestone", 1f, 1f, 1f);
        var fTiles = GenSet("Fountain_Tiles", 1f, 1f, 0.8f);
        var marble = PHSet("marble_01", 0.6f, 1f, new Color(1f, 0.97f, 0.92f));
        var cobble = PHSet("cobblestone_floor_04", 0.45f, 1f, new Color(0.62f, 0.60f, 0.58f));
        var wood = PHSet("wood_planks", 0.8f, 1f, new Color(0.62f, 0.42f, 0.30f));
        var woodDark = PHSet("oak_wood_planks", 0.8f, 1f, new Color(0.45f, 0.30f, 0.22f));
        var plaster = PHSet("plastered_wall_02", 0.5f, 1f, new Color(0.98f, 0.93f, 0.84f));

        Swap("M_Marble", floor); Swap("M_Ablaq", ablaq); Swap("M_Limestone", lime);
        Swap("M_FountainRim", marble); Swap("M_Cobble", cobble); Swap("M_Wood", wood); Swap("M_WoodDark", woodDark);
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r.name.StartsWith("Basin_Wall_")) r.sharedMaterial = fTiles;
            if (r.name.StartsWith("Iwan_Wall_") || r.name == "Iwan_Wall_Back") r.sharedMaterial = plaster;
            if (r.name.StartsWith("Border_") || r.name.StartsWith("Diamond_") || r.name.StartsWith("Guide_") || r.name.StartsWith("Star_")) r.gameObject.SetActive(false);
        }

        // ── 2) السما والانعكاسات ──
        var mood = Object.FindFirstObjectByType<CourtyardMood>();
        mood.memorySky = Sky("kiara_7_late-afternoon", 1.0f, 140f);
        mood.presentSky = Sky("farmland_overcast", 0.85f, 0f);
        var probeGo = GameObject.Find("CourtyardReflections") ?? new GameObject("CourtyardReflections");
        probeGo.transform.SetParent(GameObject.Find("LIGHTING").transform, false);
        probeGo.transform.position = new Vector3(0, 2.2f, 0);
        var probe = probeGo.GetComponent<ReflectionProbe>();
        if (probe == null) probe = probeGo.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        probe.size = new Vector3(13f, 9f, 28f); probe.center = new Vector3(0, 2f, 2f); probe.boxProjection = true;
        probe.resolution = 256; probe.intensity = 1f;
        mood.reflectionProbe = probe;
        var bounce = GameObject.Find("CourtyardBounce (fill)")?.GetComponent<Light>();
        if (bounce) bounce.intensity = 0.7f;

        // ── 3) أغراض حقيقية (CC0) ──
        var old = GameObject.Find("PROPS (Poly Haven CC0)"); if (old) Object.DestroyImmediate(old);
        var props = new GameObject("PROPS (Poly Haven CC0)").transform;
        Prop("brass_pot_01", props, new Vector3(-1.5f, 0.6f, 9.6f), 0.32f, 20f, 1f, 0.75f);
        Prop("brass_vase_02", props, new Vector3(1.9f, 0.6f, 13.4f), 0.62f, 0f, 1f, 0.7f);
        Prop("ceramic_vase_01", props, new Vector3(-1.5f, 0.6f, 13.4f), 0.45f, 30f, 0f, 0.6f);
        Prop("jug_01", props, new Vector3(1.05f, 0.56f, -0.75f), 0.3f, 200f, 0f, 0.5f);
        Prop("wicker_basket_01", props, new Vector3(-5.35f, 0f, -3.5f), 0.32f, 15f, 0f, 0.2f);
        float[] pz = { -5.2f, -1.2f, 4.4f };
        foreach (var z in pz) Prop("planter_pot_clay", props, new Vector3(5.45f, 0f, z), 0.55f, z * 40f, 0f, 0.25f);
        Prop("potted_plant_02", props, new Vector3(5.35f, 0f, 1.6f), 1.1f, 0f, 0f, 0.3f);
        Prop("potted_plant_02", props, new Vector3(-5.2f, 0f, -6.6f), 1.0f, 90f, 0f, 0.3f);
        Prop("potted_plant_02", props, new Vector3(-2.2f, 0.6f, 8.6f), 0.9f, 45f, 0f, 0.3f);

        mood.SetRestored(0f);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        // ── 4) صور التحقق ──
        var cam = Camera.main;
        var shots = GameObject.Find("PRESENTATION_SHOTS (اختار لقطة واضغط Align View to Selected)").transform;
        var ps = Object.FindFirstObjectByType<ParticleSystem>(FindObjectsInactive.Include);
        foreach (Transform s in shots)
        {
            float mem = s.name.Contains("Present") ? 0f : 1f;
            mood.SetRestored(mem);
            if (mem < 0.5f && ps) ps.Simulate(12f, true, true);
            probe.RenderProbe();
            cam.transform.SetPositionAndRotation(s.position, s.rotation);
            cam.fieldOfView = s.name.StartsWith("03") ? 48f : (s.name.StartsWith("04") ? 62f : 56f);
            Snap(cam, $"{Root}/Snapshots/Pass1_{s.name}.png");
        }
        mood.SetRestored(0f);
        var first = shots.GetChild(0); cam.transform.SetPositionAndRotation(first.position, first.rotation);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BeitSitti] ART PASS 1 DONE");
    }
}
