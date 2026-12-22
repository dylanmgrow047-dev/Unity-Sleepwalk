using UnityEngine;
using UnityEngine.Rendering;

namespace Sleepwalk.Dream
{
    /// <summary>
    /// The look of the dream world: bright cloud-sky for the Old Monastery (values from the original game), which
    /// slowly blends toward each area's own sky, fog and sunlight as you walk between areas.
    /// </summary>
    public class DreamAtmosphere : MonoBehaviour
    {
        [Header("Sky and fog (the Old Monastery's values)")]
        public Color skyColor = new Color(0.741f, 0.847f, 0.933f, 1f);   // #bdd8ee
        public float fogStart = 30f;
        public float fogEnd = 98f;

        [Header("Light")]
        public Color sunColor = new Color(1f, 0.957f, 0.839f, 1f);       // #fff4d6
        public float sunIntensity = 1.1f;
        public Color ambientSky = new Color(0.894f, 0.937f, 0.98f, 1f);  // #e4effa
        public Color ambientGround = new Color(0.478f, 0.424f, 0.369f, 1f); // #7a6c5e
        [Range(0f, 2f)] public float ambientIntensity = 0.95f;
        public bool sunShadows = true;
        public float shadowDistance = 90f;

        [Header("Moving between areas")]
        [Tooltip("How quickly the sky changes colour when you cross into a new area (bigger = faster).")]
        public float blendSpeed = 0.7f;

        Light sun;
        Camera cam;
        Color currentSky, targetSky;
        float currentSun = 1f, targetSun = 1f;

        public void Apply(Camera camera)
        {
            cam = camera;
            currentSky = targetSky = skyColor;
            currentSun = targetSun = 1f;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            if (cam != null) cam.clearFlags = CameraClearFlags.SolidColor;

            if (sun == null)
            {
                GameObject go = new GameObject("Dream Sun");
                go.transform.SetParent(transform, false);
                sun = go.AddComponent<Light>();
                sun.type = LightType.Directional;
                // the original sun sits at (28, 48, 20) looking at the origin; Unity's z is mirrored
                sun.transform.rotation = Quaternion.LookRotation(new Vector3(-28f, -48f, 20f));
            }
            sun.color = sunColor;
            sun.shadows = sunShadows ? LightShadows.Soft : LightShadows.None;
            QualitySettings.shadowDistance = shadowDistance;
            sun.enabled = true;
            Push();
        }

        public void Remove()
        {
            if (sun != null) sun.enabled = false;
        }

        /// <summary>Blend toward an area's colours (instant = jump straight there).</summary>
        public void SetArea(AreaTheme theme, bool instant)
        {
            targetSky = theme.sky;
            targetSun = theme.sunScale;
            if (instant) { currentSky = targetSky; currentSun = targetSun; Push(); }
        }

        void Update()
        {
            if (sun == null || !sun.enabled) return;
            float t = Mathf.Clamp01(Time.deltaTime * blendSpeed);
            currentSky = Color.Lerp(currentSky, targetSky, t);
            currentSun = Mathf.Lerp(currentSun, targetSun, t);
            Push();
        }

        void Push()
        {
            // the sky colour also tints the ambient light a little, so a dark area feels dark everywhere
            Color skyAmbient = Color.Lerp(ambientSky, currentSky, 0.45f);
            Color groundAmbient = Color.Lerp(ambientGround, currentSky * 0.5f, 0.35f);
            float k = ambientIntensity * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(currentSun));
            RenderSettings.ambientSkyColor = skyAmbient * k;
            RenderSettings.ambientEquatorColor = Color.Lerp(skyAmbient, groundAmbient, 0.5f) * k;
            RenderSettings.ambientGroundColor = groundAmbient * k;
            RenderSettings.fogColor = currentSky;
            if (cam != null) cam.backgroundColor = currentSky;
            if (sun != null) sun.intensity = sunIntensity * currentSun;
        }
    }
}
