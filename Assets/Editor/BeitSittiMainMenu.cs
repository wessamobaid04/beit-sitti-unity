// القائمة الرئيسية (00_MainMenu): ليل الليوان، السراج مولّع بالكوّة، وجنبه كتاب الحكواتي مسكّر.
// «ابدأ الحكاية» ← الغلاف بينفتح، الصفحات بتضوي، الكاميرا بتغطس بالصفحة (نفس فكرة «فتح الكتاب» بخطة المقدمة).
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

public static class BeitSittiMainMenu
{
    const string Root = "Assets/BeitSitti";
    const string SNAP = Root + "/Snapshots";
    const int TEXT_LAYER = 31;

    static Material Lit(string name, Color c, float smooth, float metal = 0f)
    {
        string p = $"{Root}/Materials/MAT_Menu_{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); EditorUtility.SetDirty(m); return m;
    }
    static GameObject Box(string n, Transform p, Vector3 size, Vector3 lpos, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetParent(p, false);
        g.transform.localScale = size; g.transform.localPosition = lpos; g.GetComponent<Renderer>().sharedMaterial = m; Object.DestroyImmediate(g.GetComponent<Collider>()); return g;
    }

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(Root + "/Scenes/03_Intro_LampNight.unity", OpenSceneMode.Single);
        var w = Object.FindAnyObjectByType<LampWipe>();
        w.interactive = false; w.externalTime = true; w.ResetLamp(); w.Finish(); w.ReleaseCloth(); w.Ignite();
        for (int i = 0; i < 120; i++) w.Step(1f / 30f);
        var body = w.GetComponentsInChildren<Transform>(true).First(t => t.name == "Lamp_Body").GetComponent<Renderer>().bounds;
        Vector3 C = body.center; float shelfY = body.min.y;

