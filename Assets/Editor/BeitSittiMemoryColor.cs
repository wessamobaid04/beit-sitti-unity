using System.IO;
using System.Linq;
using BeitSitti;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// "دايرة الذكرى": الحاضر رمادي، وضو سراج بيرجّع الألوان حواليه + نبضة الضو بتطلق موجة ألوان
public static class BeitSittiMemoryColor
{
    const string Root = "Assets/BeitSitti";
    const string PREFAB = Root + "/Prefabs/Siraj_Flame.prefab";
    const string SNAP = Root + "/Snapshots";

    public static void Run()
    {
        var mat = SetupFeature();
        SetupProfile();
        SetupPrefab();
        Debug.Log("MEMCOLOR setup OK " + mat.name);
        RenderCourtyard();
        Debug.Log("MEMCOLOR DONE");
    }

    // ---------------------------------------------------------------- renderer feature
    static Material SetupFeature()
    {
        var sh = Shader.Find("BeitSitti/MemoryColorBubble");
        string mp = Root + "/Materials/MAT_MemoryColorBubble.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (!mat) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, mp); } else mat.shader = sh;
        mat.SetFloat("_GreySat", 0.1f); mat.SetFloat("_GreyExposure", 0.86f); mat.SetColor("_GreyTint", new Color(0.9f, 0.96f, 1.07f)); mat.SetFloat("_EdgeDark", 0.55f);
        mat.SetColor("_InsideWarm", new Color(1.08f, 1.0f, 0.88f));
        EditorUtility.SetDirty(mat);

        var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
        var feat = data.rendererFeatures.OfType<FullScreenPassRendererFeature>().FirstOrDefault(f => f && f.name == "MemoryColorBubble");
        if (!feat)
        {
            feat = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
            feat.name = "MemoryColorBubble";
            AssetDatabase.AddObjectToAsset(feat, data);
            AssetDatabase.SaveAssets();
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out string guid, out long id);
            var so = new SerializedObject(data);
            var fp = so.FindProperty("m_RendererFeatures"); var mpp = so.FindProperty("m_RendererFeatureMap");
            fp.arraySize++; fp.GetArrayElementAtIndex(fp.arraySize - 1).objectReferenceValue = feat;
            mpp.arraySize++; mpp.GetArrayElementAtIndex(mpp.arraySize - 1).longValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"MEMCOLOR feature added id {id}");
        }
        feat.passMaterial = mat;
        feat.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
        feat.requirements = ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Color;
        feat.fetchColorBuffer = true;
        feat.SetActive(true);
        EditorUtility.SetDirty(feat); EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        return mat;
    }

    static void SetupProfile()
    {
        var vp = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root + "/Volumes/VP_Present_Grey.asset");
        if (vp && vp.TryGet(out ColorAdjustments ca))
        {
            ca.saturation.Override(0f);            // الرمادي صار بالشيدر، مش هون
            EditorUtility.SetDirty(ca); EditorUtility.SetDirty(vp);
        }
        AssetDatabase.SaveAssets();
    }

    static void SetupPrefab()
    {
        var pc = PrefabUtility.LoadPrefabContents(PREFAB);
        var sf = pc.GetComponentInChildren<SirajFlame>();
        var ml = sf.GetComponent<MemoryLight>(); if (!ml) ml = sf.gameObject.AddComponent<MemoryLight>();
        ml.flame = sf; ml.offset = new Vector3(0f, 0.2f, 0f);
        PrefabUtility.SaveAsPrefabAsset(pc, PREFAB);
        PrefabUtility.UnloadPrefabContents(pc);
    }

    // ---------------------------------------------------------------- render helpers
    static Camera MakeCam(Vector3 pos, Vector3 look, float fov)
    {
        var cgo = new GameObject("Cam_MemColor");
        var cam = cgo.AddComponent<Camera>();
        cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 250f; cam.allowHDR = true;
        var ad = cgo.AddComponent<UniversalAdditionalCameraData>(); ad.renderPostProcessing = true;
        ad.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        ad.requiresDepthOption = CameraOverrideOption.On;
        cgo.transform.position = pos; cgo.transform.LookAt(look);
        return cam;
    }

    static void Snap(Camera cam, string path, int W = 1920, int H = 1080)
    {
        MemoryLight.PushGlobals();
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        cam.targetTexture = rt; cam.Render(); cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null; rt.Release(); Object.DestroyImmediate(tex);
    }

    static void Mood(SirajFlame f, float brave, float sad, float scared, float happy, float energy)
    { f.brave = brave; f.sad = sad; f.scared = scared; f.happy = happy; f.energy = energy; }

    static void Warm(SirajFlame f, MemoryLight ml, float secs, float t0)
    {
        f.externalTime = true; f.autoBlink = false; f.blinkOverride = 0; f.simTime = t0;
        ml.externalTime = true; ml.time = t0;
        for (int i = 0; i < Mathf.RoundToInt(secs * 60); i++) { f.Tick(1f / 60f); ml.Step(1f / 60f); }
        if (f.embers) f.embers.Simulate(2f, true, true);
    }

    // ---------------------------------------------------------------- courtyard renders + video
    static void RenderCourtyard()
    {
        var scene = EditorSceneManager.OpenScene(Root + "/Scenes/01_Courtyard.unity", OpenSceneMode.Single);
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        var mood = Object.FindAnyObjectByType<CourtyardMood>();
        var hero = Object.FindAnyObjectByType<SirajFlame>();
        var ml = hero.GetComponent<MemoryLight>();
        if (!ml) { ml = hero.gameObject.AddComponent<MemoryLight>(); ml.flame = hero; }

        // السراج القديم بالليوان: جزيرة لون صغيرة دايمة
        var lampLight = all.FirstOrDefault(t => t.name == "Lamp_Light");
        if (lampLight)
        {
            var lm = lampLight.GetComponent<MemoryLight>(); if (!lm) lm = lampLight.gameObject.AddComponent<MemoryLight>();
            lm.fixedRadius = 0.95f; lm.offset = Vector3.zero; lm.breathe = 0.03f;
        }
        mood.SetRestored(0f);
        foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude)) if (ps != hero.embers) ps.Simulate(10f, true, true);

        Transform heroRoot = hero.transform.parent;
        Vector3 H0 = heroRoot.position;
        var shots = all.First(t => t && t.name.StartsWith("PRESENTATION_SHOTS"));
        var s14 = shots.Find("14_Siraj_Hero");

        // 1) البطل الملوّن بعالم رمادي
        Mood(hero, 0, 0, 0, 0.45f, 8); Warm(hero, ml, 2f, 3f);
        var cam = MakeCam(s14.position, H0 + Vector3.up * 0.23f, 34f);
        Snap(cam, $"{SNAP}/MemColor_01_Hero.png");
        // 2) واسعة: دايرة الألوان عالرخام
        Vector3 wPos = H0 + new Vector3(-1.7f, 1.45f, -3.3f), wLook = H0 + new Vector3(0.25f, 0.15f, 0.9f);
        cam.transform.position = wPos; cam.transform.LookAt(wLook); cam.fieldOfView = 52f;
        Snap(cam, $"{SNAP}/MemColor_02_Wide.png");
        // 3) طاقة قليلة (قطبتين) = دايرة صغيرة وسراج حزين
        Mood(hero, 0, 0.8f, 0, 0, 2); Warm(hero, ml, 2f, 7f);
        Snap(cam, $"{SNAP}/MemColor_03_LowEnergy.png");
        // 4) قمّة نبضة الضو
        Mood(hero, 1, 0, 0, 0, 8); Warm(hero, ml, 1.5f, 11f);
        ml.Pulse(); for (int i = 0; i < 80; i++) ml.Step(1f / 60f);
        Snap(cam, $"{SNAP}/MemColor_04_PulsePeak.png");
        for (int i = 0; i < 400; i++) ml.Step(1f / 60f);
        // 5) السراج القديم بالليوان بالحاضر
        var s13 = shots.Find("13_Lamp_Memory");
        if (s13) { cam.transform.SetPositionAndRotation(s13.position, s13.rotation); cam.fieldOfView = 40f; Snap(cam, $"{SNAP}/MemColor_05_Lamp.png"); }
        Debug.Log("MEMCOLOR snaps OK");

        if (!System.Environment.GetCommandLineArgs().Contains("-noVideo")) RenderPulseVideo(hero, ml, cam, H0, wPos, wLook);

        // رجّع كل شي
        Mood(hero, 0, 0, 0, 0, 8); hero.externalTime = false; hero.autoBlink = true; ml.externalTime = false;
        hero.transform.localScale = Vector3.one; hero.baseLight = 1f;
        Object.DestroyImmediate(cam.gameObject);
        mood.SetRestored(0f);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    static void RenderPulseVideo(SirajFlame f, MemoryLight ml, Camera cam, Vector3 H0, Vector3 wPos, Vector3 wLook)
    {
        string dir = Path.GetFullPath("Renders/MemoryPulse");
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        const int W = 1920, H = 1080, FPS = 30; const float DUR = 9.5f;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        cam.targetTexture = rt; cam.fieldOfView = 50f;
        var vis = f.transform;
        Mood(f, 0, 0, 0, 0.3f, 8); Warm(f, ml, 1.5f, 20f);
        const float PULSE = 2.2f;
        bool fired = false;
        int frames = Mathf.RoundToInt(DUR * FPS);
        Vector3 c0 = wPos, c1 = H0 + new Vector3(-1.15f, 0.95f, -2.25f);
        for (int fr = 0; fr < frames; fr++)
        {
            float t = fr / (float)FPS;
            // تمثيل: سراج بيتجمّع (anticipation) → بيطلق الضو (stretch) → بيرتاح ويبتسم
            float ant = S((t - (PULSE - 0.45f)) / 0.45f) * (1f - S((t - PULSE) / 0.06f));
            float rel = Mathf.Exp(-Mathf.Max(0f, t - PULSE) * 6f) * (t >= PULSE ? 1f : 0f);
            float sy = 1f - 0.16f * ant + 0.2f * rel * Mathf.Cos((t - PULSE) * 18f);
            vis.localScale = new Vector3(1f / Mathf.Sqrt(sy), sy, 1f / Mathf.Sqrt(sy));
            f.brave = S((t - 1.2f) / 0.6f) * (1f - S((t - 4.6f) / 0.8f));
            f.happy = S((t - 4.4f) / 0.9f) * 0.8f;
            f.lookY = 0.4f * f.brave;
            f.lookX = 0.35f * Mathf.Sin(t * 0.9f) * (1f - f.brave);
            float bo = 0; foreach (var b in new[] { 0.8f, 5.6f, 8.3f }) { float bt = (t - b) / 0.17f; if (bt >= 0 && bt <= 1) bo = Mathf.Max(bo, 1 - Mathf.Abs(bt * 2 - 1)); }
            f.blinkOverride = Mathf.Max(bo, 0.85f * ant);   // بيغمّض وهو عم يتجمّع
            f.baseLight = 1f + 2.6f * rel;
            if (!fired && t >= PULSE)
            {
                fired = true; ml.Pulse();
                if (f.embers) f.embers.Emit(60);
            }
            f.Tick(1f / FPS); ml.Step(1f / FPS);
            if (f.embers) f.embers.Simulate(1f / FPS, true, false, false);

            float k = S(t / DUR);
            cam.transform.position = Vector3.Lerp(c0, c1, k) + Vector3.up * 0.03f * Mathf.Sin(t * 0.8f);
            cam.transform.LookAt(Vector3.Lerp(wLook, H0 + new Vector3(0.1f, 0.35f, 1.2f), k));
            MemoryLight.PushGlobals();
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, $"f_{fr:0000}.jpg"), tex.EncodeToJPG(94));
        }
        cam.targetTexture = null; RenderTexture.active = null; rt.Release();
        vis.localScale = Vector3.one;
        Debug.Log($"MEMCOLOR video frames {frames} -> {dir}");
    }
}
