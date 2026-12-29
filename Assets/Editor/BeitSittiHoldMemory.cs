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
using UnityEngine.Video;

// المقدّمة: «امسك الذكرى» — فوق فيديو الحضن والغبرة
public static class BeitSittiHoldMemory
{
    const string Root = "Assets/BeitSitti";
    const int TEXT_LAYER = 31;

    public static void Run()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 0.5f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.nearClipPlane = 0.01f; cam.farClipPlane = 10f;
        camGo.transform.position = new Vector3(0, 0, -1);
        var ad = camGo.AddComponent<UniversalAdditionalCameraData>(); ad.renderPostProcessing = false;

        string mp = Root + "/Materials/MAT_MemoryHold.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (!mat) { mat = new Material(Shader.Find("BeitSitti/MemoryHold")); AssetDatabase.CreateAsset(mat, mp); }
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.name = "MemoryScreen"; quad.transform.localScale = new Vector3(16f / 9f, 1f, 1f);
        var qr = quad.GetComponent<Renderer>(); qr.sharedMaterial = mat; qr.shadowCastingMode = ShadowCastingMode.Off;

        var vgo = new GameObject("MemoryVideo"); var vp = vgo.AddComponent<VideoPlayer>();
        vp.source = VideoSource.Url; vp.url = "Video/Memory_HugDust.mp4"; vp.playOnAwake = true; vp.renderMode = VideoRenderMode.APIOnly;
        vp.audioOutputMode = VideoAudioOutputMode.Direct; vp.isLooping = false;
        vgo.AddComponent<VideoUrlFromStreaming>();

