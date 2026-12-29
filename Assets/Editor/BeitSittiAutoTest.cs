// بيبني نسخة لعب (exe) للفحص الآلي: بيت ستي + الغوطة.
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BeitSittiAutoTest
{
    public static void Build()
    {
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/BeitSitti/Scenes/40_Play_BeitSitti.unity", "Assets/BeitSitti/Scenes/41_Play_Ghouta.unity" },
            locationPathName = "C:/BeitSittiBuilds/AutoTest/BeitSitti.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        var r = BuildPipeline.BuildPlayer(opts);
        Debug.Log("[AUTOBUILD] " + r.summary.result + " errors=" + r.summary.totalErrors + " size=" + r.summary.totalSize);
        if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
