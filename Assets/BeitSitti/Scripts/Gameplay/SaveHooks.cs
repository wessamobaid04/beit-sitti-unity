// بيربط الحفظ باللعب بلا ما يغيّر سكربتات اللعب: قنديل بيضوي ← حفظ، دخول عالم ← حفظ، «تابع» ← سراج بيظهر عند آخر قنديل.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti.Gameplay
{
    public class SaveHooks : MonoBehaviour
    {
        static SaveHooks inst;
        Checkpoint[] cps; bool[] lit; float nextScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (inst) return;
            var g = new GameObject("SaveHooks"); DontDestroyOnLoad(g); inst = g.AddComponent<SaveHooks>();
            SceneManager.sceneLoaded += (s, m) => inst.OnScene(s);
            inst.OnScene(SceneManager.GetActiveScene());
        }

        void OnScene(Scene s)
        {
            cps = null;
            if (!SaveSystem.IsPlayScene(s.name)) return;
            StartCoroutine(Arrive(s.name));
        }

        System.Collections.IEnumerator Arrive(string scene)
        {
            yield return null; // خلّي SirajPlayer يخلّص Awake/Start
            var p = SirajPlayer.I;
            if (p && SaveSystem.TakePendingSpawn(scene, out var pos, out var rot))
            {
                var cc = p.GetComponent<CharacterController>();
                if (cc) cc.enabled = false;
                p.transform.SetPositionAndRotation(pos, rot);
                if (cc) cc.enabled = true;
                p.SetCheckpoint(pos, rot);
            }
            cps = FindObjectsByType<Checkpoint>(FindObjectsSortMode.None);
            lit = new bool[cps.Length];
            yield return new WaitForSeconds(1.5f);
            SaveSystem.Autosave(); // دخول عالم
        }

        void Update()
        {
            if (cps == null) return;
            var p = SirajPlayer.I; if (!p) return;
            for (int i = 0; i < cps.Length; i++)
            {
                if (lit[i] || !cps[i]) continue;
                var c = cps[i].transform;
                if (Vector3.Distance(p.transform.position, c.position) < 1.3f)
                {
                    lit[i] = true;
                    SaveSystem.NoteCheckpoint(c.position + c.forward * 0.8f, c.rotation);
                    SaveSystem.Autosave();
                }
            }
        }

        void OnApplicationQuit() => SaveSystem.Autosave();
    }
}