        // فوليوم خاص بالقائمة (نسخة، حتى ما نغيّر مشهد السراج)
        var vol = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None).FirstOrDefault(v => v.name == "NIGHT_CinematicVolume");
        if (vol)
        {
            string vp = Root + "/Volumes/VP_Menu.asset"; if (File.Exists(vp)) AssetDatabase.DeleteAsset(vp);
            var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, vp);
            foreach (var c0 in vol.sharedProfile.components) { var c = Object.Instantiate(c0); c.name = c0.name; prof.components.Add(c); AssetDatabase.AddObjectToAsset(c, prof); }
            prof.isDirty = true;
            if (prof.TryGet<ColorAdjustments>(out var ca)) ca.postExposure.Override(-0.05f);
            if (prof.TryGet<DepthOfField>(out var dof)) { dof.focusDistance.Override(1.05f); dof.aperture.Override(3.2f); }
            EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets(); vol.sharedProfile = prof;
        }

        // كتاب الحكواتي: جلد خمري، زوايا نحاس، صفحات كريمية، نجمة شامية عالغلاف
        var leather = Lit("Leather", new Color(0.33f, 0.09f, 0.07f), 0.38f);
        var pages = Lit("Pages", new Color(0.93f, 0.86f, 0.70f), 0.1f);
        var brass = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/MAT_HeroBrass.mat") ?? Lit("Brass", new Color(0.78f, 0.56f, 0.22f), 0.75f, 1f);
        var ink = Lit("Ink", new Color(0.22f, 0.12f, 0.06f), 0.2f);
        float BW = 0.17f, BD = 0.23f, BT = 0.045f, CT = 0.007f;
        var book = new GameObject("HAKAWATI_BOOK (كتاب الحكواتي)").transform;
        book.position = new Vector3(C.x + 0.27f, shelfY, C.z - 0.03f); book.rotation = Quaternion.Euler(0, -14f, 0);
        Box("BackCover", book, new Vector3(BW, CT, BD), new Vector3(0, CT / 2, 0), leather);
        Box("PageBlock", book, new Vector3(BW - 0.012f, BT - 2 * CT, BD - 0.012f), new Vector3(0.004f, BT / 2, 0), pages);
        Box("Spine", book, new Vector3(0.008f, BT, BD), new Vector3(-BW / 2 - 0.002f, BT / 2, 0), leather);
        // الصفحة الفاتحة: خطوط حبر (كتابة) + زخرفة
        var pageTop = new GameObject("PageTop").transform; pageTop.SetParent(book, false); pageTop.localPosition = new Vector3(0.004f, BT - CT + 0.0006f, 0);
        for (int i = 0; i < 9; i++) Box("InkLine", pageTop, new Vector3(BW * 0.62f * (i == 8 ? 0.5f : 1f), 0.0004f, 0.0035f), new Vector3(0.006f, 0, BD * 0.32f - i * 0.019f), ink);
        var focus = new GameObject("BookFocus").transform; focus.SetParent(book, false); focus.localPosition = new Vector3(0.004f, BT, 0);
        var hinge = new GameObject("CoverHinge").transform; hinge.SetParent(book, false); hinge.localPosition = new Vector3(-BW / 2, BT - CT / 2, 0);
        Box("FrontCover", hinge, new Vector3(BW, CT, BD), new Vector3(BW / 2, 0, 0), leather);
        foreach (var sx in new[] { 0.012f, BW - 0.012f }) foreach (var sz in new[] { -BD / 2 + 0.012f, BD / 2 - 0.012f })
                Box("BrassCorner", hinge, new Vector3(0.024f, CT * 1.2f, 0.024f), new Vector3(sx, 0.0012f, sz), brass);
        var star = Box("CoverStar", hinge, new Vector3(0.05f, CT * 1.25f, 0.05f), new Vector3(BW / 2, 0.0013f, 0), brass); star.transform.localRotation = Quaternion.Euler(0, 45, 0);
        var star2 = Box("CoverStar2", hinge, new Vector3(0.05f, CT * 1.25f, 0.05f), new Vector3(BW / 2, 0.0013f, 0), brass);
        var pl = new GameObject("PageLight").AddComponent<Light>(); pl.type = LightType.Point; pl.color = new Color(1f, 0.78f, 0.45f); pl.range = 0.45f; pl.intensity = 0f;
        pl.transform.SetParent(book, false); pl.transform.localPosition = new Vector3(0.01f, BT + 0.06f, 0);

        // كاميرا القائمة: السراج والكتاب سوا
        var cam = Camera.main;
        Vector3 mid = (C + book.position) * 0.5f + Vector3.up * 0.02f;
        cam.transform.position = mid + new Vector3(-0.22f, 0.24f, -0.98f); cam.transform.LookAt(mid + new Vector3(0.13f, -0.01f, 0)); cam.fieldOfView = 30f;

        var mm = new GameObject("MAIN_MENU").AddComponent<MainMenuBook>();
        mm.coverHinge = hinge; mm.pageLight = pl; mm.cam = cam.transform; mm.bookFocus = focus; mm.lamp = w;
        mm.externalTime = false; w.externalTime = false;
        EditorSceneManager.SaveScene(scene, Root + "/Scenes/00_MainMenu.unity", true);
        // ترتيب المشاهد للبناء
        var order = new[] { "00_MainMenu", "04_Intro_HoldMemory", "05_Intro_Door", "03_Intro_LampNight", "01_Courtyard" };
        EditorBuildSettings.scenes = order.Select(n => $"{Root}/Scenes/{n}.unity").Where(File.Exists).Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        Debug.Log("MENU scene saved");
        mm.externalTime = true; w.externalTime = true;
        if (!System.Environment.GetCommandLineArgs().Contains("-noVideo")) Render(mm, w, cam);
        Debug.Log("MENU DONE");
    }

    static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static RTLTextMeshPro3D Text(Transform cam, string name, Vector3 lp, float size, Color c, string txt, TextAlignmentOptions al, string font = "Amiri-Bold SDF")
    {
        var go = new GameObject(name); go.layer = TEXT_LAYER; go.transform.SetParent(cam, false); go.transform.localPosition = lp;
        var t = go.AddComponent<RTLTextMeshPro3D>(); t.Farsi = false;
        t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{Root}/Fonts/{font}.asset");
        t.fontSize = size; t.alignment = al; t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = new Vector2(0.5f, 0.1f); t.outlineWidth = 0.15f; t.outlineColor = new Color32(14, 9, 5, 255);
        t.color = new Color(c.r, c.g, c.b, 0); t.text = txt; t.ForceMeshUpdate(); return t;
    }
    static void Alpha(RTLTextMeshPro3D t, float a, Color? c = null) { var k = c ?? t.color; k.a = a; t.color = k; t.ForceMeshUpdate(); }

    static void Render(MainMenuBook mm, LampWipe w, Camera cam)
    {
        string dir = Path.GetFullPath("Renders/MainMenu"); if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir);
        const int W = 1920, H = 1080, FPS = 30; const float T_CLICK = 4.2f, END = T_CLICK + 4.4f;
        var rtBig = new RenderTexture(W * 2, H * 2, 24, RenderTextureFormat.ARGBHalf) { antiAliasing = 4 };
        var rt = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32); var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        cam.targetTexture = rtBig; cam.cullingMask = ~(1 << TEXT_LAYER);
        var subCam = new GameObject("SubCam").AddComponent<Camera>(); subCam.transform.SetParent(cam.transform, false);
        subCam.cullingMask = 1 << TEXT_LAYER; subCam.clearFlags = CameraClearFlags.SolidColor; subCam.backgroundColor = new Color(0, 0, 0, 0); subCam.nearClipPlane = 0.01f;
        subCam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
        var rtSub = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; var texSub = new Texture2D(W, H, TextureFormat.RGBA32, false); subCam.targetTexture = rtSub;
        float halfH = 0.29f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), halfW = halfH * 16f / 9f;
        var gold = new Color(0.86f, 0.62f, 0.26f); var cream = new Color(0.95f, 0.88f, 0.74f); var dim = new Color(0.72f, 0.66f, 0.58f);
        var title = Text(cam.transform, "Title", new Vector3(halfW * 0.64f, halfH * 0.55f, 0.29f), 0.3f, gold, "بيت ستّي", TextAlignmentOptions.Center); title.outlineWidth = 0f;
        var sub = Text(cam.transform, "Sub", new Vector3(halfW * 0.64f, halfH * 0.15f, 0.29f), 0.07f, dim, "حكاية من حكايات الشام", TextAlignmentOptions.Center, "NotoSansArabic SDF");
        var m1 = Text(cam.transform, "M_Start", new Vector3(halfW * 0.64f, -halfH * 0.18f, 0.29f), 0.1f, cream, "ابدأ الحكاية", TextAlignmentOptions.Center);
        var m2 = Text(cam.transform, "M_Settings", new Vector3(halfW * 0.64f, -halfH * 0.36f, 0.29f), 0.08f, dim, "الإعدادات", TextAlignmentOptions.Center);
        var m3 = Text(cam.transform, "M_Quit", new Vector3(halfW * 0.64f, -halfH * 0.52f, 0.29f), 0.08f, dim, "خروج", TextAlignmentOptions.Center);
        var mark = Text(cam.transform, "M_Mark", new Vector3(halfW * 0.64f, -halfH * 0.18f, 0.29f), 0.1f, gold, "◆                    ◆", TextAlignmentOptions.Center, "NotoSansArabic SDF");
        mm.openAt = -1f;
        int fr = 0; const float dt = 1f / FPS; var stills = new HashSet<string>();
        for (float t = 0; t < END; t += dt, fr++)
        {
            if (t >= T_CLICK && mm.openAt < 0) mm.openAt = T_CLICK;
            mm.Evaluate(t); w.Step(dt);
            float o = t - T_CLICK;
            float ui = S((t - 0.6f) / 1.4f) * (o > 0 ? 1f - S(o / 0.5f) : 1f);
            float hov = S((t - 2.8f) / 0.5f);
            Alpha(title, S((t - 0.3f) / 1.6f) * (o > 0 ? 1f - S(o / 0.8f) : 1f));
            Alpha(sub, ui * 0.9f); Alpha(m2, ui * 0.85f); Alpha(m3, ui * 0.85f);
            Alpha(m1, ui, Color.Lerp(cream, new Color(1f, 0.85f, 0.5f), hov));
            m1.transform.localScale = Vector3.one * (1f + 0.06f * hov + (o > 0 && o < 0.25f ? 0.05f * Mathf.Sin(o / 0.25f * Mathf.PI) : 0f));
            Alpha(mark, 0f);
            Shader.SetGlobalFloat("_MemGrey", 0f);
            cam.Render(); Graphics.Blit(rtBig, rt);
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = null;
            var fp = tex.GetPixels32();
            subCam.fieldOfView = cam.fieldOfView; subCam.Render();
            RenderTexture.active = rtSub; texSub.ReadPixels(new Rect(0, 0, W, H), 0, 0); texSub.Apply(); RenderTexture.active = null;
            var sp = texSub.GetPixels32();
            float fadeIn = S(t / 1.0f), warm = S((o - 2.6f) / 0.9f), black = S((o - 3.7f) / 0.6f);
            var wc = new Color32(255, 236, 200, 255);
            for (int i = 0; i < fp.Length; i++)
            {
                var c = fp[i]; byte a = sp[i].a;
                if (a > 0) { float k = a / 255f; c = new Color32((byte)Mathf.Min(255, c.r * (1 - k) + sp[i].r), (byte)Mathf.Min(255, c.g * (1 - k) + sp[i].g), (byte)Mathf.Min(255, c.b * (1 - k) + sp[i].b), 255); }
                if (warm > 0) c = Color32.Lerp(c, wc, warm);
                if (black > 0) c = Color32.Lerp(c, new Color32(0, 0, 0, 255), black);
                if (fadeIn < 1) c = Color32.Lerp(new Color32(0, 0, 0, 255), c, fadeIn);
                fp[i] = c;
            }
            tex.SetPixels32(fp); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, $"f_{fr:0000}.jpg"), tex.EncodeToJPG(94));
            void Still(string n, float at) { if (t >= at && stills.Add(n)) File.WriteAllBytes($"{SNAP}/{n}.png", tex.EncodeToPNG()); }
            Still("Menu_01_Idle", 3.6f); Still("Menu_02_BookOpens", T_CLICK + 1.2f); Still("Menu_03_Dive", T_CLICK + 2.4f);
        }
        File.WriteAllText(Path.Combine(dir, "events.txt"), $"click {T_CLICK}\nend {END}\n");
        cam.targetTexture = null; rtBig.Release(); rt.Release(); rtSub.Release();
        Debug.Log($"MENU video frames {fr}");
    }
}
