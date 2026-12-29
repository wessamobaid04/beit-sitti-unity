// سراج الإنسان: استيراد Humanoid + حركات Quaternius UAL (CC0) + فحص بصري بالـ batchmode
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

public static class BeitSittiSirajHuman
{
    const string CharFbx = "Assets/BeitSitti/Meshes/Characters/Human/Siraj_Rigged.fbx";
    const string TexDir = "Assets/BeitSitti/Meshes/Characters/Human/Siraj_Tex";
    const string MatPath = "Assets/BeitSitti/Materials/Characters/MAT_SirajHuman.mat";
    const string CtrlPath = "Assets/BeitSitti/Animations/Siraj_Human.controller";
    static readonly string[] UalFbx = { "Assets/BeitSitti/Animations/UAL/UAL1_Standard.fbx", "Assets/BeitSitti/Animations/UAL/UAL2_Standard.fbx" };
    static readonly string[] Wanted = { "Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Interact", "Idle_Lantern_Loop", "Idle_Talking_Loop", "Yes", "Idle_No_Loop", "Walk_Carry_Loop", "Push_Loop", "Sitting_Idle_Loop", "Jump_Start", "Jump_Loop", "Jump_Land", "Crouch_Idle_Loop", "Crouch_Fwd_Loop", "Consume", "PickUp_Table", "Sprint_Loop" };

