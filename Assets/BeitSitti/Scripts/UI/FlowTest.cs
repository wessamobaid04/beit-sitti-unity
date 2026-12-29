using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using BeitSitti.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace BeitSitti
{
    /// <summary>
    /// فحص آلي لبداية اللعبة (بس إذا انشغلت بـ -flowtest): اضغط E ← المقدمة ← المسح ← المنيو ← بيت ستي،
    /// ومع -flowfresh بيبلش كأنو أول مرة. بيكتب report_flow.txt وبيسكّر. باللعب العادي ما بيعمل شي.
    /// </summary>
    public class FlowTest : MonoBehaviour
    {
        static string outDir; static bool fresh, rec, full;
        readonly StringBuilder log = new StringBuilder(); int pass, fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            if (!args.Contains("-flowtest")) return;
            int i = System.Array.IndexOf(args, "-autolog");
            outDir = i >= 0 && i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
            Directory.CreateDirectory(outDir);
            Application.runInBackground = true;   // ما يوقف إذا الشباك مو بالواجهة
            fresh = args.Contains("-flowfresh");
            if (fresh)
            {
                string sp = Path.Combine(Application.persistentDataPath, "beitsitti_save.json");
                if (File.Exists(sp)) File.Delete(sp);
                PlayerPrefs.DeleteKey("bs_intro_seen"); PlayerPrefs.Save();
            }
            rec = args.Contains("-flowrec"); full = args.Contains("-flowfull");
            var g = new GameObject("FlowTest"); DontDestroyOnLoad(g); g.AddComponent<FlowTest>();
        }

        void Check(string n, bool ok, string d = "")
        {
            if (ok) pass++; else fail++;
            string line = (ok ? "PASS " : "FAIL ") + n + (d.Length > 0 ? "  (" + d + ")" : "");
            log.AppendLine(line); Debug.Log("[FLOW] " + line);
            File.WriteAllText(Path.Combine(outDir, fresh ? "report_flow_fresh.txt" : "report_flow_continue.txt"), log.ToString());
        }
        static string Scene => SceneManager.GetActiveScene().name;

        IEnumerator WaitScene(string n, float max)
        {
            float t = 0; while (Scene != n && t < max) { t += Time.unscaledDeltaTime; yield return null; }
        }

        // تسجيل الشاشة من جوّا اللعبة (24 صورة بالثانية بالوقت الحقيقي) لنعمل منو فيديو
        IEnumerator Record()
        {
            string dir = Path.Combine(outDir, "frames_" + (fresh ? (full ? "full" : "fresh") : "continue"));
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            var times = new StringBuilder(); int n = 0; float last = -1;
            var eof = new WaitForEndOfFrame();
            while (true)
            {
                yield return eof;
                float now = Time.realtimeSinceStartup;
                if (now - last < 1f / 24f) continue;
                last = now;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                byte[] jpg = tex.EncodeToJPG(88); Destroy(tex);
                string f = Path.Combine(dir, $"f{n:D5}.jpg"); n++;
                System.Threading.Tasks.Task.Run(() => File.WriteAllBytes(f, jpg));
                times.AppendLine(now.ToString("F4", System.Globalization.CultureInfo.InvariantCulture));
                if (n % 12 == 0) File.WriteAllText(Path.Combine(dir, "times.txt"), times.ToString());
            }
        }

        IEnumerator Start()
        {
            if (rec) StartCoroutine(Record());
            if (fresh)
            {
                yield return WaitScene(SaveSystem.IntroScene, 10);
                Check("first launch opens the intro", Scene == SaveSystem.IntroScene, Scene);
                yield return new WaitForSeconds(4f);
                float pressAt = Time.realtimeSinceStartup;
                IntroCinematic.SimPress = true; yield return null; yield return null; IntroCinematic.SimPress = false;
                yield return new WaitForSeconds(1f);
                var vp = FindAnyObjectByType<VideoPlayer>();
                Check("press E starts the video", vp && vp.isPlaying, vp ? vp.url : "no player");
                yield return new WaitForSeconds(9f);
                if (vp && !full) vp.time = 114.0;                // بالفحص الكامل منخلي الفيديو يمشي كلو                       // نقفز لقرب المسح (الفيديو شافو قبل)
                float t = 0; ImageWipe w = null;
                while (t < (full ? 140f : 15f)) { w = FindAnyObjectByType<ImageWipe>(); if (w && w.isActiveAndEnabled) break; t += Time.deltaTime; yield return null; }
                Check("video pauses for the lamp wipe", w && w.isActiveAndEnabled, "t=" + (vp ? vp.time.ToString("F2") : "?"));
                if (full && vp) { float real = Time.realtimeSinceStartup - pressAt; float ratio = (float)vp.time / real;
                    Check("whole video played at real speed (no stalls)", ratio > 0.97f && ratio < 1.03f, $"video {vp.time:F2}s in {real:F2}s real, ratio {ratio:F3}"); }
                if (w && w.isActiveAndEnabled)
                {
                    yield return new WaitForSeconds(1.5f);
                    var rt = (RectTransform)w.transform; var c = new Vector3[4]; rt.GetWorldCorners(c);
                    Vector2 a = c[0], b = c[2]; var r = w.region;
                    ImageWipe.SimActive = true; ImageWipe.SimPressed = true; t = 0;
                    while (!w.done && t < 12f)
                    {
                        float u = r.x + r.width * (0.5f + 0.48f * Mathf.Sin(t * 7f));
                        float v = r.y + r.height * Mathf.Repeat(t * 0.35f, 1f);
                        ImageWipe.SimScreen = new Vector2(Mathf.Lerp(a.x, b.x, u), Mathf.Lerp(a.y, b.y, v));
                        t += Time.deltaTime; yield return null;
                    }
                    ImageWipe.SimActive = false; ImageWipe.SimPressed = false;
                    Check("wiping the lamp resumes the video", w.done, "progress " + w.progress.ToString("F2"));
                }
                yield return WaitScene(SaveSystem.MenuScene, 40);
                Check("video ends in the main menu", Scene == SaveSystem.MenuScene, Scene);
                Check("intro marked as seen", SaveSystem.IntroSeen);
            }
            else
            {
                yield return WaitScene(SaveSystem.MenuScene, 10);
                Check("later launch skips the intro", Scene == SaveSystem.MenuScene, Scene);
            }
            yield return new WaitForSeconds(5f);
            var menu = FindAnyObjectByType<MainMenuCourtyard>();
            Check("menu found", menu);
            Check(fresh ? "no continue button without a save" : "continue button shown with a save",
                  menu && (menu.buttons.Length == (fresh ? 3 : 4)), menu ? "buttons " + menu.buttons.Length : "");
            if (menu) menu.Click(0);
            yield return WaitScene(SaveSystem.HubScene, 20);
            Check(fresh ? "start loads Teta's house" : "continue loads the saved scene", Scene.StartsWith("4"), Scene);
            yield return new WaitForSeconds(fresh ? 14f : 6f);
            Check("autosave written", SaveSystem.HasSave);
            if (SirajPlayer.I) Check("Siraj spawned", true, SirajPlayer.I.transform.position.ToString());
            Debug.Log($"[FLOW] DONE pass={pass} fail={fail}");
            log.AppendLine($"DONE pass={pass} fail={fail}");
            File.WriteAllText(Path.Combine(outDir, fresh ? "report_flow_fresh.txt" : "report_flow_continue.txt"), log.ToString());
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }
    }
}
