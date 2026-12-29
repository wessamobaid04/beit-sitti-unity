using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// «العب بالشاشة الكاملة»: بيبني اللعبة كاملة (كل مشاهد ترتيب البناء) وبيشغّلها بالشاشة الكاملة بلا Unity حواليها.
/// القائمة: BeitSitti > ▶ العب بالشاشة الكاملة  (أو F6). اللعبة بتنحط بـ C:/BeitSittiBuilds/Game
/// وفي اختصار عسطح المكتب «بيت ستي» بيشغّل آخر نسخة.
/// </summary>
public static class BeitSittiPlayFullscreen
{
    public const string ExePath = "C:/BeitSittiBuilds/Game/BeitSitti.exe";

    [MenuItem("BeitSitti/▶ Play Full Screen (build + run) _F6", priority = 0)]
    public static void BuildAndRun()
    {
        if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        if (!Build()) return;
        Process.Start(new ProcessStartInfo(ExePath) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(ExePath) });
    }

    [MenuItem("BeitSitti/▶ Run last full-screen build", priority = 1)]
    public static void RunLast()
    {
        if (!File.Exists(ExePath)) { BuildAndRun(); return; }
        Process.Start(new ProcessStartInfo(ExePath) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(ExePath) });
    }

    // للبناء من سطر الأوامر كمان: -executeMethod BeitSittiPlayFullscreen.Build
    public static bool Build()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToArray();
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = ExePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        bool ok = r.summary.result == BuildResult.Succeeded;
        Debug.Log("FULLSCREEN BUILD: " + r.summary.result + " errors=" + r.summary.totalErrors + " time=" + r.summary.totalTime);
        if (!ok && !Application.isBatchMode)
            EditorUtility.DisplayDialog("بيت ستي", "ما زبط البناء. شوف رسائل الـ Console.", "تمام");
        return ok;
    }
}
