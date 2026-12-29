// العالم التاني: نهر بردى. منفوت عليه من بحرة بيت ستي.
// نبع الفيجة (حجار نطّ) ← ورقة تين عالتيار ← الربوة (النهر بيتفرّع ٧، ٣ بوابات) ← وحش الطحلب ← سيران العيلة (الذكرى)
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using BeitSitti.Gameplay;

public static partial class BeitSittiPlayable
{
    const string BaradaScene = Scenes + "42_Play_Barada.unity";

    public static void BuildBaradaOnly()
    {
        Directory.CreateDirectory(Snap);
        BuildBarada();
        BuildHub();
        var list = EditorBuildSettings.scenes.Where(s => s.path != BaradaScene).ToList();
        list.Add(new EditorBuildSettingsScene(BaradaScene, true));
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("PLAYABLE_DONE");
    }

    static void BuildBarada()
    {
        grng = new System.Random(4321);
        Random.InitState(4321);
        LoadNatureKit();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var W = Group("PLAY_BARADA");

        // ── مواد: صيف شامي فاتح ومبهج ──
        var mGrass = SoftMat("B_Grass", new Color(0.4f, 0.66f, 0.26f), new Color(0.58f, 0.78f, 0.32f), 3f, 0.08f);
        var mPath = SoftMat("B_Path", new Color(0.88f, 0.74f, 0.52f), new Color(0.97f, 0.86f, 0.66f), 9f, 0.05f);
        var mRock = SoftMat("B_Rock", new Color(0.86f, 0.74f, 0.6f), new Color(0.95f, 0.85f, 0.72f), 3f, 0.08f);
        var mCliff = SoftMat("B_Cliff", new Color(0.82f, 0.62f, 0.46f), new Color(0.92f, 0.74f, 0.56f), 2f, 0.05f);
        var mStone = SoftMat("B_StepStone", new Color(0.78f, 0.76f, 0.72f), new Color(0.9f, 0.88f, 0.84f), 6f, 0.25f);
        var mWet = SoftMat("B_WetSoil", new Color(0.42f, 0.3f, 0.22f), new Color(0.52f, 0.38f, 0.27f), 6f, 0.35f);
        var mWood = SoftMat("B_Wood", new Color(0.66f, 0.42f, 0.24f), new Color(0.78f, 0.52f, 0.32f), 8f, 0.15f);
        var mTrench = SoftMat("B_Trench", new Color(0.8f, 0.64f, 0.46f), new Color(0.88f, 0.72f, 0.52f), 4f, 0.05f);
        var waterTex = NoiseTex("B_WaterNoise", new Color(0.2f, 0.62f, 0.72f), new Color(0.42f, 0.82f, 0.86f), 4f);
        var waterNor = NoiseTex("WaterNormal", Color.black, Color.white, 6f, true);
        var mWater = Mat("B_RiverWater", Color.white, 0.05f, 0.97f);
        mWater.SetTexture("_BaseMap", waterTex); mWater.SetTextureScale("_BaseMap", new Vector2(2, 6));
        mWater.SetTexture("_BumpMap", waterNor); mWater.SetFloat("_BumpScale", 0.7f); mWater.EnableKeyword("_NORMALMAP");
        mWater.SetColor("_BaseColor", new Color(0.85f, 1f, 1f));
        var leafTex = NoiseTex("LeafNoise", new Color(0.2f, 0.42f, 0.12f), new Color(0.45f, 0.7f, 0.22f), 9f);
        var mLeafTree = Mat("G_TreeLeaves", Color.white, 0, 0.25f); mLeafTree.SetTexture("_BaseMap", leafTex); mLeafTree.SetTextureScale("_BaseMap", Vector2.one * 2);
        var mBark = Mat("G_Bark", new Color(0.42f, 0.29f, 0.2f), 0, 0.1f);
        var mFruit = Mat("B_Apricot", new Color(1f, 0.62f, 0.18f), 0.3f, 0.6f);   // مشمش عالضفاف
        lemonBlossomMat = Mat("LemonBlossom", new Color(1f, 0.99f, 0.94f), 0.35f, 0.3f);
        var mBlade = Mat("G_GrassBlade", new Color(0.45f, 0.68f, 0.22f), 0, 0.2f);
        var flowers = new[] { Mat("G_Poppy", new Color(0.95f, 0.12f, 0.1f), 0.1f), Mat("G_Daisy", new Color(1f, 0.98f, 0.9f), 0.1f), Mat("B_Oleander", new Color(1f, 0.45f, 0.65f), 0.1f) };
        var mStem = Mat("SproutStem", new Color(0.42f, 0.66f, 0.25f));
        var mLeaf = Mat("SproutLeaf", new Color(0.46f, 0.78f, 0.3f), 0.15f);
        var mBlossom = Mat("B_WillowBloom", new Color(1f, 0.92f, 0.98f), 0.4f);
        var mSeed = Mat("LemonSeed", new Color(0.93f, 0.86f, 0.62f), 0.3f, 0.5f);
        var mSpark = Mat("B_WaterSpark", new Color(0.55f, 0.92f, 1f), 1.6f, 0.65f);
        var mFig = Mat("B_FigLeaf", new Color(0.36f, 0.66f, 0.24f), 0.1f, 0.35f); mFig.SetFloat("_Cull", 0);
        var mPoplar = Mat("PoplarLeaves", new Color(0.36f, 0.6f, 0.24f)); mPoplar.SetTexture("_BaseMap", leafTex);
        var mPoplarBark = Mat("PoplarBark", new Color(0.85f, 0.83f, 0.78f));
        var mWillow = Mat("B_Willow", new Color(0.55f, 0.75f, 0.32f)); mWillow.SetTexture("_BaseMap", leafTex);
        var mLantern = Mat("LanternGlass", new Color(1f, 0.75f, 0.4f), 0.2f);
        var mDust = Mat("DustBunnyFluff", new Color(0.72f, 0.7f, 0.76f), 0.08f, 0.05f);
        var mWhite = Mat("EyeWhite", Color.white, 0.2f, 0.6f);
        var mBlack = Mat("EyeBlack", new Color(0.04f, 0.04f, 0.05f), 0, 0.8f);
        var mWing = Mat("ButterflyWing", new Color(0.45f, 0.85f, 1f), 0.8f, 0.3f); mWing.SetFloat("_Cull", 0);
        var mStraw = SoftMat("B_Straw", new Color(0.92f, 0.78f, 0.45f), new Color(1f, 0.88f, 0.58f), 10f, 0.1f);
        var mCloth = new[] { Mat("B_Cloth_Red", new Color(0.86f, 0.2f, 0.18f)), Mat("B_Cloth_Teal", new Color(0.12f, 0.62f, 0.6f)), Mat("B_Cloth_Yellow", new Color(1f, 0.78f, 0.15f)) };

        // ── الوادي: أرض + جبال عالجنبين + قاسيون بالآخر ──
        Prim(PrimitiveType.Plane, W, "Ground_Valley", new Vector3(0, 0, 40), new Vector3(6, 1, 12), mGrass).GetComponent<Renderer>().sharedMaterial.SetTextureScale("_BaseMap", new Vector2(6, 12));
        foreach (var (p, s) in new[] { (new Vector3(-26f, 3, 40), new Vector3(1, 8, 110)), (new Vector3(26f, 3, 40), new Vector3(1, 8, 110)), (new Vector3(0, 3, -10.5f), new Vector3(54, 8, 1)), (new Vector3(0, 3, 92f), new Vector3(54, 8, 1)) })
            Box(W, "InvisibleWall", p, s, mRock).GetComponent<Renderer>().enabled = false;
        var hills = Group("ValleyCliffs (وادي بردى)", W.transform);
        for (int i = 0; i < 12; i++)
        {
            float z = -8f + i * 9f;
            foreach (int side in new[] { -1, 1 })
            {
                var h = Prim(PrimitiveType.Sphere, hills, "Cliff", new Vector3(side * Rr(30f, 34f), Rr(2f, 4f), z + Rr(-2, 2)), new Vector3(Rr(14, 18), Rr(14, 22), Rr(12, 16)), mCliff, 0, false);
                h.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }
        Prim(PrimitiveType.Sphere, hills, "Qasioun (قاسيون)", new Vector3(0, -6f, 140f), new Vector3(170, 60, 40), mCliff, 0, false);

        // النهر: بيمشي عالشمال، وبيقطع الممر مرتين
        var river = Group("Barada_River (بردى)", W.transform);
        Water(river, "River_Upper (hazard)", new Vector3(-9f, 0.04f, 4f), new Vector3(10f, 0.1f, 14f), mWater, new Vector2(0, -0.35f));
        Water(river, "River_Crossing1 (hazard)", new Vector3(0f, 0.04f, 15.5f), new Vector3(50f, 0.1f, 9f), mWater, new Vector2(0.3f, 0));
        Water(river, "River_Wide (hazard)", new Vector3(0f, 0.04f, 32f), new Vector3(50f, 0.1f, 14f), mWater, new Vector2(0.25f, -0.15f));
        for (int z = 0; z <= 36; z += 9) Bed(W.transform, new Vector3(0, 0.3f, z), 0.55f, 12f);
        // ممر التراب بين المقاطع
        Box(W, "Path_A", new Vector3(0, 0.005f, 4f), new Vector3(3.2f, 0.01f, 18f), mPath, 0, false);
        Box(W, "Path_B", new Vector3(0, 0.005f, 22.5f), new Vector3(3.2f, 0.01f, 5f), mPath, 0, false);
        Box(W, "Path_C", new Vector3(0, 0.005f, 62f), new Vector3(3.2f, 0.01f, 46f), mPath, 0, false);

        // حور وصفصاف عالضفاف (علامة بردى) + مشمش
        var trees = Group("Poplars_Willows (حور وصفصاف)", W.transform);
        for (float z = -6f; z <= 86f; z += 5.5f)
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * Rr(13f, 22f);
                if (z > 9 && z < 40) x = side * Rr(19f, 23f);
                if (R01() < 0.55f) Poplar(trees, new Vector3(x, 0, z + Rr(-1.5f, 1.5f)), Rr(10f, 15f), mPoplarBark, mPoplar);
                else if (R01() < 0.5f) Willow(trees, new Vector3(x, 0, z), mBark, mWillow);
                else LemonTree(trees, new Vector3(x, 0, z), Rr(0.9f, 1.15f), mBark, mLeafTree, mFruit);
            }
        var tufts = Group("GrassAndFlowers", W.transform);
        for (int i = 0; i < 700; i++)
        {
            var p = new Vector3(Rr(-24, 24), 0, Rr(-9, 90));
            if (Mathf.Abs(p.x) < 1.8f || (p.z > 10.5f && p.z < 39.5f)) continue;
            Tuft(tufts, p, mBlade, flowers);
        }

        // ===== 1) نبع الفيجة: البركة والقنطرة الحجرية القديمة + حجار النطّ =====
        var s1 = Group("S1_AinAlFijeh (نبع الفيجة)", W.transform);
        Prim(PrimitiveType.Cylinder, s1, "SpringPool", new Vector3(-9f, 0.03f, -4f), new Vector3(7f, 0.03f, 5f), mWater, 0, false).AddComponent<HazardWater>();
        foreach (float x in new[] { -12.4f, -5.6f }) Box(s1, "Arch_Pillar", new Vector3(x, 1.6f, -6.5f), new Vector3(0.9f, 3.2f, 0.9f), mRock);
        Box(s1, "Arch_Lintel (القنطرة)", new Vector3(-9f, 3.45f, -6.5f), new Vector3(7.8f, 0.6f, 1.1f), mRock);
        for (int i = 0; i < 6; i++) Prim(PrimitiveType.Sphere, s1, "Boulder", new Vector3(-9f + Rr(-5, 5), 0.2f, -8f + Rr(-1, 1)), new Vector3(Rr(1, 2), Rr(0.6f, 1.2f), Rr(1, 2)), mRock);
        var spray = new GameObject("SpringSpray").AddComponent<ParticleSystem>(); spray.transform.SetParent(s1); spray.transform.position = new Vector3(-9f, 0.2f, -5.5f);
        { var m = spray.main; m.startLifetime = 1.4f; m.startSpeed = 2.2f; m.startSize = 0.08f; m.gravityModifier = 0.6f; m.startColor = new Color(0.8f, 0.95f, 1f); var e = spray.emission; e.rateOverTime = 40; var sh = spray.shape; sh.angle = 18; spray.transform.rotation = Quaternion.Euler(-90, 0, 0); spray.GetComponent<ParticleSystemRenderer>().sharedMaterial = mSpark; }
        Lantern(s1, new Vector3(-1.4f, 0, 2.5f), mLantern, mWood);
        TutorialAt(s1, new Vector3(0, 0, 9f), "Space  نطّ عالحجار… ونطّتين للبعيدة", 2.4f);
        // حجار بالنهر (التالتة بعيدة: نطّة مزدوجة)
        var stones = new[] { new Vector3(0.3f, 0.25f, 12.2f), new Vector3(-0.8f, 0.35f, 14.0f), new Vector3(0.9f, 0.5f, 17.4f), new Vector3(-0.2f, 0.35f, 19.2f) };
        foreach (var st in stones) MeshCol(Prim(PrimitiveType.Cylinder, s1, "StepStone", st, new Vector3(1.3f, st.y, 1.3f), mStone));
        for (int i = 0; i < stones.Length; i++) Spark(s1, stones[i] + Vector3.up * (stones[i].y + 0.45f), mSpark);
        var shard = Mat("MemoryShard", new Color(1f, 0.82f, 0.4f), 2.2f, 0.9f);
        var p1 = MemoryShard(W.transform, "MemoryPiece1 (الإبريق)", new Vector3(0.9f, 2.1f, 17.4f), shard, out var v1, out var l1);
        var mp1 = p1.gameObject.AddComponent<MemoryPiece>(); mp1.index = 0; mp1.visual = v1; mp1.glow = l1;
        mp1.clipOverride = "HB3_Piece1"; mp1.lineOverride = "الإبريق! ريحة الشاي عالحطب... لسّا في قطعتين.";
        Kettle(v1, v1.position, mWood, mCloth[1]);

        // ===== 2) ورقة التين عالتيار + أرانب الغبرة عالضفة =====
        var s2 = Group("S2_FigLeafRide (ورقة التين)", W.transform);
        Lantern(s2, new Vector3(-1.4f, 0, 22.5f), mLantern, mWood);
        TutorialAt(s2, new Vector3(0, 0, 24.3f), "اطلع عورقة التين… التيار بيوصّلك", 2.2f);
        var leaf = Group("FigLeaf_Raft", s2);
        var pad = MeshCol(Prim(PrimitiveType.Cylinder, leaf, "Leaf", Vector3.zero, new Vector3(2.4f, 0.06f, 2.0f), mFig));
        foreach (int i in new[] { -1, 0, 1 }) Prim(PrimitiveType.Sphere, leaf, "Lobe", new Vector3(i * 0.9f, 0.01f, 0.75f - Mathf.Abs(i) * 0.25f), new Vector3(1.1f, 0.04f, 1.0f), mFig, 0, false);
        Prim(PrimitiveType.Cylinder, leaf, "Stem", new Vector3(0, 0.03f, -1.15f), new Vector3(0.08f, 0.35f, 0.08f), mStem, 0, false).transform.rotation = Quaternion.Euler(90, 0, 0);
        var raft = leaf.gameObject.AddComponent<LeafRaft>(); raft.from = new Vector3(0, 0.2f, 25.6f); raft.to = new Vector3(-3.5f, 0.2f, 38.2f); leaf.position = raft.from;
        for (int i = 0; i < 5; i++) Spark(s2, Vector3.Lerp(raft.from, raft.to, (i + 1) / 6f) + Vector3.up * 0.9f, mSpark);
        Box(s2, "Landing_Bank", new Vector3(-2f, 0.15f, 41f), new Vector3(8f, 0.3f, 3f), mPath);
        var bunnies = Group("DustBunnies", s2);
        Bunny(bunnies, new Vector3(-1.8f, 0, 44f), mDust, mWhite, mBlack, mWing, mSeed);
        Bunny(bunnies, new Vector3(1.6f, 0, 45.5f), mDust, mWhite, mBlack, mWing, mSeed);
        TutorialAt(s2, new Vector3(0, 0, 42.6f), "F  نفخة ضو بترجّع الغبرة فراشات", 2.5f);

        // ===== 3) الربوة: النهر بيتفرّع ٧ فروع، ٣ منهن ناشفين ببوابات =====
        var s3 = Group("S3_Rabweh (الربوة)", W.transform);
        Lantern(s3, new Vector3(-1.4f, 0, 48f), mLantern, mWood);
        Water(s3, "Rabweh_Pool", new Vector3(10f, 0.04f, 52f), new Vector3(6f, 0.1f, 6f), mWater, new Vector2(0.1f, 0.1f));
        float[] flowing = { -20f, -16f, 16f, 20f };            // ٤ فروع ماشية (زينة)
        foreach (float x in flowing) Water(s3, "Branch_Flowing", new Vector3(x, 0.04f, 60f), new Vector3(1.0f, 0.1f, 22f), mWater, new Vector2(0, -0.4f));
        // كراسي قش وطاولات عالضفة (مقاهي الربوة)
        for (int i = 0; i < 4; i++) Cafe(s3, new Vector3(i < 2 ? -7.5f - i * 3f : 7f + (i - 2) * 3f, 0, 50f + (i % 2) * 2.5f), mWood, mStraw, mCloth[i % 3]);
        // بزر للزرع (٣ بقع + وحدة زيادة)
        Seed(s3, new Vector3(-1.2f, 0.35f, 46.5f), mSeed); Seed(s3, new Vector3(1.2f, 0.35f, 48.5f), mSeed);
        Seed(s3, new Vector3(-2.6f, 0.35f, 50.5f), mSeed); Seed(s3, new Vector3(2.4f, 0.35f, 51.5f), mSeed);
        TutorialAt(s3, new Vector3(0, 0, 51.5f), "E  ارفع البوابات الثلاث… كل فرع بيرجّع المي لحارة", 2.4f);
        MudWallAt(s3, 59.5f, 2.8f, mRock);
        var spots = new PlantSpot[3];
        for (int i = 0; i < 3; i++)
        {
            float x = -3.4f + i * 1.6f, h = 0.85f + i * 0.82f;
            spots[i] = Spot(s3, new Vector3(x, 0, 58.2f), 0, PlantSpot.Kind.Step, h, false, mWet, mStem, mLeaf, mBlossom);
            // فرع ناشف بيوصل لعند البقعة
            // الساقية بتمشي مايلة من البوابة لحد البقعة بالظبط
            Vector3 g0 = new Vector3(6f, 0.03f, 54f + i * 1.4f), g1 = new Vector3(x, 0.03f, 58.2f);
            Vector3 dv = g1 - g0; float len = dv.magnitude - 0.35f; var rot = Quaternion.LookRotation(dv.normalized);
            var root = Group("Branch_Gate" + (i + 1), s3); root.position = g0; root.rotation = rot;
            var tr = Box(s3, "DryTrench", g0 + dv * 0.5f, new Vector3(0.62f, 0.04f, len + 0.1f), mTrench, 0, false); tr.transform.rotation = rot; tr.transform.position = new Vector3(tr.transform.position.x, 0.012f, tr.transform.position.z);
            var wb = Box(root, "Water", Vector3.zero, Vector3.one, mWater, 0, false).transform; wb.localPosition = new Vector3(0, 0, 0.5f); wb.localRotation = Quaternion.identity; wb.localScale = Vector3.one;
            root.localScale = new Vector3(0.42f, 0.08f, 0.001f);
            root.gameObject.AddComponent<WaterFill>().fullLength = len;   // ساقية ضيّقة جنب البوابة: مو خطر (كانت ترجّعك وإنت واقف عند البوابة)
            var gr = Group("WaterGate" + (i + 1) + " (E)", s3); gr.position = new Vector3(5.7f, 0, 54f + i * 1.4f);
            var gate = Box(gr, "GatePlank", new Vector3(6.1f, 0.45f, 54f + i * 1.4f), new Vector3(0.12f, 0.9f, 0.9f), mWood);
            Box(gr, "GatePost", new Vector3(6.1f, 0.7f, 53.5f + i * 1.4f), new Vector3(0.14f, 1.4f, 0.14f), mWood);
            var wg = gr.gameObject.AddComponent<WaterGate>(); wg.gate = gate.transform; wg.water = root; wg.radius = 1.2f; wg.irrigates = new[] { spots[i] };
        }
        for (int i = 0; i < 3; i++) Spark(s3, new Vector3(-3.4f + i * 1.6f, 1.3f + i * 0.82f, 58.3f), mSpark);
        var p2 = MemoryShard(W.transform, "MemoryPiece2 (البطيخة)", new Vector3(-0.2f, 3.6f, 58.6f), shard, out var v2, out var l2);
        var mp2 = p2.gameObject.AddComponent<MemoryPiece>(); mp2.index = 1; mp2.visual = v2; mp2.glow = l2;
        mp2.clipOverride = "HB4_Piece2"; mp2.lineOverride = "البطيخة! كانت تتبرّد بمي بردى الباردة. بقيت قطعة وحدة.";
        Watermelon(v2, v2.position, 0.3f);

        // ===== 4) وحش الطحلب: سادد النهر بسدّ غبرة =====
        var s4 = Group("S4_MossMonster (وحش الطحلب)", W.transform);
        Lantern(s4, new Vector3(-1.4f, 0, 64f), mLantern, mWood);
        Vector3 c = new Vector3(0, 0, 74f);
        Box(s4, "DryRiverBed", new Vector3(9f, 0.01f, 74f), new Vector3(10f, 0.02f, 16f), mTrench, 0, false);
        var fill = Group("River_Refill", s4); fill.position = new Vector3(9f, 0.04f, 66f);
        var fb = Box(fill, "Water", Vector3.zero, Vector3.one, mWater, 0, false).transform; fb.localPosition = new Vector3(0, 0, 0.5f); fb.localScale = Vector3.one;
        fb.gameObject.AddComponent<HazardWater>(); fill.localScale = new Vector3(9f, 0.1f, 0.001f); fill.gameObject.AddComponent<WaterFill>().fullLength = 16f;
        var dam = Prim(PrimitiveType.Sphere, s4, "DustDam (سدّ الغبرة)", new Vector3(9f, 0.6f, 66.5f), new Vector3(10f, 2.4f, 3f), mDust).transform;
        var mon = BuildMoss(s4, c, mDust, mWhite, mBlack, mStone, out var monster);
        monster.dam = dam; monster.riverFill = fill;

        // ===== 5) السيران: بساط وإبريق وبطيخة وطاولة زهر + ستّي =====
        var s5 = Group("S5_Picnic (السيران)", W.transform);
        Vector3 pc = new Vector3(-6f, 0, 82f);
        Box(s5, "Rug (بساط)", pc + Vector3.up * 0.015f, new Vector3(3.2f, 0.03f, 2.2f), mCloth[0], 0, false);
        Box(s5, "RugBorder", pc + Vector3.up * 0.012f, new Vector3(3.5f, 0.02f, 2.5f), mCloth[2], 0, false);
        Kettle(s5, pc + new Vector3(-0.8f, 0.2f, 0.3f), mWood, mCloth[1]);
        Watermelon(s5, pc + new Vector3(0.7f, 0.25f, -0.2f), 0.5f);
        Box(s5, "Backgammon (طاولة)", pc + new Vector3(0.2f, 0.08f, 0.6f), new Vector3(0.7f, 0.1f, 0.45f), mWood, 0, false);
        var goalT = MemoryShard(s5, "MemoryPiece3 (goal)", pc + new Vector3(0.2f, 1.1f, 0.6f), shard, out var gVis, out var gLight);
        var goal = goalT.gameObject.AddComponent<MemoryGoalTrigger>();
        goal.visual = gVis; goal.glow = gLight; goal.voice = Load<AudioClip>("Teta_YaSiraji");
        goal.title = "الذكرى التانية"; goal.subtitle = "سيران العيلة عالربوة";
        goal.memoryKey = "memory_barada"; goal.photoId = "Memory_Barada"; goal.tetaLineId = "Siraj_BaradaMemory";
        goal.tetaLine = "بتتذكري يا ستّي سيرانّا عالربوة؟ البطيخة كانت تبرد بالنهر، وإنتِ تصبّي الشاي للكل.";
        monster.memoryGoal = goalT.gameObject;
        var tetaFbx = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Meshes/Characters/Human/Teta_ShapeTemp.fbx");
        if (false && tetaFbx) { var teta = (GameObject)PrefabUtility.InstantiatePrefab(tetaFbx); teta.name = "Teta (waiting)"; teta.transform.SetParent(s5, true); teta.transform.position = pc + new Vector3(-2.2f, 0, 1.2f); teta.transform.rotation = Quaternion.Euler(0, 150, 0); }

        // ── الضو والسما: صباح صيفي ──
        var sun = GameObject.Find("Directional Light").GetComponent<Light>();
        sun.name = "Sun (summer morning)"; sun.color = new Color(1f, 0.93f, 0.78f); sun.intensity = 3.1f;
        sun.transform.rotation = Quaternion.Euler(42f, -40f, 0f); sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.55f;
        var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/BeitSitti/Materials/Play/Hub/Hub_Sky.mat");
        if (sky) RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.7f, 0.82f, 0.92f); RenderSettings.ambientEquatorColor = new Color(0.66f, 0.7f, 0.62f); RenderSettings.ambientGroundColor = new Color(0.4f, 0.38f, 0.28f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.004f; RenderSettings.fogColor = new Color(0.86f, 0.93f, 0.96f);
        var vol = new GameObject("PostFX (Barada)").AddComponent<Volume>(); vol.isGlobal = true;
        vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/BeitSitti/Materials/Play/Hub/Hub_Bright_Profile.asset");

        // ── سراج: بيطلع من مي النبع ──
        var player = MakePlayer(new Vector3(0, 0.02f, 0.5f), 0);
        player.AddComponent<SirajLight>();
        var cam = SetupCamera(player);
        cam.farClipPlane = 320;
        var data = cam.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.antialiasingQuality = AntialiasingQuality.High;
        var hud = SetupSystems("نهر بردى", "تمّوز… مي باردة وريحة مشمش");
        hud.gameObject.AddComponent<FadeInOnStart>().color = new Color(0.8f, 0.95f, 1f);
        hud.gameObject.AddComponent<GhoutaColour>();
        var story = hud.gameObject.AddComponent<GhoutaStory>();
        story.music = "M_Barada"; story.clip = "HB2_BaradaArrive";
        story.line = "هاد نهر بردى... من نبع الفيجة لقلب الشام. هون كانت ستّك تعمل سيرانها. لاقي قطع الذكرى يا سراج.";
        hud.sparkLabel = "قطرات"; hud.seedLabel = "بزر";
        var arr = new GameObject("Arrival").AddComponent<SirajArrival>();
        var dl = new GameObject("DropLight").AddComponent<Light>(); dl.type = LightType.Point; dl.color = new Color(0.6f, 0.9f, 1f); dl.range = 4f; dl.intensity = 0; dl.transform.SetParent(arr.transform);
        arr.dropLight = dl;

        EditorSceneManager.SaveScene(scene, BaradaScene);
        Shader.SetGlobalFloat("_MemGrey", 0f);
        cam.transform.position = new Vector3(4, 3, -4); cam.transform.LookAt(new Vector3(-4, 1, 8)); Shot(cam, "Barada_Fijeh");
        cam.transform.position = new Vector3(8, 6, 20); cam.transform.LookAt(new Vector3(-2, 0, 32)); Shot(cam, "Barada_FigLeaf");
        cam.transform.position = new Vector3(6, 5, 46); cam.transform.LookAt(new Vector3(0, 1, 57)); Shot(cam, "Barada_Rabweh");
        cam.transform.position = new Vector3(-2, 2.6f, 66); cam.transform.LookAt(c + Vector3.up * 2f); Shot(cam, "Barada_Moss");
        cam.transform.position = new Vector3(-16, 12, -8); cam.transform.LookAt(new Vector3(0, 0, 35)); Shot(cam, "Barada_Overview");
        cam.transform.position = player.transform.position + new Vector3(0, 1.1f, -3.2f); cam.transform.LookAt(player.transform.position + Vector3.up * 0.4f);
        EditorSceneManager.SaveScene(scene, BaradaScene);
        Debug.Log("[Play] BARADA DONE");
    }

