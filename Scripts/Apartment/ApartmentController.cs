using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Sleepwalk.Core;
using Sleepwalk.Interaction;

namespace Sleepwalk.Apartment
{
    /// <summary>Every on/off thing in the apartment.</summary>
    public enum AptFlag
    {
        LightBedroom, LightKitchen, LightBathroom, LightEmpty,
        LampBedside, LampFloor,
        DrawerNightstand, DrawerTvLeft, DrawerTvRight,
        DrawerKitchenLeft, DrawerKitchenMid, DrawerKitchenRight,
        DrawerBathLeft, DrawerBathRight,
        FaucetKitchen, FaucetBathroom,
        FridgeOpen
    }

    /// <summary>A drawer: which object slides, and which way/how far (world direction x distance).</summary>
    [Serializable]
    public class DrawerBinding
    {
        public AptFlag flag;
        public Transform target;
        public Vector3 slide;

        [NonSerialized] public Vector3 closedLocal;
        [NonSerialized] public Vector3 openLocal;
        [NonSerialized] public float progress;
    }

    /// <summary>
    /// The brain of Apartment 14B. Holds the on/off state of every light, drawer, faucet and the fridge, gives each
    /// ApartmentPoint its prompt and action, and animates the drawers, fridge door, ceiling fan and TV.
    /// Every number here is from the original game. Run "Sleepwalk > Set Up Apartment Interactions" to wire it up.
    /// </summary>
    public class ApartmentController : MonoBehaviour
    {
        [Header("Dream Transition")]
        public AudioSource dreamAudioSource;
        public AudioClip dreamTransitionSfx;
        public string dreamSceneName = "DreamI";
        public Transform transitionCamera;

        public struct PointDef
        {
            public string id; public Vector3 position; public float range;
            public PointDef(string id, float x, float y, float z, float range) { this.id = id; position = new Vector3(x, y, z); this.range = range; }
        }

        /// <summary>All 22 interaction points (Unity coordinates, apartment at the origin).</summary>
        public static readonly PointDef[] PointTable =
        {
            new PointDef("sleep_bed",          -6.9f, 0.8f,  0.5f, 3.4f),
            new PointDef("tv",                 -4.6f, 1.5f,  7.25f, 3.5f),
            new PointDef("paintings",           7.4f, 1.0f, -7.0f, 3.2f),
            new PointDef("switch_bedroom",     -0.2f, 1.38f, 2.0f, 2.6f),
            new PointDef("switch_kitchen",      0.2f, 1.38f, 2.0f, 2.6f),
            new PointDef("switch_bathroom",     4.2f, 1.38f, 3.1f, 2.6f),
            new PointDef("switch_empty",        3.7f, 1.38f,-3.1f, 2.6f),
            new PointDef("lamp_bedside",       -7.85f,1.1f,  2.85f, 2.8f),
            new PointDef("lamp_floor",         -1.15f,1.8f, -5.75f, 2.8f),
            new PointDef("drawer_nightstand",  -7.55f,0.45f, 2.85f, 2.35f),
            new PointDef("drawer_tv_left",     -5.25f,0.62f, 6.72f, 2.35f),
            new PointDef("drawer_tv_right",    -3.95f,0.62f, 6.72f, 2.35f),
            new PointDef("drawer_kitchen_left", 0.9f, 0.52f, 6.35f, 2.35f),
            new PointDef("drawer_kitchen_mid",  1.9f, 0.52f, 6.35f, 2.35f),
            new PointDef("drawer_kitchen_right",2.9f, 0.52f, 6.35f, 2.35f),
            new PointDef("drawer_bath_left",    5.05f,0.46f, 6.68f, 2.35f),
            new PointDef("drawer_bath_right",   5.05f,0.46f, 5.92f, 2.35f),
            new PointDef("egg",                 1.9f, 0.52f, 6.15f, 2.4f),
            new PointDef("faucet_kitchen",      2.4f, 1.25f, 7.0f,  2.6f),
            new PointDef("faucet_bathroom",     4.6f, 1.18f, 6.3f,  2.6f),
            new PointDef("fridge",              0.9f, 1.25f, 4.2f,  2.7f),
            new PointDef("toilet",              6.15f,0.85f, 7.25f, 2.4f),
        };

