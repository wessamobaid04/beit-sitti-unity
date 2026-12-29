using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BeitSitti
{
    /// <summary>
    /// لقطة 4 بمشهد السراج: اللاعب بيمسح الغبرة عن صورة السراج (1080p) بالماوس أو اللمس.
    /// - الماسك Texture2D صغير (480x270) بينرسم عليه بفرشاة ناعمة، والشيدر ImageWipe بيخلط المغبّرة بالنضيفة.
    /// - التقدّم = نسبة البكسلات الممسوحة جوّا منطقة السراج؛ عند cleanAt بيكمّل المسح لحالو + لمعة + onClean.
    /// - إذا وقف اللاعب idleHint ثواني، الغبرة الباقية بتلمع كتلميح.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class ImageWipe : MonoBehaviour
    {
        [Header("الصور")]
        public Texture dusty;
        public Texture clean;
        [Tooltip("منطقة السراج بإحداثيات UV (x, y, عرض, ارتفاع)، y من تحت")]
        public Rect region = new Rect(0.42f, 0.22f, 0.33f, 0.50f);

        [Header("المسح")]
        public int maskWidth = 480, maskHeight = 270;
        [Tooltip("نصف قطر الفرشاة بنسبة من ارتفاع الصورة")]
        public float brushRadius = 0.055f;
        public float brushStrength = 0.55f;
        [Range(0, 1)] public float cleanAt = 0.65f;
        public float idleHint = 4f;

        [Header("ردّ الفعل")]
        public RectTransform cloth;          // صورة طرف الشال تلحق الماوس (اختياري)
        public AudioSource rubLoop;          // صوت فرك (اختياري)، الصوت بيعلى مع سرعة المسح
        public AudioSource cleanChime;       // صوت لمعة لما يخلص (اختياري)
        public UnityEvent onClean;
        public static bool SimActive, SimPressed; public static Vector2 SimScreen;

        [Header("الحالة")]
        [Range(0, 1)] public float progress;
        public bool done;

        RawImage img; Material mat; Texture2D mask; byte[] px;
        float idle, finishT = -1f; Vector2 lastUv = new Vector2(-1, -1);
        int regionTotal;
        static readonly int ID_Clean = Shader.PropertyToID("_CleanTex"), ID_Mask = Shader.PropertyToID("_MaskTex"),
            ID_Region = Shader.PropertyToID("_Region"), ID_Hint = Shader.PropertyToID("_Hint"), ID_Shine = Shader.PropertyToID("_Shine");

        void Awake()
        {
            img = GetComponent<RawImage>();
            mat = new Material(Shader.Find("BeitSitti/ImageWipe"));
            mask = new Texture2D(maskWidth, maskHeight, TextureFormat.R8, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            px = new byte[maskWidth * maskHeight];
            mask.LoadRawTextureData(px); mask.Apply();
            if (dusty) img.texture = dusty;
            mat.SetTexture(ID_Clean, clean);
            mat.SetTexture(ID_Mask, mask);
            mat.SetVector(ID_Region, new Vector4(region.x, region.y, region.width, region.height));
            img.material = mat;
            for (int y = 0; y < maskHeight; y++) for (int x = 0; x < maskWidth; x++) if (InRegion(x, y)) regionTotal++;
            if (cloth) cloth.gameObject.SetActive(false);
        }

        bool InRegion(int x, int y)
        {
            float u = (x + 0.5f) / maskWidth, v = (y + 0.5f) / maskHeight;
            return region.Contains(new Vector2(u, v));
        }

        bool Pointer(out Vector2 screen, out bool pressed)
        {
            screen = default; pressed = false;
            if (SimActive) { screen = SimScreen; pressed = SimPressed; return true; }   // للفحص الآلي بس
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            { screen = Touchscreen.current.primaryTouch.position.ReadValue(); pressed = true; return true; }
            if (Mouse.current != null)
            { screen = Mouse.current.position.ReadValue(); pressed = Mouse.current.leftButton.isPressed; return true; }
            return false;
#else
            screen = Input.mousePosition; pressed = Input.GetMouseButton(0); return true;
#endif
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (done) { Finishing(dt); return; }
            idle += dt;
            float speed = 0f;
            if (Pointer(out var screen, out bool pressed))
            {
                var rt = (RectTransform)transform;
                Camera uiCam = img.canvas && img.canvas.renderMode != RenderMode.ScreenSpaceOverlay ? img.canvas.worldCamera : null;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, uiCam, out var local))
                {
                    var r = rt.rect;
                    var uv = new Vector2((local.x - r.x) / r.width, (local.y - r.y) / r.height);
                    if (cloth) { cloth.gameObject.SetActive(pressed); cloth.position = screen; }
                    if (pressed && uv.x >= 0 && uv.x <= 1 && uv.y >= 0 && uv.y <= 1)
                    {
                        if (lastUv.x >= 0) speed = (uv - lastUv).magnitude / Mathf.Max(dt, 1e-4f);
                        // نرسم على طول الخط بين آخر نقطتين لمسح ناعم بدون فراغات
                        Vector2 from = lastUv.x >= 0 ? lastUv : uv;
                        int steps = Mathf.Max(1, Mathf.CeilToInt((uv - from).magnitude / (brushRadius * 0.3f)));
                        for (int s = 1; s <= steps; s++) Stamp(Vector2.Lerp(from, uv, s / (float)steps));
                        mask.LoadRawTextureData(px); mask.Apply();
                        lastUv = uv; idle = 0;
                        Measure();
                    }
                    else lastUv = new Vector2(-1, -1);
                }
            }
            if (rubLoop) rubLoop.volume = Mathf.MoveTowards(rubLoop.volume, Mathf.Clamp01(speed * 0.6f), dt * 4f);
            mat.SetFloat(ID_Hint, Mathf.MoveTowards(mat.GetFloat(ID_Hint), idle > idleHint ? 1f : 0f, dt * 2f));
            if (progress >= cleanAt) { done = true; finishT = 0f; if (cloth) cloth.gameObject.SetActive(false); if (cleanChime) cleanChime.Play(); }
        }

        void Stamp(Vector2 uv)
        {
            float aspect = (float)maskWidth / maskHeight;
            int cx = Mathf.RoundToInt(uv.x * maskWidth), cy = Mathf.RoundToInt(uv.y * maskHeight);
            int ry = Mathf.CeilToInt(brushRadius * maskHeight), rx = ry;
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                if (y < 0 || y >= maskHeight) continue;
                for (int x = cx - rx; x <= cx + rx; x++)
                {
                    if (x < 0 || x >= maskWidth) continue;
                    float d = new Vector2(x - cx, y - cy).magnitude / ry;
                    if (d > 1f) continue;
                    float a = brushStrength * (1f - d * d) * 255f * 0.35f;
                    int i = y * maskWidth + x;
                    px[i] = (byte)Mathf.Min(255, px[i] + a);
                }
            }
        }

        void Measure()
        {
            int n = 0;
            for (int y = 0; y < maskHeight; y++) for (int x = 0; x < maskWidth; x++)
                    if (px[y * maskWidth + x] > 150 && InRegion(x, y)) n++;
            progress = regionTotal > 0 ? n / (float)regionTotal : 0f;
        }

        void Finishing(float dt)
        {
            finishT += dt;
            if (rubLoop) rubLoop.volume = Mathf.MoveTowards(rubLoop.volume, 0, dt * 3f);
            mat.SetFloat(ID_Hint, 0);
            // الغبرة الباقية بتطير لحالها خلال 0.8 ثانية
            if (finishT < 0.9f)
            {
                byte add = (byte)Mathf.CeilToInt(255 * dt / 0.8f);
                for (int i = 0; i < px.Length; i++) px[i] = (byte)Mathf.Min(255, px[i] + add);
                mask.LoadRawTextureData(px); mask.Apply();
            }
            float shine = Mathf.Clamp01((finishT - 0.5f) / 1.1f);
            mat.SetFloat(ID_Shine, shine);
            if (finishT - dt < 1.8f && finishT >= 1.8f) onClean?.Invoke();
        }

        void OnDestroy() { if (mat) Destroy(mat); if (mask) Destroy(mask); }
    }
}
