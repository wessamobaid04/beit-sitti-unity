// القائمة الرئيسية: كتاب الحكواتي مسكّر جنب السراج. «ابدأ الحكاية» بيفتح الغلاف، الصفحات بتضوي، والكاميرا بتغطس جوّا الكتاب.
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BeitSitti
{
    public class MainMenuBook : MonoBehaviour
    {
        public Transform coverHinge;       // مفصلة الغلاف (على الكعب)
        public Light pageLight;            // ضو دافي طالع من الصفحات
        public Transform cam;              // كاميرا القائمة
        public Transform bookFocus;        // نص الصفحة المفتوحة
        public LampWipe lamp;              // السراج المولّع جنب الكتاب (بيرجف)
        public string nextScene = "05_Intro_Door";
        public float openAt = -1f;         // وقت ضغطة «ابدأ الحكاية»
        public bool externalTime; public float time;
        Vector3 camPos0; Quaternion camRot0; bool init;

        void Init() { if (init || !cam) return; camPos0 = cam.position; camRot0 = cam.rotation; init = true; }
        static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        public void StartStory() { if (openAt < 0) openAt = time; }

        void Update()
        {
            if (externalTime) return;
            time += Time.deltaTime;
            var kb = Keyboard.current; var ms = Mouse.current;
            if (openAt < 0 && ((kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) || (ms != null && ms.leftButton.wasPressedThisFrame))) StartStory();
            Evaluate(time);
            if (lamp) lamp.Step(Time.deltaTime);
            if (openAt >= 0 && time - openAt > 3.6f && !string.IsNullOrEmpty(nextScene)) SceneManager.LoadScene(nextScene);
        }

        // كل شي كدالة من الوقت (نفسها باللعب وبالريندر)
        public void Evaluate(float t)
        {
            Init(); time = t;
            float o = openAt < 0 ? 0f : t - openAt;
            float open = S(o / 1.5f);
            if (coverHinge) coverHinge.localRotation = Quaternion.Euler(0, 0, 172f * open * (1f + 0.03f * Mathf.Sin(open * Mathf.PI)));
            if (pageLight) pageLight.intensity = Mathf.Lerp(0f, 0.38f, S((o - 0.4f) / 1.2f)) * (0.95f + 0.05f * Mathf.PerlinNoise(t * 3f, 0.3f));
            if (cam && init)
            {
                Vector3 p = camPos0 + new Vector3(Mathf.Sin(t * 0.31f) * 0.01f, Mathf.Sin(t * 0.47f) * 0.006f, 0);
                Quaternion r = camRot0;
                if (bookFocus)
                {
                    float dive = S((o - 1.0f) / 2.2f);
                    Vector3 pe = bookFocus.position + Vector3.up * 0.12f + (camPos0 - bookFocus.position).normalized * 0.04f;
                    p = Vector3.Lerp(p, pe, dive * dive);
                    r = Quaternion.Slerp(r, Quaternion.LookRotation(bookFocus.position - p, Vector3.forward), S(dive * 1.2f));
                }
                cam.SetPositionAndRotation(p, r);
            }
        }
    }
}