    public static void Run()
    {
        // 1) الشخصية Humanoid
        var mi = (ModelImporter)AssetImporter.GetAtPath(CharFbx);
        mi.animationType = ModelImporterAnimationType.Human;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.importAnimation = false;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        mi.SaveAndReimport();
        Directory.CreateDirectory(TexDir);
        mi.ExtractTextures(TexDir);
        AssetDatabase.Refresh();
        var avatar = AssetDatabase.LoadAllAssetsAtPath(CharFbx).OfType<Avatar>().FirstOrDefault();
        Debug.Log("SIRAJ_AVATAR valid=" + (avatar && avatar.isValid) + " human=" + (avatar && avatar.isHuman));
        if (avatar && avatar.isHuman)
        {
            var hd = mi.humanDescription;
            foreach (var h in hd.human) Debug.Log("MAP " + h.humanName + " -> " + h.boneName);
        }
        // مادة URP
        Directory.CreateDirectory(Path.GetDirectoryName(MatPath));
        var tex = AssetDatabase.FindAssets("t:Texture2D", new[] { TexDir }).Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault();
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, MatPath); }
        mat.SetTexture("_BaseMap", tex); mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", 0.18f); mat.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(mat);
        foreach (var m in AssetDatabase.LoadAllAssetsAtPath(CharFbx).OfType<Material>())
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), mat);
        mi.SaveAndReimport();

        // 2) مكتبة الحركات Humanoid + loop
        var clips = new Dictionary<string, AnimationClip>();
        foreach (var p in UalFbx)
        {
            var ai = (ModelImporter)AssetImporter.GetAtPath(p);
            if (ai == null) { Debug.LogWarning("MISSING " + p); continue; }
            ai.animationType = ModelImporterAnimationType.Human;
            ai.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            ai.importAnimation = true;
            var src = ai.defaultClipAnimations;
            foreach (var c in src)
            {
                if (c.name.Contains("|")) c.name = c.name.Substring(c.name.IndexOf('|') + 1);
                bool loop = c.name.Contains("Loop") || c.name.StartsWith("Idle");
                c.loopTime = loop; c.loopPose = loop;
                c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = !c.name.EndsWith("_RM");
                c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = true;
            }
            ai.clipAnimations = src;
            ai.SaveAndReimport();
            foreach (var c in AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>())
                if (!c.name.StartsWith("__preview") && !clips.ContainsKey(c.name)) clips[c.name] = c;
        }
        Debug.Log("CLIPS " + clips.Count + ": " + string.Join(",", clips.Keys));

        // 3) Animator Controller: Idle افتراضي + Speed للمشي
        AssetDatabase.DeleteAsset(CtrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(CtrlPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Knock", AnimatorControllerParameterType.Trigger);
        var sm = ctrl.layers[0].stateMachine;
        var bt = new BlendTree { name = "Locomotion", blendParameter = "Speed", hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(bt, ctrl);
        if (clips.TryGetValue("Idle_Loop", out var idle)) bt.AddChild(idle, 0f);
        if (clips.TryGetValue("Walk_Loop", out var walk)) bt.AddChild(walk, 1.2f);
        if (clips.TryGetValue("Jog_Fwd_Loop", out var jog)) bt.AddChild(jog, 3f);
        var loco = sm.AddState("Locomotion"); loco.motion = bt; sm.defaultState = loco;
        foreach (var n in Wanted)
            if (clips.TryGetValue(n, out var c) && n != "Idle_Loop" && n != "Walk_Loop" && n != "Jog_Fwd_Loop") sm.AddState(n).motion = c;
        if (clips.TryGetValue("Interact", out var inter))
        {
            var st = sm.states.First(s => s.state.name == "Interact").state;
            var t = sm.AddAnyStateTransition(st); t.AddCondition(AnimatorConditionMode.If, 0, "Knock"); t.duration = 0.15f;
            var back = st.AddTransition(loco); back.hasExitTime = true; back.exitTime = 0.95f; back.duration = 0.2f;
        }
        AssetDatabase.SaveAssets();

        // 4) فحص بصري: صفّ إطارات لكل حركة
        RenderSheets(clips, mat);
    }

    static void RenderSheets(Dictionary<string, AnimationClip> clips, Material mat)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharFbx);
        var go = (GameObject)Object.Instantiate(prefab);
        go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
        foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.sharedMaterial = mat; r.updateWhenOffscreen = true; }
        var anim = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
        anim.avatar = AssetDatabase.LoadAllAssetsAtPath(CharFbx).OfType<Avatar>().FirstOrDefault();
        anim.applyRootMotion = false;
        var camGo = new GameObject("Cam"); var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.78f, 0.76f, 0.73f);
        cam.fieldOfView = 24; cam.nearClipPlane = 0.05f;
        var lightGo = new GameObject("Key"); var L = lightGo.AddComponent<Light>(); L.type = LightType.Directional; L.intensity = 2.2f; L.color = new Color(1f, 0.95f, 0.88f);
        lightGo.transform.rotation = Quaternion.Euler(35, 150, 0); L.shadows = LightShadows.Soft;
        var fill = new GameObject("Fill").AddComponent<Light>(); fill.type = LightType.Directional; fill.intensity = 0.7f; fill.color = new Color(0.75f, 0.85f, 1f); fill.transform.rotation = Quaternion.Euler(20, -60, 0);
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.45f);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * 2;
        var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.62f, 0.58f, 0.53f)); ground.GetComponent<Renderer>().sharedMaterial = gm;

        string outDir = "Renders/Characters/Rig/Unity"; Directory.CreateDirectory(outDir);
        const int W = 360, Hh = 540, N = 6;
        var rt = new RenderTexture(W * 2, Hh * 2, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;
        var show = new[] { "Idle_Loop", "Walk_Loop", "Interact", "Idle_Lantern_Loop", "Jog_Fwd_Loop", "Yes" };
        var views = new[] { ("front", 180f), ("side", 90f), ("q", 145f) };
        foreach (var name in show)
        {
            if (!clips.TryGetValue(name, out var clip)) continue;
            if (!AnimationMode.InAnimationMode()) AnimationMode.StartAnimationMode(); var graph = PlayableGraph.Create("s"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(graph, "o", anim);
            var cp = AnimationClipPlayable.Create(graph, clip); cp.SetApplyFootIK(true);
            /* sampling via AnimationMode */
            foreach (var (vn, yaw) in views)
            {
                var sheet = new Texture2D(W * N, Hh, TextureFormat.RGB24, false);
                for (int i = 0; i < N; i++)
                {
                    double t = clip.length * i / N;
                    AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(go, clip, (float)t); AnimationMode.EndSampling(); foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.forceMatrixRecalculationPerRender = true;
                    var rot = Quaternion.Euler(4, yaw, 0);
                    cam.transform.position = new Vector3(0, 0.95f, 0) + rot * new Vector3(0, 0, 4.6f);
                    cam.transform.LookAt(new Vector3(0, 0.86f, 0));
                    cam.Render();
                    RenderTexture.active = rt;
                    var big = new Texture2D(W * 2, Hh * 2, TextureFormat.RGB24, false); big.ReadPixels(new Rect(0, 0, W * 2, Hh * 2), 0, 0); big.Apply();
                    for (int y = 0; y < Hh; y++) for (int x = 0; x < W; x++)
                    {
                        var c = (big.GetPixel(2 * x, 2 * y) + big.GetPixel(2 * x + 1, 2 * y) + big.GetPixel(2 * x, 2 * y + 1) + big.GetPixel(2 * x + 1, 2 * y + 1)) * 0.25f;
                        sheet.SetPixel(i * W + x, y, c);
                    }
                    Object.DestroyImmediate(big);
                }
                File.WriteAllBytes($"{outDir}/{name}_{vn}.png", sheet.EncodeToPNG()); Object.DestroyImmediate(sheet);
            }
            graph.Destroy();
            Debug.Log("SHEET " + name);
        }
        // فيديو قصير: وقفة ← مشي ← ركض بخفة، كاميرا بتلف حواليه
        string vdir = outDir + "/video"; if (Directory.Exists(vdir)) Directory.Delete(vdir, true); Directory.CreateDirectory(vdir);
        var seq = new List<(string, float)> { ("Idle_Loop", 2.0f), ("Walk_Loop", 3.0f), ("Jog_Fwd_Loop", 2.0f) };
        var vrt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        cam.targetTexture = vrt; cam.fieldOfView = 26;
        int fidx = 0; float total = seq.Sum(s => s.Item2);
        foreach (var (cn, dur) in seq)
        {
            if (!clips.TryGetValue(cn, out var clip)) continue;
            for (float tt = 0; tt < dur; tt += 1f / 30f, fidx++)
            {
                AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(go, clip, tt % clip.length); AnimationMode.EndSampling();
                float yaw = 150f + 70f * (fidx / (30f * total));
                var rot = Quaternion.Euler(6, yaw, 0);
                cam.transform.position = new Vector3(0, 1.0f, 0) + rot * new Vector3(0, 0, 4.4f);
                cam.transform.LookAt(new Vector3(0, 0.85f, 0));
                cam.Render(); RenderTexture.active = vrt;
                var fr = new Texture2D(1280, 720, TextureFormat.RGB24, false); fr.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); fr.Apply();
                File.WriteAllBytes($"{vdir}/f_{fidx:0000}.png", fr.EncodeToPNG()); Object.DestroyImmediate(fr);
            }
        }
        AnimationMode.StopAnimationMode();
        Debug.Log("VIDEO frames " + fidx);
        RenderTexture.active = null;
    }
}
