using UnityEngine;
using UnityEngine.Video;

namespace BeitSitti
{
    /// <summary>بيحوّل رابط الفيديو النسبي لمسار StreamingAssets الحقيقي (بيشتغل بالمحرّر وبالنسخة المبنية).</summary>
    [RequireComponent(typeof(VideoPlayer))]
    public class VideoUrlFromStreaming : MonoBehaviour
    {
        void Awake()
        {
            var vp = GetComponent<VideoPlayer>();
            if (!string.IsNullOrEmpty(vp.url) && !vp.url.Contains("://") && !System.IO.Path.IsPathRooted(vp.url))
                vp.url = System.IO.Path.Combine(Application.streamingAssetsPath, vp.url);
        }
    }
}
