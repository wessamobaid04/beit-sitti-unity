using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeitSitti.Gameplay
{
    /// <summary>بيفتح الشاشة بعد التحميل (الانتقال من الليمونة).</summary>
    public class FadeInOnStart : MonoBehaviour
    {
        public Color color = new Color(1f, 0.85f, 0.55f);
        IEnumerator Start()
        {
            ScreenFader.SetInstant(1f, color);
            yield return null;
            yield return ScreenFader.FadeTo(0f, 1.4f, color);
        }
    }
}
