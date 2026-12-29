// بيت ستّي — تركيب الحزم تلقائياً (Batchmode)
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

public static class BeitSittiPackageSetup
{
    static AddAndRemoveRequest _request;

    static readonly string[] Packages =
    {
        "com.unity.cinemachine",
        "com.unity.timeline",
        "com.unity.probuilder",
        "com.unity.visualeffectgraph",
        "com.unity.shadergraph",
        "com.nosuchstudio.rtltmpro",
    };

    public static void Run()
    {
        Debug.Log("[BeitSitti] Adding packages: " + string.Join(", ", Packages));
        _request = Client.AddAndRemove(Packages, null);
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        if (_request == null || !_request.IsCompleted) return;
        EditorApplication.update -= Poll;

        if (_request.Status == StatusCode.Success)
        {
            foreach (var p in _request.Result)
                Debug.Log($"[BeitSitti] PKG {p.name} {p.version}");
            Debug.Log("[BeitSitti] DONE OK");
            EditorApplication.Exit(0);
        }
        else
        {
            Debug.LogError("[BeitSitti] FAILED: " + _request.Error?.message);
            EditorApplication.Exit(1);
        }
    }
}

