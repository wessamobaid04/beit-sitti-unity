// بيبني تسلسل بداية اللعبة: 00_Boot (أول مرة ← المقدمة، بعدين ← المنيو)، 06_Intro_Video الجديد (IntroCinematic)،
// بيجهّز صور الترجمة واللوحات بـ Resources، وبيرتّب مشاهد البناء. تشغيل: BeitSitti/Start Flow/Build  أو  -executeMethod BeitSittiStartFlow.Run
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class BeitSittiStartFlow
{
    const string Root = "Assets/BeitSitti";
    const string ScenesDir = Root + "/Scenes";
    const string Res = Root + "/Resources";

    [MenuItem("BeitSitti/Start Flow/Build")]
    public static void Run()
    {
        // 1) Resources: الترجمة القديمة + الصور اللي جبناها
        Directory.CreateDirectory(Res + "/IntroSubs"); Directory.CreateDirectory(Res + "/StartFlow");
        string oldSubs = Root + "/Textures/IntroSubs";
        if (Directory.Exists(oldSubs))
            foreach (var f in Directory.GetFiles(oldSubs, "*.png"))
            {
                string dst = Res + "/IntroSubs/" + Path.GetFileName(f);
                if (!File.Exists(dst)) AssetDatabase.CopyAsset(f.Replace('\\', '/'), dst);
            }
        foreach (var n in new[] { "LN_Wipe_Dusty", "LN_Wipe_Clean" })
        {
            string src = Root + "/Textures/LampNight/" + n + ".png", dst = Res + "/StartFlow/" + n + ".png";
            if (File.Exists(src) && !File.Exists(dst)) AssetDatabase.CopyAsset(src, dst);
        }
        AssetDatabase.Refresh();
        foreach (var dir in new[] { Res + "/IntroSubs", Res + "/StartFlow" })
            foreach (var f in Directory.GetFiles(dir, "*.png"))
            {
                var ti = AssetImporter.GetAtPath(f.Replace('\\', '/')) as TextureImporter; if (!ti) continue;
                bool big = Path.GetFileName(f).StartsWith("LN_");
                ti.textureType = TextureImporterType.Default; ti.alphaIsTransparency = !big; ti.mipmapEnabled = false;
                ti.npotScale = TextureImporterNPOTScale.None; ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.maxTextureSize = 2048; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
            }

        // 2) شيدر المسح لازم يدخل بالبناء (بينلقى بـ Shader.Find)
        var wipeShader = Shader.Find("BeitSitti/ImageWipe");
        if (wipeShader)
        {
            var gs = AssetDatabase.LoadAssetAtPath<GraphicsSettings>("ProjectSettings/GraphicsSettings.asset");
            var so = new SerializedObject(gs); var arr = so.FindProperty("m_AlwaysIncludedShaders");
            bool has = false; for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == wipeShader) has = true;
            if (!has) { arr.InsertArrayElementAtIndex(arr.arraySize); arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = wipeShader; so.ApplyModifiedProperties(); }
        }

        // 3) 00_Boot
        string boot = ScenesDir + "/00_Boot.unity";
        var s0 = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("BootCam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 0;
        new GameObject("Boot").AddComponent<BeitSitti.BootLoader>();
        EditorSceneManager.SaveScene(s0, boot);

        // 4) 06_Intro_Video الجديد (القديم بينحفظ نسخة)
        string intro = ScenesDir + "/06_Intro_Video.unity", old = ScenesDir + "/06_Intro_Video_Old.unity";
        if (File.Exists(intro) && !File.Exists(old)) AssetDatabase.CopyAsset(intro, old);
        var s1 = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("IntroCinematic").AddComponent<BeitSitti.IntroCinematic>();
        if (!Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>())
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        EditorSceneManager.SaveScene(s1, intro);

        // 5) ترتيب البناء
        string[] first = { boot, intro, ScenesDir + "/00_MainMenu.unity", ScenesDir + "/40_Play_BeitSitti.unity", ScenesDir + "/41_Play_Ghouta.unity" };
        var list = first.Where(File.Exists).Select(p => new EditorBuildSettingsScene(p, true)).ToList();
        foreach (var sc in EditorBuildSettings.scenes) if (!list.Any(x => x.path == sc.path) && sc.path != old) list.Add(sc);
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("START FLOW DONE: " + string.Join(" | ", list.Select(x => Path.GetFileNameWithoutExtension(x.path))));
    }

    // نسخة تجربة للعبة بترتيب البداية (للفحص الآلي -flowtest)
    public static void BuildTestPlayer()
    {
        var scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).Take(5).ToArray();
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "C:/BeitSittiBuilds/StartFlow/BeitSitti.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        Debug.Log("FLOW BUILD: " + r.summary.result + " errors=" + r.summary.totalErrors + " scenes=" + string.Join(",", scenes));
    }
}
