using UnityEditor;
using UnityEngine;

/// <summary>
/// لما تضغط Play جوّا Unity: شاشة اللعب (Game) بتكبر لتعبّي كل نافذة Unity، وبترجع متل ما كانت لما توقف.
/// (اللعبة المبنية أصلاً بتفتح بالشاشة الكاملة.) لتطفيها: BeitSitti > Play Maximized.
/// </summary>
[InitializeOnLoad]
public static class BeitSittiPlayMaximized
{
    const string Key = "BeitSitti.PlayMaximized";
    const string MenuPath = "BeitSitti/Play Maximized";

    static BeitSittiPlayMaximized()
    {
        EditorApplication.playModeStateChanged -= OnPlay;
        EditorApplication.playModeStateChanged += OnPlay;
    }

    static bool On => EditorPrefs.GetBool(Key, true);

    [MenuItem(MenuPath)]
    static void Toggle() => EditorPrefs.SetBool(Key, !On);

    [MenuItem(MenuPath, true)]
    static bool ToggleCheck() { Menu.SetChecked(MenuPath, On); return true; }

    static EditorWindow GameView()
    {
        var t = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        return t == null ? null : EditorWindow.GetWindow(t, false, null, false);
    }

    static void OnPlay(PlayModeStateChange s)
    {
        if (!On) return;
        if (s == PlayModeStateChange.EnteredPlayMode)
        {
            var gv = GameView();
            if (gv != null) { gv.maximized = true; gv.Focus(); }
        }
        else if (s == PlayModeStateChange.EnteredEditMode)
        {
            var gv = GameView();
            if (gv != null && gv.maximized) gv.maximized = false;
        }
    }
}
