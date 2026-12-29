// بيبني مشهد 06_Intro_Video: فيديو خيال الظل 1080p + ترجمة عربية + تخطّي بالضغط المطوّل، وبيربطه بعد القائمة.
using System.IO;
using System.Linq;
using BeitSitti;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.Video;

public static class BeitSittiIntroVideo
{
    const string Root = "Assets/BeitSitti";
    const string TEX = Root + "/Textures/IntroSubs";
    const string SNAP = Root + "/Snapshots";

    [System.Serializable] class Cue { public string file; public float start, end; public bool teta; }
    [System.Serializable] class CueList { public Cue[] items; }

    static Sprite Spr(string p) { var ti = (TextureImporter)AssetImporter.GetAtPath(p); ti.textureType = TextureImporterType.Sprite; ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Sprite>(p); }

    public static void Run()
    {
        AssetDatabase.Refresh();
        var json = File.ReadAllText(TEX + "/cues.json");
        var cues = JsonUtility.FromJson<CueList>("{\"items\":" + json + "}").items;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGo = new GameObject("Camera"); camGo.tag = "MainCamera"; var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false; camGo.AddComponent<AudioListener>();

        var rt = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
        string rtp = Root + "/Textures/RT_IntroVideo.renderTexture"; if (File.Exists(rtp)) AssetDatabase.DeleteAsset(rtp); AssetDatabase.CreateAsset(rt, rtp);

        var vgo = new GameObject("IntroVideo"); var vp = vgo.AddComponent<VideoPlayer>();
        vp.source = VideoSource.Url; vp.url = "Video/Intro_1080p.mp4"; vp.playOnAwake = false; vp.isLooping = false; vp.waitForFirstFrame = true; vp.skipOnDrop = true;
        vp.renderMode = VideoRenderMode.RenderTexture; vp.targetTexture = rt; vp.audioOutputMode = VideoAudioOutputMode.Direct; vp.aspectRatio = VideoAspectRatio.FitInside;
        vgo.AddComponent<VideoUrlFromStreaming>();

        var cgo = new GameObject("IntroCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
        var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
        RectTransform Full(GameObject g) { var r = (RectTransform)g.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r; }
        var scr = new GameObject("Screen", typeof(RectTransform), typeof(RawImage)); scr.transform.SetParent(cgo.transform, false); Full(scr);
        var raw = scr.GetComponent<RawImage>(); raw.texture = rt; raw.raycastTarget = false;
        // تدرّج خفيف تحت الترجمة حتى تنقرى عأي لقطة
        var grad = new GameObject("SubShade", typeof(RectTransform), typeof(Image)); grad.transform.SetParent(cgo.transform, false);
        var grt = (RectTransform)grad.transform; grt.anchorMin = new Vector2(0, 0); grt.anchorMax = new Vector2(1, 0); grt.pivot = new Vector2(0.5f, 0); grt.sizeDelta = new Vector2(0, 260); grt.anchoredPosition = Vector2.zero;
        var gimg = grad.GetComponent<Image>(); gimg.sprite = MakeGradient(); gimg.color = new Color(0, 0, 0, 0.45f); gimg.raycastTarget = false;
        var sub = new GameObject("Subtitle", typeof(RectTransform), typeof(Image)); sub.transform.SetParent(cgo.transform, false);
        var srt = (RectTransform)sub.transform; srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0); srt.pivot = new Vector2(0.5f, 0.5f); srt.anchoredPosition = new Vector2(0, 90);
        var simg = sub.GetComponent<Image>(); simg.raycastTarget = false; simg.color = new Color(1, 1, 1, 0);

        var skip = new GameObject("Skip", typeof(RectTransform), typeof(CanvasGroup)); skip.transform.SetParent(cgo.transform, false);
        var krt = (RectTransform)skip.transform; krt.anchorMin = krt.anchorMax = new Vector2(1, 0); krt.pivot = new Vector2(1, 0); krt.anchoredPosition = new Vector2(-50, 40); krt.sizeDelta = new Vector2(420, 80);
        var ksp = Spr(TEX + "/K_Skip.png"); var ring = Spr(TEX + "/K_Ring.png");
        var label = new GameObject("Label", typeof(RectTransform), typeof(Image)); label.transform.SetParent(skip.transform, false);
        var lrt = (RectTransform)label.transform; lrt.anchorMin = lrt.anchorMax = new Vector2(1, 0.5f); lrt.pivot = new Vector2(1, 0.5f); lrt.anchoredPosition = new Vector2(-80, 0);
        var limg = label.GetComponent<Image>(); limg.sprite = ksp; limg.SetNativeSize(); limg.raycastTarget = false;
        Image RingImg(string n, float a) { var g = new GameObject(n, typeof(RectTransform), typeof(Image)); g.transform.SetParent(skip.transform, false); var r = (RectTransform)g.transform; r.anchorMin = r.anchorMax = new Vector2(1, 0.5f); r.pivot = new Vector2(1, 0.5f); r.anchoredPosition = new Vector2(-10, 0); r.sizeDelta = new Vector2(56, 56); var im = g.GetComponent<Image>(); im.sprite = ring; im.color = new Color(1f, 0.94f, 0.84f, a); im.raycastTarget = false; return im; }
        RingImg("RingBack", 0.3f);
        var fill = RingImg("RingFill", 1f); fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Radial360; fill.fillOrigin = 2; fill.fillClockwise = true; fill.fillAmount = 0; fill.color = new Color(1f, 0.8f, 0.4f, 1f);
        skip.GetComponent<CanvasGroup>().alpha = 0;

        var fade = new GameObject("Fade", typeof(RectTransform), typeof(Image)); fade.transform.SetParent(cgo.transform, false); Full(fade);
        var fimg = fade.GetComponent<Image>(); fimg.raycastTarget = false; fimg.color = new Color(1f, 0.8f, 0.48f, 1f);
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var ip = new GameObject("INTRO").AddComponent<IntroVideoPlayer>();
        ip.video = vp; ip.screen = raw; ip.fade = fimg; ip.subtitle = simg; ip.skipGroup = skip.GetComponent<CanvasGroup>(); ip.skipRing = fill;
        ip.cues = cues.Select(c => new SubCue { sprite = Spr($"{TEX}/{c.file}"), start = c.start, end = c.end, teta = c.teta }).ToArray();
        ip.nextScene = "05_Intro_Door";

        string path = Root + "/Scenes/06_Intro_Video.unity";
        EditorSceneManager.SaveScene(scene, path);
        // ترتيب البناء: القائمة ← خيال الظل ← الباب ...
        var list = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
        int mi = list.FindIndex(s => s.path.EndsWith("00_MainMenu.unity"));
        list.Insert(mi >= 0 ? mi + 1 : 0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log("INTRO VIDEO scene saved: " + string.Join(" | ", EditorBuildSettings.scenes.Select(s => Path.GetFileNameWithoutExtension(s.path))));

        // ---- معاينة: صور ثابتة بفريمات من الفيديو ----
        var rtOut = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        cam.targetTexture = rtOut; ip.externalTime = true;
        void Shot(string frame, float vt, bool showSkip, float ringFill, string name)
        {
            var ft = new Texture2D(2, 2); ft.LoadImage(File.ReadAllBytes($"Renders/IntroPreviewFrames/{frame}")); raw.texture = ft;
            ip.time = 5f;
            ip.Step(0.016f, vt, showSkip, false);
            for (int i = 0; i < 40; i++) ip.Step(0.05f, vt, showSkip, false);
            fill.fillAmount = ringFill; fimg.color = new Color(0, 0, 0, 0);
            Canvas.ForceUpdateCanvases(); cam.Render();
            RenderTexture.active = rtOut; tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes($"{SNAP}/{name}.png", tex.EncodeToPNG());
        }
        Shot("f_2.4.png", 2.4f, true, 0.45f, "IntroV_01_Hakawati_Skip");
        Shot("f_31.6.png", 31.6f, false, 0f, "IntroV_02_Story");
        Shot("f_40.6.png", 40.6f, false, 0f, "IntroV_03_Teta");
        // أول لحظة: الدهبي عم يذوب على الفيديو
        { var ft = new Texture2D(2, 2); ft.LoadImage(File.ReadAllBytes("Renders/IntroPreviewFrames/f_1.2.png")); raw.texture = ft; skip.GetComponent<CanvasGroup>().alpha = 0; simg.color = new Color(1,1,1,0);
          fimg.color = new Color(1f, 0.8f, 0.48f, 0.4f); Canvas.ForceUpdateCanvases(); cam.Render(); RenderTexture.active = rtOut; tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes($"{SNAP}/IntroV_00_GoldDissolve.png", tex.EncodeToPNG()); }
        cam.targetTexture = null; raw.texture = rt; fimg.color = new Color(1f, 0.8f, 0.48f, 1f); ip.externalTime = false; ip.time = 0;
        EditorSceneManager.SaveScene(scene, path);
        Debug.Log("INTRO VIDEO DONE");
    }

    static Sprite MakeGradient()
    {
        string p = TEX + "/T_SubShade.png";
        if (!File.Exists(p)) { var t = new Texture2D(4, 128, TextureFormat.RGBA32, false); for (int y = 0; y < 128; y++) { float a = 1f - y / 127f; a = a * a; for (int x = 0; x < 4; x++) t.SetPixel(x, y, new Color(1, 1, 1, a)); } File.WriteAllBytes(p, t.EncodeToPNG()); AssetDatabase.ImportAsset(p); }
        return Spr(p);
    }
}
