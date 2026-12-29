// حفظ الحكاية: ملف JSON بجهاز اللاعب (المشهد، آخر قنديل، والذكريات). «تابع الحكاية» بترجّعك لهون.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti.Gameplay
{
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public string scene;
        public bool hasSpawn;
        public Vector3 pos;
        public Quaternion rot = Quaternion.identity;
        public List<string> flags = new List<string>();
        public int memories;
        public string savedAt;
    }

    public static class SaveSystem
    {
        public const string HubScene = "40_Play_BeitSitti";
        public const string MenuScene = "00_MainMenu";
        public const string IntroScene = "06_Intro_Video";
        public const string BootScene = "00_Boot";

        /// <summary>المشاهد اللي فيها لعب (بس هي بتنحفظ).</summary>
        public static bool IsPlayScene(string s) => s != null && s.StartsWith("4");

        static string FilePath => Path.Combine(Application.persistentDataPath, "beitsitti_save.json");
        public static bool HasSave => File.Exists(FilePath);
        public static event Action Saved;

        // ── المقدمة: بتنعرض مرة وحدة بس، وبعدين منروح عالمنيو مباشرة ──
        public static bool IntroSeen
        {
            get => PlayerPrefs.GetInt("bs_intro_seen", 0) == 1;
            set { PlayerPrefs.SetInt("bs_intro_seen", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        // آخر نقطة رجعة بالمشهد الحالي (بيحدّثها SaveHooks لما يضوي قنديل)
        static string spawnScene; static Vector3 spawnPos; static Quaternion spawnRot; static bool hasSpawn;
        public static void NoteCheckpoint(Vector3 p, Quaternion r) { spawnScene = SceneManager.GetActiveScene().name; spawnPos = p; spawnRot = r; hasSpawn = true; }

        // مكان الظهور بعد «تابع»
        static SaveData pending;

        public static SaveData Load()
        {
            try { return HasSave ? JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)) : null; }
            catch (Exception e) { Debug.LogWarning("Save read failed: " + e.Message); return null; }
        }

        public static void Autosave()
        {
            string scene = SceneManager.GetActiveScene().name;
            if (!IsPlayScene(scene)) return;
            var d = new SaveData { scene = scene, savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm") };
            if (hasSpawn && spawnScene == scene) { d.hasSpawn = true; d.pos = spawnPos; d.rot = spawnRot; }
            d.flags.AddRange(GameProgress.All); d.memories = GameProgress.MemoriesFound;
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(d, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
                Saved?.Invoke();
            }
            catch (Exception e) { Debug.LogWarning("Save failed: " + e.Message); }
        }

        public static string AfterIntro;

        // الماوس: بالقائمة لازم يبيّن دايماً (حتى لو رجعنا من اللعب والماوس مقفول)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void HookCursor()
        {
            SceneManager.sceneLoaded += (s, m) => { if (s.name == MenuScene) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } };
            if (SceneManager.GetActiveScene().name == MenuScene) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }

        public static void NewGame()
        {
            try { if (HasSave) File.Delete(FilePath); } catch { }
            GameProgress.Clear(); hasSpawn = false; pending = null;
            AfterIntro = HubScene;                    // حكاية جديدة = من الصفر: المقدّمة أول شي، وبعدها بيت ستي
            SceneManager.LoadScene(IntroScene);
        }

        public static bool Continue()
        {
            var d = Load();
            if (d == null || string.IsNullOrEmpty(d.scene) || !Application.CanStreamedLevelBeLoaded(d.scene)) return false;
            GameProgress.LoadFrom(d.flags);
            pending = d; hasSpawn = false;
            SceneManager.LoadScene(d.scene);
            return true;
        }

        /// <summary>بيرجّع مكان الظهور المحفوظ مرة وحدة، إذا المشهد هو نفسه.</summary>
        public static bool TakePendingSpawn(string scene, out Vector3 p, out Quaternion r)
        {
            p = default; r = Quaternion.identity;
            if (pending == null || pending.scene != scene) { pending = null; return false; }
            bool ok = pending.hasSpawn; p = pending.pos; r = pending.rot; pending = null;
            if (ok) NoteCheckpoint(p, r);
            return ok;
        }
    }
}
