// أول مشهد باللعبة: أول مرة ← المقدمة («اضغط E»)، وبعدها ← المنيو مباشرة.
using BeitSitti.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti
{
    public class BootLoader : MonoBehaviour
    {
        void Start()
        {
            string next = SaveSystem.IntroSeen ? SaveSystem.MenuScene : SaveSystem.IntroScene;
            if (!Application.CanStreamedLevelBeLoaded(next)) next = SaveSystem.MenuScene;
            SceneManager.LoadScene(next);
        }
    }
}
