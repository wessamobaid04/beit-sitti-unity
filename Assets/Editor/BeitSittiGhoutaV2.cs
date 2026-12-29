// الغوطة الشرقية — النسخة الجديدة: عالم مبني من الصفر بخامات حقيقية (Poly Haven)، شمس ذهبية،
// بساتين ليمون، سواقي بتجري، أرانب غبرة، وساحة "جدّو الليمون" بالآخر، وتلات قطع من ذكرى ستي.
// إذا ملفات Quaternius MegaKit موجودة بـ ThirdParty/Quaternius، الشجر والعشب والورد بيجي منها؛
// إذا لأ، في شجر بديل مبني بالكود.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeitSitti;
using BeitSitti.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class BeitSittiPlayable
{
    const string PHDir = "Assets/BeitSitti/ThirdParty/PolyHaven/";
    const string QDir = "Assets/BeitSitti/ThirdParty/Quaternius";
    static System.Random grng;
    static float R01() => (float)grng.NextDouble();
    static float Rr(float a, float b) => a + (b - a) * R01();

    static Texture2D PH(string f, bool normal = false)
    {
        string path = PHDir + f;
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null && normal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material GMat(string name, string texId, Color tint, float tile, float smooth = 0.1f, float bump = 1f)
    {
        var m = Mat(name, tint, 0f, smooth);
        if (texId != null)
        {
            m.SetTexture("_BaseMap", PH(texId + "_diff.jpg")); m.SetTextureScale("_BaseMap", Vector2.one * tile);
            var n = PH(texId + "_nor.jpg", true);
            if (n) { m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); }
        }
        m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black);
        EditorUtility.SetDirty(m);
        return m;
    }

    internal static Texture2D NoiseTex(string name, Color a, Color b, float scale, bool normal = false)
    {
        string path = MatDir + name + ".png";
        int N = 256; var t = new Texture2D(N, N, TextureFormat.RGBA32, true);
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                // ضجيج بيتكرّر بلا خطوط (tileable) بجمع 4 زوايا
                float u = x / (float)N, v = y / (float)N;
                float n = 0;
                for (int o = 0; o < 3; o++)
                {
                    float f = scale * (1 << o);
                    float n00 = Mathf.PerlinNoise(u * f, v * f), n10 = Mathf.PerlinNoise((u - 1) * f, v * f), n01 = Mathf.PerlinNoise(u * f, (v - 1) * f), n11 = Mathf.PerlinNoise((u - 1) * f, (v - 1) * f);
                    float nn = Mathf.Lerp(Mathf.Lerp(n00, n10, u), Mathf.Lerp(n01, n11, u), v);
                    n += nn / (1 << o);
                }
                n /= 1.75f;
                t.SetPixel(x, y, Color.Lerp(a, b, Mathf.SmoothStep(0, 1, n)));
            }
        t.Apply();
        if (normal)
        {
            var nt = new Texture2D(N, N, TextureFormat.RGBA32, true);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float h = t.GetPixel(x, y).grayscale, hx = t.GetPixel((x + 1) % N, y).grayscale, hy = t.GetPixel(x, (y + 1) % N).grayscale;
                    var nv = new Vector3((h - hx) * 6f, (h - hy) * 6f, 1f).normalized;
                    nt.SetPixel(x, y, new Color(nv.x * 0.5f + 0.5f, nv.y * 0.5f + 0.5f, nv.z * 0.5f + 0.5f, 1));
                }
            nt.Apply(); t = nt;
        }
        File.WriteAllBytes(path, t.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.wrapMode = TextureWrapMode.Repeat; if (normal) imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    internal static Material SoftMat(string name, Color a, Color b, float noiseScale, float smooth)
    {
        var m = Mat(name, Color.white, 0f, smooth);
        m.SetTexture("_BaseMap", NoiseTex("Soft_" + name, a, b, noiseScale));
        m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP");
        m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ───────────── مكتبة الطبيعة (Quaternius إذا موجودة) ─────────────
    static List<GameObject> qTrees, qBushes, qGrass, qFlowers, qRocks;
    static void LoadNatureKit()
    {
        qTrees = new List<GameObject>(); qBushes = new List<GameObject>(); qGrass = new List<GameObject>(); qFlowers = new List<GameObject>(); qRocks = new List<GameObject>();
        if (!AssetDatabase.IsValidFolder(QDir)) { Debug.Log("[Ghouta] no Quaternius kit, using built-in trees"); return; }
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { QDir }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid); var n = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!go) continue;
            if (n.Contains("pine") || n.Contains("dead") || n.Contains("twisted") || n.Contains("palm") || n.Contains("petal") || n.Contains("fern") || n.Contains("big") || n.Contains("rockpath") || n.Contains("plant_7")) continue;
            if (n.Contains("tree")) qTrees.Add(go);
            else if (n.Contains("bush")) qBushes.Add(go);
            else if (n.Contains("grass")) qGrass.Add(go);
            else if (n.Contains("flower") || n.Contains("plant") || n.Contains("clover") || n.Contains("mushroom")) qFlowers.Add(go);
            else if (n.Contains("rock") || n.Contains("pebble")) qRocks.Add(go);
        }
        Debug.Log($"[Ghouta] kit: trees {qTrees.Count} bushes {qBushes.Count} grass {qGrass.Count} flowers {qFlowers.Count} rocks {qRocks.Count}");
    }

    // مواد الكيت: نسخ URP ناعمة (ورق بشفافية مقصوصة ووجهين، ألوان مشبّعة شوي متل الكرتون)
    static Dictionary<string, Material> kitMats = new Dictionary<string, Material>();
    static Material KitMat(Material src)
    {
        if (!src) return src;
        string n = src.name.Replace(" (Instance)", "");
        if (kitMats.TryGetValue(n, out var cached)) return cached;
        var tex = src.mainTexture as Texture2D;
        if (n.StartsWith("Leaves_TwistedTree")) tex = AssetDatabase.LoadAssetAtPath<Texture2D>(QDir + "/Textures/Leaves_NormalTree_C.png");   // ورق أخضر بدل الخريفي
        bool foliage = n.Contains("Leaves") || n.Contains("Grass") || n.Contains("Flowers");
        Color tint = Color.white;
        if (n.StartsWith("Leaves_NormalTree")) tint = new Color(0.86f, 1.0f, 0.78f);
        else if (n == "Leaves") tint = new Color(0.9f, 1.0f, 0.82f);
        else if (n == "Grass") tint = new Color(0.9f, 1.0f, 0.75f);
        else if (n.StartsWith("Bark")) tint = new Color(1.0f, 0.92f, 0.85f);
        var m = Mat("Kit_" + n, tint, 0f, foliage ? 0.12f : 0.06f);
        if (tex) m.SetTexture("_BaseMap", tex);
        if (n.StartsWith("Bark"))
        {
            var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(QDir + "/Textures/" + n + "_Normal.png");
            if (nor)
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(QDir + "/Textures/" + n + "_Normal.png");
                if (imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
                m.SetTexture("_BumpMap", nor); m.SetFloat("_BumpScale", 0.6f); m.EnableKeyword("_NORMALMAP");
            }
        }
        if (foliage)
        {
            m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", 0.45f); m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0); m.doubleSidedGI = true;
            m.renderQueue = (int)RenderQueue.AlphaTest;
        }
        m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black);
        EditorUtility.SetDirty(m);
        kitMats[n] = m;
        return m;
    }
    static void FixKit(GameObject g)
    {
        foreach (var r in g.GetComponentsInChildren<Renderer>())
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++) ms[i] = KitMat(ms[i]);
            r.sharedMaterials = ms;
        }
    }

    static GameObject PlaceModel(GameObject model, Transform parent, Vector3 pos, float height, float rotY)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(model);
        FixKit(g);
        g.transform.SetParent(parent, true); g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, rotY, 0);
        var rs = g.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return g;
        Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        if (height > 0 && b.size.y > 0.001f) g.transform.localScale *= height / b.size.y;
        rs = g.GetComponentsInChildren<Renderer>(); b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        g.transform.position += Vector3.up * (pos.y - b.min.y);
        return g;
    }

    // شجرة ليمون (موديل أو بديل) + حبات ليمون صفرا وزهر ليمون أبيض
    static void LemonTree(Transform parent, Vector3 pos, float size, Material bark, Material leaf, Material fruit, bool collide = true)
    {
        var root = Group("LemonTree (ليمون)", parent); root.position = pos;
        Bounds canopy;
        if (qTrees != null && qTrees.Count > 0)
        {
            var m = qTrees[grng.Next(qTrees.Count)];
            var g = PlaceModel(m, root, pos, 4.6f * size, Rr(0, 360));
            // الغصن = الريندرر يلي مادته ورق
            canopy = new Bounds(pos + Vector3.up * 3f, Vector3.one * 2f); bool first = true;
            foreach (var r in g.GetComponentsInChildren<Renderer>())
                if (r.sharedMaterials.Any(mm => mm && mm.name.Contains("Leaves")))
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (r.sharedMaterials.Length > 1 && mf) { var bb = r.bounds; if (first) { canopy = bb; first = false; } else canopy.Encapsulate(bb); }
                    else { if (first) { canopy = r.bounds; first = false; } else canopy.Encapsulate(r.bounds); }
                }
            canopy = new Bounds(canopy.center + Vector3.up * canopy.extents.y * 0.15f, new Vector3(canopy.size.x * 0.82f, canopy.size.y * 0.62f, canopy.size.z * 0.82f));
            g.AddComponent<Sway>().amount = 0.6f;
        }
        else
        {
            float h = 2.0f * size;
            var trunk = Prim(PrimitiveType.Cylinder, root, "Trunk", pos + Vector3.up * h * 0.5f, new Vector3(0.22f, h * 0.5f, 0.22f) * size, bark, Rr(0, 360), false);
            trunk.transform.rotation = Quaternion.Euler(Rr(-5, 5), Rr(0, 360), Rr(-5, 5));
            Vector3 c = pos + Vector3.up * (h + 0.6f * size);
            canopy = new Bounds(c, Vector3.one * 2.6f * size);
            int blobs = 7 + grng.Next(4);
            for (int i = 0; i < blobs; i++)
            {
                var o = new Vector3(Rr(-1, 1), Rr(-0.5f, 0.8f), Rr(-1, 1)) * 0.9f * size;
                var b = Prim(PrimitiveType.Sphere, root, "LeafBlob", c + o, Vector3.one * Rr(1.1f, 1.6f) * size, leaf, 0, false);
                b.transform.localScale = new Vector3(b.transform.localScale.x, b.transform.localScale.y * 0.82f, b.transform.localScale.z);
                b.AddComponent<Sway>().amount = 1.2f;
            }
        }
        // ليمون: حبات بيضاوية صفرا على سطح الغصن + زهر ليمون أبيض زغير
        int n = 18 + grng.Next(10);
        for (int i = 0; i < n; i++)
        {
            float u = Rr(0, Mathf.PI * 2), v = Rr(-0.7f, 0.5f), cv = Mathf.Sqrt(1 - v * v);
            var d = new Vector3(Mathf.Cos(u) * cv, v, Mathf.Sin(u) * cv);
            var p = canopy.center + Vector3.Scale(d, canopy.extents) * Rr(0.9f, 1.02f);
            float r = Rr(0.11f, 0.15f) * Mathf.Max(0.8f, size);
            var lm = Prim(PrimitiveType.Sphere, root, "Lemon", p, new Vector3(r, r * 1.3f, r), fruit, 0, false);
            lm.transform.rotation = Quaternion.Euler(Rr(-25, 25), Rr(0, 360), Rr(-25, 25));
        }
        if (lemonBlossomMat)
            for (int i = 0; i < 10; i++)
            {
                float u = Rr(0, Mathf.PI * 2), v = Rr(-0.3f, 0.8f), cv = Mathf.Sqrt(1 - v * v);
                var d = new Vector3(Mathf.Cos(u) * cv, v, Mathf.Sin(u) * cv);
                Prim(PrimitiveType.Sphere, root, "LemonBlossom", canopy.center + Vector3.Scale(d, canopy.extents) * 1.01f, Vector3.one * 0.07f, lemonBlossomMat, 0, false);
            }
        if (collide)
        {
            var col = root.gameObject.AddComponent<CapsuleCollider>(); col.center = Vector3.up * 1.2f; col.radius = 0.3f * size; col.height = 2.4f;
        }
    }

    static void Tuft(Transform parent, Vector3 pos, Material grass, Material[] flowers)
    {
        if (qGrass != null && qGrass.Count > 0 && R01() < 0.7f) { DropShadows(PlaceModel(qGrass[grng.Next(qGrass.Count)], parent, pos, Rr(0.35f, 0.7f), Rr(0, 360))); return; }
        if (qFlowers != null && qFlowers.Count > 0 && R01() < 0.75f) { DropShadows(PlaceModel(qFlowers[grng.Next(qFlowers.Count)], parent, pos, Rr(0.35f, 0.65f), Rr(0, 360))); return; }
        if (qBushes != null && qBushes.Count > 0) { PlaceModel(qBushes[grng.Next(qBushes.Count)], parent, pos, Rr(0.6f, 1.1f), Rr(0, 360)); return; }
        // بديل: عشبة (أوراق مسطّحة مايلة) وأحياناً زهرة
        var g = Group("GrassTuft", parent); g.position = pos;
        for (int i = 0; i < 5; i++)
        {
            var b = Prim(PrimitiveType.Cube, g, "Blade", pos + new Vector3(Rr(-0.08f, 0.08f), 0.14f, Rr(-0.08f, 0.08f)), new Vector3(0.03f, 0.3f, 0.008f) * Rr(0.7f, 1.3f), grass, Rr(0, 360), false);
            b.transform.rotation = Quaternion.Euler(Rr(-20, 20), Rr(0, 360), Rr(-20, 20));
            b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        if (R01() < 0.3f) Prim(PrimitiveType.Sphere, g, "Flower", pos + Vector3.up * Rr(0.25f, 0.35f), Vector3.one * 0.08f, flowers[grng.Next(flowers.Length)], 0, false);
    }

    static void DropShadows(GameObject g) { foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off; }

    static Material lemonBlossomMat;

    // ───────────── جدّو الليمون ─────────────
    static Mesh LatheMesh(string name, Vector2[] prof, int seg = 32)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int i = 0; i < prof.Length; i++) for (int s = 0; s <= seg; s++)
            {
                float a = s / (float)seg * Mathf.PI * 2f;
                float wob = 1f + 0.06f * Mathf.Sin(a * 5f + i * 1.3f);   // جذع مو مدوّر تمام (أطبع)
                v.Add(new Vector3(Mathf.Cos(a) * prof[i].x * wob, prof[i].y, Mathf.Sin(a) * prof[i].x * wob));
                uv.Add(new Vector2(s / (float)seg * 3f, prof[i].y / 2f));
            }
        int row = seg + 1;
        for (int i = 0; i < prof.Length - 1; i++) for (int s = 0; s < seg; s++)
            { int a0 = i * row + s, a1 = a0 + 1, b0 = a0 + row, b1 = b0 + 1; tri.AddRange(new[] { a0, b0, a1, a1, b0, b1 }); }
        var m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateTangents();
        string dir = "Assets/BeitSitti/Meshes/Play/"; Directory.CreateDirectory(dir);
        AssetDatabase.DeleteAsset(dir + name + ".asset"); AssetDatabase.CreateAsset(m, dir + name + ".asset");
        return m;
    }

    static GrandpaLemon BuildGrandpa(Transform parent, Vector3 c, Material wetSoil, Material stem, Material leafM, Material blossomM, Material seedM, Material dustM, GameObject bunnyTemplate)
    {
        var root = Group("GrandpaLemon (جدّو الليمون — الزعيم)", parent); root.position = c;
        var barkGrey = Mat("Grandpa_Bark", new Color(0.52f, 0.5f, 0.5f), 0, 0.1f);
        barkGrey.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(QDir + "/Textures/Bark_TwistedTree.png")); barkGrey.SetTextureScale("_BaseMap", new Vector2(2, 2));
        var leafGrey = Mat("Grandpa_Leaves", new Color(0.55f, 0.58f, 0.55f), 0, 0.2f);
        var trunkMesh = LatheMesh("GrandpaTrunk", new[] { new Vector2(1.25f, 0), new Vector2(0.9f, 0.35f), new Vector2(0.8f, 1.4f), new Vector2(0.74f, 2.8f), new Vector2(0.6f, 3.9f), new Vector2(0.45f, 4.7f), new Vector2(0.3f, 5.1f) }, 40);
        var trunk = new GameObject("Trunk"); trunk.transform.SetParent(root, false); trunk.transform.position = c;
        trunk.AddComponent<MeshFilter>().sharedMesh = trunkMesh; var tr = trunk.AddComponent<MeshRenderer>(); tr.sharedMaterial = barkGrey;
        trunk.AddComponent<MeshCollider>().sharedMesh = trunkMesh;
        var leafRends = new List<Renderer> { tr };
        // أغصان ضخمة + غصن مورّق رمادي
        for (int i = 0; i < 5; i++)
        {
            float a = i / 5f * 360f + 20f;
            var br = Prim(PrimitiveType.Cylinder, root, "Branch", c + Quaternion.Euler(0, a, 0) * new Vector3(0, 4.6f, 0.9f), new Vector3(0.28f, 1.1f, 0.28f), barkGrey, 0, false);
            br.transform.rotation = Quaternion.Euler(0, a, 0) * Quaternion.Euler(50, 0, 0);
            leafRends.Add(br.GetComponent<Renderer>());
        }
        var crown = Group("Crown", root);
        for (int i = 0; i < 13; i++)
        {
            float a = i / 13f * Mathf.PI * 2f; float rr = i % 2 == 0 ? 2.3f : 1.3f;
            var cp = c + new Vector3(Mathf.Cos(a) * rr, 5.9f + Rr(-0.4f, 0.7f), Mathf.Sin(a) * rr);
            var bush = qBushes != null ? qBushes.FirstOrDefault(x => x.name == "Bush_Common") : null;
            if (bush)
            {
                var bg = PlaceModel(bush, crown, cp - Vector3.up * 1.2f, Rr(2.2f, 2.9f), Rr(0, 360));
                foreach (var r in bg.GetComponentsInChildren<Renderer>()) { var gm = new Material(r.sharedMaterial) { name = "Grandpa_GreyLeaves" }; gm.SetColor("_BaseColor", new Color(0.85f, 0.52f, 0.78f)); r.sharedMaterial = gm; leafRends.Add(r); }
            }
            else
            {
                var b = Prim(PrimitiveType.Sphere, crown, "GreyLeaves", cp, Vector3.one * Rr(2.0f, 2.7f), leafGrey, 0, false);
                leafRends.Add(b.GetComponent<Renderer>());
            }
        }
        // الوجه: بيلف ليطلّع عسراج
        var face = Group("Face", root); face.position = c + Vector3.up * 2.3f;
        var white = Mat("Grandpa_EyeWhite", new Color(0.97f, 0.96f, 0.92f), 0.15f, 0.6f);
        var black = Mat("Grandpa_Pupil", new Color(0.05f, 0.04f, 0.04f), 0, 0.8f);
        var browM = Mat("Grandpa_Brow", new Color(0.25f, 0.24f, 0.24f));
        Transform browL = null, browR = null, mouth = null;
        for (int s = -1; s <= 1; s += 2)
        {
            var e = Prim(PrimitiveType.Sphere, face, "Eye", face.position + new Vector3(0.3f * s, 0.15f, 0.72f), new Vector3(0.36f, 0.42f, 0.2f), white, 0, false);
            Prim(PrimitiveType.Sphere, e.transform, "Pupil", face.position + new Vector3(0.28f * s, 0.12f, 0.82f), Vector3.one * 0.45f, black, 0, false).transform.localScale = new Vector3(0.45f, 0.4f, 0.6f);
            var brow = Group(s < 0 ? "BrowL" : "BrowR", face); brow.position = face.position + new Vector3(0.3f * s, 0.46f, 0.76f);
            Box(brow, "Brow", brow.position, new Vector3(0.42f, 0.09f, 0.1f), browM, 0, false);
            if (s < 0) browL = brow; else browR = brow;
        }
        var mouthG = Group("Mouth", face); mouthG.position = face.position + new Vector3(0, -0.38f, 0.86f);
        Prim(PrimitiveType.Sphere, mouthG, "MouthShape", mouthG.position, new Vector3(0.46f, 0.2f, 0.14f), black, 0, false);
        mouth = mouthG;

        // تلات عقد ضو
        var knotMat = Mat("GlowKnot", new Color(1f, 0.6f, 0.25f), 0.8f, 0.6f);
        Vector3[] kp = { c + new Vector3(0, 1.25f, -0.86f), c + new Vector3(0.85f, 3.0f, 0.05f), c + new Vector3(-0.1f, 4.4f, 0.72f) };
        var knots = new GlowKnot[3];
        for (int i = 0; i < 3; i++)
        {
            var k = Prim(PrimitiveType.Sphere, root, "GlowKnot_" + (i + 1), kp[i], Vector3.one * 0.32f, knotMat, 0, false);
            var l = new GameObject("KnotLight").AddComponent<Light>(); l.transform.SetParent(k.transform, false); l.type = LightType.Point; l.range = 2.5f; l.intensity = 1.2f; l.color = new Color(1f, 0.65f, 0.3f); l.shadows = LightShadows.None;
            var gk = k.AddComponent<GlowKnot>(); gk.rend = k.GetComponent<Renderer>(); gk.lamp = l; knots[i] = gk;
        }

        // منصّات زرع بتبيّن مع كل مرحلة (لازم تزرع لتوصل للعقدة الجاية)
        var rev0 = Group("Phase1_Reveal", root);
        var rev1 = Group("Phase2_Reveal", root);
        Spot(rev1, c + new Vector3(1.75f, 0, -0.55f), 0, PlantSpot.Kind.Step, 1.9f, true, wetSoil, stem, leafM, blossomM);
        Seed(rev1, c + new Vector3(3.2f, 0.35f, -2.2f), seedM);
        var rev2 = Group("Phase3_Reveal", root);
        Spot(rev2, c + new Vector3(-1.9f, 0, 1.4f), 0, PlantSpot.Kind.Step, 1.0f, true, wetSoil, stem, leafM, blossomM);
        Spot(rev2, c + new Vector3(-1.2f, 0, 2.4f), 0, PlantSpot.Kind.Step, 2.1f, true, wetSoil, stem, leafM, blossomM);
        Spot(rev2, c + new Vector3(-0.1f, 0, 1.75f), 0, PlantSpot.Kind.Step, 3.2f, true, wetSoil, stem, leafM, blossomM);
        for (int i = 0; i < 3; i++) Seed(rev2, c + new Vector3(-3.6f + i * 0.9f, 0.35f, -1.6f), seedM);

        // زهر بالآخر
        var bloom = Group("Blossoms (بعد الشفا)", root); bloom.position = c + Vector3.up * 5.9f;
        var pink = Mat("Grandpa_Blossom", new Color(1f, 0.8f, 0.86f), 0.25f, 0.3f);
        var whiteB = Mat("Grandpa_BlossomWhite", new Color(1f, 0.97f, 0.95f), 0.25f, 0.3f);
        var fruitM = Mat("LemonFruit", new Color(1f, 0.86f, 0.16f), 0.3f, 0.65f);
        for (int i = 0; i < 140; i++)
        {
            float u = Rr(0, Mathf.PI * 2), v = Rr(-0.5f, 0.9f), cv = Mathf.Sqrt(1 - v * v);
            var p = c + Vector3.up * 5.9f + new Vector3(Mathf.Cos(u) * cv * 3.1f, v * 1.6f, Mathf.Sin(u) * cv * 3.1f);
            Prim(PrimitiveType.Sphere, bloom, i % 4 == 0 ? "Lemon" : "Blossom", p, Vector3.one * (i % 4 == 0 ? 0.2f : Rr(0.14f, 0.22f)), i % 4 == 0 ? fruitM : (i % 3 == 0 ? whiteB : pink), 0, false);
        }

        var ga = root.gameObject.AddComponent<GrandpaLemon>();
        ga.knots = knots; ga.phaseReveal = new[] { rev0.gameObject, rev1.gameObject, rev2.gameObject };
        ga.barkAndLeaves = leafRends.ToArray();
        ga.healedColors = leafRends.Select(r => r.sharedMaterial == barkGrey ? new Color(1f, 0.85f, 0.7f) : (r.sharedMaterial.name == "Grandpa_GreyLeaves" ? new Color(0.85f, 1f, 0.7f) : new Color(0.33f, 0.62f, 0.22f))).ToArray();
        face.rotation = Quaternion.Euler(0, 180, 0);   // الوجه بيطلّع عالجاي من الممر
        ga.wobble = crown;
        ga.face = face; ga.browL = browL; ga.browR = browR; ga.mouth = mouth; ga.blossoms = bloom.gameObject;
        ga.pitMat = Mat("DustyPit", new Color(0.6f, 0.58f, 0.6f), 0.05f);
        ga.shadowMat = Mat("PitShadow", new Color(0.15f, 0.12f, 0.1f));
        var tf = Group("ThrowFrom", root); tf.position = c + new Vector3(0, 4.6f, -0.8f); ga.throwFrom = tf;
        ga.arenaRadius = 8f;
        ga.bunnyPrefab = bunnyTemplate;
        var sp1 = Group("BunnySpawn", root); sp1.position = c + new Vector3(4, 0, 1); var sp2 = Group("BunnySpawn", root); sp2.position = c + new Vector3(-4, 0, -1);
        ga.bunnySpawns = new[] { sp1, sp2 };
        return ga;
    }

    static GameObject Bunny(Transform parent, Vector3 pos, Material dust, Material white, Material black, Material wing, Material seedM)
    {
        var g = Group("DustBunny (أرنب غبرة)", parent); g.position = pos;
        var body = Group("Body", g); body.position = pos;
        var rnd = new System.Random((int)(pos.x * 100 + pos.z * 7));
        Prim(PrimitiveType.Sphere, body, "Fluff", pos + Vector3.up * 0.2f, Vector3.one * 0.42f, dust, 0, false);
        for (int i = 0; i < 6; i++)
        {
            var o = Random.onUnitSphere * 0.17f; o.y = Mathf.Abs(o.y) * 0.6f;
            Prim(PrimitiveType.Sphere, body, "Fluff", pos + Vector3.up * 0.2f + o, Vector3.one * (0.2f + (float)rnd.NextDouble() * 0.1f), dust, 0, false);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            Prim(PrimitiveType.Sphere, body, "Ear", pos + new Vector3(0.08f * s, 0.48f, -0.02f), new Vector3(0.08f, 0.2f, 0.06f), dust, 0, false).transform.rotation = Quaternion.Euler(0, 0, -12 * s);
            Prim(PrimitiveType.Sphere, body, "Eye", pos + new Vector3(0.075f * s, 0.27f, 0.17f), new Vector3(0.1f, 0.12f, 0.06f), white, 0, false);
            Prim(PrimitiveType.Sphere, body, "Pupil", pos + new Vector3(0.07f * s, 0.26f, 0.2f), new Vector3(0.05f, 0.06f, 0.03f), black, 0, false);
        }
        var db = g.gameObject.AddComponent<DustBunny>(); db.butterflyWing = wing; db.seedMat = seedM;
        return g.gameObject;
    }

    // ───────────── البناء ─────────────
    static void BuildGhoutaV2()
    {
        grng = new System.Random(1234);
        Random.InitState(1234);
        LoadNatureKit();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var W = Group("PLAY_GHOUTA");

        // مواد
        // ستايل كرتون ناعم: ألوان مرسومة بضجيج ناعم، بلا خامات واقعية
        var mGrass = SoftMat("G_Grass", new Color(0.33f, 0.56f, 0.22f), new Color(0.5f, 0.7f, 0.3f), 3f, 0.08f);
        var mPath = SoftMat("G_Path", new Color(0.82f, 0.64f, 0.44f), new Color(0.95f, 0.8f, 0.6f), 9f, 0.05f);
        var mMud = SoftMat("G_MudBrick", new Color(0.9f, 0.66f, 0.46f), new Color(0.97f, 0.76f, 0.55f), 4f, 0.05f);
        var mMudTop = SoftMat("G_MudTop", new Color(0.8f, 0.55f, 0.38f), new Color(0.88f, 0.64f, 0.45f), 4f, 0.05f);
        var mBank = SoftMat("G_CanalBank", new Color(0.72f, 0.52f, 0.36f), new Color(0.82f, 0.62f, 0.44f), 4f, 0.05f);
        var mWet = SoftMat("WetSoil", new Color(0.42f, 0.28f, 0.2f), new Color(0.52f, 0.36f, 0.25f), 6f, 0.35f);
        var mWood = SoftMat("GateWood", new Color(0.62f, 0.4f, 0.24f), new Color(0.72f, 0.48f, 0.3f), 8f, 0.15f);
        var waterTex = NoiseTex("WaterNoise", new Color(0.22f, 0.55f, 0.62f), new Color(0.35f, 0.72f, 0.78f), 4f);
        var waterNor = NoiseTex("WaterNormal", Color.black, Color.white, 6f, true);
        var mWater = Mat("CanalWater", Color.white, 0f, 0.96f);
        mWater.SetTexture("_BaseMap", waterTex); mWater.SetTextureScale("_BaseMap", new Vector2(1, 3));
        mWater.SetTexture("_BumpMap", waterNor); mWater.SetFloat("_BumpScale", 0.6f); mWater.EnableKeyword("_NORMALMAP");
        mWater.SetColor("_BaseColor", new Color(0.8f, 0.95f, 1f));
        var leafTex = NoiseTex("LeafNoise", new Color(0.2f, 0.42f, 0.12f), new Color(0.45f, 0.7f, 0.22f), 9f);
        var mLeafTree = Mat("G_TreeLeaves", Color.white, 0, 0.25f); mLeafTree.SetTexture("_BaseMap", leafTex); mLeafTree.SetTextureScale("_BaseMap", Vector2.one * 2);
        var mBark = Mat("G_Bark", new Color(0.42f, 0.29f, 0.2f), 0, 0.1f);
        var mFruit = Mat("LemonFruit", new Color(1f, 0.86f, 0.16f), 0.3f, 0.65f);
        lemonBlossomMat = Mat("LemonBlossom", new Color(1f, 0.99f, 0.94f), 0.35f, 0.3f);
        var mBlade = Mat("G_GrassBlade", new Color(0.45f, 0.68f, 0.22f), 0, 0.2f);
        var flowers = new[] { Mat("G_Poppy", new Color(0.95f, 0.12f, 0.1f), 0.1f), Mat("G_Daisy", new Color(1f, 0.98f, 0.9f), 0.1f), Mat("G_YellowFlower", new Color(1f, 0.8f, 0.1f), 0.1f) };
        var mStem = Mat("SproutStem", new Color(0.42f, 0.66f, 0.25f));
        var mLeaf = Mat("SproutLeaf", new Color(0.46f, 0.78f, 0.3f), 0.15f);
        var mBlossom = Mat("LemonBlossomBig", new Color(1f, 0.98f, 0.9f), 0.4f);
        var mSeed = Mat("LemonSeed", new Color(0.93f, 0.86f, 0.62f), 0.3f, 0.5f);
        var mSpark = Mat("LemonSpark", new Color(1f, 0.85f, 0.12f), 1.4f, 0.65f);
        var mQamar = Mat("LemonHoney", new Color(1f, 0.8f, 0.2f), 0.35f, 0.8f);
        var mBoard = SoftMat("DryingBoard", new Color(0.68f, 0.46f, 0.28f), new Color(0.78f, 0.55f, 0.34f), 8f, 0.15f);
        var mPoplar = Mat("PoplarLeaves", new Color(0.36f, 0.6f, 0.24f)); mPoplar.SetTexture("_BaseMap", leafTex);
        var mPoplarBark = Mat("PoplarBark", new Color(0.85f, 0.83f, 0.78f));
        var mLantern = Mat("LanternGlass", new Color(1f, 0.75f, 0.4f), 0.2f);
        var mDust = Mat("DustBunnyFluff", new Color(0.72f, 0.7f, 0.76f), 0.08f, 0.05f);
        var mWhite = Mat("EyeWhite", Color.white, 0.2f, 0.6f);
        var mBlack = Mat("EyeBlack", new Color(0.04f, 0.04f, 0.05f), 0, 0.8f);
        var mWing = Mat("ButterflyWing", new Color(1f, 0.88f, 0.25f), 0.8f, 0.3f);
        mWing.SetFloat("_Cull", 0);
        var mCopper = Mat("Copper", new Color(0.82f, 0.45f, 0.24f), 0.1f, 0.8f); mCopper.SetFloat("_Metallic", 0.8f);

        // ── الأرض ──
        var ground = Prim(PrimitiveType.Plane, W, "Ground_Orchard", new Vector3(0, 0, 35), new Vector3(7, 1, 12), mGrass);
        ground.GetComponent<Renderer>().sharedMaterial.SetTextureScale("_BaseMap", new Vector2(6f, 10f));
        // ممر التراب بالنص
        Box(W, "DirtPath", new Vector3(0, 0.005f, 35), new Vector3(3.2f, 0.01f, 96), mPath, 0, false).GetComponent<Renderer>().sharedMaterial.SetTextureScale("_BaseMap", new Vector2(1, 20));
        // حدود
        foreach (var (p, s) in new[] { (new Vector3(-25.5f, 3, 35), new Vector3(1, 8, 100)), (new Vector3(25.5f, 3, 35), new Vector3(1, 8, 100)), (new Vector3(0, 3, -14.5f), new Vector3(52, 8, 1)), (new Vector3(0, 3, 86.5f), new Vector3(52, 8, 1)) })
            Box(W, "InvisibleWall", p, s, mMud).GetComponent<Renderer>().enabled = false;

        // ── الساقية الرئيسية (يمين الممر) ──
        var canal = Box(W, "MainCanal_Water (hazard)", new Vector3(3.5f, 0.04f, 35), new Vector3(1.2f, 0.1f, 96), mWater, 0, true);
        canal.GetComponent<Collider>().isTrigger = true; canal.AddComponent<HazardWater>(); canal.AddComponent<WaterFlow>().speed = new Vector2(0, -0.3f);
        Box(W, "CanalBank_L", new Vector3(2.8f, 0.06f, 35), new Vector3(0.25f, 0.12f, 96), mBank, 0, false);
        Box(W, "CanalBank_R", new Vector3(4.2f, 0.06f, 35), new Vector3(0.25f, 0.12f, 96), mBank, 0, false);
        for (int z = 0; z <= 75; z += 15) Bed(W.transform, new Vector3(3.5f, 0.3f, z), 0.45f, 9f);

        // ── البساتين: صفوف ليمون عالجنبين ──
        var orch = Group("Orchards (بساتين الليمون)", W.transform);
        for (float z = -10f; z <= 80f; z += 4.2f)
            for (float x = -22f; x <= 22f; x += 4.4f)
            {
                if (Mathf.Abs(x) < 6f) continue;
                if (z > 55 && z < 78 && Mathf.Abs(x) < 12f) continue;      // ساحة جدّو الليمون
                if (z > 24 && z < 30 && x < 0) continue;                    // الساقية العريضة
                var p = new Vector3(x + Rr(-0.8f, 0.8f), 0, z + Rr(-0.8f, 0.8f));
                LemonTree(orch, p, Rr(0.85f, 1.2f), mBark, mLeafTree, mFruit);
            }
        // عشب وورد
        var tufts = Group("GrassAndFlowers", W.transform);
        for (int i = 0; i < 900; i++)
        {
            var p = new Vector3(Rr(-24, 24), 0, Rr(-12, 84));
            if (Mathf.Abs(p.x) < 1.8f || (p.x > 2.6f && p.x < 4.4f)) continue;
            Tuft(tufts, p, mBlade, flowers);
        }

        // ===== 1) الوصول + أول بزرة وسياج الطين =====
        var s1 = Group("S1_Arrival_FirstSeed", W.transform);
        Lantern(s1, new Vector3(-1.4f, 0, 3.2f), mLantern, mWood);
        Seed(s1, new Vector3(0, 0.35f, 5.5f), mSeed); Seed(s1, new Vector3(0.6f, 0.35f, 8f), mSeed);
        var t2 = new GameObject("Tutorial_Plant"); t2.transform.SetParent(s1); t2.transform.position = new Vector3(-0.8f, 0, 9.8f);
        var tz2 = t2.AddComponent<TutorialZone>(); tz2.text = "E  التراب الرطب بيستنّى بزرة ليمون… ازرعها"; tz2.radius = 2.2f;
        for (int i = 0; i < 4; i++) Spark(s1, new Vector3(-0.3f + i * 0.2f, 0.4f, 4.5f + i * 1.2f), mSpark);
        MudWall(s1, 12f, 2.4f, mMud, mMudTop);
        Spot(s1, new Vector3(-0.8f, 0, 10.7f), 0, PlantSpot.Kind.Step, 0.85f, true, mWet, mStem, mLeaf, mBlossom);
        for (int i = 0; i < 3; i++) Spark(s1, new Vector3(-0.8f + i * 0.5f, 2.3f, 12f), mSpark);

        // ===== 2) أرانب الغبرة + جسر الورق =====
        var s2 = Group("S2_DustBunnies_LeafBridge", W.transform);
        Lantern(s2, new Vector3(-1.4f, 0, 15.5f), mLantern, mWood);
        var t3 = new GameObject("Tutorial_Light"); t3.transform.SetParent(s2); t3.transform.position = new Vector3(0, 0, 15.8f);
        var tz3 = t3.AddComponent<TutorialZone>(); tz3.text = "F  أرانب غبرة! نفخة ضو بترجّعها فراشات"; tz3.radius = 2.5f; tz3.seconds = 5f;
        var bunnies = Group("DustBunnies", s2);
        Bunny(bunnies, new Vector3(-1.8f, 0, 19.5f), mDust, mWhite, mBlack, mWing, mSeed);
        Bunny(bunnies, new Vector3(1.6f, 0, 21.5f), mDust, mWhite, mBlack, mWing, mSeed);
        Bunny(bunnies, new Vector3(-0.5f, 0, 22.5f), mDust, mWhite, mBlack, mWing, mSeed);
        Seed(s2, new Vector3(0, 0.35f, 18f), mSeed); Seed(s2, new Vector3(-2.5f, 0.35f, 20.5f), mSeed);
        var cross = Box(s2, "CrossCanal_Water (hazard)", new Vector3(-11.5f, 0.04f, 27f), new Vector3(29f, 0.1f, 6f), mWater);
        cross.GetComponent<Collider>().isTrigger = true; cross.AddComponent<HazardWater>(); cross.AddComponent<WaterFlow>().speed = new Vector2(0.2f, 0);
        Bed(W.transform, new Vector3(-1, 0.3f, 27), 0.6f, 10f);
        Spot(s2, new Vector3(0, 0, 23.6f), 0, PlantSpot.Kind.Bridge, 0, true, mWet, mStem, mLeaf, mBlossom).bridgeLength = 6.8f;
        for (int i = 0; i < 5; i++) Spark(s2, new Vector3(0, 0.8f, 24.5f + i * 1.2f), mSpark);
        Spot(s2, new Vector3(2.4f, 0, 17f), 90, PlantSpot.Kind.Bridge, 0, true, mWet, mStem, mLeaf, mBlossom).bridgeLength = 2.4f;
        Seed(s2, new Vector3(6.5f, 0.35f, 19f), mSeed);
        for (int i = 0; i < 6; i++) Spark(s2, new Vector3(6f + (i % 3) * 1.1f, 0.4f, 15f + (i / 3) * 2.5f), mSpark);

        // ===== 3) بوابة الساقية =====
        var s3 = Group("S3_WaterGate", W.transform);
        Lantern(s3, new Vector3(-1.4f, 0, 31.5f), mLantern, mWood);
        Seed(s3, new Vector3(1.2f, 0.35f, 32.5f), mSeed); Seed(s3, new Vector3(-4.5f, 0.35f, 32.2f), mSeed);
        Box(s3, "SideCanal_DryTrench", new Vector3(-1.6f, 0.012f, 34f), new Vector3(9f, 0.04f, 1.0f), SoftMat("G_Trench", new Color(0.78f, 0.6f, 0.42f), new Color(0.86f, 0.68f, 0.48f), 4f, 0.05f), 0, false);
        var wRoot = Group("SideCanal_Water", s3); wRoot.position = new Vector3(2.9f, 0.03f, 34f); wRoot.rotation = Quaternion.Euler(0, -90, 0);
        var wBox = Box(wRoot, "Water", Vector3.zero, Vector3.one, mWater, 0, false).transform; wBox.localPosition = new Vector3(0, 0, 0.5f); wBox.localRotation = Quaternion.identity; wBox.localScale = Vector3.one;
        wRoot.localScale = new Vector3(0.8f, 0.08f, 0.001f);
        wRoot.gameObject.AddComponent<WaterFill>().fullLength = 8.9f; wBox.gameObject.AddComponent<HazardWater>();
        var gateRoot = Group("WaterGate (E)", s3); gateRoot.position = new Vector3(2.6f, 0, 33.2f);
        var gate = Box(gateRoot, "GatePlank", new Vector3(3.0f, 0.45f, 34f), new Vector3(0.12f, 0.9f, 1.0f), mWood);
        Box(gateRoot, "GatePost_A", new Vector3(3.0f, 0.7f, 33.4f), new Vector3(0.14f, 1.4f, 0.14f), mWood);
        Box(gateRoot, "GatePost_B", new Vector3(3.0f, 0.7f, 34.6f), new Vector3(0.14f, 1.4f, 0.14f), mWood);
        var wg = gateRoot.gameObject.AddComponent<WaterGate>(); wg.gate = gate.transform; wg.water = wRoot; wg.radius = 1.3f;
        MudWall(s3, 38f, 2.8f, mMud, mMudTop);
        wg.irrigates = new[]
        {
            Spot(s3, new Vector3(-3.4f, 0, 36.6f), 0, PlantSpot.Kind.Step, 0.85f, false, mWet, mStem, mLeaf, mBlossom),
            Spot(s3, new Vector3(-1.8f, 0, 36.9f), 0, PlantSpot.Kind.Step, 1.7f, false, mWet, mStem, mLeaf, mBlossom),
            Spot(s3, new Vector3(-0.2f, 0, 36.9f), 0, PlantSpot.Kind.Step, 2.5f, false, mWet, mStem, mLeaf, mBlossom),
        };
        for (int i = 0; i < 3; i++) Spark(s3, new Vector3(-3.4f + i * 1.6f, 1.3f + i * 0.85f, 36.7f), mSpark);

        // ===== 4) ساحة قمر الدين (لزقة!) + أرانب =====
        var s4 = Group("S4_QamarAlDin", W.transform);
        Lantern(s4, new Vector3(-1.4f, 0, 40.5f), mLantern, mWood);
        for (int i = 0; i < 4; i++)
        {
            float z = 43f + i * 2.4f, x = (i % 2 == 0) ? -0.6f : 0.6f;
            Box(s4, "DryingBoard_Legs", new Vector3(x, 0.15f + i * 0.275f, z), new Vector3(2.6f, 0.3f + i * 0.55f, 1.9f), mBoard);
            Box(s4, "LemonHoney_Sheet (sticky)", new Vector3(x, 0.32f + i * 0.55f, z), new Vector3(2.4f, 0.04f, 1.7f), mQamar).AddComponent<StickyQamar>();
            Spark(s4, new Vector3(x, 0.71f + i * 0.55f, z), mSpark);
        }
        Lantern(s4, new Vector3(-1.4f, 0, 52f), mLantern, mWood);
        Bunny(s4, new Vector3(-2f, 0, 54f), mDust, mWhite, mBlack, mWing, mSeed);
        Bunny(s4, new Vector3(2f, 0, 55.5f), mDust, mWhite, mBlack, mWing, mSeed);
        for (int i = 0; i < 4; i++) Spark(s4, new Vector3(0, 0.4f, 53.5f + i * 1.3f), mSpark);

        // ===== 5) ساحة جدّو الليمون =====
        var s5 = Group("S5_GrandpaLemon_Arena", W.transform);
        Lantern(s5, new Vector3(-1.4f, 0, 57.5f), mLantern, mWood);
        var tmpl = Bunny(s5, new Vector3(0, -20, 0), mDust, mWhite, mBlack, mWing, mSeed); tmpl.name = "DustBunny_Template"; tmpl.SetActive(false);
        Vector3 c = new Vector3(0, 0, 67f);
        Box(s5, "ArenaDirt", c + Vector3.up * 0.004f, new Vector3(15, 0.008f, 15), mPath, 0, false).GetComponent<Renderer>().sharedMaterial = SoftMat("G_ArenaDirt", new Color(0.9f, 0.74f, 0.52f), new Color(0.97f, 0.84f, 0.62f), 4f, 0.05f);
        BuildGrandpa(s5, c, mWet, mStem, mLeaf, mBlossom, mSeed, mDust, tmpl);
        // بيت لبن + ستي + طنجرة المربى (بتبيّن بعد ما يزهّر جدّو)
        var house = Group("MudBrickFarmhouse (بيت لبن)", s5);
        Box(house, "House_Body", new Vector3(-9f, 1.6f, 75f), new Vector3(7f, 3.2f, 5f), mMud);
        Box(house, "House_Roof", new Vector3(-9f, 3.3f, 75f), new Vector3(7.4f, 0.25f, 5.4f), mMudTop);
        Box(house, "House_Door", new Vector3(-7.2f, 1.0f, 72.45f), new Vector3(1.1f, 2.0f, 0.12f), mWood);
        // القطعة التالتة من ذكرى ستي (بتبيّن لما يزهّر جدّو الليمون) + مشهد الذكرى
        var mShard = Mat("MemoryShard", new Color(1f, 0.82f, 0.4f), 2.2f, 0.9f);
        var goalT = MemoryShard(s5, "MemoryPiece3 (goal)", new Vector3(-4.5f, 1.1f, 73f), mShard, out var gVis, out var gLight);
        var goal = goalT.gameObject.AddComponent<MemoryGoalTrigger>(); goal.voice = Load<AudioClip>("Teta_YaSiraji"); goal.visual = gVis; goal.glow = gLight;
        BuildMemoryVision(goal, mBark, mLeafTree, mFruit, mGrass, flowers);
        var ga = s5.GetComponentInChildren<GrandpaLemon>(); ga.memoryGoal = goalT.gameObject;
        // القطعتين الأولى والتانية: وحدة بآخر جسر الورق، ووحدة فوق أعلى لوح عسل الليمون (بدها نطّة مزدوجة)
        var p1 = MemoryShard(W.transform, "MemoryPiece1", new Vector3(0f, 1.2f, 31.8f), mShard, out var v1, out var l1);
        var mp1 = p1.gameObject.AddComponent<MemoryPiece>(); mp1.index = 0; mp1.visual = v1; mp1.glow = l1;
        var p2 = MemoryShard(W.transform, "MemoryPiece2", new Vector3(0.6f, 3.25f, 50.2f), mShard, out var v2, out var l2);
        var mp2 = p2.gameObject.AddComponent<MemoryPiece>(); mp2.index = 1; mp2.visual = v2; mp2.glow = l2;
        var tetaFbx = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Meshes/Characters/Human/Teta_ShapeTemp.fbx");
        if (false && tetaFbx) { var teta = (GameObject)PrefabUtility.InstantiatePrefab(tetaFbx); teta.name = "Teta (waiting)"; teta.transform.SetParent(s5, true); teta.transform.position = new Vector3(-3f, 0, 74.4f); teta.transform.rotation = Quaternion.Euler(0, 200, 0); }

        // صف حور بآخر العالم (علامة من بعيد)
        var pop = Group("Poplars_Landmark (حور)", W.transform);
        for (int i = 0; i < 13; i++)
        {
            float x = -18f + i * 3f; float hgt = 13f + (i % 3) * 1.5f;
            Prim(PrimitiveType.Cylinder, pop, "PoplarTrunk", new Vector3(x, hgt * 0.35f, 82f), new Vector3(0.35f, hgt * 0.35f, 0.35f), mPoplarBark, 0, false);
            Prim(PrimitiveType.Capsule, pop, "PoplarCrown", new Vector3(x, hgt * 0.68f, 82f), new Vector3(1.8f, hgt * 0.36f, 1.8f), mPoplar, 0, false).AddComponent<Sway>().amount = 1f;
        }

        // ── الضو والسما ──
        var sun = GameObject.Find("Directional Light").GetComponent<Light>();
        sun.name = "Sun (golden afternoon)"; sun.type = LightType.Directional; sun.color = new Color(1f, 0.86f, 0.64f); sun.intensity = 2.9f;
        sun.transform.rotation = Quaternion.Euler(36f, -30f, 0f); sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.62f;
        var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/BeitSitti/Materials/Play/Hub/Hub_Sky.mat");
        if (sky) RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.72f, 0.78f, 0.86f); RenderSettings.ambientEquatorColor = new Color(0.68f, 0.64f, 0.55f); RenderSettings.ambientGroundColor = new Color(0.42f, 0.36f, 0.26f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.0045f; RenderSettings.fogColor = new Color(1f, 0.9f, 0.76f);
        var vol = new GameObject("PostFX (Ghouta)").AddComponent<Volume>(); vol.isGlobal = true;
        vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/BeitSitti/Materials/Play/Hub/Hub_Bright_Profile.asset");

        // ── سراج: بينزل من السما بنقطة ضو ليمونية ──
        var player = MakePlayer(new Vector3(0, 0.02f, 1.2f), 0);
        player.AddComponent<SirajLight>();
        var cam = SetupCamera(player);
        cam.farClipPlane = 300;
        var data = cam.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.antialiasingQuality = AntialiasingQuality.High;
        var hud = SetupSystems("الغوطة الشرقية", "أيار… ريحة زهر الليمون");
        hud.gameObject.AddComponent<FadeInOnStart>().color = new Color(1f, 0.95f, 0.78f);
        hud.gameObject.AddComponent<GhoutaColour>();
        hud.gameObject.AddComponent<GhoutaStory>();
        hud.sparkLabel = "ليمون"; hud.seedLabel = "بزر ليمون";
        var arr = new GameObject("Arrival").AddComponent<SirajArrival>();
        var dl = new GameObject("DropLight").AddComponent<Light>(); dl.type = LightType.Point; dl.color = new Color(1f, 0.65f, 0.3f); dl.range = 4f; dl.intensity = 0; dl.transform.SetParent(arr.transform);
        arr.dropLight = dl;

        EditorSceneManager.SaveScene(scene, GhoutaScene);
        Shader.SetGlobalFloat("_MemGrey", 0f);
        cam.transform.position = player.transform.position + new Vector3(0, 1.1f, -3.2f); cam.transform.LookAt(player.transform.position + new Vector3(0, 0.6f, 4f)); Shot(cam, "Ghouta_Start");
        cam.transform.position = new Vector3(9, 7, 12); cam.transform.LookAt(new Vector3(-1, 0, 24)); Shot(cam, "Ghouta_Bunnies_Bridge");
        cam.transform.position = new Vector3(7, 4, 47); cam.transform.LookAt(c + Vector3.up * 3f); Shot(cam, "Ghouta_Grandpa");
        cam.transform.position = new Vector3(-3, 1.4f, 60.5f); cam.transform.LookAt(c + Vector3.up * 2.3f); Shot(cam, "Ghouta_Grandpa_Face");
        cam.transform.position = new Vector3(-14, 10, -6); cam.transform.LookAt(new Vector3(0, 0, 25)); Shot(cam, "Ghouta_Overview");
        cam.transform.position = player.transform.position + new Vector3(0, 1.1f, -3.2f); cam.transform.LookAt(player.transform.position + Vector3.up * 0.4f);
        EditorSceneManager.SaveScene(scene, GhoutaScene);
        Debug.Log("[Play] GHOUTA V2 DONE");
    }

    // بلّورة ذكرى: ماسة دهبية (مكعّبين مايلين) + هالة + ضو
    static Transform MemoryShard(Transform parent, string name, Vector3 pos, Material m, out Transform visual, out Light glow)
    {
        var root = Group(name, parent); root.position = pos;
        visual = Group("Visual", root); visual.position = pos;
        var a = Prim(PrimitiveType.Cube, visual, "ShardA", pos, new Vector3(0.32f, 0.32f, 0.32f), m, 0, false); a.transform.rotation = Quaternion.Euler(45, 0, 45);
        var b = Prim(PrimitiveType.Cube, visual, "ShardB", pos, new Vector3(0.2f, 0.46f, 0.2f), m, 0, false); b.transform.rotation = Quaternion.Euler(0, 45, 0);
        var halo = Prim(PrimitiveType.Sphere, visual, "Halo", pos, Vector3.one * 0.75f, Mat("MemoryHalo", new Color(1f, 0.9f, 0.6f, 0.18f), 0.8f, 0.2f), 0, false);
        var hm = halo.GetComponent<Renderer>().sharedMaterial; hm.SetFloat("_Surface", 1); hm.SetFloat("_Blend", 0); hm.SetOverrideTag("RenderType", "Transparent");
        hm.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); hm.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One); hm.SetInt("_ZWrite", 0);
        hm.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); hm.renderQueue = 3000;
        halo.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        glow = new GameObject("Glow").AddComponent<Light>(); glow.transform.SetParent(root, false); glow.transform.position = pos;
        glow.type = LightType.Point; glow.color = new Color(1f, 0.8f, 0.45f); glow.intensity = 2.5f; glow.range = 4.5f;
        var ps = new GameObject("Sparkles").AddComponent<ParticleSystem>(); ps.transform.SetParent(root, false); ps.transform.position = pos;
        var main = ps.main; main.startLifetime = 1.6f; main.startSpeed = 0.25f; main.startSize = 0.06f; main.startColor = new Color(1f, 0.9f, 0.6f); main.maxParticles = 60;
        var em = ps.emission; em.rateOverTime = 18f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.4f;
        var pr = ps.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = Mat("MemorySparkle", new Color(1f, 0.92f, 0.65f), 2f, 0.2f);
        return root;
    }

    // مشهد الذكرى: بستان ليمون صغير لحالو (بعيد عن العالم)، سراج الزغير وستي، وزهر ليمون طاير بالهوا
    static void BuildMemoryVision(MemoryGoalTrigger goal, Material bark, Material leaf, Material fruit, Material grass, Material[] flowers)
    {
        var o = new Vector3(70f, 0, 30f);
        var root = Group("MemoryVision (ذكرى: سراج الزغير وستي)"); root.position = o;
        var g = Prim(PrimitiveType.Plane, root, "Meadow", o + new Vector3(0, 0, 0), new Vector3(4, 1, 4), grass, 0, false);
        g.GetComponent<Renderer>().sharedMaterial = grass;
        for (int i = 0; i < 26; i++)
        {
            float z = -16f + (i / 2) * 2.8f, x = (i % 2 == 0 ? -1 : 1) * Rr(2.6f, 4.2f);
            LemonTree(root, o + new Vector3(x, 0, z), Rr(0.9f, 1.15f), bark, leaf, fruit, false);
        }
        for (int i = 0; i < 220; i++) Tuft(root, o + new Vector3(Rr(-14, 14), 0, Rr(-18, 18)), grass, flowers);
        var from = Group("RunFrom", root); from.position = o + new Vector3(0, 0, -6f);
        var to = Group("RunTo", root); to.position = o + new Vector3(0, 0, 9f);
        var ca = Group("CamA", root); ca.position = o + new Vector3(2.2f, 1.1f, -9.5f);
        var cb = Group("CamB", root); cb.position = o + new Vector3(-2.4f, 1.6f, 4.5f);
        goal.runFrom = from; goal.runTo = to; goal.camA = ca; goal.camB = cb;

        var kidFbx = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Meshes/Characters/Human/Siraj_Human.fbx");
        if (kidFbx)
        {
            var k = (GameObject)PrefabUtility.InstantiatePrefab(kidFbx); k.name = "LittleSiraj"; k.transform.SetParent(root, true);
            var sm = AssetDatabase.LoadAssetAtPath<Material>("Assets/BeitSitti/Materials/Characters/MAT_SirajHuman.mat");
            if (sm) foreach (var r in k.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => sm).ToArray();
            FitHeight(k, 0.95f); k.transform.position = from.position + Vector3.forward * 0.6f; goal.kid = k.transform;
        }
        var tetaFbx = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Meshes/Characters/Human/Teta_ShapeTemp.fbx");
        if (tetaFbx)
        {
            var t = (GameObject)PrefabUtility.InstantiatePrefab(tetaFbx); t.name = "Teta_Young"; t.transform.SetParent(root, true);
            // ستي: فستان خمري ناعم (الموديل لسا بدون تكستشر)، ومنتأكد إنها واقفة مو نايمة
            var dress = Mat("Teta_DressPlum", new Color(0.52f, 0.2f, 0.36f), 0.25f, 0f);
            foreach (var r in t.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => dress).ToArray();
            StandUp(t);
            FitHeight(t, 1.6f); t.transform.position = from.position - Vector3.right * 0.7f; goal.teta = t.transform;
        }
        // زهر ليمون طاير بالهوا
        var ps = new GameObject("BlossomBreeze").AddComponent<ParticleSystem>(); ps.transform.SetParent(root, false); ps.transform.position = o + new Vector3(-8, 3, 0);
        var main = ps.main; main.startLifetime = 7f; main.startSpeed = 1.2f; main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f); main.maxParticles = 400;
        main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); main.gravityModifier = 0.02f;
        var em = ps.emission; em.rateOverTime = 45f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(1, 4, 30); sh.rotation = new Vector3(0, 90, 0);
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(1.2f, 2.2f); vel.y = new ParticleSystem.MinMaxCurve(-0.2f, 0.25f); vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.4f;
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mat("BlossomPetal", new Color(1f, 0.98f, 0.92f), 0.4f, 0.2f);
        var sunL = new GameObject("MemorySun").AddComponent<Light>(); sunL.transform.SetParent(root, false); sunL.transform.position = o + new Vector3(0, 5, 0);
        sunL.type = LightType.Point; sunL.range = 30f; sunL.intensity = 3f; sunL.color = new Color(1f, 0.88f, 0.65f);
        goal.vision = root.gameObject;
        root.gameObject.SetActive(false);
    }

    // إذا الموديل مستورد نايم (Z لفوق) منوقّفو
    static void StandUp(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        if (b.size.y >= Mathf.Max(b.size.x, b.size.z) * 0.9f) return;
        var axis = b.size.z > b.size.x ? Vector3.right : Vector3.forward;
        g.transform.rotation = Quaternion.AngleAxis(-90f, axis) * g.transform.rotation;
    }

    static void FitHeight(GameObject g, float h)
    {
        var rs = g.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        if (b.size.y > 0.01f) g.transform.localScale *= h / b.size.y;
        rs = g.GetComponentsInChildren<Renderer>(); b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        g.transform.position += Vector3.up * (0 - b.min.y);
    }

    public static void BuildGhoutaOnly()
    {
        Directory.CreateDirectory(Snap);
        BuildGhoutaV2();
        AssetDatabase.SaveAssets();
        Debug.Log("PLAYABLE_DONE");
    }
}
