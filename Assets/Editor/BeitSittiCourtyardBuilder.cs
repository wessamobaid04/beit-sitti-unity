// بيت ستّي — بناء الحوش الشامي (Blockout احترافي بقياسات حقيقية) + صور تحقق
// الوحدة = متر. الحوش 12×16 م، الليوان على الجهة الشمالية ووجهو للجنوب.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeitSitti;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BeitSittiCourtyardBuilder
{
    const string Root = "Assets/BeitSitti";
    static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

    // ───────────── ألوان مأخوذة من البيوت الشامية ─────────────
    static readonly Color Limestone = new Color(0.90f, 0.85f, 0.75f);
    static readonly Color Basalt = new Color(0.17f, 0.16f, 0.16f);
    static readonly Color Ochre = new Color(0.80f, 0.58f, 0.38f);
    static readonly Color Terracotta = new Color(0.66f, 0.30f, 0.20f);
    static readonly Color Marble = new Color(0.94f, 0.91f, 0.84f);
    static readonly Color Wood = new Color(0.33f, 0.20f, 0.12f);
    static readonly Color Brass = new Color(0.78f, 0.58f, 0.25f);

    // ───────────── قوام (Textures) مرسومة بالكود ─────────────
    static Texture2D SaveTex(string name, Texture2D t)
    {
        string path = $"{Root}/Textures/{name}.png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true; imp.anisoLevel = 4;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static float N(float x, float y, float s) => Mathf.PerlinNoise(x * s + 13.1f, y * s + 7.7f);

    // رخام الأرض: بلاطة 1.5 م، فواصل رفيعة، عروق خفيفة
    static Texture2D MarbleTex()
    {
        int S = 512; var t = new Texture2D(S, S, TextureFormat.RGB24, true);
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float u = x / (float)S, v = y / (float)S;
            float vein = Mathf.Abs(Mathf.Sin((u * 3f + N(u, v, 4f) * 2.2f) * 6.28f));
            float k = 0.94f + 0.05f * N(u, v, 9f) - 0.06f * Mathf.Pow(1f - vein, 18f);
            Color c = Marble * k;
            if (x < 3 || y < 3) c = Color.Lerp(c, new Color(0.62f, 0.58f, 0.52f), 0.8f);
            t.SetPixel(x, y, c);
        }
        t.Apply(); return SaveTex("T_Marble", t);
    }

    // أبلق: مداميك متر طول، أبيض / بازلت / أبيض / حجر أصفر، مع فواصل الحجارة
    static Texture2D AblaqTex()
    {
        int W = 256, H = 512; var t = new Texture2D(W, H, TextureFormat.RGB24, true);
        float[] bands = { 0.42f, 0.09f, 0.40f, 0.09f };
        Color[] cols = { Limestone, Basalt, Limestone, new Color(0.74f, 0.62f, 0.47f) };
        for (int y = 0; y < H; y++)
        {
            float v = y / (float)H; int b = 0; float acc = 0, start = 0;
            for (b = 0; b < 4; b++) { if (v < acc + bands[b]) { start = acc; break; } acc += bands[b]; }
            b = Mathf.Min(b, 3);
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)W;
                float off = (b % 2) * 0.25f;
                bool joint = ((u + off) % 0.5f) < 0.012f || (v - start) < 0.008f;
                Color c = cols[b] * (0.93f + 0.07f * N(u, v, 14f));
                if (joint) c *= 0.72f;
                t.SetPixel(x, y, c);
            }
        }
        t.Apply(); return SaveTex("T_Ablaq", t);
    }

    // حجر كلسي عادي للطابق الفوقاني
    static Texture2D LimeTex()
    {
        int S = 256; var t = new Texture2D(S, S, TextureFormat.RGB24, true);
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float u = x / (float)S, v = y / (float)S;
            float off = (Mathf.Floor(v * 3f) % 2) * 0.25f;
            bool joint = ((u + off) % 0.5f) < 0.01f || (v * 3f % 1f) < 0.02f;
            Color c = Limestone * (0.92f + 0.08f * N(u, v, 10f));
            if (joint) c *= 0.8f;
            t.SetPixel(x, y, c);
        }
        t.Apply(); return SaveTex("T_Limestone", t);
    }

    // خشب
    static Texture2D WoodTex()
    {
        int S = 256; var t = new Texture2D(S, S, TextureFormat.RGB24, true);
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float u = x / (float)S, v = y / (float)S;
            float g = 0.8f + 0.2f * Mathf.Sin((v * 40f + N(u, v, 6f) * 6f));
            t.SetPixel(x, y, Wood * g);
        }
        t.Apply(); return SaveTex("T_Wood", t);
    }

    // ───────────── مواد URP ─────────────
    static Material Mat(string name, Color color, Texture2D tex = null, float tile = 1f,
                        float smooth = 0.25f, Color? emission = null, float metallic = 0f)
    {
        if (Mats.TryGetValue(name, out var m)) return m;
        string path = $"{Root}/Materials/M_{name}.mat";
        AssetDatabase.DeleteAsset(path);
        m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_" + name };
        m.SetColor("_BaseColor", tex ? Color.white * color.grayscale * 0 + new Color(1, 1, 1) : color);
        if (tex) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", new Vector2(tile, tile)); }
        else m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metallic);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        AssetDatabase.CreateAsset(m, path);
        Mats[name] = m;
        return m;
    }

    // ───────────── شبكات (Meshes) بقياسات بالمتر ─────────────
    class MB
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector2> UV = new List<Vector2>();
        public readonly List<int> T = new List<int>();

        static Vector2 Plan(Vector3 p, Vector3 n)
        {
            n = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            if (n.y >= n.x && n.y >= n.z) return new Vector2(p.x, p.z);
            if (n.x >= n.z) return new Vector2(p.z, p.y);
            return new Vector2(p.x, p.y);
        }

        // مثلث بيتقلب لحالو إذا كان وجهو غلط
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 n)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0) { var tmp = b; b = c; c = tmp; }
            int i = V.Count;
            V.Add(a); V.Add(b); V.Add(c);
            UV.Add(Plan(a, n)); UV.Add(Plan(b, n)); UV.Add(Plan(c, n));
            T.Add(i); T.Add(i + 1); T.Add(i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n) { Tri(a, b, c, n); Tri(a, c, d, n); }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(V); m.SetUVs(0, UV); m.SetTriangles(T, 0);
            m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents();
            string path = $"{Root}/Meshes/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }

    static Mesh BoxMesh(Vector3 s)
    {
        string name = $"Box_{s.x:0.###}x{s.y:0.###}x{s.z:0.###}";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>($"{Root}/Meshes/{name}.asset");
        if (existing) return existing;
        var mb = new MB(); Vector3 h = s * 0.5f;
        Vector3 p(float x, float y, float z) => new Vector3(x * h.x, y * h.y, z * h.z);
        mb.Quad(p(-1, 1, -1), p(-1, 1, 1), p(1, 1, 1), p(1, 1, -1), Vector3.up);
        mb.Quad(p(-1, -1, -1), p(1, -1, -1), p(1, -1, 1), p(-1, -1, 1), Vector3.down);
        mb.Quad(p(-1, -1, -1), p(-1, 1, -1), p(1, 1, -1), p(1, -1, -1), Vector3.back);
        mb.Quad(p(-1, -1, 1), p(1, -1, 1), p(1, 1, 1), p(-1, 1, 1), Vector3.forward);
        mb.Quad(p(-1, -1, -1), p(-1, -1, 1), p(-1, 1, 1), p(-1, 1, -1), Vector3.left);
        mb.Quad(p(1, -1, -1), p(1, 1, -1), p(1, 1, 1), p(1, -1, 1), Vector3.right);
        return mb.Build(name);
    }

    // تقسيم مضلع بسيط لمثلثات (Ear clipping)
    static List<int> Triangulate(List<Vector2> pts)
    {
        float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(b - a, p - a), d2 = Cross(c - b, p - b), d3 = Cross(a - c, p - c);
            return d1 > 0 && d2 > 0 && d3 > 0;
        }
        var idx = Enumerable.Range(0, pts.Count).ToList(); var tris = new List<int>();
        int guard = 0;
        while (idx.Count > 3 && guard++ < 20000)
        {
            bool found = false;
            for (int i = 0; i < idx.Count; i++)
            {
                int a = idx[(i - 1 + idx.Count) % idx.Count], b = idx[i], c = idx[(i + 1) % idx.Count];
                if (Cross(pts[b] - pts[a], pts[c] - pts[b]) <= 1e-7f) continue;
                bool inside = false;
                foreach (int j in idx) { if (j == a || j == b || j == c) continue; if (InTri(pts[j], pts[a], pts[b], pts[c])) { inside = true; break; } }
                if (inside) continue;
                tris.Add(a); tris.Add(b); tris.Add(c); idx.RemoveAt(i); found = true; break;
            }
            if (!found) break;
        }
        if (idx.Count == 3) { tris.Add(idx[0]); tris.Add(idx[1]); tris.Add(idx[2]); }
        return tris;
    }

    // بثق مضلع (XY) لعمق على محور Z
    static Mesh Extrude(string name, List<Vector2> pts, float depth)
    {
        float area = 0; for (int i = 0; i < pts.Count; i++) { var a = pts[i]; var b = pts[(i + 1) % pts.Count]; area += a.x * b.y - b.x * a.y; }
        if (area < 0) pts.Reverse();
        var mb = new MB(); float z0 = -depth / 2, z1 = depth / 2;
        var tris = Triangulate(pts);
        for (int i = 0; i < tris.Count; i += 3)
        {
            Vector2 a = pts[tris[i]], b = pts[tris[i + 1]], c = pts[tris[i + 2]];
            mb.Tri(new Vector3(a.x, a.y, z0), new Vector3(b.x, b.y, z0), new Vector3(c.x, c.y, z0), Vector3.back);
            mb.Tri(new Vector3(a.x, a.y, z1), new Vector3(b.x, b.y, z1), new Vector3(c.x, c.y, z1), Vector3.forward);
        }
        for (int i = 0; i < pts.Count; i++)
        {
            Vector2 a = pts[i], b = pts[(i + 1) % pts.Count];
            var n = new Vector3(b.y - a.y, -(b.x - a.x), 0).normalized;
            mb.Quad(new Vector3(a.x, a.y, z0), new Vector3(b.x, b.y, z0), new Vector3(b.x, b.y, z1), new Vector3(a.x, a.y, z1), n);
        }
        return mb.Build(name);
    }

    // ───────────── أدوات وضع الأغراض ─────────────
    static GameObject Group(string name, Transform parent = null)
    {
        var g = new GameObject(name); if (parent) g.transform.SetParent(parent, false); return g;
    }

    static GameObject MeshObj(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, float rotY = 0f, bool collider = true)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(0, rotY, 0);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = mat;
        if (collider) g.AddComponent<MeshCollider>().sharedMesh = mesh;
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
        return g;
    }

    // صندوق: pos = مركز القاعدة السفلية (أسهل لترتيب الأرض)
    static GameObject Box(string name, Transform parent, Vector3 size, Vector3 basePos, Material mat, float rotY = 0f, bool collider = true)
        => MeshObj(name, parent, BoxMesh(size), mat, basePos + Vector3.up * size.y / 2f, rotY, collider);

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = false)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    // واجهة الليوان: جدار بفتحة قوس مدبّب (قوس بمركزين)، نصّين متناظرين
    static List<Vector2> ArchHalf(float facadeHalfW, float facadeH, float halfSpan, float spring, float radius, bool right)
    {
        float cx = halfSpan - radius; // مركز القوس للنص اليميني
        float apex = spring + Mathf.Sqrt(radius * radius - cx * cx);
        var pts = new List<Vector2>
        {
            new Vector2(halfSpan, 0), new Vector2(facadeHalfW, 0), new Vector2(facadeHalfW, facadeH),
            new Vector2(0, facadeH), new Vector2(0, apex)
        };
        float a0 = Mathf.Atan2(apex - spring, 0 - cx), a1 = 0f;
        for (int i = 1; i < 16; i++)
        {
            float a = Mathf.Lerp(a0, a1, i / 16f);
            pts.Add(new Vector2(cx + radius * Mathf.Cos(a), spring + radius * Mathf.Sin(a)));
        }
        pts.Add(new Vector2(halfSpan, spring));
        if (!right) for (int i = 0; i < pts.Count; i++) pts[i] = new Vector2(-pts[i].x, pts[i].y);
        return pts;
    }

    static GameObject Line(string name, Transform parent, Vector3 a, Vector3 b, float width, Material mat)
    {
        Vector3 d = b - a; float len = d.magnitude;
        float rot = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        return Box(name, parent, new Vector3(width, 0.012f, len), (a + b) / 2f + Vector3.up * 0.001f, mat, rot, false);
    }

    static Material TransparentMat(string name, Color c, string shader = "Universal Render Pipeline/Particles/Unlit")
    {
        string path = $"{Root}/Materials/M_{name}.mat";
        AssetDatabase.DeleteAsset(path);
        var m = new Material(Shader.Find(shader)) { name = "M_" + name };
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static VolumeProfile MakeProfile(string name, float saturation, Color filter, float exposure, float bloom, float vignette, float contrast)
    {
        string path = $"{Root}/Volumes/VP_{name}.asset";
        AssetDatabase.DeleteAsset(path);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, path);
        var tm = p.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
        var ca = p.Add<ColorAdjustments>(true);
        ca.saturation.Override(saturation); ca.colorFilter.Override(filter);
        ca.postExposure.Override(exposure); ca.contrast.Override(contrast);
        var bl = p.Add<Bloom>(true); bl.intensity.Override(bloom); bl.threshold.Override(0.95f); bl.scatter.Override(0.65f);
        var vg = p.Add<Vignette>(true); vg.intensity.Override(vignette); vg.smoothness.Override(0.45f);
        foreach (var c in p.components) { c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(c, p); }
        EditorUtility.SetDirty(p);
        return p;
    }

    static Volume MakeVolume(string name, Transform parent, VolumeProfile prof)
    {
        var g = Group(name, parent);
        var v = g.AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = prof; v.priority = 1;
        return v;
    }

    // ═════════════ البناء ═════════════
    public static void Run()
    {
        Mats.Clear();
        var marbleT = MarbleTex(); var ablaqT = AblaqTex(); var limeT = LimeTex(); var woodT = WoodTex();

        var mMarble = Mat("Marble", Marble, marbleT, 1f / 1.5f, 0.45f);
        var mAblaq = Mat("Ablaq", Limestone, ablaqT, 1f, 0.15f);
        var mLime = Mat("Limestone", Limestone, limeT, 1f / 1.2f, 0.12f);
        var mWood = Mat("Wood", Wood, woodT, 1f, 0.3f);
        var mWoodDark = Mat("WoodDark", Wood * 0.6f, null, 1f, 0.3f);
        var mBasalt = Mat("Basalt", Basalt, null, 1f, 0.35f);
        var mTerra = Mat("Terracotta", Terracotta, null, 1f, 0.3f);
        var mCobble = Mat("Cobble", new Color(0.30f, 0.29f, 0.28f), null, 1f, 0.2f);
        var mRim = Mat("FountainRim", new Color(0.96f, 0.94f, 0.89f), null, 1f, 0.55f);
        var mBasin = Mat("FountainBasin", new Color(0.55f, 0.62f, 0.62f), null, 1f, 0.3f);
        var mWater = Mat("Water", new Color(0.16f, 0.42f, 0.50f), null, 1f, 0.95f);
        var mLeaf = Mat("LemonLeaf", new Color(0.16f, 0.36f, 0.15f), null, 1f, 0.35f);
        var mLemon = Mat("Lemon", new Color(1.0f, 0.82f, 0.15f), null, 1f, 0.5f, new Color(0.25f, 0.18f, 0.0f));
        var mBark = Mat("Bark", new Color(0.30f, 0.22f, 0.15f), null, 1f, 0.15f);
        var mDry = Mat("DryLeaf", new Color(0.42f, 0.36f, 0.27f), null, 1f, 0.1f);
        var mJasmine = Mat("JasmineLeaf", new Color(0.20f, 0.40f, 0.18f), null, 1f, 0.3f);
        var mFlower = Mat("JasmineFlower", Color.white, null, 1f, 0.4f, new Color(0.3f, 0.3f, 0.28f));
        var mCushion = Mat("Cushion", new Color(0.55f, 0.10f, 0.12f), null, 1f, 0.2f);
        var mBrass = Mat("Brass", Brass, null, 1f, 0.75f, null, 0.9f);
        var mFlame = Mat("Flame", new Color(1f, 0.6f, 0.2f), null, 1f, 0.5f, new Color(4f, 1.8f, 0.4f));
        var mMustard = Mat("Siraj_Mustard", new Color(0.85f, 0.62f, 0.15f), null, 1f, 0.2f);
        var mRedScarf = Mat("Scarf_Red", new Color(0.62f, 0.08f, 0.08f), null, 1f, 0.2f);
        var mPlum = Mat("Teta_Plum", new Color(0.38f, 0.14f, 0.30f), null, 1f, 0.2f);
        var mWhite = Mat("Headscarf_White", new Color(0.95f, 0.94f, 0.92f), null, 1f, 0.2f);
        var mSkin = Mat("Skin", new Color(0.86f, 0.66f, 0.52f), null, 1f, 0.3f);
        var mDust = TransparentMat("Dust", new Color(0.62f, 0.60f, 0.57f, 0.18f));

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var env = Group("ENVIRONMENT").transform;
        var courtyard = Group("Courtyard", env).transform;

        // ── الأرض: رخام 12×16 ──
        Box("Floor_Marble", courtyard, new Vector3(12f, 0.2f, 16f), new Vector3(0, -0.2f, 0), mMarble);

        // ── خطوط الحجر الملوّن: بتدلّ العين من الباب للبحرة لليمونة ──
        var inlay = Group("Floor_Inlay (glows on Light Pulse)", courtyard).transform;
        float bx = 5.2f, bz = 7.2f;
        Vector3[] border = { new Vector3(-bx, 0, -bz), new Vector3(bx, 0, -bz), new Vector3(bx, 0, bz), new Vector3(-bx, 0, bz) };
        for (int i = 0; i < 4; i++) { Line("Border_Basalt_" + i, inlay, border[i], border[(i + 1) % 4], 0.14f, mBasalt); }
        Vector3[] dia = { new Vector3(0, 0, -6.4f), new Vector3(4.4f, 0, 0), new Vector3(0, 0, 6.4f), new Vector3(-4.4f, 0, 0) };
        for (int i = 0; i < 4; i++) Line("Diamond_Terracotta_" + i, inlay, dia[i], dia[(i + 1) % 4], 0.16f, mTerra);
        for (int s = 0; s < 2; s++)
            for (int i = 0; i < 4; i++)
            {
                float a0 = (i * 90f + s * 45f) * Mathf.Deg2Rad, a1 = ((i + 1) * 90f + s * 45f) * Mathf.Deg2Rad;
                float r = 2.55f;
                Line($"Star_{s}_{i}", inlay, new Vector3(Mathf.Sin(a0) * r, 0, Mathf.Cos(a0) * r),
                     new Vector3(Mathf.Sin(a1) * r, 0, Mathf.Cos(a1) * r), 0.12f, s == 0 ? mBasalt : mTerra);
            }
        // الخط يلي بيدل على الليمونة
        Line("Guide_ToLemon", inlay, new Vector3(-1.9f, 0, -1.9f), new Vector3(-3.0f, 0, -3.3f), 0.12f, mTerra);

        // ── الجدران: أبلق تحت (3.5 م) وحجر كلسي فوق، ارتفاع طابقين 7.5 م ──
        var walls = Group("Walls", courtyard).transform;
        void Wall(string n, Vector3 size, Vector3 basePos)
        {
            float lower = Mathf.Min(3.5f, size.y);
            Box(n + "_Ablaq", walls, new Vector3(size.x, lower, size.z), basePos, mAblaq);
            if (size.y > lower) Box(n + "_Upper", walls, new Vector3(size.x, size.y - lower, size.z), basePos + Vector3.up * lower, mLime);
        }
        Wall("Wall_West", new Vector3(0.6f, 7.5f, 17.2f), new Vector3(-6.3f, 0, 0));
        Wall("Wall_East", new Vector3(0.6f, 7.5f, 17.2f), new Vector3(6.3f, 0, 0));
        Wall("Wall_South_L", new Vector3(9.9f, 7.5f, 0.6f), new Vector3(-1.65f, 0, -8.3f));
        Wall("Wall_South_R", new Vector3(1.9f, 7.5f, 0.6f), new Vector3(5.65f, 0, -8.3f));
        Box("Wall_South_DoorLintel_Ablaq", walls, new Vector3(1.4f, 0.9f, 0.6f), new Vector3(4.0f, 2.6f, -8.3f), mAblaq);
        Box("Wall_South_DoorUpper", walls, new Vector3(1.4f, 4.0f, 0.6f), new Vector3(4.0f, 3.5f, -8.3f), mLime);
        // كورنيش حجري فوق الطابق الأرضي
        Box("Cornice_W", walls, new Vector3(0.25f, 0.18f, 16f), new Vector3(-5.9f, 3.5f, 0), mBasalt);
        Box("Cornice_E", walls, new Vector3(0.25f, 0.18f, 16f), new Vector3(5.9f, 3.5f, 0), mBasalt);
        Box("Cornice_S", walls, new Vector3(12f, 0.18f, 0.25f), new Vector3(0, 3.5f, -7.9f), mBasalt);

        // شبابيك الطابق الفوقاني (مشربيات خشب)
        var windows = Group("Windows_Upper", courtyard).transform;
        for (int i = 0; i < 4; i++)
        {
            float z = -5.4f + i * 3.6f;
            Box("Win_W_" + i, windows, new Vector3(0.12f, 1.5f, 1.0f), new Vector3(-5.96f, 4.4f, z), mWood);
            Box("Win_E_" + i, windows, new Vector3(0.12f, 1.5f, 1.0f), new Vector3(5.96f, 4.4f, z), mWood);
        }
        for (int i = 0; i < 3; i++) Box("Win_S_" + i, windows, new Vector3(1.0f, 1.5f, 0.12f), new Vector3(-4.2f + i * 3.4f, 4.4f, -7.96f), mWood);
        // أبواب غرف الطابق الأرضي
        Box("Door_Kitchen_W", windows, new Vector3(0.12f, 2.4f, 1.1f), new Vector3(-5.96f, 0, -2.5f), mWoodDark);
        Box("Door_Room_E", windows, new Vector3(0.12f, 2.4f, 1.1f), new Vector3(5.96f, 0, 2.5f), mWoodDark);
        Box("Window_Ground_E", windows, new Vector3(0.12f, 1.2f, 0.9f), new Vector3(5.96f, 1.0f, -2.0f), mWood);

        // ── الليوان: على الشمال ووجهو للجنوب، قوس مدبّب، أرضو مرفوعة ──
        var iwan = Group("Iwan (الليوان)", env).transform;
        float halfSpan = 2.5f, spring = 3.6f, radius = 3.5f, facadeH = 8.5f;
        var right = Extrude("Iwan_Facade_R", ArchHalf(6.6f, facadeH, halfSpan, spring, radius, true), 0.6f);
        var left = Extrude("Iwan_Facade_L", ArchHalf(6.6f, facadeH, halfSpan, spring, radius, false), 0.6f);
        MeshObj("Iwan_Facade_R", iwan, right, mAblaq, new Vector3(0, 0, 8.3f));
        MeshObj("Iwan_Facade_L", iwan, left, mAblaq, new Vector3(0, 0, 8.3f));
        // إطار القوس الحجري الداكن
        Box("Iwan_Step", iwan, new Vector3(5.0f, 0.3f, 0.45f), new Vector3(0, 0, 7.78f), mMarble);
        Box("Iwan_Floor", iwan, new Vector3(5.0f, 0.6f, 5.9f), new Vector3(0, 0, 10.95f), mMarble);
        Box("Iwan_Wall_W", iwan, new Vector3(0.6f, 8.0f, 5.28f), new Vector3(-2.8f, 0, 11.26f), mLime);
        Box("Iwan_Wall_E", iwan, new Vector3(0.6f, 8.0f, 5.28f), new Vector3(2.8f, 0, 11.26f), mLime);
        Box("Iwan_Wall_Back", iwan, new Vector3(6.2f, 8.0f, 0.6f), new Vector3(0, 0, 14.2f), mLime);
        Box("Iwan_Ceiling_Wood", iwan, new Vector3(5.0f, 0.3f, 5.6f), new Vector3(0, 7.1f, 11.1f), mWood);
        // سجادة رخام ملوّن عند مدخل الليوان
        Box("Iwan_MarbleCarpet_Terra", iwan, new Vector3(4.2f, 0.01f, 1.6f), new Vector3(0, 0.6f, 9.0f), mTerra);
        Box("Iwan_MarbleCarpet_Inner", iwan, new Vector3(3.6f, 0.012f, 1.0f), new Vector3(0, 0.6f, 9.0f), mMarble);
        // مصاطب وطراريح
        Box("Iwan_Bench_W", iwan, new Vector3(0.8f, 0.45f, 4.2f), new Vector3(-2.05f, 0.6f, 11.4f), mWood);
        Box("Iwan_Bench_E", iwan, new Vector3(0.8f, 0.45f, 4.2f), new Vector3(2.05f, 0.6f, 11.4f), mWood);
        Box("Iwan_Cushion_W", iwan, new Vector3(0.75f, 0.15f, 4.1f), new Vector3(-2.05f, 1.05f, 11.4f), mCushion);
        Box("Iwan_Cushion_E", iwan, new Vector3(0.75f, 0.15f, 4.1f), new Vector3(2.05f, 1.05f, 11.4f), mCushion);
        // كوّة اللمبة + الرف + اللمبة (السراج)
        Box("Iwan_LampNiche", iwan, new Vector3(1.0f, 1.4f, 0.1f), new Vector3(0, 1.6f, 13.86f), mWoodDark, 0, false);
        Box("Iwan_LampShelf", iwan, new Vector3(1.1f, 0.08f, 0.35f), new Vector3(0, 1.6f, 13.75f), mWood);
        var lamp = Group("OilLamp (السراج)", iwan).transform;
        lamp.localPosition = new Vector3(0, 1.68f, 13.72f);
        Prim(PrimitiveType.Cylinder, "Lamp_Base", lamp, new Vector3(0, 0.05f, 0), new Vector3(0.18f, 0.05f, 0.18f), mBrass);
        Prim(PrimitiveType.Sphere, "Lamp_Body", lamp, new Vector3(0, 0.16f, 0), new Vector3(0.22f, 0.14f, 0.22f), mBrass);
        Prim(PrimitiveType.Sphere, "Lamp_Flame", lamp, new Vector3(0, 0.3f, 0), new Vector3(0.05f, 0.09f, 0.05f), mFlame);
        var lampLight = new GameObject("Lamp_Light").AddComponent<Light>();
        lampLight.transform.SetParent(lamp, false); lampLight.transform.localPosition = new Vector3(0, 0.35f, -0.15f);
        lampLight.type = LightType.Point; lampLight.color = new Color(1f, 0.62f, 0.3f); lampLight.intensity = 2.2f; lampLight.range = 4f;
        lampLight.shadows = LightShadows.Soft;

        // أبواب وشبابيك على واجهة الليوان
        Box("Facade_Door_W", iwan, new Vector3(1.1f, 2.4f, 0.12f), new Vector3(-4.4f, 0, 7.96f), mWoodDark);
        Box("Facade_Door_E", iwan, new Vector3(1.1f, 2.4f, 0.12f), new Vector3(4.4f, 0, 7.96f), mWoodDark);
        Box("Facade_Win_W", iwan, new Vector3(1.0f, 1.5f, 0.12f), new Vector3(-4.4f, 4.6f, 7.96f), mWood);
        Box("Facade_Win_E", iwan, new Vector3(1.0f, 1.5f, 0.12f), new Vector3(4.4f, 4.6f, 7.96f), mWood);

        // ── البحرة: ثمانية، قطر 3 م، حفّتها 0.55 م (بتنط عليها الشعلة) ──
        var fountain = Group("Fountain (البحرة)", env).transform;
        float ap = 1.5f; float side = 2f * ap * Mathf.Tan(22.5f * Mathf.Deg2Rad);
        for (int i = 0; i < 8; i++)
        {
            float th = i * 45f; var dir = Quaternion.Euler(0, th, 0) * Vector3.forward;
            Box("Basin_Wall_" + i, fountain, new Vector3(side + 0.06f, 0.5f, 0.25f), dir * (ap - 0.125f), mRim, th);
            Box("Basin_Rim_" + i, fountain, new Vector3(side + 0.16f, 0.06f, 0.34f), dir * (ap - 0.11f) + Vector3.up * 0.5f, mRim, th);
        }
        var octPts = new List<Vector2>();
        for (int i = 0; i < 8; i++) { float a = (i * 45f + 22.5f) * Mathf.Deg2Rad; float rr = ap / Mathf.Cos(22.5f * Mathf.Deg2Rad); octPts.Add(new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr)); }
        var basinFloor = MeshObj("Basin_Floor", fountain, Extrude("Fountain_BasinFloor", octPts, 0.1f), mBasin, new Vector3(0, 0.05f, 0));
        basinFloor.transform.localRotation = Quaternion.Euler(90, 0, 0);
        basinFloor.transform.localScale = Vector3.one * 0.97f;
        Prim(PrimitiveType.Cylinder, "Jet_Column", fountain, new Vector3(0, 0.5f, 0), new Vector3(0.26f, 0.45f, 0.26f), mRim, true);
        Prim(PrimitiveType.Cylinder, "Jet_Bowl", fountain, new Vector3(0, 0.95f, 0), new Vector3(0.7f, 0.05f, 0.7f), mRim);
        var water = Prim(PrimitiveType.Cylinder, "Water (memory)", fountain, new Vector3(0, 0.42f, 0), new Vector3(2.9f, 0.01f, 2.9f), mWater);
        var jetWater = Prim(PrimitiveType.Cylinder, "BowlWater (memory)", fountain, new Vector3(0, 1.0f, 0), new Vector3(0.62f, 0.01f, 0.62f), mWater);
        var dryStain = Prim(PrimitiveType.Cylinder, "DryStain (present)", fountain, new Vector3(0, 0.11f, 0), new Vector3(2.6f, 0.005f, 2.6f), Mat("DryStain", new Color(0.48f, 0.47f, 0.43f), null, 1f, 0.05f));

        // ── الليمونة ──
        var lemonTree = Group("LemonTree (الليمونة)", env).transform;
        lemonTree.localPosition = new Vector3(-3.6f, 0, -4.2f);
        Box("Planter", lemonTree, new Vector3(1.8f, 0.5f, 1.8f), Vector3.zero, mAblaq);
        Box("Planter_Soil", lemonTree, new Vector3(1.6f, 0.02f, 1.6f), new Vector3(0, 0.5f, 0), Mat("Soil", new Color(0.25f, 0.18f, 0.12f), null, 1f, 0.05f), 0, false);
        Prim(PrimitiveType.Cylinder, "Trunk", lemonTree, new Vector3(0, 1.4f, 0), new Vector3(0.2f, 0.9f, 0.2f), mBark, true);
        var canopy = Group("Canopy (memory)", lemonTree).transform;
        Vector3[] blobs = { new Vector3(0, 3.0f, 0), new Vector3(0.8f, 2.7f, 0.3f), new Vector3(-0.7f, 2.8f, -0.4f), new Vector3(0.2f, 3.6f, -0.5f), new Vector3(-0.3f, 2.6f, 0.8f) };
        float[] bs = { 1.9f, 1.3f, 1.4f, 1.2f, 1.2f };
        for (int i = 0; i < blobs.Length; i++) Prim(PrimitiveType.Sphere, "Leaves_" + i, canopy, blobs[i], Vector3.one * bs[i], mLeaf);
        var rnd = new System.Random(7);
        for (int i = 0; i < 18; i++)
        {
            var dir = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() * 0.8f - 0.3f, (float)rnd.NextDouble() - 0.5f).normalized;
            Prim(PrimitiveType.Sphere, "Lemon_" + i, canopy, new Vector3(0, 2.9f, 0) + dir * 1.05f, new Vector3(0.13f, 0.11f, 0.11f), mLemon);
        }
        var bare = Group("BareBranches (present)", lemonTree).transform;
        for (int i = 0; i < 6; i++)
        {
            var b = Prim(PrimitiveType.Cylinder, "Branch_" + i, bare, Vector3.zero, new Vector3(0.06f, 0.75f, 0.06f), mBark);
            b.transform.localRotation = Quaternion.Euler(35f + (i % 2) * 15f, i * 60f, 0);
            b.transform.localPosition = new Vector3(0, 2.3f, 0) + b.transform.up * 0.7f;
        }
        for (int i = 0; i < 7; i++)
            Prim(PrimitiveType.Sphere, "DryLeaf_" + i, bare, new Vector3((float)rnd.NextDouble() * 1.4f - 0.7f, 0.52f, (float)rnd.NextDouble() * 1.4f - 0.7f), new Vector3(0.14f, 0.01f, 0.09f), mDry);

        // ── الياسمين على الحيط الغربي ──
        var jasmine = Group("Jasmine (الياسمين)", env).transform;
        var jasMem = Group("Jasmine_Bloom (memory)", jasmine).transform;
        var jasDry = Group("Jasmine_Dry (present)", jasmine).transform;
        // دالية ياسمين بتطلع على الحيط: سيقان + عناقيد ورق مسطّحة + زهر أبيض
        var jr = new System.Random(11);
        for (int s = 0; s < 3; s++)
        {
            Prim(PrimitiveType.Cylinder, "Stem_" + s, jasMem, new Vector3(-5.95f, 1.7f, 1.3f + s * 1.9f), new Vector3(0.05f, 1.7f, 0.05f), mBark);
            Prim(PrimitiveType.Cylinder, "StemDry_" + s, jasDry, new Vector3(-5.95f, 1.7f, 1.3f + s * 1.9f), new Vector3(0.05f, 1.7f, 0.05f), mBark);
        }
        for (int i = 0; i < 90; i++)
        {
            float z = 0.5f + (float)jr.NextDouble() * 5.4f;
            float y = 0.25f + Mathf.Pow((float)jr.NextDouble(), 0.8f) * (2.6f + 0.9f * Mathf.Sin(z * 1.3f));
            var p = new Vector3(-5.9f + (float)jr.NextDouble() * 0.1f, y, z);
            var sc = new Vector3(0.1f, 0.22f + (float)jr.NextDouble() * 0.25f, 0.28f + (float)jr.NextDouble() * 0.3f);
            Prim(PrimitiveType.Sphere, "Leaf_" + i, jasMem, p, sc, mJasmine);
            if (i % 2 == 0) Prim(PrimitiveType.Sphere, "DryLeaf_" + i, jasDry, p, sc * 0.75f, mDry);
            if (jr.NextDouble() < 0.55)
                Prim(PrimitiveType.Sphere, "Flower_" + i, jasMem, p + new Vector3(0.07f, (float)jr.NextDouble() * 0.2f - 0.1f, (float)jr.NextDouble() * 0.2f - 0.1f), Vector3.one * 0.065f, mFlower);
        }
        // بتلات ياسمين على الأرض: بتدل اللاعب أول خطوة بالبرولوج
        var petals = Group("JasminePetals_Trail (prologue step 1)", jasmine).transform;
        for (int i = 0; i < 10; i++)
            Prim(PrimitiveType.Sphere, "Petal_" + i, petals, new Vector3(3.4f - i * 0.34f, 0.01f, -6.6f + i * 0.5f), new Vector3(0.06f, 0.008f, 0.04f), mFlower);

        // ── الدهليز (ممر الدخول المكسور للخصوصية) وباب الحارة ──
        var entry = Group("Entrance (الدهليز وباب البيت)", env).transform;
        Box("Dihliz_Wall_W", entry, new Vector3(0.3f, 3.6f, 2.6f), new Vector3(3.15f, 0, -9.9f), mLime);
        Box("Dihliz_Wall_E", entry, new Vector3(0.3f, 3.6f, 2.6f), new Vector3(4.85f, 0, -9.9f), mLime);
        Box("Dihliz_Roof", entry, new Vector3(2.0f, 0.3f, 2.6f), new Vector3(4.0f, 3.6f, -9.9f), mWood);
        Box("Dihliz_Floor", entry, new Vector3(1.4f, 0.2f, 2.6f), new Vector3(4.0f, -0.2f, -9.9f), mCobble);
        Box("CourtyardDoor_Leaf_Open", entry, new Vector3(0.08f, 2.5f, 1.3f), new Vector3(3.35f, 0, -8.95f), mWood, 0, false);
        // باب الحارة: خشب مسمّر بإطار بازلت
        Box("StreetDoor_Frame_L", entry, new Vector3(0.35f, 3.0f, 0.45f), new Vector3(3.25f, 0, -11.2f), mBasalt);
        Box("StreetDoor_Frame_R", entry, new Vector3(0.35f, 3.0f, 0.45f), new Vector3(4.75f, 0, -11.2f), mBasalt);
        Box("StreetDoor_Frame_Top", entry, new Vector3(1.85f, 0.4f, 0.45f), new Vector3(4.0f, 2.6f, -11.2f), mBasalt);
        var streetDoor = Box("StreetDoor (باب البيت — الدقّة)", entry, new Vector3(1.15f, 2.6f, 0.12f), new Vector3(4.0f, 0, -11.2f), mWood);
        Prim(PrimitiveType.Sphere, "DoorKnocker", streetDoor.transform, new Vector3(0.25f, -0.1f, -0.08f), new Vector3(0.09f, 0.09f, 0.03f), mBrass);

        // ── الزاروب: عرضو 2.6 م، بأرض حجر بازلت، وساباط فوقو ──
        var alley = Group("Alley (الزاروب)", env).transform;
        Box("Alley_Floor", alley, new Vector3(22f, 0.2f, 2.8f), new Vector3(1f, -0.2f, -12.6f), mCobble);
        Box("Alley_HouseWall_W", alley, new Vector3(13.1f, 6.5f, 0.5f), new Vector3(-3.5f, 0, -11.2f), mLime);
        Box("Alley_HouseWall_E", alley, new Vector3(7.0f, 6.5f, 0.5f), new Vector3(8.4f, 0, -11.2f), mLime);
        Box("Alley_HouseWall_Above", alley, new Vector3(1.85f, 3.5f, 0.5f), new Vector3(4.0f, 3.0f, -11.2f), mLime);
        Box("Alley_OppositeWall", alley, new Vector3(22f, 6.0f, 0.5f), new Vector3(1f, 0, -14.05f), mLime);
        Box("Alley_Sabat (ساباط)", alley, new Vector3(3.0f, 2.2f, 2.8f), new Vector3(-4.0f, 3.6f, -12.6f), mWood);
        Box("Alley_Sabat_Beam", alley, new Vector3(3.2f, 0.25f, 2.9f), new Vector3(-4.0f, 3.45f, -12.6f), mBasalt);

        // ── كتل الغرف حوالين الحوش (للظل والسيلويت) ──
        var mass = Group("RoomMasses", env).transform;
        Box("Rooms_West", mass, new Vector3(3.2f, 7.5f, 17.2f), new Vector3(-8.2f, 0, 0), mLime);
        Box("Rooms_East", mass, new Vector3(3.2f, 7.5f, 17.2f), new Vector3(8.2f, 0, 0), mLime);
        Box("Rooms_South_W", mass, new Vector3(9.7f, 6.5f, 2.3f), new Vector3(-1.85f, 0, -9.75f), mLime);
        Box("Rooms_South_E", mass, new Vector3(1.6f, 6.5f, 2.3f), new Vector3(5.8f, 0, -9.75f), mLime);
        Box("Rooms_North_W", mass, new Vector3(3.8f, 8.5f, 5.9f), new Vector3(-4.7f, 0, 11.55f), mLime);
        Box("Rooms_North_E", mass, new Vector3(3.8f, 8.5f, 5.9f), new Vector3(4.7f, 0, 11.55f), mLime);
        Box("Roof_Parapet_N", mass, new Vector3(13.2f, 0.6f, 0.6f), new Vector3(0, facadeH, 8.3f), mBasalt);

        // ── الشخصيات (بدائل مؤقتة بقياسات حقيقية، بتنبدل بالموديلات) ──
        var chars = Group("CHARACTERS (placeholders, real scale)").transform;
        var siraj = Group("Siraj_Human (16y, 1.75m)", chars).transform;
        siraj.localPosition = new Vector3(-6.5f, 0, -12.6f); siraj.localRotation = Quaternion.Euler(0, 90, 0);
        Prim(PrimitiveType.Capsule, "Body", siraj, new Vector3(0, 0.74f, 0), new Vector3(0.44f, 0.74f, 0.32f), mMustard, true);
        Prim(PrimitiveType.Sphere, "Head", siraj, new Vector3(0, 1.6f, 0), Vector3.one * 0.24f, mSkin);
        Prim(PrimitiveType.Sphere, "Hair", siraj, new Vector3(0, 1.68f, -0.02f), new Vector3(0.26f, 0.16f, 0.27f), Mat("Hair", new Color(0.30f, 0.18f, 0.10f), null, 1f, 0.3f));
        Prim(PrimitiveType.Cylinder, "Scarf", siraj, new Vector3(0, 1.43f, 0), new Vector3(0.3f, 0.05f, 0.3f), mRedScarf);
        Box("Backpack", siraj, new Vector3(0.32f, 0.42f, 0.16f), new Vector3(0, 0.95f, -0.24f), Mat("Canvas", new Color(0.55f, 0.48f, 0.36f), null, 1f, 0.1f), 0, false);

        var teta = Group("Teta (1.56m, cane)", chars).transform;
        teta.localPosition = new Vector3(1.3f, 0.6f, 9.4f); teta.localRotation = Quaternion.Euler(0, 200, 0);
        Prim(PrimitiveType.Capsule, "Body", teta, new Vector3(0, 0.66f, 0), new Vector3(0.46f, 0.66f, 0.38f), mPlum, true);
        Prim(PrimitiveType.Sphere, "Headscarf", teta, new Vector3(0, 1.38f, 0), new Vector3(0.27f, 0.29f, 0.27f), mWhite);
        Prim(PrimitiveType.Sphere, "Face", teta, new Vector3(0, 1.36f, 0.09f), new Vector3(0.17f, 0.2f, 0.12f), mSkin);
        var cane = Prim(PrimitiveType.Cylinder, "Cane", teta, new Vector3(0.28f, 0.45f, 0.12f), new Vector3(0.035f, 0.45f, 0.035f), mWood);
        cane.transform.localRotation = Quaternion.Euler(0, 0, -6f);

        var flame = Group("Siraj_Flame (0.45m, memory flame)", chars).transform;
        flame.localPosition = new Vector3(3.6f, 0, -6.9f);
        Prim(PrimitiveType.Sphere, "FlameBody", flame, new Vector3(0, 0.2f, 0), new Vector3(0.26f, 0.34f, 0.26f), mFlame);
        Prim(PrimitiveType.Sphere, "FlameTip", flame, new Vector3(0.02f, 0.42f, 0), new Vector3(0.1f, 0.18f, 0.1f), mFlame);
        Prim(PrimitiveType.Cylinder, "Scarf", flame, new Vector3(0, 0.12f, 0), new Vector3(0.28f, 0.025f, 0.28f), mRedScarf);
        var fl = new GameObject("FlameLight").AddComponent<Light>();
        fl.transform.SetParent(flame, false); fl.transform.localPosition = new Vector3(0, 0.35f, 0);
        fl.type = LightType.Point; fl.color = new Color(1f, 0.6f, 0.25f); fl.intensity = 3f; fl.range = 3.5f;

        // ── غبار النسيان (الحاضر بس) ──
        var dust = new GameObject("DustOfForgetting (present)");
        dust.transform.SetParent(env, false); dust.transform.localPosition = new Vector3(0, 0.6f, 0);
        var ps = dust.AddComponent<ParticleSystem>();
        var main = ps.main; main.startLifetime = 9f; main.startSpeed = 0.08f; main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
        main.maxParticles = 220; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startColor = new Color(0.65f, 0.63f, 0.6f, 0.16f);
        var em = ps.emission; em.rateOverTime = 18f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(11f, 1.2f, 15f);
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.x = new ParticleSystem.MinMaxCurve(0.05f); vel.y = new ParticleSystem.MinMaxCurve(0.02f); vel.z = new ParticleSystem.MinMaxCurve(-0.03f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.15f; noise.frequency = 0.2f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
        col.color = g;
        dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = mDust;

        // ── الإضاءة والجو ──
        var lighting = Group("LIGHTING").transform;
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.transform.SetParent(lighting, false);
        sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.9f;
        var bounce = new GameObject("CourtyardBounce (fill)").AddComponent<Light>();
        bounce.transform.SetParent(lighting, false); bounce.transform.localPosition = new Vector3(0, 2.5f, 0);
        bounce.type = LightType.Point; bounce.range = 14f; bounce.intensity = 1.2f; bounce.color = new Color(1f, 0.9f, 0.78f); bounce.shadows = LightShadows.None;

        var presentVP = MakeProfile("Present_Grey", 0f, new Color(0.93f, 0.96f, 1f), 0.2f, 0.35f, 0.3f, 6f);
        var memoryVP = MakeProfile("Memory_Warm", 2f, new Color(1f, 0.96f, 0.9f), 0.15f, 0.8f, 0.24f, 8f);
        var vPresent = MakeVolume("Volume_Present_Grey", lighting, presentVP);
        var vMemory = MakeVolume("Volume_Memory_Warm", lighting, memoryVP);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.006f;
        RenderSettings.fogColor = new Color(0.75f, 0.72f, 0.68f);

        var mood = Group("MOOD (اسحب memoryRestored)").AddComponent<CourtyardMood>();
        mood.sun = sun; mood.presentVolume = vPresent; mood.memoryVolume = vMemory;
        mood.presentAmbient = new Color(0.46f, 0.48f, 0.52f); mood.presentSunIntensity = 1.4f;
        mood.presentOnly = new[] { dust, dryStain, bare.gameObject, jasDry.gameObject };
        mood.memoryOnly = new[] { water, jetWater, canopy.gameObject, jasMem.gameObject };

        // ── الكاميرات: لقطة رئيسية + لقطات العرض ──
        var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>(); camGo.AddComponent<AudioListener>();
        cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f;
        var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true; camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        camData.antialiasingQuality = AntialiasingQuality.High;

        var shots = Group("PRESENTATION_SHOTS (اختار لقطة واضغط Align View to Selected)").transform;
        (string name, Vector3 pos, Vector3 look, float fov, float mem)[] list =
        {
            ("01_Entrance_Memory",  new Vector3(3.3f, 1.65f, -6.7f), new Vector3(-0.3f, 2.6f, 7f), 58f, 1f),
            ("02_Entrance_Present", new Vector3(3.3f, 1.65f, -6.7f), new Vector3(-0.3f, 2.6f, 7f), 58f, 0f),
            ("03_Overview_Memory",  new Vector3(10.5f, 15f, -14f),   new Vector3(0f, 1f, 1.5f),    48f, 1f),
            ("04_FlameEye_Memory",  new Vector3(2.3f, 0.32f, -3.1f), new Vector3(0f, 0.75f, 0.4f), 62f, 1f),
            ("05_Alley_Present",    new Vector3(-8.6f, 2.0f, -13.5f), new Vector3(4f, 1.2f, -11.3f), 55f, 0f),
            ("06_Iwan_Memory",      new Vector3(0f, 1.6f, -3.5f),    new Vector3(0f, 3.2f, 12f),   55f, 1f),
            ("07_LemonTree_Memory", new Vector3(1.2f, 1.5f, -1.2f),  new Vector3(-3.6f, 2.2f, -4.2f), 55f, 1f),
        };
        foreach (var s in list)
        {
            var sg = new GameObject(s.name); sg.transform.SetParent(shots, false);
            sg.transform.position = s.pos; sg.transform.LookAt(s.look);
        }
        camGo.transform.position = list[0].pos; camGo.transform.LookAt(list[0].look); cam.fieldOfView = list[0].fov;

        mood.SetRestored(0f);
        Directory.CreateDirectory($"{Root}/Scenes");
        EditorSceneManager.SaveScene(scene, $"{Root}/Scenes/01_Courtyard.unity");
        AssetDatabase.SaveAssets();

        // ── صور التحقق ──
        foreach (var s in list)
        {
            mood.SetRestored(s.mem);
            if (s.mem < 0.5f) { ps.Simulate(12f, true, true); }
            camGo.transform.position = s.pos; camGo.transform.LookAt(s.look); cam.fieldOfView = s.fov;
            Snap(cam, $"{Root}/Snapshots/{s.name}.png");
        }
        camGo.transform.position = list[0].pos; camGo.transform.LookAt(list[0].look); cam.fieldOfView = list[0].fov;
        mood.SetRestored(0f);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BeitSitti] COURTYARD DONE");
    }

    static void Snap(Camera cam, string path)
    {
        int W = 1600, H = 900;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.Render(); cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null; rt.Release();
    }
}