        static readonly string[] TvTextureProperties = { "baseColorTexture", "_BaseMap", "_MainTex", "_BaseColorMap", "_UnlitColorMap" };

        [Header("Wired by the setup tool (you can also drag things in by hand)")]
        public ApartmentAtmosphere atmosphere;

        [Header("Interaction Points")]
        [Tooltip("All interaction points in the apartment. These are the actual editable points in the Scene.")]
        public ApartmentPoint[] interactionPoints = new ApartmentPoint[0];

        public DrawerBinding[] drawers = new DrawerBinding[0];
        [Tooltip("The fridge door object, and the hinge it swings around (world position).")]
        public Transform fridgeDoor;
        public Vector3 fridgeHinge;
        [Header("Ceiling Fan")]
        [Tooltip("The ceiling fan blades.")]
        public Transform fanBlades;

        [Tooltip("Empty GameObject placed at the exact center of the ceiling fan.")]
        public Transform fanPivot;
        [Tooltip("The TV picture surface.")]
        public Renderer tvScreen;
        [Tooltip("The Dream Egg hidden in the middle kitchen drawer.")]
        public Transform easterEgg;

        [Header("Tuning (from the original game)")]
        public float fridgeOpenAngle = -83.08f;      // the original opens it 1.45 radians
        public float fanDegreesPerSecond = -63f;     // 1.1 radians per second
        public float drawerSmoothing = 9f;
        public float fridgeSmoothing = 8f;

        [Header("Faucet Water")]
        [Tooltip("World position of the kitchen faucet water stream.")]
        public Vector3 kitchenWaterPosition = new Vector3(-9.968f, 1.3f, -13.734f);

        [Tooltip("World position of the bathroom faucet water stream.")]
        public Vector3 bathroomWaterPosition = new Vector3(-12.107f, 1.072f, -12.901f);

        [Tooltip("Radius of the kitchen water stream.")]
        public float kitchenWaterRadius = 0.021f;

        [Tooltip("Height of the kitchen water stream.")]
        public float kitchenWaterHeight = 0.4f;

        [Tooltip("Radius of the bathroom water stream.")]
        public float bathroomWaterRadius = 0.0185f;

        [Tooltip("Height of the bathroom water stream.")]
        public float bathroomWaterHeight = 0.3f;

        [Tooltip("Show the hidden egg on every visit (the original only shows it on your very first).")]
        public bool alwaysShowEasterEgg = false;

        [Header("Events")]
        [Tooltip("Called when the player sleeps in the bed. Dream I will hook in here in a later step.")]
        public UnityEvent onSleep;

        readonly bool[] flags = new bool[Enum.GetValues(typeof(AptFlag)).Length];
        SaveData fallbackSave;
        float fridgeProgress;
        Vector3 fridgeClosedPosition;
        Quaternion fridgeClosedRotation;
        Light fridgeLight;
        Transform waterKitchen;
        Transform waterBathroom;

        SaveData Save
        {
            get
            {
                if (GameManager.Instance != null && GameManager.Instance.Save != null) return GameManager.Instance.Save;
                if (fallbackSave == null) fallbackSave = SaveData.Load();
                return fallbackSave;
            }
        }

        bool EggAvailable
        {
            get { return !Save.foundApartmentEgg && (Save.runsAttempted == 0 || alwaysShowEasterEgg); }
        }

        public bool Get(AptFlag f) { return flags[(int)f]; }

        // ------------------------------------------------------------------ setup