    // ── مساعدات بردى ──
    // كولايدر الأسطوانة بيونتي كبسولة: لما تكون مسطّحة بتصير كرة كبيرة. منبدّلها بشكلها الحقيقي.
    static GameObject MeshCol(GameObject g)
    {
        var cc = g.GetComponent<CapsuleCollider>(); if (cc) Object.DestroyImmediate(cc);
        g.AddComponent<MeshCollider>().sharedMesh = g.GetComponent<MeshFilter>().sharedMesh;
        return g;
    }
    static GameObject Water(Transform p, string n, Vector3 pos, Vector3 s, Material m, Vector2 flow)
    {
        var w = Box(p, n, pos, s, m, 0, true);
        w.GetComponent<Collider>().isTrigger = true; w.AddComponent<HazardWater>(); w.AddComponent<WaterFlow>().speed = flow;
        return w;
    }

    static void TutorialAt(Transform p, Vector3 pos, string text, float r)
    {
        var t = new GameObject("Tutorial"); t.transform.SetParent(p); t.transform.position = pos;
        var tz = t.AddComponent<TutorialZone>(); tz.text = text; tz.radius = r; tz.seconds = 5f;
    }

    static void MudWallAt(Transform p, float z, float h, Material m)
    {
        Box(p, "TerraceWall_L", new Vector3(-15.2f, h / 2, z), new Vector3(21.6f, h, 0.8f), m);
        Box(p, "TerraceWall_R", new Vector3(13.4f, h / 2, z), new Vector3(25.2f, h, 0.8f), m);
        Box(p, "TerraceWall_Mid", new Vector3(-1.8f, h / 2, z), new Vector3(5.2f, h, 0.8f), m);
    }

