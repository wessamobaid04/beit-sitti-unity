// لما Claude يفتح Unity لتجرّب: إذا لقى الملف OpenPlay.flag بيفتح مشهد بيت ستي وبيشغّل اللعب لحاله، وبيمسح الملف.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class BeitSittiOpenPlay
{
    const string Flag = "Tools/OpenPlay.flag";
    static BeitSittiOpenPlay() { EditorApplication.delayCall += Run; }

    static void Run()
    {
        if (!File.Exists(Flag) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        string scene = File.ReadAllText(Flag).Trim();
        File.Delete(Flag);
        if (string.IsNullOrEmpty(scene)) scene = "Assets/BeitSitti/Scenes/40_Play_BeitSitti.unity";
        EditorSceneManager.OpenScene(scene);
        EditorApplication.delayCall += () => EditorApplication.EnterPlaymode();
    }

    [MenuItem("Beit Sitti/Play/Open House + Play")]
    static void OpenAndPlay()
    {
        EditorSceneManager.OpenScene("Assets/BeitSitti/Scenes/40_Play_BeitSitti.unity");
        EditorApplication.EnterPlaymode();
    }
}