        void Awake()
        {
            // the original game starts with every light on and everything else closed/off
            flags[(int)AptFlag.LightBedroom] = true;
            flags[(int)AptFlag.LightKitchen] = true;
            flags[(int)AptFlag.LightBathroom] = true;
            flags[(int)AptFlag.LightEmpty] = true;
            flags[(int)AptFlag.LampBedside] = true;
            flags[(int)AptFlag.LampFloor] = true;

            for (int i = 0; i < drawers.Length; i++)
            {
                DrawerBinding d = drawers[i];
                if (d == null || d.target == null) continue;
                d.closedLocal = d.target.localPosition;
                Vector3 localSlide = d.target.parent != null
                ? d.target.parent.InverseTransformVector(d.slide)
                : d.slide;

                localSlide = -localSlide;

                d.openLocal = d.closedLocal + localSlide;
            }

            if (fridgeDoor != null)
            {
                fridgeClosedPosition = fridgeDoor.position;
                fridgeClosedRotation = fridgeDoor.rotation;
            }

            CreateRuntimeVisuals();

            // Use the serialized interaction point list when available.
            // This makes the points visible and editable from the Inspector.
            if (interactionPoints != null && interactionPoints.Length > 0)
            {
                for (int i = 0; i < interactionPoints.Length; i++)
                {
                    if (interactionPoints[i] != null)
                        BindPoint(interactionPoints[i]);
                }
            }
            else
            {
                // Fallback for older scenes that have not had the points
                // assigned to the Inspector yet.
                ApartmentPoint[] points =
                    GetComponentsInChildren<ApartmentPoint>(true);

                interactionPoints =
                    points;

                for (int i = 0; i < points.Length; i++)
                {
                    if (points[i] != null)
                        BindPoint(points[i]);
                }
            }
        }

        void Start()
        {
            if (easterEgg != null) easterEgg.gameObject.SetActive(EggAvailable);
            ApplyTv();
            ApplyLights();
        }

        void CreateRuntimeVisuals()
        {
            Vector3 origin = transform.position;

            GameObject lightGo = new GameObject("Fridge Light");
            lightGo.transform.SetParent(transform, true);
            lightGo.transform.position = origin + new Vector3(0.85f, 1.6f, 4.2f);
            fridgeLight = lightGo.AddComponent<Light>();
            fridgeLight.type = LightType.Point;
            fridgeLight.color = new Color(0.8f, 0.93f, 1f, 1f);
            fridgeLight.range = 6f;
            fridgeLight.intensity = 5.5f * (atmosphere != null ? atmosphere.lightScale : 0.18f);
            fridgeLight.shadows = LightShadows.None;
            fridgeLight.enabled = false;

            waterKitchen = MakeWater(
                "Kitchen Water",
                transform.position + kitchenWaterPosition,
                kitchenWaterRadius,
                kitchenWaterHeight
            );

            waterBathroom = MakeWater(
                "Bathroom Water",
                transform.position + bathroomWaterPosition,
                bathroomWaterRadius,
                bathroomWaterHeight
            );
        }

        Transform MakeWater(string objectName, Vector3 position, float radius, float height)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = objectName;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
                Destroy(col);

            // Keep the water OUTSIDE the apartment hierarchy
            // so the apartment scale cannot make it gigantic.
            go.transform.SetParent(null, true);

            // Use the position exactly as supplied.
            go.transform.position = position;

            // Fixed world-space size.
            go.transform.localScale = new Vector3(
                radius * 2f,
                height * 0.5f,
                radius * 2f
            );

            Renderer r = go.GetComponent<Renderer>();

            if (r != null)
            {
                r.material.color = new Color(0.61f, 0.85f, 1f, 1f);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            go.SetActive(false);

            return go.transform;
        }

        // ------------------------------------------------------------------ frame update

