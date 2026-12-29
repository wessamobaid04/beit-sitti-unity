using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// فحص آلي للعبة (بس إذا انشغلت بـ -autopilot): بيلعب بيت ستي والغوطة لحاله بأزرار مزيّفة،
    /// بيكتب تقرير PASS/FAIL وبياخد صور، وبيسكّر. باللعب العادي ما بيعمل شي.
    /// </summary>
    public class AutoPilot : MonoBehaviour
    {
        static string outDir;
        static bool capture;
        public static bool Running { get; private set; }
        int frame;

        // تسجيل فريمات (30 بالثانية) للقطة دخول الليمونة، لنعمل منها فيديو
        IEnumerator Record()
        {
            Time.captureFramerate = 30;
            string dir = Path.Combine(outDir, "frames"); Directory.CreateDirectory(dir);
            float t = 0;
            while (t < 14f) { ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"f{frame++:D4}.png")); t += Time.deltaTime; yield return null; }
            Time.captureFramerate = 0;
            Application.Quit();
        }
        readonly StringBuilder log = new StringBuilder();
        int pass, fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            if (!args.Contains("-autopilot")) return;
            int i = System.Array.IndexOf(args, "-autolog");
            outDir = i >= 0 && i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
            Directory.CreateDirectory(outDir);
            capture = args.Contains("-capture"); Running = true; Application.runInBackground = true;
            var g = new GameObject("AutoPilot"); DontDestroyOnLoad(g); g.AddComponent<AutoPilot>();
        }

        void Check(string name, bool ok, string detail = "")
        {
            if (ok) pass++; else fail++;
            string line = (ok ? "PASS " : "FAIL ") + name + (detail.Length > 0 ? "  (" + detail + ")" : "");
            log.AppendLine(line); Debug.Log("[AUTO] " + line);
            File.WriteAllText(Path.Combine(outDir, "report.txt"), log.ToString());
        }
        void Note(string s) { log.AppendLine("     " + s); Debug.Log("[AUTO] " + s); }
        void Shot(string n) { ScreenCapture.CaptureScreenshot(Path.Combine(outDir, n + ".png")); }

        static IEnumerator Press(System.Action<bool> set) { set(true); yield return null; set(false); yield return null; }
        static IEnumerator Hold(Vector2 dir, float secs) { PlayInput.SimMove = dir; yield return new WaitForSeconds(secs); PlayInput.SimMove = Vector2.zero; }

        static void Teleport(Vector3 p, float yawDeg = 0)
        {
            var pl = SirajPlayer.I; var cc = pl.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            pl.transform.position = p; pl.transform.rotation = Quaternion.Euler(0, yawDeg, 0);
            Physics.SyncTransforms();
            if (cc) cc.enabled = true;
            if (PlayCamera.I) PlayCamera.I.SnapBehind();   // الكاميرا وراه، فـ "لقدّام" = لقدّامه
        }

        IEnumerator WaitScene(string name, float timeout)
        {
            float t = 0; while (SceneManager.GetActiveScene().name != name && t < timeout) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator Start()
        {
            PlayInput.SimMove = Vector2.zero;
            Note("Start " + System.DateTime.Now);
            if (SceneManager.GetActiveScene().name != "40_Play_BeitSitti") SceneManager.LoadScene("40_Play_BeitSitti");
            yield return WaitScene("40_Play_BeitSitti", 20);
            yield return new WaitForSeconds(2.5f);
            yield return Hub();
            yield return Ghouta();
            Note($"DONE  pass={pass} fail={fail}");
            File.WriteAllText(Path.Combine(outDir, "report.txt"), log.ToString());
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        // ───────── بيت ستي ─────────
        IEnumerator Hub()
        {
            var pl = SirajPlayer.I;
            Check("hub: player exists", pl);
            if (!pl) yield break;
            Shot("01_hub_start");
            // سراج بيبلّش قدّام السراج (وجّه للحيط)؛ للفحص منلفّو للحوش
            Teleport(pl.transform.position, pl.transform.eulerAngles.y + 180f);
            yield return new WaitForSeconds(0.5f);
            // مشي لقدّام + الإجرين عم يتحرّكوا
            var flame = pl.GetComponentInChildren<SirajFlame>();
            Vector3 p0 = pl.transform.position; float maxWalk = 0;
            PlayInput.SimMove = new Vector2(0, 1);
            for (float t = 0; t < 1.5f; t += Time.deltaTime) { if (flame) maxWalk = Mathf.Max(maxWalk, flame.walk); yield return null; }
            PlayInput.SimMove = Vector2.zero;
            float moved = Vector3.Distance(p0, pl.transform.position);
            Check("hub: walking forward moves Siraj", moved > 1.5f, $"moved {moved:F2} m");
            Check("hub: legs animate while walking", maxWalk > 0.5f, $"walk {maxWalk:F2}");
            // سهم لورا: الكاميرا ما لازم تلف حوالين حالها
            yield return new WaitForSeconds(0.5f);
            var cam = Camera.main.transform; float y0 = cam.eulerAngles.y; float maxTurn = 0;
            PlayInput.SimMove = new Vector2(0, -1);
            for (float t = 0; t < 2.5f; t += Time.deltaTime) { maxTurn = Mathf.Max(maxTurn, Mathf.Abs(Mathf.DeltaAngle(y0, cam.eulerAngles.y))); yield return null; }
            PlayInput.SimMove = Vector2.zero;
            Check("hub: walking back does not spin the camera", maxTurn < 25f, $"camera turned {maxTurn:F1}°");
            Shot("02_hub_after_back");
            // الحكواتي والتعليم
            Check("hub: Hakawati tutorial exists", FindFirstObjectByType<HakawatiTutorial>());
            Check("hub: Hakawati voice lines load", Resources.Load<AudioClip>("Hakawati/H01_Start") && Resources.Load<AudioClip>("Hakawati/H06_LemonDoor"));
            // نطّة وحدة ضد نطّة مزدوجة
            yield return new WaitForSeconds(0.6f);
            float baseY = pl.transform.position.y, max1 = baseY;
            yield return Press(b => PlayInput.SimJump = b);
            for (float t = 0; t < 1.1f; t += Time.deltaTime) { max1 = Mathf.Max(max1, pl.transform.position.y); yield return null; }
            yield return new WaitForSeconds(0.4f);
            float max2 = baseY; int dj = 0; System.Action<Vector3> onDj = _ => dj++; SirajPlayer.OnDoubleJump += onDj;
            yield return Press(b => PlayInput.SimJump = b);
            yield return new WaitForSeconds(0.3f);
            yield return Press(b => PlayInput.SimJump = b);
            for (float t = 0; t < 1.3f; t += Time.deltaTime) { max2 = Mathf.Max(max2, pl.transform.position.y); if (t > 0.15f && t < 0.4f) Shot("02b_hub_doublejump_flip"); yield return null; }
            SirajPlayer.OnDoubleJump -= onDj;
            Check("hub: single jump works", max1 - baseY > 1.0f, $"{max1 - baseY:F2} m");
            Check("hub: double jump goes higher", dj == 1 && max2 - baseY > (max1 - baseY) + 0.5f, $"{max2 - baseY:F2} m, double jumps {dj}");
            yield return new WaitForSeconds(0.5f);
            int extra = 0; System.Action<Vector3> onX = _ => extra++; SirajPlayer.OnDoubleJump += onX;
            yield return Press(b => PlayInput.SimJump = b); yield return new WaitForSeconds(0.25f);
            yield return Press(b => PlayInput.SimJump = b); yield return new WaitForSeconds(0.2f);
            yield return Press(b => PlayInput.SimJump = b);
            SirajPlayer.OnDoubleJump -= onX;
            Check("hub: no triple jump", extra <= 1, $"air jumps {extra}");
            yield return new WaitForSeconds(1.2f);
            // شجرة الليمون (باب الغوطة)
            var door = FindFirstObjectByType<LemonDive>();
            Check("hub: lemon tree door exists", door);
            if (!door) yield break;
            Vector3 dp = door.transform.position; Vector3 toward = (pl.transform.position - dp); toward.y = 0;
            Vector3 stand = dp + (toward.sqrMagnitude > 0.01f ? toward.normalized : Vector3.back) * 2.0f;
            Teleport(new Vector3(stand.x, 0.05f, stand.z), Quaternion.LookRotation(dp - stand).eulerAngles.y);
            yield return new WaitForSeconds(0.8f);
            Shot("03_hub_lemon_prompt");
            if (capture) StartCoroutine(Record());
            yield return Press(b => PlayInput.SimInteract = b);
            Check("hub: E on the lemon tree starts the dive", LemonDive.Diving);
            yield return new WaitForSeconds(1.2f); Shot("04_hub_lemon_lookup");
            yield return new WaitForSeconds(1.4f); Shot("05_hub_lemon_inside");
            yield return new WaitForSeconds(1.6f); Shot("05b_hub_lemon_tunnel");
            yield return WaitScene("41_Play_Ghouta", 15);
            Check("hub: lemon tree takes Siraj to Ghouta", SceneManager.GetActiveScene().name == "41_Play_Ghouta");
        }

        // ───────── الغوطة ─────────
        IEnumerator Ghouta()
        {
            if (SceneManager.GetActiveScene().name != "41_Play_Ghouta") { SceneManager.LoadScene("41_Play_Ghouta"); yield return WaitScene("41_Play_Ghouta", 20); }
            var pl = SirajPlayer.I; Check("ghouta: player exists", pl); if (!pl) yield break;
            yield return new WaitForSeconds(0.9f); Shot("06_ghouta_arrival_drop");
            yield return new WaitForSeconds(3.2f);
            Check("ghouta: arrival finished (player free)", !pl.frozen);
            Check("ghouta: landed on the ground", pl.transform.position.y < 0.4f, $"y {pl.transform.position.y:F2}");
            Shot("07_ghouta_landed");

            // 1) نوى + زرع أول درجة
            yield return Hold(new Vector2(0, 1), 2.4f);
            yield return new WaitForSeconds(0.3f);
            Check("ghouta: picked first seeds on the path", PlayHUD.I.Seeds >= 1, $"seeds {PlayHUD.I.Seeds}");
            var spot1 = FindObjectsByType<PlantSpot>(FindObjectsSortMode.None).OrderBy(s => Vector3.Distance(s.transform.position, new Vector3(-0.8f, 0, 10.7f))).First();
            if (PlayHUD.I.Seeds < 1) PlayHUD.I.AddSeed();
            Teleport(spot1.transform.position + new Vector3(0, 0.05f, -0.6f));
            yield return new WaitForSeconds(0.4f);
            int seedsBefore = PlayHUD.I.Seeds;
            yield return Press(b => PlayInput.SimInteract = b);
            yield return new WaitForSeconds(1.2f);
            Check("ghouta: planting a seed grows a step", spot1.transform.Find("Sprout") != null && PlayHUD.I.Seeds == seedsBefore - 1);
            Shot("08_ghouta_first_sprout");
            // نطّة على الدرجة وفوق السور
            // متل اللاعب: نطّة على الورقة، وقوف، ونطّة تانية فوق السور
            Vector3 sp = spot1.transform.position;
            Teleport(sp + new Vector3(0, 0.05f, -2.0f));
            yield return new WaitForSeconds(0.4f);
            PlayInput.SimMove = new Vector2(0, 1);
            float tt = 0; while (pl.transform.position.z < sp.z - 0.95f && tt < 2f) { tt += Time.deltaTime; yield return null; }
            yield return Press(b => PlayInput.SimJump = b); PlayInput.SimJumpHeld = true;
            float maxY = 0; tt = 0;
            while (tt < 1.5f) { tt += Time.deltaTime; maxY = Mathf.Max(maxY, pl.transform.position.y); if (pl.transform.position.z >= sp.z - 0.05f) PlayInput.SimMove = Vector2.zero; yield return null; }
            PlayInput.SimJumpHeld = false; PlayInput.SimMove = Vector2.zero;
            yield return new WaitForSeconds(0.4f);
            float onLeaf = pl.transform.position.y;
            Note($"jump1: max y {maxY:F2}, standing y {onLeaf:F2}, z {pl.transform.position.z:F2}");
            Check("ghouta: can land on the leaf step", onLeaf > 0.7f, $"y {onLeaf:F2}");
            PlayInput.SimMove = new Vector2(0, 1);
            yield return Press(b => PlayInput.SimJump = b); PlayInput.SimJumpHeld = true;
            yield return new WaitForSeconds(1.6f);
            PlayInput.SimJumpHeld = false; PlayInput.SimMove = Vector2.zero;
            yield return new WaitForSeconds(0.6f);
            Check("ghouta: can climb the leaf step over the mud wall", pl.transform.position.z > 12.4f, $"z {pl.transform.position.z:F2}, max y {maxY:F2}");

            // 2) أرانب الغبرة + نفخة الضو
            var bunnies = FindObjectsByType<DustBunny>(FindObjectsSortMode.None).Where(b => b.transform.position.z > 15 && b.transform.position.z < 25).ToList();
            Check("ghouta: dust bunnies placed", bunnies.Count >= 3, $"{bunnies.Count}");
            Teleport(new Vector3(0, 0.05f, 17.5f));
            yield return new WaitForSeconds(2.5f);
            Shot("09_ghouta_bunnies_chase");
            int before = FindObjectsByType<DustBunny>(FindObjectsSortMode.None).Length;
            for (int k = 0; k < 4; k++) { yield return Press(b => PlayInput.SimLight = b); yield return new WaitForSeconds(0.7f); if (k == 0) Shot("10_ghouta_light_burst"); }
            int after = FindObjectsByType<DustBunny>(FindObjectsSortMode.None).Length;
            Check("ghouta: light burst turns bunnies into butterflies", after < before, $"bunnies {before} -> {after}, butterflies {FindObjectsByType<Butterfly>(FindObjectsSortMode.None).Length}");
            Shot("11_ghouta_butterflies");

            // 3) جسر الورق فوق الساقية العريضة
            foreach (var bb in FindObjectsByType<DustBunny>(FindObjectsSortMode.None)) if (bb.transform.position.z < 30) bb.gameObject.SetActive(false);   // عزل الفحص: الأرانب الباقية ما تدفشه بالمي
            var bridge = FindObjectsByType<PlantSpot>(FindObjectsSortMode.None).Where(s => s.kind == PlantSpot.Kind.Bridge).OrderBy(s => Vector3.Distance(s.transform.position, new Vector3(0, 0, 23.6f))).First();
            if (PlayHUD.I.Seeds < 1) PlayHUD.I.AddSeed();
            Teleport(bridge.transform.position + new Vector3(0, 0.05f, -0.6f));
            yield return new WaitForSeconds(0.4f);
            yield return Press(b => PlayInput.SimInteract = b);
            yield return new WaitForSeconds(1.3f);
            yield return Hold(new Vector2(0, 1), 3.2f);
            yield return new WaitForSeconds(0.5f);
            Check("ghouta: leaf bridge carries Siraj across the canal", pl.transform.position.z > 30f, $"z {pl.transform.position.z:F2}");
            Shot("12_ghouta_after_bridge");

            // قطع الذكرى 1 و 2
            var pieces = FindObjectsByType<MemoryPiece>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(m => m.index).ToList();
            Check("ghouta: two memory pieces placed", pieces.Count == 2, $"{pieces.Count}");
            if (pieces.Count > 0 && PlayHUD.I.MemoryPieces == 0)
            {
                Teleport(new Vector3(pieces[0].transform.position.x, 0.05f, 30.5f));
                yield return Hold(new Vector2(0, 1), 1.2f);
                yield return new WaitForSeconds(0.9f);
                Shot("12b_ghouta_memory_piece1");
            }
            Check("ghouta: memory piece 1 collected", PlayHUD.I.MemoryPieces == 1, $"pieces {PlayHUD.I.MemoryPieces}");

            // 4) بوابة الساقية
            var gate = FindFirstObjectByType<WaterGate>();
            Teleport(gate.transform.position + new Vector3(-0.9f, 0.05f, 0.8f));
            yield return new WaitForSeconds(0.4f);
            yield return Press(b => PlayInput.SimInteract = b);
            yield return new WaitForSeconds(2.6f);
            Check("ghouta: water gate wets the dry soil", gate.irrigates.All(s => s.wet));
            Shot("13_ghouta_watergate");

            if (pieces.Count > 1)
            {
                // فوق أعلى لوح: نطّة مزدوجة من اللوح
                var mp = pieces[1].transform.position;
                Teleport(new Vector3(mp.x, 1.5f, mp.z - 0.2f));
                yield return new WaitForSeconds(0.5f);
                yield return Press(b => PlayInput.SimJump = b); yield return new WaitForSeconds(0.28f);
                yield return Press(b => PlayInput.SimJump = b);
                yield return new WaitForSeconds(1.2f);
                Check("ghouta: memory piece 2 collected (double jump)", PlayHUD.I.MemoryPieces == 2, $"pieces {PlayHUD.I.MemoryPieces}");
            }

            // 5) جدّو الليمون
            var ga = FindFirstObjectByType<GrandpaLemon>();
            Check("ghouta: Grandpa Apricot exists", ga); if (!ga) yield break;
            Vector3 c = ga.transform.position;
            Teleport(c + new Vector3(0, 0.05f, -5.5f));
            yield return new WaitForSeconds(3.5f);
            Shot("14_ghouta_grandpa_awake");
            int hits = 0;
            for (int k = 0; k < 3; k++)
            {
                var knot = ga.knots[k];
                Check($"ghouta: knot {k + 1} visible", knot.gameObject.activeInHierarchy);
                // واقف بأقرب نقطة تحت العقدة (أو على درجة الزرع المناسبة)
                Vector3 kp = knot.transform.position; Vector3 dir = kp - c; dir.y = 0; dir = dir.normalized;
                Vector3 stand = c + dir * 1.35f; stand.y = Mathf.Max(0.05f, kp.y - 1.1f);
                Teleport(stand);
                yield return null;
                yield return Press(b => PlayInput.SimLight = b);
                yield return new WaitForSeconds(0.5f);
                if (knot.lit) hits++;
                Check($"ghouta: knot {k + 1} lights up", knot.lit, $"phase {ga.Phase}, stand y {stand.y:F2}");
                yield return new WaitForSeconds(1.5f);
                if (k == 0) Shot("15_ghouta_phase2");
            }
            yield return new WaitForSeconds(4f);
            Shot("16_ghouta_grandpa_bloom");
            Check("ghouta: Grandpa blooms after 3 knots", ga.blossoms && ga.blossoms.activeInHierarchy);
            Check("ghouta: memory piece 3 appears", ga.memoryGoal && ga.memoryGoal.activeInHierarchy);
            // درجات الزرع حوالين جدّو قابلة للزرع؟
            var arenaSpots = FindObjectsByType<PlantSpot>(FindObjectsSortMode.None).Where(s => Vector3.Distance(s.transform.position, c) < 4f).ToList();
            Check("ghouta: Grandpa plant steps are revealed", arenaSpots.Count >= 4, $"{arenaSpots.Count}");

            // 6) الذكرى
            if (ga.memoryGoal)
            {
                Teleport(ga.memoryGoal.transform.position + new Vector3(0, 0.05f, -1.5f));
                yield return new WaitForSeconds(5f);
                Shot("17_ghouta_memory_vision");
                yield return new WaitForSeconds(5f);
                Shot("17b_ghouta_memory_vision");
                Check("ghouta: all 3 memory pieces", PlayHUD.I && PlayHUD.I.MemoryPieces == 3);
                yield return WaitScene("40_Play_BeitSitti", 40);
                Check("ghouta: memory returns Siraj to Teta's house", SceneManager.GetActiveScene().name == "40_Play_BeitSitti");
            }
        }
    }
}
