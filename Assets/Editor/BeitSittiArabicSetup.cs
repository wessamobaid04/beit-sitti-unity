// بيت ستّي — خطوط عربية + مشهد اختبار + صورة تحقق (Batchmode)
using System.IO;
using RTLTMPro;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BeitSittiArabicSetup
{
    const string FontDir = "Assets/BeitSitti/Fonts";
    const string SceneDir = "Assets/BeitSitti/Scenes";

    static TMP_FontAsset MakeFont(string ttf, string assetName)
    {
        string path = $"{FontDir}/{assetName}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (existing != null) return existing;

        AssetDatabase.ImportAsset($"{FontDir}/{ttf}");
        var font = AssetDatabase.LoadAssetAtPath<Font>($"{FontDir}/{ttf}");
        var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9,
            UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048,
            AtlasPopulationMode.Dynamic, true);
        fa.name = assetName;
        AssetDatabase.CreateAsset(fa, path);
        // حفظ الأطلس والمادة جوّا نفس الملف
        foreach (var tex in fa.atlasTextures) { tex.name = assetName + " Atlas"; AssetDatabase.AddObjectToAsset(tex, fa); }
        fa.material.name = assetName + " Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        AssetDatabase.SaveAssets();
        Debug.Log("[BeitSitti] Font asset: " + path);
        return fa;
    }

    static RTLTextMeshPro3D MakeText(string name, string text, TMP_FontAsset font, float size, Vector3 pos, Color color)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        var t = go.AddComponent<RTLTextMeshPro3D>();
        t.Farsi = false; t.font = font;
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = color;
        t.rectTransform.sizeDelta = new Vector2(16, 3);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    public static void Run()
    {
        Directory.CreateDirectory(SceneDir);
        var title = MakeFont("Amiri-Bold.ttf", "Amiri-Bold SDF");
        var story = MakeFont("Amiri-Regular.ttf", "Amiri SDF");
        var ui = MakeFont("NotoSansArabic.ttf", "NotoSansArabic SDF");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        var cam = camGo.AddComponent<Camera>();
        camGo.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.09f, 0.06f, 0.04f);
        camGo.transform.position = new Vector3(0, 0, -10);

        var gold = new Color(1f, 0.78f, 0.42f);
        MakeText("Title", "بيت ستّي", title, 14, new Vector3(0, 1.6f, 0), gold);
        MakeText("Story", "كان يا ما كان، في قديم الزمان…", story, 6, new Vector3(0, -0.6f, 0), new Color(0.95f, 0.9f, 0.82f));
        MakeText("Subtitle", "مين انت يا تقبرني؟ — أنا سراج يا ستّي… حفيدك.", ui, 4.5f, new Vector3(0, -2.4f, 0), Color.white);

        EditorSceneManager.SaveScene(scene, $"{SceneDir}/00_ArabicTest.unity");

        // صورة تحقق
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), "Snapshots_ArabicTest.png"), tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;

        AssetDatabase.SaveAssets();
        Debug.Log("[BeitSitti] ARABIC DONE");
    }
}
