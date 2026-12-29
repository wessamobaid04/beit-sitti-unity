// بيت ستّي — مزاج الحوش: الحاضر الرمادي ↔ الذكرى الدافية
// قيمة وحدة (memoryRestored) من 0 لـ 1 بتتحكم بالشمس والألوان والأغراض.
using UnityEngine;
using UnityEngine.Rendering;

namespace BeitSitti
{
    [ExecuteAlways]
    public class CourtyardMood : MonoBehaviour
    {
        [Range(0f, 1f)] public float memoryRestored = 0f;

        [Header("الأغراض")]
        public GameObject[] presentOnly;   // غبار، شجرة يابسة، بحرة ناشفة
        public GameObject[] memoryOnly;    // مي، ورق، ياسمين مفتّح

        [Header("الشمس")]
        public Light sun;
        public Color presentSunColor = new Color(0.80f, 0.86f, 0.95f);
        public Color memorySunColor = new Color(1.00f, 0.80f, 0.58f);
        public float presentSunIntensity = 1.1f;
        public float memorySunIntensity = 2.4f;
        public Vector3 presentSunEuler = new Vector3(62f, 20f, 0f);
        public Vector3 memorySunEuler = new Vector3(28f, -35f, 0f);

        [Header("الجو")]
        public Color presentAmbient = new Color(0.34f, 0.36f, 0.40f);
        public Color memoryAmbient = new Color(0.55f, 0.45f, 0.36f);
        public Volume presentVolume;
        public Volume memoryVolume;
        public Material presentSky;        // سما غايمة (HDRI)
        public Material memorySky;         // سما العصرية الدافية (HDRI)
        public ReflectionProbe reflectionProbe;

        void OnEnable() => Apply();
        void OnValidate() => Apply();

        public void SetRestored(float value)
        {
            memoryRestored = Mathf.Clamp01(value);
            Apply();
        }

        public void Apply()
        {
            float t = memoryRestored;
            if (sun != null)
            {
                sun.color = Color.Lerp(presentSunColor, memorySunColor, t);
                sun.intensity = Mathf.Lerp(presentSunIntensity, memorySunIntensity, t);
                sun.transform.rotation = Quaternion.Slerp(
                    Quaternion.Euler(presentSunEuler), Quaternion.Euler(memorySunEuler), t);
            }
            // جو بثلاث طبقات: سما / أفق / أرض (الأرض بترد ضو دافي من الرخام)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            Color amb = Color.Lerp(presentAmbient, memoryAmbient, t);
            RenderSettings.ambientSkyColor = amb * 1.15f;
            RenderSettings.ambientEquatorColor = amb;
            RenderSettings.ambientGroundColor = Color.Lerp(amb * 0.7f, new Color(0.45f, 0.34f, 0.24f), 0.5f);
            var sky = t >= 0.5f ? memorySky : presentSky;
            if (sky != null && RenderSettings.skybox != sky) RenderSettings.skybox = sky;
            if (reflectionProbe != null && reflectionProbe.isActiveAndEnabled) reflectionProbe.RenderProbe();

            // الرمادي صار بشيدر "دايرة الذكرى" (مش بالـ Volume) مشان ضو سراج يقدر يرجّع اللون حواليه
            Shader.SetGlobalFloat("_MemGrey", 1f - t);
            Shader.SetGlobalFloat("_MemBloomForce", t >= 0.5f ? 1f : 0f);   // بالذكرى الياسمين مفتّح كلّو
            if (presentVolume != null) presentVolume.weight = 1f - t;
            if (memoryVolume != null) memoryVolume.weight = t;

            bool memory = t >= 0.5f;
            if (presentOnly != null) foreach (var g in presentOnly) if (g) g.SetActive(!memory);
            if (memoryOnly != null) foreach (var g in memoryOnly) if (g) g.SetActive(memory);
        }

        [ContextMenu("الحاضر (رمادي)")] void ToPresent() => SetRestored(0f);
        [ContextMenu("الذكرى (دافية)")] void ToMemory() => SetRestored(1f);
    }
}
