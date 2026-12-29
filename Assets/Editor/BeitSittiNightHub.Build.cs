using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeitSitti;
using BeitSitti.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// بيت ستي بالليل متل فيديو السراج (LampNight v3):
// قمر ونجوم، حيطان حجر بلوكات، أرض بلاط حجري، درج عالحيط الشرقي بدرابزين خشب محفور،
// تحت الدرج قوس محراب فيه سراج نحاس مولّع، فانوس حديد معلّق جنبه، جيرانيوم أحمر وزهر،
// ليوان بمخدّات حمرا وفوانيس، وضو فوانيس دافي بقلب ليل أزرق.
public static partial class BeitSittiNightHub
{
    const string TexDir = "Assets/BeitSitti/Textures/Night/";
    const string MatDir = "Assets/BeitSitti/Materials/Play/Night/";
    static readonly System.Random rng = new System.Random(7);
    static float R() => (float)rng.NextDouble();
    static float Rr(float a, float b) => a + (b - a) * R();

    public static Vector3 LampSpawn { get; private set; }
    public static float LampSpawnYaw { get; private set; }

    /// بيتنادى من BuildHub بعد Restyle و Props
    public static void Apply(CourtyardMood mood, Camera cam, HubGuide guide)
    {
        Directory.CreateDirectory(TexDir); Directory.CreateDirectory(MatDir);
        var stoneTex = BlocksTexture("Night_StoneBlocks", 1024, 6, new Color(0.78f, 0.74f, 0.68f), new Color(0.88f, 0.84f, 0.77f), new Color(0.42f, 0.39f, 0.36f), 3.2f);
        var flagTex = FlagstoneTexture("Night_Flagstones", 1024, new Color(0.62f, 0.6f, 0.57f), new Color(0.74f, 0.71f, 0.66f), new Color(0.3f, 0.28f, 0.27f));
        var stone = TexMat("Night_Stone", stoneTex, 0.12f);
        var flags = TexMat("Night_Flagstone", flagTex, 0.22f);

        // 1) المواد: حيطان بلوكات، أرض بلاط حجري، بحرة حجر
        var swap = new Dictionary<string, Material>
        {
            { "PBR_Wall_Limestone", stone }, { "Hub_Limestone", stone }, { "Hub_Plaster", stone }, { "PBR_plastered_wall_02", stone },
            { "PBR_Floor_Diyar", flags }, { "Hub_FloorStone", flags }, { "PBR_Fountain_Tiles", stone }, { "Hub_Cobble", flags },
        };
        var scaleCache = new Dictionary<(Material, Vector2), Material>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r is ParticleSystemRenderer) continue;
            if (r.GetComponentInParent<SirajPlayer>()) continue;
            var ms = r.sharedMaterials; bool ch = false;
            for (int i = 0; i < ms.Length; i++)
            {
                if (!ms[i] || !swap.TryGetValue(ms[i].name, out var nm)) continue;
                Vector2 sc = ms[i].HasProperty("_BaseMap") ? ms[i].GetTextureScale("_BaseMap") : Vector2.one;
                var key = (nm, new Vector2(Mathf.Round(sc.x * 100) / 100, Mathf.Round(sc.y * 100) / 100));
                if (!scaleCache.TryGetValue(key, out var inst))
                {
                    inst = new Material(nm) { name = nm.name + "_" + key.Item2.x + "x" + key.Item2.y };
                    inst.SetTextureScale("_BaseMap", key.Item2 * 0.8f);
                    AssetDatabase.CreateAsset(inst, MatDir + inst.name + ".mat");
                    scaleCache[key] = inst;
                }
                ms[i] = inst; ch = true;
            }
            if (ch) r.sharedMaterials = ms;
        }
        // الخطوط الملوّنة بالأرض والمرطبان (المشمش) ما إلهن محل بفيديو الليل
        foreach (var n in new[] { "Floor_Inlay", "ApricotJamJar" })
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x && x.name.StartsWith(n)).ToArray())
                Object.DestroyImmediate(t.gameObject);
        if (guide) { guide.inlay = new Renderer[0]; guide.enabled = false; }
        // أصص وكراسي بمحل الدرج
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r) continue; var c = r.bounds.center;
            if (c.x > 4.2f && c.z > -2.4f && c.z < 7.6f && c.y < 2.5f && !r.GetComponentInParent<SirajPlayer>())
            {
                var root = r.transform; while (root.parent && root.parent.name != "PROPS (Poly Haven CC0)" && root.parent.name != "BRIGHT_PROPS" && root.parent.parent) root = root.parent;
                if (root.parent && (root.parent.name == "PROPS (Poly Haven CC0)" || root.parent.name == "BRIGHT_PROPS")) Object.DestroyImmediate(root.gameObject);
            }
        }

        var night = new GameObject("NIGHT_HOUSE (بيت ستي بالليل)").transform;
        var wood = BeitSittiHubBright.ColMat("Night_WoodCarved", new Color(0.36f, 0.21f, 0.12f), 0.35f);
        var iron = BeitSittiHubBright.ColMat("Night_Iron", new Color(0.09f, 0.08f, 0.08f), 0.4f);
        var brass = BeitSittiHubBright.ColMat("Night_Brass", new Color(0.86f, 0.62f, 0.26f), 0.78f);
        brass.SetFloat("_Metallic", 0.85f);
        var glass = BeitSittiHubBright.ColMat("Night_LanternGlass", new Color(1f, 0.78f, 0.42f), 0.6f, new Color(2.6f, 1.6f, 0.6f));
        var flame = BeitSittiHubBright.ColMat("Night_Flame", new Color(1f, 0.85f, 0.5f), 0.2f, new Color(5f, 3.2f, 1.2f));
        var cushion = BeitSittiHubBright.ColMat("Night_CushionRed", new Color(0.62f, 0.1f, 0.1f), 0.25f);
        var gold = BeitSittiHubBright.ColMat("Night_GoldTrim", new Color(0.95f, 0.72f, 0.3f), 0.5f);

        // 2) الدرج + المحراب + السراج
        Stairs(night, stone, wood, brass, iron, glass, flame);
        // 3) الليوان: مخدّات حمرا وفوانيس
        Iwan(night, cushion, gold, brass, iron, glass);
        // 4) فوانيس عالحيطان
        var wallLanterns = new (Vector3 p, Vector3 n)[]
        {
            (new Vector3(-5.85f, 2.7f, -1.6f), Vector3.right), (new Vector3(-5.85f, 2.7f, 4.2f), Vector3.right),
            (new Vector3(-1.2f, 2.7f, -7.85f), Vector3.forward), (new Vector3(2.4f, 2.9f, -7.85f), Vector3.forward),
            (new Vector3(5.85f, 2.6f, -4.6f), Vector3.left),
        };
        foreach (var (p, n) in wallLanterns) WallLantern(night, p, n, iron, brass, glass, 3.2f, 7f);
        // 5) جيرانيوم إضافي حوالين الدرج
        Geraniums(night, new Vector3(4.2f, 0, 0.9f), new Vector3(4.3f, 0, 4.6f));

        // 6) الضو والسما
        Lights(mood, cam);
    }

    // ───────────── الدرج عالحيط الشرقي ─────────────
    static void Stairs(Transform root, Material stone, Material wood, Material brass, Material iron, Material glass, Material flame)
    {
        var g = new GameObject("Stairs (الدرج)").transform; g.SetParent(root, false);
        const float wallX = 5.9f, width = 1.35f, rise = 0.3f, run = 0.48f;
        float x0 = wallX - width;                 // حافة الدرج من جهة الحوش
        float zBottom = -1.6f; int steps = 14;
        for (int i = 0; i < steps; i++)
        {
            float top = (i + 1) * rise, z = zBottom + i * run;
            // كتلة صلبة من الأرض لفوق الدرجة (درج حجري مليان)
            Box(g, "Step_" + i, new Vector3(wallX - width * 0.5f, top * 0.5f, z + run * 0.5f), new Vector3(width, top, run), stone, true);
            Box(g, "StepNose_" + i, new Vector3(wallX - width * 0.5f, top - 0.02f, z + 0.03f), new Vector3(width + 0.04f, 0.05f, 0.08f), stone, false);
        }
        float landZ = zBottom + steps * run;      // البسطة فوق
        float landY = steps * rise;
        Box(g, "Landing", new Vector3(wallX - width * 0.5f, landY * 0.5f, landZ + 0.9f), new Vector3(width, landY, 1.8f), stone, true);

        // الحيط تحت الدرج من جهة الحوش (مثلث مبلّط) — منبنيه شرايح عمودية
        for (int i = 0; i < steps; i++)
        {
            float z = zBottom + i * run, h = (i + 1) * rise;
            Box(g, "SideWall_" + i, new Vector3(x0 - 0.06f, h * 0.5f, z + run * 0.5f), new Vector3(0.14f, h, run), stone, false);
        }

        // المحراب تحت الدرج: قوس مدبّب وفيه السراج
        float nz = zBottom + 7.4f * run, ny = 0.95f;
        var niche = new GameObject("LampNiche (محراب السراج)").transform; niche.SetParent(g, false);
        niche.position = new Vector3(x0 - 0.14f, ny, nz);
        var dark = BeitSittiHubBright.ColMat("Night_NicheBack", new Color(0.36f, 0.32f, 0.29f), 0.1f);
        Box(niche, "NicheBack", niche.position + new Vector3(0.22f, 0.45f, 0), new Vector3(0.04f, 0.95f, 0.78f), dark, false);
        Box(niche, "NicheShelf", niche.position + new Vector3(-0.05f, -0.02f, 0), new Vector3(0.5f, 0.07f, 1.0f), stone, false);
        // إطار القوس: عمودين + قطع مايلة بتتلاقى فوق
        Box(niche, "Jamb_L", niche.position + new Vector3(-0.08f, 0.35f, -0.44f), new Vector3(0.16f, 0.75f, 0.1f), stone, false);
        Box(niche, "Jamb_R", niche.position + new Vector3(-0.08f, 0.35f, 0.44f), new Vector3(0.16f, 0.75f, 0.1f), stone, false);
        for (int s = -1; s <= 1; s += 2)
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.Lerp(0, 62, k / 4f) * Mathf.Deg2Rad;
                Vector3 c = niche.position + new Vector3(-0.08f, 0.72f + Mathf.Sin(a) * 0.36f, s * (0.44f - (1 - Mathf.Cos(a)) * 0.44f));
                var v = Box(niche, "Voussoir", c, new Vector3(0.16f, 0.16f, 0.1f), stone, false);
                v.transform.rotation = Quaternion.Euler(s * -Mathf.Rad2Deg * a * 0.9f, 0, 0);
            }
        // السراج النحاس
        var lampFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BeitSitti/Meshes/Kit/Hero_OilLamp.fbx");
        Vector3 lampPos = niche.position + new Vector3(0.02f, 0.03f, 0);
        if (lampFbx)
        {
            var l = (GameObject)PrefabUtility.InstantiatePrefab(lampFbx); l.name = "OilLamp (السراج — منّو طلع سراج)";
            l.transform.SetParent(niche, true); l.transform.position = lampPos; l.transform.rotation = Quaternion.Euler(0, 180, 0);
            Fit(l, 0.42f, lampPos);
            foreach (var r in l.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => brass).ToArray();
        }
        else Ball(niche, "OilLamp_Body", lampPos + Vector3.up * 0.1f, new Vector3(0.36f, 0.16f, 0.2f), brass);
        var fl = Ball(niche, "LampFlame", lampPos + new Vector3(0, 0.26f, 0.17f), new Vector3(0.05f, 0.1f, 0.05f), flame);
        fl.AddComponent<BeitSitti.Gameplay.Sway>().amount = 2f;
        var ll = new GameObject("LampLight").AddComponent<Light>(); ll.transform.SetParent(niche, false); ll.transform.position = lampPos + new Vector3(-0.25f, 0.35f, 0.1f);
        ll.type = LightType.Point; ll.color = new Color(1f, 0.7f, 0.35f); ll.intensity = 2.4f; ll.range = 3.5f;
        // فانوس حديد معلّق جنب المحراب (متل الفيديو)
        WallLantern(g, new Vector3(x0 - 0.1f, 2.0f, nz + 1.25f), Vector3.left, iron, brass, glass, 3f, 6.5f);

        // درابزين خشب محفور على طول الدرج والبسطة
        var rail = new GameObject("Balustrade (درابزين محفور)").transform; rail.SetParent(g, false);
        float railX = x0 + 0.08f, railH = 0.9f;
        for (float z = zBottom + 0.15f; z < landZ + 1.7f; z += 0.24f)
        {
            float baseY = z < landZ ? Mathf.Floor((z - zBottom) / run + 1) * rise : landY;
            bool post = Mathf.Abs(((z - zBottom) / 1.2f) - Mathf.Round((z - zBottom) / 1.2f)) < 0.1f;
            if (post) Box(rail, "Post", new Vector3(railX, baseY + railH * 0.5f, z), new Vector3(0.11f, railH + 0.1f, 0.11f), wood, false);
            else
            {
                // عمود مخروط: جسم + بصلة + خصر (شكل محفور)
                Cyl(rail, "Baluster", new Vector3(railX, baseY + railH * 0.45f, z), new Vector3(0.05f, railH * 0.45f, 0.05f), wood);
                Ball(rail, "BalusterBulb", new Vector3(railX, baseY + railH * 0.38f, z), new Vector3(0.1f, 0.2f, 0.1f), wood);
                Ball(rail, "BalusterRing", new Vector3(railX, baseY + railH * 0.72f, z), new Vector3(0.085f, 0.06f, 0.085f), wood);
            }
        }
        // الدرابزين العلوي: مايل مع الدرج، ودغري عالبسطة
        Vector3 a0 = new Vector3(railX, rise + railH, zBottom), a1 = new Vector3(railX, landY + railH, landZ);
        var hr = Box(rail, "Handrail", (a0 + a1) * 0.5f, new Vector3(0.12f, 0.07f, Vector3.Distance(a0, a1)), wood, false);
        hr.transform.rotation = Quaternion.LookRotation(a1 - a0);
        Box(rail, "Handrail_Landing", new Vector3(railX, landY + railH, landZ + 0.9f), new Vector3(0.12f, 0.07f, 1.8f), wood, false);

        // سراج بيبلّش اللعب قدّام المحراب، وجّه للحوش
        LampSpawn = new Vector3(x0 - 1.7f, 0.03f, nz - 0.2f);
        LampSpawnYaw = 90f;   // وجّه للسراج: أول لقطة هي المحراب متل الفيديو
    }

    // ───────────── الليوان ─────────────
    static void Iwan(Transform root, Material cushion, Material gold, Material brass, Material iron, Material glass)
    {
        var g = new GameObject("Iwan_Night (مخدّات وفوانيس)").transform; g.SetParent(root, false);
        // مصاطب بمخدّات حمرا على التلات حيطان
        float zb = 13.9f;
        Box(g, "Bench_Back", new Vector3(0, 0.22f, zb), new Vector3(8.6f, 0.44f, 0.9f), cushion, true);
        for (float x = -3.6f; x <= 3.7f; x += 1.2f)
        {
            var c = Box(g, "BackCushion", new Vector3(x, 0.72f, zb + 0.32f), new Vector3(1.05f, 0.55f, 0.22f), cushion, false);
            c.transform.rotation = Quaternion.Euler(-12, 0, 0);
            Box(g, "Trim", new Vector3(x, 0.45f, zb - 0.44f), new Vector3(1.0f, 0.05f, 0.03f), gold, false);
        }
        foreach (int s in new[] { -1, 1 })
        {
            Box(g, "Bench_Side", new Vector3(s * 4.45f, 0.22f, 11.6f), new Vector3(0.9f, 0.44f, 3.6f), cushion, true);
            for (float z = 10.3f; z <= 13f; z += 1.2f)
                Box(g, "SideCushion", new Vector3(s * 4.78f, 0.72f, z), new Vector3(0.22f, 0.55f, 1.05f), cushion, false);
        }
        // سجادة
        var rug = BeitSittiHubBright.ColMat("Night_Rug", new Color(0.55f, 0.13f, 0.12f), 0.15f);
        Box(g, "Rug", new Vector3(0, 0.012f, 11.6f), new Vector3(5.6f, 0.02f, 3.4f), rug, false);
        Box(g, "RugBorder", new Vector3(0, 0.011f, 11.6f), new Vector3(5.9f, 0.018f, 3.7f), gold, false);
        // فوانيس معلّقة بالليوان
        HangingLantern(g, new Vector3(-2.2f, 2.85f, 11.3f), iron, brass, glass);
        HangingLantern(g, new Vector3(2.2f, 2.85f, 11.3f), iron, brass, glass);
    }

    // ───────────── فوانيس ─────────────
    static void LanternBody(Transform p, Vector3 c, Material iron, Material brass, Material glass, float s = 1f)
    {
        Cyl(p, "Lantern_Glass", c, new Vector3(0.2f, 0.17f, 0.2f) * s, glass);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            Box(p, "Lantern_Bar", c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.1f * s, new Vector3(0.018f, 0.36f, 0.018f) * s, iron, false);
        }
        Cyl(p, "Lantern_Base", c - Vector3.up * 0.19f * s, new Vector3(0.24f, 0.025f, 0.24f) * s, brass);
        Cyl(p, "Lantern_Cap", c + Vector3.up * 0.2f * s, new Vector3(0.26f, 0.03f, 0.26f) * s, brass);
        var dome = Ball(p, "Lantern_Dome", c + Vector3.up * 0.25f * s, new Vector3(0.2f, 0.14f, 0.2f) * s, iron);
        Ball(p, "Lantern_Finial", c + Vector3.up * 0.35f * s, Vector3.one * 0.05f * s, brass);
        Ball(p, "Lantern_Drop", c - Vector3.up * 0.26f * s, new Vector3(0.05f, 0.08f, 0.05f) * s, brass);
    }

    static void WallLantern(Transform root, Vector3 wallPoint, Vector3 outward, Material iron, Material brass, Material glass, float intensity, float range)
    {
        var g = new GameObject("WallLantern (فانوس)").transform; g.SetParent(root, false); g.position = wallPoint;
        // ذراع حديد بلولب
        Vector3 tip = wallPoint + outward * 0.42f + Vector3.up * 0.25f;
        var arm = Box(g, "Bracket", (wallPoint + tip) * 0.5f + Vector3.up * 0.1f, new Vector3(0.03f, 0.03f, 0.5f), iron, false);
        arm.transform.rotation = Quaternion.LookRotation(outward);
        Box(g, "BracketPlate", wallPoint + Vector3.up * 0.1f, new Vector3(0.12f, 0.36f, 0.12f), iron, false);
        Ball(g, "BracketCurl", wallPoint + outward * 0.18f - Vector3.up * 0.02f, new Vector3(0.12f, 0.12f, 0.12f), iron);
        Box(g, "Hook", tip + Vector3.up * 0.0f, new Vector3(0.015f, 0.18f, 0.015f), iron, false);
        Vector3 c = tip - Vector3.up * 0.32f;
        LanternBody(g, c, iron, brass, glass);
        var l = new GameObject("LanternLight").AddComponent<Light>(); l.transform.SetParent(g, false); l.transform.position = c;
        l.type = LightType.Point; l.color = new Color(1f, 0.68f, 0.34f); l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
    }

    static void HangingLantern(Transform root, Vector3 c, Material iron, Material brass, Material glass)
    {
        var g = new GameObject("HangingLantern (فانوس معلّق)").transform; g.SetParent(root, false); g.position = c;
        Box(g, "Chain", c + Vector3.up * 0.9f, new Vector3(0.02f, 1.5f, 0.02f), iron, false);
        LanternBody(g, c, iron, brass, glass, 1.3f);
        var l = new GameObject("LanternLight").AddComponent<Light>(); l.transform.SetParent(g, false); l.transform.position = c;
        l.type = LightType.Point; l.color = new Color(1f, 0.66f, 0.32f); l.intensity = 3.6f; l.range = 7.5f;
        g.gameObject.AddComponent<BeitSitti.Gameplay.Sway>().amount = 0.6f;
    }

    static void Geraniums(Transform root, params Vector3[] spots)
    {
        var terra = BeitSittiHubBright.ColMat("Night_Terracotta", new Color(0.66f, 0.3f, 0.17f), 0.2f);
        var leaf = BeitSittiHubBright.ColMat("Night_GeraniumLeaf", new Color(0.16f, 0.42f, 0.14f), 0.3f);
        var red = BeitSittiHubBright.ColMat("Night_GeraniumRed", new Color(0.86f, 0.06f, 0.08f), 0.3f, new Color(0.12f, 0, 0));
        var pink = BeitSittiHubBright.ColMat("Night_GeraniumPink", new Color(0.95f, 0.42f, 0.58f), 0.3f, new Color(0.1f, 0.03f, 0.05f));
        foreach (var s in spots)
            for (int k = 0; k < 3; k++)
            {
                var p = s + new Vector3(Rr(-0.35f, 0.35f), 0, Rr(-0.6f, 0.6f));
                var g = new GameObject("NightGeranium").transform; g.SetParent(root, false); g.position = p;
                Cyl(g, "Pot", p + Vector3.up * 0.17f, new Vector3(0.34f, 0.17f, 0.34f), terra);
                for (int i = 0; i < 6; i++) Ball(g, "Leaves", p + new Vector3(Rr(-0.15f, 0.15f), Rr(0.38f, 0.5f), Rr(-0.15f, 0.15f)), new Vector3(0.22f, 0.12f, 0.22f), leaf);
                var fm = R() < 0.6f ? red : pink;
                for (int i = 0; i < 5; i++) Ball(g, "Flowers", p + new Vector3(Rr(-0.17f, 0.17f), Rr(0.55f, 0.68f), Rr(-0.17f, 0.17f)), Vector3.one * Rr(0.08f, 0.12f), fm);
            }
    }

    // ───────────── الضو والسما بالليل ─────────────
    static void Lights(CourtyardMood mood, Camera cam)
    {
        var skyTex = NightSkyTexture("Night_Sky", 2048, 1024);
        var sky = new Material(Shader.Find("Skybox/Panoramic")) { name = "Night_Sky" };
        sky.SetTexture("_MainTex", skyTex); sky.SetFloat("_Exposure", 1.0f); sky.SetFloat("_Rotation", 200f); sky.SetFloat("_Mapping", 1); sky.SetFloat("_ImageType", 0);
        AssetDatabase.CreateAsset(sky, MatDir + "Night_Sky.mat");

        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
        var ca = prof.Add<ColorAdjustments>(true); ca.postExposure.Override(0.85f); ca.contrast.Override(12f); ca.saturation.Override(14f);
        var wb = prof.Add<WhiteBalance>(true); wb.temperature.Override(-4f);
        var bl = prof.Add<Bloom>(true); bl.threshold.Override(0.85f); bl.intensity.Override(1.15f); bl.scatter.Override(0.72f); bl.tint.Override(new Color(1f, 0.82f, 0.6f));
        var vg = prof.Add<Vignette>(true); vg.intensity.Override(0.28f); vg.smoothness.Override(0.45f);
        var smh = prof.Add<ShadowsMidtonesHighlights>(true); smh.shadows.Override(new Vector4(0.86f, 0.92f, 1.1f, 0)); smh.highlights.Override(new Vector4(1.08f, 1f, 0.9f, 0));
        string pPath = MatDir + "Night_Profile.asset";
        AssetDatabase.DeleteAsset(pPath); AssetDatabase.CreateAsset(prof, pPath);
        foreach (var c in prof.components) { c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(c, prof); }

        var moonCol = new Color(0.62f, 0.72f, 1f);
        if (mood)
        {
            mood.memorySunColor = moonCol; mood.memorySunIntensity = 0.75f; mood.memorySunEuler = new Vector3(48f, 20f, 0f);
            mood.memoryAmbient = new Color(0.2f, 0.24f, 0.38f);
            mood.memorySky = sky; mood.presentSky = sky;
            if (mood.memoryVolume) { mood.memoryVolume.sharedProfile = prof; mood.memoryVolume.priority = 10; }
            mood.SetRestored(1f);
            if (mood.sun) { mood.sun.shadows = LightShadows.Soft; mood.sun.shadowStrength = 0.7f; }
        }
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.3f, 0.34f, 0.52f);
        RenderSettings.ambientEquatorColor = new Color(0.36f, 0.31f, 0.3f);
        RenderSettings.ambientGroundColor = new Color(0.16f, 0.13f, 0.11f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.012f;
        RenderSettings.fogColor = new Color(0.1f, 0.12f, 0.22f);
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.name.StartsWith("WarmFill")) l.gameObject.SetActive(false);
            if (l.name.StartsWith("CourtyardBounce")) { l.color = new Color(1f, 0.72f, 0.45f); l.intensity = 1.8f; l.range = 14f; }
        }
        // ضو قمر أزرق خفيف من فوق (ليبيّن الحيطان العالية)
        var moonFill = new GameObject("MoonFill").AddComponent<Light>(); moonFill.type = LightType.Directional; moonFill.shadows = LightShadows.None;
        moonFill.color = new Color(0.45f, 0.55f, 0.9f); moonFill.intensity = 0.25f; moonFill.transform.rotation = Quaternion.Euler(70f, -140f, 0);
        if (cam) cam.backgroundColor = new Color(0.04f, 0.05f, 0.12f);
    }

    // ───────────── قوام (تكستشر) مرسوم بالكود ─────────────
    static Texture2D Save(Texture2D t, string name, bool srgb = true)
    {
        string path = TexDir + name + ".png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.sRGBTexture = srgb; imp.mipmapEnabled = true; imp.wrapMode = name.Contains("Sky") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        imp.textureCompression = TextureImporterCompression.CompressedHQ; imp.maxTextureSize = 2048;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static float Hash(int x, int y) { unchecked { int h = x * 374761393 + y * 668265263; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
    static float VNoise(float x, float y)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float xf = x - xi, yf = y - yi;
        float u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
        return Mathf.Lerp(Mathf.Lerp(Hash(xi, yi), Hash(xi + 1, yi), u), Mathf.Lerp(Hash(xi, yi + 1), Hash(xi + 1, yi + 1), u), v);
    }
    static float Fbm(float x, float y) => VNoise(x, y) * 0.55f + VNoise(x * 2.1f, y * 2.1f) * 0.3f + VNoise(x * 4.3f, y * 4.3f) * 0.15f;

    // بلوكات حجر: صفوف، كل بلوك بعرض عشوائي ولون شوي مختلف، وطينة غامقة بيناتهن
    static Texture2D BlocksTexture(string name, int size, int rows, Color a, Color b, Color mortar, float avgLen)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var px = new Color[size * size];
        float rowH = size / (float)rows, mort = size * 0.006f;
        for (int r = 0; r < rows; r++)
        {
            // حدود البلوكات بهالصف
            var cuts = new List<float> { 0 };
            float x = Hash(r, 99) * size / avgLen;
            while (x < size) { cuts.Add(x); x += size / avgLen * Rr(0.7f, 1.35f); }
            cuts.Add(size);
            for (int k = 0; k < cuts.Count - 1; k++)
            {
                Color bc = Color.Lerp(a, b, Hash(r * 31 + k, 7)) * Rr(0.94f, 1.05f);
                int x0 = Mathf.RoundToInt(cuts[k]), x1 = Mathf.RoundToInt(cuts[k + 1]);
                int y0 = Mathf.RoundToInt(r * rowH), y1 = Mathf.RoundToInt((r + 1) * rowH);
                for (int yy = y0; yy < y1; yy++)
                    for (int xx = x0; xx < x1; xx++)
                    {
                        float dx = Mathf.Min(xx - x0, x1 - 1 - xx), dy = Mathf.Min(yy - y0, y1 - 1 - yy);
                        float edge = Mathf.Min(dx, dy);
                        float n = Fbm(xx * 0.02f, yy * 0.02f) * 0.16f + VNoise(xx * 0.15f, yy * 0.15f) * 0.05f;
                        Color c = bc * (0.92f + n);
                        // حافة ناعمة مدوّرة (كرتون) + ظل خفيف تحت البلوك
                        float bevel = Mathf.Clamp01(edge / (mort * 3f));
                        c = Color.Lerp(c * 0.82f, c, bevel);
                        if (yy - y0 < mort * 2.5f) c *= 0.9f;
                        if (edge < mort) c = mortar * (0.9f + n);
                        c.a = 1; px[yy * size + xx] = c;
                    }
            }
        }
        t.SetPixels(px); t.Apply();
        return Save(t, name);
    }

    // بلاط حجري غير منتظم (متل أرض الحوش بالفيديو)
    static Texture2D FlagstoneTexture(string name, int size, Color a, Color b, Color mortar)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var px = new Color[size * size];
        int cells = 7; var pts = new Vector2[cells * cells]; var cols = new Color[cells * cells];
        for (int j = 0; j < cells; j++) for (int i = 0; i < cells; i++)
            {
                pts[j * cells + i] = new Vector2((i + 0.2f + R() * 0.6f) / cells, (j + 0.2f + R() * 0.6f) / cells) * size;
                cols[j * cells + i] = Color.Lerp(a, b, R()) * Rr(0.92f, 1.06f);
            }
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d1 = 1e9f, d2 = 1e9f; int best = 0;
                for (int k = 0; k < pts.Length; k++)
                {
                    for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
                        {
                            float dx = x - (pts[k].x + ox * size), dy = y - (pts[k].y + oy * size);
                            float d = dx * dx + dy * dy;
                            if (d < d1) { d2 = d1; d1 = d; best = k; } else if (d < d2) d2 = d;
                        }
                }
                float edge = Mathf.Sqrt(d2) - Mathf.Sqrt(d1);
                float n = Fbm(x * 0.018f, y * 0.018f) * 0.18f;
                Color c = cols[best] * (0.9f + n);
                c = Color.Lerp(c * 0.8f, c, Mathf.Clamp01(edge / 14f));
                if (edge < 4.5f) c = mortar * (0.9f + n);
                c.a = 1; px[y * size + x] = c;
            }
        t.SetPixels(px); t.Apply();
        return Save(t, name);
    }

    // سما ليل: أزرق غامق لفوق وأفتح عالأفق، نجوم، وقمر مدوّر بهالة
    static Texture2D NightSkyTexture(string name, int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        Color top = new Color(0.02f, 0.035f, 0.11f), mid = new Color(0.06f, 0.1f, 0.24f), hor = new Color(0.17f, 0.2f, 0.36f);
        Vector2 moon = new Vector2(w * 0.25f, h * 0.78f); float moonR = h * 0.028f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float v = y / (float)h; // 0 تحت، 1 فوق
                Color c = v > 0.5f ? Color.Lerp(hor, Color.Lerp(mid, top, Mathf.Clamp01((v - 0.62f) / 0.38f)), Mathf.Clamp01((v - 0.5f) / 0.14f)) : hor * 0.7f;
                c += new Color(0.02f, 0.025f, 0.05f) * (Fbm(x * 0.004f, y * 0.008f) - 0.4f);
                float s = Hash(x, y);
                if (v > 0.53f && s > 0.9975f) c += Color.white * Mathf.Lerp(0.5f, 1.6f, Hash(y, x)) * Mathf.Clamp01((v - 0.53f) * 6f);
                float dm = Vector2.Distance(new Vector2(x, y), moon);
                if (dm < moonR) { float sh = Fbm(x * 0.08f, y * 0.08f); c = new Color(1f, 0.97f, 0.88f) * (2.4f - sh * 0.5f); }
                else c += new Color(0.75f, 0.8f, 1f) * Mathf.Exp(-(dm - moonR) / (moonR * 2.5f)) * 0.5f;
                c.a = 1; px[y * w + x] = c;
            }
        t.SetPixels(px); t.Apply();
        return Save(t, name);
    }

    static Material TexMat(string name, Texture2D tex, float smooth)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", smooth);
        string p = MatDir + name + ".mat"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p);
        return m;
    }

    // ───────────── أدوات ─────────────
    static GameObject Box(Transform p, string n, Vector3 pos, Vector3 s, Material m, bool col)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetParent(p, true);
        g.transform.position = pos; g.transform.localScale = s; g.GetComponent<Renderer>().sharedMaterial = m;
        if (!col) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static GameObject Ball(Transform p, string n, Vector3 pos, Vector3 s, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name = n; g.transform.SetParent(p, true);
        g.transform.position = pos; g.transform.localScale = s; g.GetComponent<Renderer>().sharedMaterial = m;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static GameObject Cyl(Transform p, string n, Vector3 pos, Vector3 s, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = n; g.transform.SetParent(p, true);
        g.transform.position = pos; g.transform.localScale = s; g.GetComponent<Renderer>().sharedMaterial = m;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static void Fit(GameObject g, float len, Vector3 basePos)
    {
        var rs = g.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        float m = Mathf.Max(b.size.x, b.size.z); if (m > 0.001f) g.transform.localScale *= len / m;
        rs = g.GetComponentsInChildren<Renderer>(); b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        g.transform.position += new Vector3(basePos.x - b.center.x, basePos.y - b.min.y, basePos.z - b.center.z);
    }
}