        void Update()
        {
            float dt = Time.deltaTime;

            // drawers glide out and back (original: smoothing 9)
            float blend = Mathf.Min(1f, dt * drawerSmoothing);
            for (int i = 0; i < drawers.Length; i++)
            {
                DrawerBinding d = drawers[i];
                if (d == null || d.target == null) continue;
                d.progress = Mathf.Lerp(d.progress, Get(d.flag) ? 1f : 0f, blend);
                d.target.localPosition = Vector3.Lerp(d.closedLocal, d.openLocal, d.progress);
            }

            // fridge door swings around its hinge
            if (fridgeDoor != null)
            {
                fridgeProgress = Mathf.Lerp(fridgeProgress, Get(AptFlag.FridgeOpen) ? 1f : 0f, Mathf.Min(1f, dt * fridgeSmoothing));
                Quaternion swing = Quaternion.Euler(0f, fridgeOpenAngle * fridgeProgress, 0f);
                fridgeDoor.position = fridgeHinge + swing * (fridgeClosedPosition - fridgeHinge);
                fridgeDoor.rotation = swing * fridgeClosedRotation;
            }
            if (fridgeLight != null) fridgeLight.enabled = fridgeProgress > 0.05f;

            //ceiling fan spins 
            if (fanBlades != null && fanPivot != null)
            {
                fanBlades.RotateAround(
                    fanPivot.position,
                    fanPivot.up,
                    fanDegreesPerSecond * dt
                );
            }
        }

        // ------------------------------------------------------------------ state changes

        void Toggle(AptFlag f)
        {
            flags[(int)f] = !flags[(int)f];
            ApplyLights();
            if (waterKitchen != null) waterKitchen.gameObject.SetActive(Get(AptFlag.FaucetKitchen));
            if (waterBathroom != null) waterBathroom.gameObject.SetActive(Get(AptFlag.FaucetBathroom));
        }

        void ApplyLights()
        {
            if (atmosphere == null) return;
            atmosphere.SetLightOn(ApartmentAtmosphere.BedroomCeiling, Get(AptFlag.LightBedroom));
            atmosphere.SetLightOn(ApartmentAtmosphere.KitchenHallway, Get(AptFlag.LightKitchen));
            atmosphere.SetLightOn(ApartmentAtmosphere.BathroomDome, Get(AptFlag.LightBathroom));
            atmosphere.SetLightOn(ApartmentAtmosphere.EmptyRoomPendant, Get(AptFlag.LightEmpty));
            atmosphere.SetLightOn(ApartmentAtmosphere.BedsideLamp, Get(AptFlag.LampBedside));
            atmosphere.SetLightOn(ApartmentAtmosphere.FloorLamp, Get(AptFlag.LampFloor));
        }

        void ApplyTv()
        {
            if (tvScreen == null) return;
            Texture2D tex = Resources.Load<Texture2D>("Apartment/tv_channel_" + (Save.tvChannel % 3));
            if (tex == null) return;
            Material m = tvScreen.material;
            for (int i = 0; i < TvTextureProperties.Length; i++)
                if (m.HasProperty(TvTextureProperties[i])) m.SetTexture(TvTextureProperties[i], tex);
        }

        // ------------------------------------------------------------------ what each point does

