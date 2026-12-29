// إعدادات اللاعب (بتنحفظ بـ PlayerPrefs): علو الصوت، الترجمة، الشاشة الكاملة، حساسية الماوس.
using UnityEngine;

namespace BeitSitti
{
    public static class GameSettings
    {
        public static float Volume
        {
            get => PlayerPrefs.GetFloat("bs_volume", 1f);
            set { PlayerPrefs.SetFloat("bs_volume", Mathf.Clamp01(value)); AudioListener.volume = Mathf.Clamp01(value); }
        }
        public static bool Subtitles
        {
            get => PlayerPrefs.GetInt("bs_subs", 1) == 1;
            set => PlayerPrefs.SetInt("bs_subs", value ? 1 : 0);
        }
        public static bool Fullscreen
        {
            get => Screen.fullScreen;
            set { Screen.fullScreen = value; PlayerPrefs.SetInt("bs_full", value ? 1 : 0); }
        }
        /// <summary>0.25 .. 2 (1 = عادي). كاميرا اللعب بتقراها.</summary>
        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat("bs_mouse", 1f);
            set => PlayerPrefs.SetFloat("bs_mouse", Mathf.Clamp(value, 0.25f, 2f));
        }
        public static void Save() => PlayerPrefs.Save();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply() { AudioListener.volume = Volume; }
    }
}