    static void Poplar(Transform p, Vector3 pos, float h, Material bark, Material leaf)
    {
        Prim(PrimitiveType.Cylinder, p, "PoplarTrunk", pos + Vector3.up * h * 0.35f, new Vector3(0.3f, h * 0.35f, 0.3f), bark, 0, false);
        Prim(PrimitiveType.Capsule, p, "PoplarCrown", pos + Vector3.up * h * 0.68f, new Vector3(1.6f, h * 0.36f, 1.6f), leaf, 0, false).AddComponent<Sway>().amount = 1f;
    }

    static void Willow(Transform p, Vector3 pos, Material bark, Material leaf)
    {
        Prim(PrimitiveType.Cylinder, p, "WillowTrunk", pos + Vector3.up * 1.4f, new Vector3(0.45f, 1.4f, 0.45f), bark, 0, true);
        var crown = Prim(PrimitiveType.Sphere, p, "WillowCrown", pos + Vector3.up * 3.4f, new Vector3(4.2f, 3.2f, 4.2f), leaf, 0, false);
        crown.AddComponent<Sway>().amount = 0.8f;
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f; Vector3 o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.8f;
            Prim(PrimitiveType.Capsule, p, "WillowDrape", pos + o + Vector3.up * 2.2f, new Vector3(0.7f, 1.3f, 0.7f), leaf, 0, false).AddComponent<Sway>().amount = 1.4f;
        }
    }

    static void Cafe(Transform p, Vector3 pos, Material wood, Material straw, Material cloth)
    {
        var g = Group("RabwehCafe (قهوة)", p); g.position = pos;
        Box(g, "Deck", pos + Vector3.up * 0.1f, new Vector3(2.6f, 0.2f, 2.2f), wood);
        Prim(PrimitiveType.Cylinder, g, "Table", pos + Vector3.up * 0.55f, new Vector3(0.8f, 0.03f, 0.8f), cloth, 0, false);
        Prim(PrimitiveType.Cylinder, g, "TableLeg", pos + Vector3.up * 0.38f, new Vector3(0.08f, 0.18f, 0.08f), wood, 0, false);
        foreach (int s in new[] { -1, 1 })
        {
            Box(g, "StrawChair", pos + new Vector3(s * 0.75f, 0.4f, 0), new Vector3(0.45f, 0.06f, 0.45f), straw, 0, false);
            Box(g, "ChairBack", pos + new Vector3(s * 0.98f, 0.65f, 0), new Vector3(0.05f, 0.5f, 0.45f), wood, 0, false);
        }
    }

    static void Kettle(Transform p, Vector3 pos, Material wood, Material enamel)
    {
        var k = Group("Kettle (إبريق)", p); k.position = pos;
        Prim(PrimitiveType.Sphere, k, "Body", pos, new Vector3(0.32f, 0.26f, 0.32f), enamel, 0, false);
        Prim(PrimitiveType.Cylinder, k, "Lid", pos + Vector3.up * 0.14f, new Vector3(0.14f, 0.03f, 0.14f), enamel, 0, false);
        Prim(PrimitiveType.Cylinder, k, "Spout", pos + new Vector3(0.2f, 0.04f, 0), new Vector3(0.04f, 0.1f, 0.04f), enamel, 0, false).transform.rotation = Quaternion.Euler(0, 0, -50);
        Prim(PrimitiveType.Capsule, k, "Handle", pos + new Vector3(-0.17f, 0.04f, 0), new Vector3(0.04f, 0.09f, 0.04f), wood, 0, false);
    }

    static void Watermelon(Transform p, Vector3 pos, float r)
    {
        var mRind = Mat("B_MelonRind", new Color(0.18f, 0.5f, 0.2f), 0.05f, 0.55f);
        var mFlesh = Mat("B_MelonFlesh", new Color(0.95f, 0.22f, 0.28f), 0.15f, 0.4f);
        Prim(PrimitiveType.Sphere, p, "Watermelon (بطيخة)", pos, new Vector3(r * 1.2f, r, r), mRind, 0, false);
        var slice = Prim(PrimitiveType.Cylinder, p, "MelonSlice", pos + new Vector3(r * 0.9f, -r * 0.35f, r * 0.3f), new Vector3(r * 0.8f, 0.03f, r * 0.8f), mFlesh, 0, false);
        slice.transform.rotation = Quaternion.Euler(0, 0, 20);
    }

    // وحش الطحلب: كومة طحلب كيوت بعيون كبيرة وحواجب زعلانة، و٣ عُقد ضو عليه (بدها نطّ)
    static Transform BuildMoss(Transform parent, Vector3 c, Material dust, Material white, Material black, Material stone, out MossMonster mm)
    {
        var root = Group("MossMonster (وحش الطحلب)", parent); root.position = c;
        var moss = Mat("B_Moss", new Color(0.46f, 0.52f, 0.44f), 0.05f, 0.15f);
        var moss2 = Mat("B_Moss2", new Color(0.4f, 0.47f, 0.4f), 0.05f, 0.15f);
        var body = Prim(PrimitiveType.Sphere, root, "Body", c + Vector3.up * 1.8f, new Vector3(4.2f, 3.6f, 3.4f), moss);
        var lumps = new System.Collections.Generic.List<Renderer> { body.GetComponent<Renderer>() };
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.7f; Vector3 o = new Vector3(Mathf.Cos(a) * 1.8f, Rr(0.8f, 3.2f), Mathf.Sin(a) * 1.4f);
            lumps.Add(Prim(PrimitiveType.Sphere, root, "MossLump", c + o, Vector3.one * Rr(0.9f, 1.5f), i % 2 == 0 ? moss2 : moss, 0, false).GetComponent<Renderer>());
        }
        var face = Group("Face", root); face.position = c + new Vector3(0, 2.3f, -1.72f);
        foreach (int s in new[] { -1, 1 })
        {
            Prim(PrimitiveType.Sphere, face, "Eye", face.position + new Vector3(s * 0.6f, 0, 0), new Vector3(0.7f, 0.8f, 0.4f), white, 0, false);
            Prim(PrimitiveType.Sphere, face, "Pupil", face.position + new Vector3(s * 0.55f, -0.08f, -0.18f), new Vector3(0.34f, 0.4f, 0.2f), black, 0, false);
            Prim(PrimitiveType.Sphere, face, "Shine", face.position + new Vector3(s * 0.48f, 0.06f, -0.27f), Vector3.one * 0.1f, white, 0, false);
        }
        var bl = Group("BrowL", face); bl.position = face.position + new Vector3(-0.6f, 0.55f, -0.1f);
        Box(bl, "Brow", bl.position, new Vector3(0.55f, 0.1f, 0.1f), black, 0, false);
        var br = Group("BrowR", face); br.position = face.position + new Vector3(0.6f, 0.55f, -0.1f);
        Box(br, "Brow", br.position, new Vector3(0.55f, 0.1f, 0.1f), black, 0, false);
        // ٣ عقد ضو + حجار للوصول إلهن
        // العُقد عوجّه، واطية: بتبيّن بس لما يدوخ (ما في حجار تسلّق)
        var knotPos = new[] { c + new Vector3(-1.1f, 1.1f, -1.75f), c + new Vector3(1.1f, 1.2f, -1.75f), c + new Vector3(0, 1.5f, -1.95f) };
        var knots = new GlowKnot[3];
        for (int i = 0; i < 3; i++)
        {
            var k = Prim(PrimitiveType.Sphere, root, "GlowKnot" + (i + 1), knotPos[i], Vector3.one * 0.55f, Mat("B_KnotDull", new Color(0.3f, 0.32f, 0.3f), 0f, 0.3f), 0, false);
            var l = new GameObject("KnotLight").AddComponent<Light>(); l.transform.SetParent(k.transform, false); l.type = LightType.Point; l.range = 2.5f; l.intensity = 0f; l.color = new Color(0.5f, 0.95f, 1f); l.shadows = LightShadows.None;
            var gk = k.AddComponent<GlowKnot>(); gk.rend = k.GetComponent<Renderer>(); gk.lamp = l; knots[i] = gk;
        }
        var fl = Group("HealedFlowers", root);
        for (int i = 0; i < 14; i++) { float a = i * 0.45f; Prim(PrimitiveType.Sphere, fl, "Flower", c + new Vector3(Mathf.Cos(a) * 2f, Rr(1f, 3.4f), Mathf.Sin(a) * 1.6f - 0.3f), Vector3.one * 0.22f, Mat(i % 2 == 0 ? "B_Oleander" : "G_Daisy", i % 2 == 0 ? new Color(1f, 0.45f, 0.65f) : new Color(1f, 0.98f, 0.9f), 0.3f), 0, false); }
        mm = root.gameObject.AddComponent<MossMonster>();
        mm.knots = knots; mm.body = lumps.ToArray(); mm.face = face; mm.browL = bl; mm.browR = br; mm.flowers = fl.gameObject;
        return root;
    }

    // باب بردى: بحرة بيت ستي. سراج بينطّ فيها والكاميرا بتغطس بنفق مي لتحت (نفس سكربت غطسة الليمونة)
    static void AddBaradaDoor(GameObject fountain)
    {
        if (!fountain) { Debug.LogWarning("[Barada] no fountain"); return; }
        var rends = fountain.GetComponentsInChildren<Renderer>(true);
        Vector3 core = fountain.transform.position + Vector3.up * 0.4f;
        if (rends.Length > 0) { Bounds b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds); core = new Vector3(b.center.x, b.min.y + 0.45f, b.center.z); }
        var go = new GameObject("BahraDoor (باب بردى)");
        go.transform.position = new Vector3(core.x, 0, core.z);
        var ct = new GameObject("WaterCore").transform; ct.SetParent(go.transform, true); ct.position = core;
        var d = go.AddComponent<LemonDive>();
        d.radius = 2.6f; d.canopy = ct; d.downward = true;
        d.nextScene = "42_Play_Barada"; d.promptText = "E  غطّس بمي البحرة";
        d.narration = "وبقلب مي البحرة... كان في نهر كامل عم يستنّى."; d.hakawatiId = "HB1_BahraDoor"; d.progressFlag = "";
        d.flashColor = new Color(0.8f, 0.95f, 1f);
        d.leafA = BeitSittiHubBright.ColMat("Dive_WaterA", new Color(0.18f, 0.55f, 0.75f), 0.8f, new Color(0.03f, 0.12f, 0.2f));
        d.leafB = BeitSittiHubBright.ColMat("Dive_WaterB", new Color(0.4f, 0.8f, 0.9f), 0.8f, new Color(0.08f, 0.2f, 0.25f));
        d.tubeMat = BeitSittiHubBright.ColMat("Dive_WaterTube", new Color(0.08f, 0.3f, 0.45f), 0.6f, new Color(0.03f, 0.1f, 0.18f));
        d.lemonMat = BeitSittiHubBright.ColMat("Dive_Bubble", new Color(0.85f, 0.97f, 1f), 0.95f, new Color(0.5f, 0.7f, 0.8f));
        d.petalMat = BeitSittiHubBright.ColMat("Dive_Spark", new Color(1f, 0.95f, 0.75f), 0.2f, new Color(1.4f, 1.2f, 0.8f));
        d.glowMat = BeitSittiHubBright.ColMat("Dive_WaterGlow", new Color(0.8f, 0.95f, 1f), 0f, new Color(3f, 4.5f, 5.5f));
        foreach (var m in new[] { d.leafA, d.leafB, d.petalMat, d.tubeMat }) { m.SetFloat("_Cull", 0f); EditorUtility.SetDirty(m); }
        Debug.Log("[Barada] bahra door at " + core);
    }

    // «بعد ١٢ سنة…» بفيديو البداية
    public static void AddIntroTimeCard()
    {
        var sc = EditorSceneManager.OpenScene(Scenes + "06_Intro_Video.unity");
        var ic = Object.FindFirstObjectByType<BeitSitti.IntroCinematic>(FindObjectsInactive.Include);
        if (!ic) { Debug.LogWarning("[Intro] no IntroCinematic"); return; }
        var tc = ic.GetComponent<BeitSitti.Intro.IntroTimeCard>() ?? ic.gameObject.AddComponent<BeitSitti.Intro.IntroTimeCard>();
        tc.font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(Root + "Fonts/Amiri-Bold SDF.asset");
        EditorSceneManager.SaveScene(sc);
        Debug.Log("[Intro] time card added");
    }

    public static void IntroOnly() { AddIntroTimeCard(); AssetDatabase.SaveAssets(); }
    public static void BuildFixesAll()
    {
        Directory.CreateDirectory(Snap);
        BuildGhoutaV2();
        BuildBarada();
        BuildHub();
        AddIntroTimeCard();
        AssetDatabase.SaveAssets();
        Debug.Log("PLAYABLE_DONE");
    }
}