        void BindPoint(ApartmentPoint p)
        {
            switch (p.id)
            {
                case "sleep_bed":
                    p.Setup(() => new Prompt("Sleep in Bed", "Enter The Cloud Castle Monastery"), Sleep);
                    break;
                case "tv":
                    p.Setup(() => new Prompt("Change TV Channel", "Cycle late-night broadcasts"), CycleTv);
                    break;
                case "paintings":
                    p.Setup(() => new Prompt("Inspect Paintings",
                        Save.apartmentStage >= 2 ? "The paint looks wet. The sky in the canvas is red." : "Strange clouds and stone arches you do not remember painting."),
                        InspectPaintings);
                    break;

                case "switch_bedroom": BindSwitch(p, AptFlag.LightBedroom, "Bedroom Light"); break;
                case "switch_kitchen": BindSwitch(p, AptFlag.LightKitchen, "Kitchen / Hall Light"); break;
                case "switch_bathroom": BindSwitch(p, AptFlag.LightBathroom, "Bathroom Light"); break;
                case "switch_empty": BindSwitch(p, AptFlag.LightEmpty, "Spare Room Light"); break;

                case "lamp_bedside": BindLamp(p, AptFlag.LampBedside, "Bedside Lamp", "Nightstand Lamp"); break;
                case "lamp_floor": BindLamp(p, AptFlag.LampFloor, "Floor Lamp", "Standing Lamp"); break;

                case "drawer_nightstand": BindDrawer(p, AptFlag.DrawerNightstand, "Nightstand Drawer"); break;
                case "drawer_tv_left": BindDrawer(p, AptFlag.DrawerTvLeft, "Left TV Console Drawer"); break;
                case "drawer_tv_right": BindDrawer(p, AptFlag.DrawerTvRight, "Right TV Console Drawer"); break;
                case "drawer_kitchen_left": BindDrawer(p, AptFlag.DrawerKitchenLeft, "Left Kitchen Drawer"); break;
                case "drawer_kitchen_mid": BindDrawer(p, AptFlag.DrawerKitchenMid, "Middle Kitchen Drawer"); break;
                case "drawer_kitchen_right": BindDrawer(p, AptFlag.DrawerKitchenRight, "Right Kitchen Drawer"); break;
                case "drawer_bath_left": BindDrawer(p, AptFlag.DrawerBathLeft, "Left Vanity Drawer"); break;
                case "drawer_bath_right": BindDrawer(p, AptFlag.DrawerBathRight, "Right Vanity Drawer"); break;

                case "egg":
                    p.Setup(() => new Prompt("Pick up Hidden Dream Egg", "A warm pale egg tucked inside the kitchen drawer..."),
                        TakeEgg, () => Get(AptFlag.DrawerKitchenMid) && EggAvailable);
                    break;

                case "faucet_kitchen":
                    BindFaucet(p, AptFlag.FaucetKitchen, "Kitchen Sink", "Cold water running", "Run tap water", null);
                    break;
                case "faucet_bathroom":
                    BindFaucet(p, AptFlag.FaucetBathroom, "Bathroom Sink", "Water running into basin", "Splash cold water on your face",
                        "Cold water runs from the brass tap.");
                    break;

                case "fridge":
                    p.Setup(() => new Prompt(Get(AptFlag.FridgeOpen) ? "Close Refrigerator" : "Open Refrigerator",
                            Get(AptFlag.FridgeOpen) ? "Cold pale light hums softly" : "Check inside the fridge"),
                        ToggleFridge);
                    break;
                case "toilet":
                    p.Setup(() => new Prompt("Flush Toilet", "Brass tank lever"), FlushToilet);
                    break;
            }
        }

        void BindSwitch(ApartmentPoint p, AptFlag flag, string name)
        {
            p.Setup(() => new Prompt((Get(flag) ? "Turn Off " : "Turn On ") + name, "Wall Light Switch"),
                () => { Toggle(flag); Sfx.Play("pickup"); });
        }

        void BindLamp(ApartmentPoint p, AptFlag flag, string name, string sublabel)
        {
            p.Setup(() => new Prompt((Get(flag) ? "Turn Off " : "Turn On ") + name, sublabel),
                () => { Toggle(flag); Sfx.Play("pickup"); });
        }

        void BindDrawer(ApartmentPoint p, AptFlag flag, string name)
        {
            p.Setup(() => new Prompt((Get(flag) ? "Close " : "Open ") + name, Get(flag) ? "Empty \u2014 smells faintly of cedar" : "Check inside"),
                () => { Toggle(flag); Sfx.Play("pickup"); });
        }

