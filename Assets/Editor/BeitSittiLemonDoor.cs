// باب الغوطة الجديد: شجرة ليمون ستي (بدل مرطبان المربى). بيحط LemonDive عالشجرة مع موادها.
using System.Linq;
using UnityEditor;
using UnityEngine;
using BeitSitti.Gameplay;

public static class BeitSittiLemonDoor
{
    public static LemonDive Add(GameObject lemonTree)
    {
        if (!lemonTree) { Debug.LogWarning("[Lemon] no lemon tree"); return null; }
        var canopy = lemonTree.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name.StartsWith("Canopy"));
        Vector3 core = lemonTree.transform.position + Vector3.up * 2.6f;
        if (canopy)
        {
            var rends = canopy.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0) { Bounds b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds); core = b.center; }
        }
        var go = new GameObject("LemonDoor (باب الغوطة)");
        go.transform.position = new Vector3(lemonTree.transform.position.x, 0, lemonTree.transform.position.z);
        var core_t = new GameObject("CanopyCore").transform; core_t.SetParent(go.transform, true); core_t.position = core;
        var d = go.AddComponent<LemonDive>();
        d.radius = 2.4f;
        if (canopy) d.canopyRenderers = canopy.GetComponentsInChildren<Renderer>(true);
        d.canopy = core_t;
        d.leafA = BeitSittiHubBright.ColMat("Dive_LeafA", new Color(0.22f, 0.55f, 0.18f), 0.55f, new Color(0.05f, 0.16f, 0.03f));
        d.leafB = BeitSittiHubBright.ColMat("Dive_LeafB", new Color(0.45f, 0.72f, 0.22f), 0.5f, new Color(0.12f, 0.2f, 0.04f));
        d.tubeMat = BeitSittiHubBright.ColMat("Dive_Tube", new Color(0.12f, 0.33f, 0.1f), 0.2f, new Color(0.06f, 0.14f, 0.04f));
        d.lemonMat = BeitSittiHubBright.ColMat("Dive_Lemon", new Color(1f, 0.85f, 0.1f), 0.6f, new Color(0.45f, 0.32f, 0.02f));
        d.petalMat = BeitSittiHubBright.ColMat("Dive_Petal", new Color(1f, 0.98f, 0.92f), 0.2f, new Color(1.2f, 1.1f, 0.9f));
        d.glowMat = BeitSittiHubBright.ColMat("Dive_Glow", new Color(1f, 0.9f, 0.6f), 0f, new Color(6f, 4.6f, 2.4f));
        foreach (var m in new[] { d.leafA, d.leafB, d.petalMat, d.tubeMat })
        { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; EditorUtility.SetDirty(m); }
        Debug.Log("[Lemon] door at " + go.transform.position + " core " + core);
        return d;
    }
}
