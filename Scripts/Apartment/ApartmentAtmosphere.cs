using UnityEngine;
using UnityEngine.Rendering;

namespace Sleepwalk.Apartment
{
    public class ApartmentAtmosphere : MonoBehaviour
    {
        const string ChildName = "Generated Lights";

        public const string BedroomCeiling = "Bedroom ceiling";
        public const string KitchenHallway = "Kitchen hallway";
        public const string BathroomDome = "Bathroom dome";
        public const string EmptyRoomPendant = "Empty room pendant";
        public const string BedsideLamp = "Bedside lamp";
        public const string FloorLamp = "Floor lamp";

        [Header("Look")]
        public Color backgroundColor = new Color(0.035f, 0.047f, 0.078f, 1f);
        public Color ambientColor = new Color(0.725f, 0.765f, 0.847f, 1f);

        [Range(0f, 2f)]
        public float ambientIntensity = 0.5f;

        public float fogStart = 18f;
        public float fogEnd = 52f;

        [Header("Lights")]
        [Tooltip("Original game light strengths are multiplied by this.")]
        public float lightScale = 0.18f;

        [Header("Light Positions")]
        [Tooltip("Position of the bathroom light.")]
        public Vector3 bathroomLightPosition = new Vector3(-0.062f, 0.052f, 0.03f);

        [Tooltip("Position of the fridge light.")]
        public Vector3 fridgeLightPosition = new Vector3(-0.006f, 0.042f, 0.015f);

        [Tooltip("Position of the bedside lamp.")]
        public Vector3 bedsideLampPosition = new Vector3(0.078f, 0.0285f, 0.012f);

        [Tooltip("Position of the kitchen light.")]
        public Vector3 kitchenLightPosition = new Vector3(-0.022f, 0.0335f, 0.03f);

        [Tooltip("Position of the floor lamp.")]
        public Vector3 floorLampPosition = new Vector3(0.012f, -0.058f, 0.02f);

        [Tooltip("Position of the bedroom ceiling lamp.")]
        public Vector3 bedroomLampPosition = new Vector3(0.045f, 0.005f, 0.03f);

        [Tooltip("Position of the spare room light.")]
        public Vector3 spareRoomLightPosition = new Vector3(-0.062f, -0.052f, 0.025f);

        struct LightDef
        {
            public string name;
            public Vector3 position;
            public string color;
            public float intensity;
            public float range;

            public LightDef(
                string name,
                Vector3 position,
                string color,
                float intensity,
                float range)
            {
                this.name = name;
                this.position = position;
                this.color = color;
                this.intensity = intensity;
                this.range = range;
            }
        }

        void Awake()
        {
            if (transform.Find(ChildName) == null)
                Rebuild();

            Apply();
        }

        public void Apply()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambientColor * ambientIntensity;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = backgroundColor;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;

            Camera cam = Camera.main;

            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = backgroundColor;
            }
        }

        public Light GetLight(string lightName)
        {
            Transform holder = transform.Find(ChildName);

            if (holder == null)
                return null;

            Transform t = holder.Find(lightName);

            return t != null
                ? t.GetComponent<Light>()
                : null;
        }

        public void SetLightOn(string lightName, bool on)
        {
            Light light = GetLight(lightName);

            if (light != null)
                light.enabled = on;
        }

        [ContextMenu("Rebuild Lights")]
        public void Rebuild()
        {
            Transform old = transform.Find(ChildName);

            if (old != null)
            {
                if (Application.isPlaying)
                    Destroy(old.gameObject);
                else
                    DestroyImmediate(old.gameObject);
            }

            GameObject holder = new GameObject(ChildName);

            // Keep the generated lights relative to the apartment.
            holder.transform.SetParent(transform, false);

            LightDef[] lights =
            {
                new LightDef(
                    BedroomCeiling,
                    bedroomLampPosition,
                    "#ffdba8",
                    14f,
                    14f
                ),

                new LightDef(
                    KitchenHallway,
                    kitchenLightPosition,
                    "#e8f0ff",
                    12f,
                    13f
                ),

                new LightDef(
                    BathroomDome,
                    bathroomLightPosition,
                    "#dcf2ff",
                    10f,
                    10f
                ),

                new LightDef(
                    EmptyRoomPendant,
                    spareRoomLightPosition,
                    "#ffdfb8",
                    7f,
                    11f
                ),

                new LightDef(
                    BedsideLamp,
                    bedsideLampPosition,
                    "#ffd085",
                    5.5f,
                    7.5f
                ),

                new LightDef(
                    FloorLamp,
                    floorLampPosition,
                    "#ffd494",
                    6.5f,
                    9f
                )
            };

            foreach (LightDef def in lights)
            {
                GameObject go = new GameObject(def.name);

                go.transform.SetParent(holder.transform, false);

                // These positions are editable local positions.
                go.transform.localPosition = def.position;

                Light light = go.AddComponent<Light>();

                light.type = LightType.Point;

                Color color;

                light.color =
                    ColorUtility.TryParseHtmlString(
                        def.color,
                        out color
                    )
                    ? color
                    : Color.white;

                light.intensity = def.intensity * lightScale;
                light.range = def.range;
                light.shadows = LightShadows.None;
            }
        }
    }
}