        void BindFaucet(ApartmentPoint p, AptFlag flag, string name, string subOn, string subOff, string toastWhenOn)
        {
            p.Setup(() => new Prompt((Get(flag) ? "Turn Off " : "Turn On ") + name, Get(flag) ? subOn : subOff),
                () =>
                {
                    Toggle(flag);
                    Sfx.Play("pickup");
                    if (Get(flag) && toastWhenOn != null) InteractionHud.Toast(toastWhenOn);
                });
        }

        void Sleep()
        {
            Debug.Log("SLEEP!");

            if (dreamAudioSource == null)
            {
                Debug.LogError("Dream Audio Source is not assigned!");
                return;
            }

            if (dreamTransitionSfx == null)
            {
                Debug.LogError("Dream Transition Sfx is not assigned!");
                return;
            }

            // Play the dream transition sound
            dreamAudioSource.PlayOneShot(dreamTransitionSfx);

            // Start camera wiggle and transition
            StartCoroutine(DreamTransition());
        }

       IEnumerator DreamTransition()
        {
            Transform cam = transitionCamera;

            Vector3 originalPosition = Vector3.zero;
            Quaternion originalRotation = Quaternion.identity;

            if (cam != null)
            {
                originalPosition = cam.localPosition;
                originalRotation = cam.localRotation;
            }

            // Use the length of the dream sound as the transition duration
            float duration = dreamTransitionSfx.length;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                if (cam != null)
                {
                    float progress = elapsed / duration;

                    // Gradually increase the camera shaking
                    float intensity = Mathf.Lerp(0.01f, 0.12f, progress);

                    float x = UnityEngine.Random.Range(-intensity, intensity);
                    float y = UnityEngine.Random.Range(-intensity, intensity);
                    float z = UnityEngine.Random.Range(-intensity, intensity);

                    cam.localPosition =
                        originalPosition + new Vector3(x, y, z);

                    float rotationAmount =
                        Mathf.Lerp(0.5f, 5f, progress);

                    cam.localRotation =
                        originalRotation *
                        Quaternion.Euler(
                            UnityEngine.Random.Range(-rotationAmount, rotationAmount),
                            UnityEngine.Random.Range(-rotationAmount, rotationAmount),
                            UnityEngine.Random.Range(-rotationAmount, rotationAmount)
                        );
                }

                yield return null;
            }

            // Restore camera
            if (cam != null)
            {
                cam.localPosition = originalPosition;
                cam.localRotation = originalRotation;
            }

            // Load the dream
            SceneManager.LoadScene(dreamSceneName);
        }

        void CycleTv()
        {
            Save.tvChannel = (Save.tvChannel + 1) % 4;
            Save.Save();
            ApplyTv();
            Sfx.Play("pickup");
        }

        void InspectPaintings()
        {
            InteractionHud.Toast(Save.apartmentStage >= 2
                ? "The paintings have shifted since you last woke up."
                : "Dreamlike paintings of a monastery above the clouds.");
        }

        void ToggleFridge()
        {
            Toggle(AptFlag.FridgeOpen);
            Sfx.Play("door_unlock");
            if (Get(AptFlag.FridgeOpen)) InteractionHud.Toast("A carton of milk, a jar of pickles, and a faint chill.");
        }

        void FlushToilet()
        {
            Sfx.Play("pickup");
            InteractionHud.Toast("The pipes rattle deep inside the building.");
        }

        void TakeEgg()
        {
            SaveData save = Save;
            if (save.foundApartmentEgg) return;
            save.foundApartmentEgg = true;
            save.eggCurrency += 1;
            save.Save();
            if (easterEgg != null) easterEgg.gameObject.SetActive(false);
            Sfx.Play("pickup_special");
            InteractionHud.Toast("You found a warm Dream Egg hidden inside the kitchen drawer! (+1 banked Dream Egg)", ToastTone.Discovery);
        }
    }
}