        var hold = quad.AddComponent<MemoryHold>(); hold.target = qr; hold.video = vp; hold.videoLength = 11.4f;
        EditorSceneManager.SaveScene(scene, Root + "/Scenes/04_Intro_HoldMemory.unity");
        Debug.Log("HOLD scene saved");
        if (!System.Environment.GetCommandLineArgs().Contains("-noVideo")) Render(cam, hold);
        Debug.Log("HOLD DONE");
    }

    static RTLTextMeshPro3D Text(Transform cam, string name, float size, Color c, string txt, string font = "Amiri-Bold SDF")
    {
        var go = new GameObject(name); go.layer = TEXT_LAYER; go.transform.SetParent(cam, false);
        var t = go.AddComponent<RTLTextMeshPro3D>(); t.Farsi = false;
        t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{Root}/Fonts/{font}.asset");
        t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = new Vector2(0.8f, 0.1f); t.outlineWidth = 0.2f; t.outlineColor = new Color32(14, 9, 5, 255);
        t.color = new Color(c.r, c.g, c.b, 0); t.text = txt; t.ForceMeshUpdate();
        return t;
    }
    static void Alpha(RTLTextMeshPro3D t, float a) { var c = t.color; c.a = a; t.color = c; t.ForceMeshUpdate(); }
    static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

    static void Render(Camera cam, MemoryHold hold)
    {
        string frames = Path.GetFullPath("Renders/Source/hug_frames");
        string dir = Path.GetFullPath("Renders/HoldMemory");
        if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir);
        const int W = 1920, H = 1080, FPS = 30;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        cam.targetTexture = rt; cam.cullingMask = ~(1 << TEXT_LAYER);
        var sub = new GameObject("SubCam").AddComponent<Camera>(); sub.transform.SetParent(cam.transform, false);
        sub.cullingMask = 1 << TEXT_LAYER; sub.clearFlags = CameraClearFlags.SolidColor; sub.backgroundColor = new Color(0, 0, 0, 0);
        sub.nearClipPlane = 0.01f; sub.fieldOfView = 30f; sub.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
        var rtSub = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; var texSub = new Texture2D(W, H, TextureFormat.RGBA32, false); sub.targetTexture = rtSub;
        float halfH = 0.29f * Mathf.Tan(15f * Mathf.Deg2Rad);
        var p1 = Text(cam.transform, "Prompt", 0.1f, new Color(1f, 0.85f, 0.6f), "امسك الذكرى… ضلّ كابس", "NotoSansArabic SDF");
        p1.transform.localPosition = new Vector3(0, -halfH * 0.72f, 0.29f);
        var p2 = Text(cam.transform, "Holding", 0.1f, new Color(1f, 0.7f, 0.6f), "لا تفلت…", "Amiri-Bold SDF");
        p2.transform.localPosition = new Vector3(0, -halfH * 0.72f, 0.29f);

        hold.videoLength = 11.4f; hold.externalTime = true; hold.ResetAll(); hold.holdInput = false;
        var frameTex = new Texture2D(2, 2, TextureFormat.RGB24, false); int lastIdx = -1;
        string[] files = Directory.GetFiles(frames, "h_*.jpg").OrderBy(f => f).ToArray();
        float t = 0, dt = 1f / FPS, tPrompt = -1, tPress = -1, tSnap = -1, tDone = -1; int fr = 0;
        var log = new System.Text.StringBuilder();
        while (fr < 1200)
        {
            if (hold.PromptVisible && tPrompt < 0) tPrompt = t;
            if (tPrompt > 0 && t >= tPrompt + 1.3f && tPress < 0) { tPress = t; hold.holdInput = true; }
            if (hold.phase == MemoryHold.Phase.Snapped && tSnap < 0) { tSnap = t; hold.holdInput = false; }
            if (hold.phase == MemoryHold.Phase.Done && tDone < 0) tDone = t;
            if (tDone > 0 && t > tDone + 2.2f) break;
            int idx = Mathf.Clamp(Mathf.FloorToInt(hold.videoTime * 24f), 0, files.Length - 1);
            if (idx != lastIdx) { frameTex.LoadImage(File.ReadAllBytes(files[idx])); lastIdx = idx; hold.SetFrame(frameTex); }
            log.AppendLine($"{t:F4};{hold.videoTime:F4};{hold.phase}");
            hold.Step(dt);

            float aP1 = hold.PromptVisible ? S(hold.phaseT - 0.5f) : (hold.IsHolding ? 1 - S(hold.phaseT / 0.3f) : 0);
            float aP2 = hold.IsHolding ? S((hold.phaseT - 0.9f) / 0.5f) * (1 - S((hold.phaseT - 3.6f) / 0.4f)) : 0;
            Alpha(p1, aP1); Alpha(p2, aP2 * 0.85f);

            cam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = null;
            var fp = tex.GetPixels32();
            if (aP1 + aP2 > 0.001f)
            {
                sub.Render();
                RenderTexture.active = rtSub; texSub.ReadPixels(new Rect(0, 0, W, H), 0, 0); texSub.Apply(); RenderTexture.active = null;
                var sp = texSub.GetPixels32();
                for (int i = 0; i < fp.Length; i++)
                {
                    byte a = sp[i].a; if (a == 0) continue; float k = a / 255f;
                    fp[i] = new Color32((byte)Mathf.Min(255, fp[i].r * (1 - k) + sp[i].r), (byte)Mathf.Min(255, fp[i].g * (1 - k) + sp[i].g), (byte)Mathf.Min(255, fp[i].b * (1 - k) + sp[i].b), 255);
                }
            }
            // فيد للأسود بالآخر
            if (tDone > 0) { float fo = S((t - tDone - 1.0f) / 1.1f); if (fo > 0) for (int i = 0; i < fp.Length; i++) fp[i] = Color32.Lerp(fp[i], new Color32(0, 0, 0, 255), fo); }
            tex.SetPixels32(fp); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, $"f_{fr:0000}.jpg"), tex.EncodeToJPG(95));
            void Still(string n, bool c) { if (c && !File.Exists($"{Root}/Snapshots/{n}.png.lock")) { File.WriteAllBytes($"{Root}/Snapshots/{n}.png", tex.EncodeToPNG()); File.WriteAllText($"{Root}/Snapshots/{n}.png.lock", ""); } }
            Still("Hold_01_Memory", t >= 3f);
            Still("Hold_02_Prompt", tPrompt > 0 && t >= tPrompt + 1.0f);
            Still("Hold_03_Holding", tPress > 0 && t >= tPress + 1.6f);
            Still("Hold_04_Fraying", tPress > 0 && t >= tPress + 4.0f);
            Still("Hold_05_Snap", tSnap > 0 && t >= tSnap + 0.15f);
            Still("Hold_06_Fiber", tDone > 0 && t >= tDone + 0.3f);
            t += dt; fr++;
        }
        foreach (var l in Directory.GetFiles(Root + "/Snapshots", "*.lock")) File.Delete(l);
        File.WriteAllText(Path.Combine(dir, "timeline.csv"), log.ToString());
        File.WriteAllText(Path.Combine(dir, "events.txt"), $"prompt={tPrompt:F3}\npress={tPress:F3}\nsnap={tSnap:F3}\ndone={tDone:F3}\nend={t:F3}\n");
        cam.targetTexture = null;
        Debug.Log($"HOLD frames {fr} prompt@{tPrompt:F2} press@{tPress:F2} snap@{tSnap:F2} done@{tDone:F2}");
    }
}
