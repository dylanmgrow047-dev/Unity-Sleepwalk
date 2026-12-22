using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Sleepwalk.Core;
using Sleepwalk.Interaction;
using Sleepwalk.Player;

namespace Sleepwalk.Dream
{
    /// <summary>
    /// Runs the Dream I scene. When the scene loads (the bed in the apartment loads it), it fades in from black,
    /// generates a new castle, builds it and drops the player in the starting courtyard.
    /// Waking up loads the apartment scene again.
    /// </summary>
    public class DreamManager : MonoBehaviour
    {
        [Header("Scene references (filled in by the setup tool)")]
        public PlayerController player;
        public Camera playerCamera;
        public CastleKit kit;

        [Header("Waking up")]
        [Tooltip("The scene to load when the dream ends (your apartment scene's name).")]
        public string apartmentSceneName = "Apartment";

        [Header("The castle")]
        [Tooltip("Where the castle is built. The dream has its own scene, so the middle is fine.")]
        public Vector3 castleOrigin = Vector3.zero;
        [Tooltip("Tick to get the SAME castle every time (handy for testing). Otherwise every dream is new.")]
        public bool useFixedSeed = false;
        public long fixedSeed = 1234;
        public bool castShadows = true;
        [Tooltip("Tick for the big world: the Old Monastery in the middle with a themed area in every direction. Untick for the single original castle.")]
        public bool generateWorld = true;

        [Header("Testing keys (Editor / development builds)")]
        [Tooltip("F5 = wake up, F6 = build a new world, F7 = jump to the next area")]
        public bool enableDebugKeys = true;

        public CastleInstance Castle { get; private set; }
        public GeneratedWorld World { get; private set; }
        public long CurrentSeed { get; private set; }

        DreamAtmosphere atmosphere;
        ScreenFader fader;
        bool busy = true;
        float respawnCooldown;
        int debugAreaIndex;

        void Awake()
        {
            atmosphere = GetComponent<DreamAtmosphere>();
            if (atmosphere == null) atmosphere = gameObject.AddComponent<DreamAtmosphere>();
            fader = GetComponent<ScreenFader>();
            if (fader == null) fader = gameObject.AddComponent<ScreenFader>();
            fader.SetAlpha(1f);        // start black so nothing pops in
        }

        IEnumerator Start()
        {
            yield return null;         // let the other scripts finish starting

            BeginPlaying();
            if (!BuildCastle(NextSeed())) { fader.SetAlpha(0f); busy = false; yield break; }
            atmosphere.Apply(playerCamera != null ? playerCamera : Camera.main);
            PlaceAtStart();
            CountThisRun();

            yield return new WaitForSeconds(0.3f);
            yield return fader.FadeTo(0f, 1.2f);
            InteractionHud.Toast("You drift into a castle above the clouds.", ToastTone.Discovery);
            busy = false;
        }

        void Update()
        {
            if (busy || Castle == null || player == null) return;

            if (enableDebugKeys)
            {
                if (GameInput.DebugReturnPressed()) { WakeUp(); return; }
                if (GameInput.DebugRerollPressed()) { StartCoroutine(Reroll()); return; }
                if (GameInput.DebugAreaPressed()) JumpToNextArea();
            }

            // fell off the castle into the clouds
            respawnCooldown -= Time.deltaTime;
            if (respawnCooldown <= 0f && player.transform.position.y < castleOrigin.y - 45f)
            {
                respawnCooldown = 2f;
                PlaceAtStart();
                InteractionHud.Toast("You fall through the clouds... and drift back to the gatehouse.", ToastTone.Warning);
            }
        }

        // ------------------------------------------------------------------ starting, waking, rerolling

