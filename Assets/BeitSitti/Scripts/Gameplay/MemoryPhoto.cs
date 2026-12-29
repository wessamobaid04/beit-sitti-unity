using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// صورة الذكرى (Resources/Memories/&lt;id&gt;): متل صورة قديمة بإطار أبيض فوق نسخة مكبّرة وغامقة منها،
    /// الكاميرا بتقرّب عليها شوي شوي، وزهر ليمون أبيض بيطير قدّامها.
    /// تحت الـHUD (لحتى تبيّن الترجمة فوقها) وتحت الـScreenFader.
    /// </summary>
    public class MemoryPhoto : MonoBehaviour
    {
        RectTransform photo, back; CanvasGroup group; RectTransform[] petals; float t0;

        public static MemoryPhoto Show(string id)
        {
            var tex = Resources.Load<Texture2D>("Memories/" + id); if (!tex) return null;
            var go = new GameObject("MemoryPhoto (صورة الذكرى)");
            var mp = go.AddComponent<MemoryPhoto>(); mp.Build(tex); return mp;
        }

        void Build(Texture2D tex)
        {
            var c = gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 5;
            var sc = gameObject.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 1f;
            group = gameObject.AddComponent<CanvasGroup>(); group.alpha = 0; group.blocksRaycasts = false;
            var root = (RectTransform)transform;
            float aspect = tex.width / (float)tex.height;

            // خلفية: لون كريمي دافي + الصورة نفسها مكبّرة وباهتة
            Img(root, "Warm", null, new Color(0.98f, 0.9f, 0.74f), Vector2.zero, new Vector2(4000, 4000));
            back = Img(root, "Back", tex, new Color(1f, 0.92f, 0.78f, 0.38f), Vector2.zero, new Vector2(2200, 2200 / aspect));

            // الصورة بإطار أبيض (متل صورة مطبوعة)، مايلة شوي
            float h = 820f, w = h * aspect;
            var frame = Img(root, "Frame", null, new Color(0.99f, 0.97f, 0.92f), new Vector2(0, 75), new Vector2(w + 44, h + 44));
            frame.localRotation = Quaternion.Euler(0, 0, -1.6f);
            var sh = frame.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0.3f, 0.18f, 0.05f, 0.35f); sh.effectDistance = new Vector2(10, -14);
            photo = Img(frame, "Photo", tex, Color.white, Vector2.zero, new Vector2(w, h));
            photo.gameObject.AddComponent<RectMask2D>();

            // زهر ليمون بيطير
            petals = new RectTransform[26];
            for (int i = 0; i < petals.Length; i++)
            {
                petals[i] = Img(root, "Petal", null, new Color(1f, 1f, 0.96f, Random.Range(0.6f, 0.95f)), new Vector2(Random.Range(-1100f, 1100f), Random.Range(-600f, 600f)), new Vector2(Random.Range(12f, 20f), Random.Range(6f, 10f)));
                petals[i].localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360));
            }
            t0 = Time.time;
        }

        static RectTransform Img(RectTransform p, string n, Texture2D tex, Color col, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(n, typeof(RectTransform)); var rt = (RectTransform)go.transform; rt.SetParent(p, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = size;
            if (tex) { var ri = go.AddComponent<RawImage>(); ri.texture = tex; ri.color = col; ri.raycastTarget = false; }
            else { var im = go.AddComponent<Image>(); im.color = col; im.raycastTarget = false; }
            return rt;
        }

        void Update()
        {
            float t = Time.time - t0;
            group.alpha = Mathf.MoveTowards(group.alpha, fadingOut ? 0 : 1, Time.deltaTime * 1.2f);
            // تقريب بطيء (Ken Burns) على الصورة، والخلفية عكسو
            if (photo) photo.localScale = Vector3.one * (1f + t * 0.006f);
            if (back) back.localScale = Vector3.one * (1.08f - t * 0.003f);
            for (int i = 0; i < petals.Length; i++)
            {
                var p = petals[i]; var a = p.anchoredPosition;
                a += new Vector2(70f + i % 5 * 12f, Mathf.Sin(t * 1.3f + i) * 22f - 18f) * Time.deltaTime;
                if (a.x > 1150f) a = new Vector2(-1150f, Random.Range(-560f, 600f));
                p.anchoredPosition = a; p.Rotate(0, 0, (40f + i * 3f) * Time.deltaTime);
            }
            if (fadingOut && group.alpha <= 0.001f) Destroy(gameObject);
        }

        bool fadingOut;
        public void Hide() => fadingOut = true;
    }
}
