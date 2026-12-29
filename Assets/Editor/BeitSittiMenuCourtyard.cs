// بيبني القائمة الرئيسية الجديدة (00_MainMenu): لوحة الحوش المشمس بالعمق + سراج قاعد عالبحرة + أزرار دهبية.
// وبيعمل ريندر معاينة (صور + فريمات فيديو) بدون Play Mode.
using System.IO;
using System.Linq;
using BeitSitti;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public static class BeitSittiMenuCourtyard
{
    const string Root = "Assets/BeitSitti";
    const string TEX = Root + "/Textures/Menu";
    const string SNAP = Root + "/Snapshots";
    const float FOV = 30f, QD = 10f, ZS = 6f;
    static readonly Vector2 SEAT_PX = new Vector2(1165, 830);
    static readonly Vector2 BOOK_PX = new Vector2(373, 880);
    const float BODY_PX = 178f;

    static Vector2 QuadSize() { float h = 2f * QD * Mathf.Tan(FOV * 0.5f * Mathf.Deg2Rad); return new Vector2(h * 16f / 9f, h); }
    static Vector2 UV(Vector2 px) => new Vector2(px.x / 1920f, 1f - px.y / 1080f);
    static Vector3 Ray(Vector2 uv, float z) { var q = QuadSize(); return new Vector3((uv.x - 0.5f) * q.x, (uv.y - 0.5f) * q.y, QD) * (z / QD); }

    static T Imp<T>(string p, System.Action<TextureImporter> f) where T : Object
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(p); f(ti); ti.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<T>(p);
    }
    static Material Mat(string name, Shader sh)
    {
        string p = $"{Root}/Materials/MAT_MenuC_{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); } else m.shader = sh;
        return m;
    }
    static Material Fx(string name, Texture t, Color c, bool additive)
    {
        var m = Mat(name, Shader.Find("BeitSitti/SpriteFX"));
        m.SetTexture("_MainTex", t); m.SetColor("_Color", c);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        EditorUtility.SetDirty(m); return m;
    }
    static Texture2D SoftTex()
    {
        string p = TEX + "/T_Menu_Soft.png";
        if (!File.Exists(p))
        {
            int N = 128; var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float d = new Vector2(x - N / 2f + 0.5f, y - N / 2f + 0.5f).magnitude / (N / 2f);
                    float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a); a *= a;
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            File.WriteAllBytes(p, t.EncodeToPNG()); AssetDatabase.ImportAsset(p);
        }
        return Imp<Texture2D>(p, ti => { ti.textureType = TextureImporterType.Default; ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; });
    }
    static GameObject FxQuad(string n, Transform p, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = n; g.transform.SetParent(p, false);
        Object.DestroyImmediate(g.GetComponent<Collider>()); var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return g;
    }
    static Image Img(string n, Transform p, Sprite s, Vector2 pos)
    {
        var g = new GameObject(n, typeof(RectTransform), typeof(Image)); g.transform.SetParent(p, false);
        var im = g.GetComponent<Image>(); im.sprite = s; im.preserveAspect = true; im.raycastTarget = false;
        var rt = (RectTransform)g.transform; rt.sizeDelta = s ? new Vector2(s.rect.width, s.rect.height) : new Vector2(1920, 1080); rt.anchoredPosition = pos; return im;
    }
    static Sprite Spr(string file) => Imp<Sprite>($"{TEX}/{file}", ti => { ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.maxTextureSize = 2048; });

    public static void Run()
    {
        AssetDatabase.Refresh();
        // ---- الصور ----
        var paint = Imp<Texture2D>(TEX + "/T_Menu_Courtyard.png", ti => { ti.maxTextureSize = 4096; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp; ti.npotScale = TextureImporterNPOTScale.None; ti.anisoLevel = 4; });
        var depth = Imp<Texture2D>(TEX + "/T_Menu_Depth.png", ti => { ti.sRGBTexture = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.mipmapEnabled = false; ti.wrapMode = TextureWrapMode.Clamp; ti.npotScale = TextureImporterNPOTScale.None; });
        var mask = Imp<Texture2D>(TEX + "/T_Menu_Mask.png", ti => { ti.sRGBTexture = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.mipmapEnabled = false; ti.wrapMode = TextureWrapMode.Clamp; ti.npotScale = TextureImporterNPOTScale.None; });
        var soft = SoftTex();
        var sTitle = Spr("T_Title.png"); var sSub = Spr("T_Sub.png");
        string[] bn = { "Start", "Settings", "Quit" };
        var sN = bn.Select(n => Spr($"B_{n}.png")).ToArray(); var sG = bn.Select(n => Spr($"B_{n}_Hover.png")).ToArray();

        var pm = Mat("Painting", Shader.Find("BeitSitti/PaintedParallax"));
        pm.SetTexture("_MainTex", paint); pm.SetTexture("_DepthTex", depth); pm.SetTexture("_MaskTex", mask); pm.SetFloat("_Focus", 0.3f); EditorUtility.SetDirty(pm);

        // ---- المشهد ----
        string scenePath = Root + "/Scenes/00_MainMenu.unity", oldPath = Root + "/Scenes/00_MainMenu_OldNight.unity";
        if (!File.Exists(oldPath) && File.Exists(scenePath)) AssetDatabase.CopyAsset(scenePath, oldPath);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.95f, 0.95f, 1f); RenderSettings.ambientEquatorColor = new Color(0.95f, 0.85f, 0.7f); RenderSettings.ambientGroundColor = new Color(0.6f, 0.5f, 0.4f);

        var world = new GameObject("MENU_WORLD (الحوش)").transform;
        var camGo = new GameObject("MenuCamera"); camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = FOV; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(1f, 0.93f, 0.8f); cam.allowHDR = true;
        var cad = camGo.AddComponent<UniversalAdditionalCameraData>(); cad.renderPostProcessing = true; cad.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        camGo.AddComponent<AudioListener>();

        // فوليوم: بلوم خفيف بس للشعلة (عتبة عالية حتى ما تتغيّر ألوان اللوحة)
        var vgo = new GameObject("MenuVolume"); var vol = vgo.AddComponent<Volume>(); vol.isGlobal = true;
        string vp = Root + "/Volumes/VP_MenuCourtyard.asset"; if (File.Exists(vp)) AssetDatabase.DeleteAsset(vp);
        Directory.CreateDirectory(Root + "/Volumes");
        var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, vp);
        var bloom = prof.Add<Bloom>(true); bloom.threshold.Override(1.05f); bloom.intensity.Override(0.7f); bloom.scatter.Override(0.65f);
        var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.None);
        EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets(); vol.sharedProfile = prof;

        var q = QuadSize();
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad); quad.name = "Painting_Courtyard"; quad.transform.SetParent(world, false);
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.transform.localPosition = new Vector3(0, 0, QD); quad.transform.localScale = new Vector3(q.x, q.y, 1f);
        var qr = quad.GetComponent<MeshRenderer>(); qr.sharedMaterial = pm; qr.shadowCastingMode = ShadowCastingMode.Off;

        var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.color = new Color(1f, 0.93f, 0.8f); sun.intensity = 1.3f;
        sun.transform.rotation = Quaternion.Euler(40f, 35f, 0f); sun.shadows = LightShadows.None;

        // ---- سراج ----
        var sirajRoot = new GameObject("SirajSeat").transform; sirajRoot.SetParent(world, false);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Siraj_Flame.prefab");
        var sj = (GameObject)PrefabUtility.InstantiatePrefab(prefab); sj.transform.SetParent(sirajRoot, false);
        sj.transform.localRotation = Quaternion.Euler(0, 180f - 14f, 0);
        var flame = sj.GetComponentInChildren<SirajFlame>(true);
        var bodyR = sj.GetComponentsInChildren<Renderer>(true).First(r => r.name == "Siraj_Body");
        var b = bodyR.bounds;
        float ppu = 1080f / (2f * ZS * Mathf.Tan(FOV * 0.5f * Mathf.Deg2Rad));
        float baseScale = BODY_PX / (b.size.y * ppu);
        Vector3 bottom = new Vector3(b.center.x, b.min.y, b.center.z) - sirajRoot.position;
        sj.transform.localPosition = -bottom;        // أسفل الجسم = نقطة القعدة
        Vector3 seat = Ray(UV(SEAT_PX), ZS);
        sirajRoot.localPosition = seat; sirajRoot.localScale = Vector3.one * baseScale;
        flame.sit = 1f; flame.happy = 0.35f;
        if (flame.flameLight) flame.flameLight.range = 0.6f;

        var halo = FxQuad("Siraj_Halo", world, Fx("Halo", soft, new Color(1f, 0.6f, 0.2f, 0.35f), true));
        var pool = FxQuad("Siraj_WarmPool", world, Fx("Pool", soft, new Color(1f, 0.62f, 0.25f, 0.35f), true));
        pool.transform.localScale = new Vector3(1.1f, 0.45f, 1f);
        var flash = FxQuad("Book_Flash", world, Fx("BookFlash", soft, new Color(1f, 0.8f, 0.45f, 0f), true));

        // ---- ذرات ضو دهبية ----
        var mg = new GameObject("GoldenMotes"); mg.transform.SetParent(world, false); mg.transform.localPosition = new Vector3(0.6f, 0.3f, 8f);
        var ps = mg.AddComponent<ParticleSystem>();
        var main = ps.main; main.loop = true; main.prewarm = true; main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.07f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.06f); main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.45f, 0.9f), new Color(1f, 0.97f, 0.8f, 0.7f));
        main.maxParticles = 90; main.simulationSpace = ParticleSystemSimulationSpace.Local; main.playOnAwake = true;
        var emi = ps.emission; emi.rateOverTime = 9f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(8f, 4.2f, 1.5f);
        var nz = ps.noise; nz.enabled = true; nz.strength = 0.12f; nz.frequency = 0.25f; nz.scrollSpeed = 0.1f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0, 1) });
        col.color = gr;
        var pr = mg.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = Fx("Motes", soft, Color.white, true);

        // ---- الواجهة ----
        var cgo = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
        var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
        var uiRoot = new GameObject("UI", typeof(RectTransform), typeof(CanvasGroup)); uiRoot.transform.SetParent(cgo.transform, false);
        var urt = (RectTransform)uiRoot.transform; urt.anchorMin = Vector2.zero; urt.anchorMax = Vector2.one; urt.offsetMin = urt.offsetMax = Vector2.zero;
        float X = 1480 - 960;
        var title = Img("Title_BeitSitti", uiRoot.transform, sTitle, new Vector2(X, 540 - 285));
        Img("Subtitle", uiRoot.transform, sSub, new Vector2(X + 20, 540 - 500));
        var mm = new GameObject("MAIN_MENU").AddComponent<MainMenuCourtyard>();
        float[] ys = { 652, 758, 852 };
        var btns = new MenuButton[3];
        for (int i = 0; i < 3; i++)
        {
            var g = new GameObject("Btn_" + bn[i], typeof(RectTransform)); g.transform.SetParent(uiRoot.transform, false);
            var rt = (RectTransform)g.transform; rt.sizeDelta = new Vector2(sG[i].rect.width, sG[i].rect.height); rt.anchoredPosition = new Vector2(X + 60, 540 - ys[i]);
            var hit = g.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true;
            var n = Img("Normal", g.transform, sN[i], Vector2.zero); var gl = Img("Glow", g.transform, sG[i], Vector2.zero); gl.color = new Color(1, 1, 1, 0);
            var mb = g.AddComponent<MenuButton>(); mb.menu = mm; mb.index = i; mb.normal = n; mb.glow = gl; mb.targetGraphic = hit; mb.transition = Selectable.Transition.None;
            btns[i] = mb;
        }
        var fade = Img("Fade", cgo.transform, null, Vector2.zero); var frt = (RectTransform)fade.transform; frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = frt.offsetMax = Vector2.zero;
        fade.color = new Color(1, 0.93f, 0.8f, 1f);
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.GetComponent<EventSystem>().firstSelectedGameObject = btns[0].gameObject;

        mm.cam = cam; mm.paintMat = pm; mm.quadDist = QD; mm.quadSize = q; mm.focus = 0.3f;
        mm.siraj = flame; mm.sirajRoot = sirajRoot; mm.sirajBase = seat; mm.sirajDepthZ = ZS; mm.baseScale = baseScale;
        var dtex = depth; mm.seatDepth = 117f / 255f;
        mm.halo = halo.transform; mm.pool = pool.transform; mm.bookFlash = flash.transform; mm.bookUV = UV(BOOK_PX);
        mm.ui = uiRoot.GetComponent<CanvasGroup>(); mm.title = (RectTransform)title.transform; mm.buttons = btns; mm.fade = fade; mm.motes = ps;
        mm.Step(0f);

        EditorSceneManager.SaveScene(scene, scenePath);
        var list = EditorBuildSettings.scenes.ToList();
        if (!list.Any(s => s.path == scenePath)) list.Insert(0, new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log($"MENU COURTYARD saved. baseScale={baseScale} bodyH={b.size.y}");
        if (!System.Environment.GetCommandLineArgs().Contains("-noVideo")) Render(mm, flame, cam, ps);
        Debug.Log("MENU COURTYARD DONE");
    }

    static void Render(MainMenuCourtyard mm, SirajFlame flame, Camera cam, ParticleSystem motes)
    {
        bool full = System.Environment.GetCommandLineArgs().Contains("-fullVideo");
        string dir = Path.GetFullPath("Renders/MenuCourtyard"); if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir);
        const int W = 1920, H = 1080, FPS = 30;
        float END = full ? 12.4f : 4.4f;
        var rtBig = new RenderTexture(W * 2, H * 2, 24, RenderTextureFormat.ARGBHalf) { antiAliasing = 1 };
        var rt = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32); var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        cam.targetTexture = rtBig;
        mm.externalTime = true; flame.externalTime = true; mm.time = 0f; flame.simTime = 0f;
        motes.Simulate(4f, true, true, false);
        int fr = 0; const float dt = 1f / FPS; var done = new System.Collections.Generic.HashSet<string>();
        for (float t = 0; t < END; t += dt, fr++)
        {
            // سيناريو المعاينة: الماوس بيتحرك، تأشير عالأزرار، وبعدين «ابدأ»
            mm.pointer = new Vector2(Mathf.Sin(t * 0.5f) * 0.6f, Mathf.Sin(t * 0.37f) * 0.4f);
            if (full)
            {
                mm.hover = t > 3.2f && t < 5.0f ? 0 : t > 5.0f && t < 6.4f ? 1 : t > 6.4f && t < 7.8f ? 2 : t > 7.8f ? 0 : -1;
                if (t >= 8.4f && mm.startAt < 0) mm.Click(0);
            }
            mm.Step(dt);
            if (flame.embers) flame.embers.Simulate(dt, true, false, false);
            Canvas.ForceUpdateCanvases();
            cam.Render(); Graphics.Blit(rtBig, rt);
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, $"f_{fr:0000}.jpg"), tex.EncodeToJPG(95));
            void Still(string n, float at) { if (t >= at && done.Add(n)) File.WriteAllBytes($"{SNAP}/{n}.png", tex.EncodeToPNG()); }
            Still("MenuC_01_Idle", 2.8f);
            if (full) { Still("MenuC_02_HoverStart", 4.4f); Still("MenuC_03_HoverQuit", 7.4f); Still("MenuC_04_Fly", 9.3f); Still("MenuC_05_Dive", 11.0f); }
        }
        cam.targetTexture = null; rtBig.Release(); rt.Release();
        mm.externalTime = false; flame.externalTime = false;
        Debug.Log($"MENU COURTYARD frames {fr}");
    }
}