        /// <summary>Gets the player moving: uses the GameManager if there is one, otherwise does it directly.</summary>
        void BeginPlaying()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartGame();     // also locks the mouse and switches on the crosshair
            }
            else if (player != null)
            {
                player.InputEnabled = true;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        public void WakeUp()
        {
            if (busy) return;
            StartCoroutine(WakeRoutine());
        }

        IEnumerator WakeRoutine()
        {
            busy = true;
            if (player != null) player.InputEnabled = false;
            yield return fader.FadeTo(1f, 0.9f);
            GameSession.SkipTitleOnce = true;            // the apartment should not show the title screen again
            SceneManager.LoadScene(apartmentSceneName);
        }

        IEnumerator Reroll()
        {
            busy = true;
            if (player != null) player.InputEnabled = false;
            yield return fader.FadeTo(1f, 0.4f);
            DestroyCastle();
            BuildCastle(NextSeed());
            PlaceAtStart();
            yield return fader.FadeTo(0f, 0.6f);
            if (player != null) player.InputEnabled = true;
            busy = false;
        }

        // ------------------------------------------------------------------ the castle

        long NextSeed()
        {
            if (useFixedSeed) return fixedSeed;
            return (DateTime.UtcNow.Ticks / 10000L) % 2147483000L;
        }

        bool BuildCastle(long seed)
        {
            if (kit == null)
            {
                Debug.LogError("[Dream] No Castle Kit is assigned on the Dream Manager. Run Sleepwalk > Castle > Create Castle Kit, then Build Dream Scene.");
                return false;
            }

            CurrentSeed = seed;
            kit.EnsureThemes();
            World = WorldGenerator.Generate(seed, null, generateWorld);
            GeneratedDream dream = World.Merged;
            Castle = CastleBuilder.Build(dream, kit, castleOrigin, castShadows);

            Transform viewer = player != null ? player.transform : null;
            RoomCuller culler = Castle.root.AddComponent<RoomCuller>();
            culler.castle = Castle;
            culler.viewer = viewer;

            AreaTracker tracker = Castle.root.AddComponent<AreaTracker>();
            tracker.castle = Castle;
            tracker.viewer = viewer;
            tracker.kit = kit;
            tracker.atmosphere = atmosphere;

            System.Text.StringBuilder areas = new System.Text.StringBuilder();
            foreach (WorldRegion region in World.Regions)
                areas.Append(Areas.Get(region.Area).Name).Append(region.Connected ? "" : " (not linked yet)").Append(", ");
            Debug.Log("[Dream] World built from seed " + dream.Seed + ": " + dream.Rooms.Count + " rooms in " + World.Regions.Count +
                      " areas [" + areas + "], " + dream.Doors.Count + " doors, " + dream.Pickups.Count + " items, " + dream.Chests.Count +
                      " chests, " + dream.Mouths.Count + " mouths, " + dream.EntitySpawns.Count + " monsters.");
            return true;
        }

        /// <summary>Testing: jump to the starting courtyard of the next area (F7), including the ones not linked yet.</summary>
        void JumpToNextArea()
        {
            if (World == null || player == null || Castle == null) return;
            debugAreaIndex = (debugAreaIndex + 1) % World.Regions.Count;
            WorldRegion region = World.Regions[debugAreaIndex];
            DVec3 spawn = region.Dream.SpawnPoint;
            Vector3 feet = Castle.ToWorld(new DVec3(spawn.X, spawn.Y - 1.7, spawn.Z));
            feet.y += 0.05f;
            player.Teleport(feet, 0f);
            InteractionHud.Toast("Jumped to " + Areas.Get(region.Area).Name + " (testing key)", ToastTone.Warning);
        }

        void DestroyCastle()
        {
            if (Castle != null && Castle.root != null) Destroy(Castle.root);
            Castle = null;
        }

        void PlaceAtStart()
        {
            if (Castle == null || player == null) return;
            DVec3 spawn = Castle.dream.SpawnPoint;                          // eye height in the original
            Vector3 feet = Castle.ToWorld(new DVec3(spawn.X, spawn.Y - 1.7, spawn.Z));
            feet.y += 0.05f;
            player.Teleport(feet, 0f);                                      // yaw 0 faces north, toward the cathedral archway
        }

        void CountThisRun()
        {
            SaveData save = GameManager.Instance != null ? GameManager.Instance.Save : SaveData.Load();
            if (save == null) return;
            save.runsAttempted += 1;
            save.Save();
        }
    }
}
