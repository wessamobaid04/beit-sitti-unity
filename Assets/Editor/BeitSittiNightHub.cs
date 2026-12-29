using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// بيت ستي بالليل متل فيديو السراج: أداة لمعرفة شكل الحوش (حيطان، درج، ليوان...) قبل البناء
public static partial class BeitSittiNightHub
{
    public static void Dump()
    {
        EditorSceneManager.OpenScene("Assets/BeitSitti/Scenes/40_Play_BeitSitti.unity", OpenSceneMode.Single);
        var sb = new StringBuilder();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(t => t.parent == null || t.parent.parent == null).OrderBy(t => t.name))
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) { sb.AppendLine($"{Path(t)}  (no renderers) pos {t.position}"); continue; }
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            sb.AppendLine($"{Path(t)}  n={rs.Length}  center {b.center:F1} size {b.size:F1}  mats {string.Join(",", rs.Select(r => r.sharedMaterial ? r.sharedMaterial.name : "-").Distinct().Take(5))}");
        }
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) sb.AppendLine($"LIGHT {l.name} {l.type} {l.color} i={l.intensity} at {l.transform.position:F1}");
        File.WriteAllText("Logs/hub_dump.txt", sb.ToString());
        Debug.Log("DUMP DONE");
    }
    static string Path(Transform t) => t.parent ? t.parent.name + "/" + t.name : t.name;
}
