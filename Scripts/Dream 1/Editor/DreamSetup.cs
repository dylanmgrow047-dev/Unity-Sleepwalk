using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Sleepwalk.Core;
using Sleepwalk.Interaction;
using Sleepwalk.Player;

namespace Sleepwalk.Dream.EditorTools
{
    /// <summary>
    /// Menu: Sleepwalk > Castle > Build Dream Scene.
    /// Makes the DreamI scene (the one your bed loads): a player, the game flow, the on-screen prompt and the Dream Manager,
    /// connected to your Castle Kit. Open and SAVE your apartment scene first - the dream uses its name to wake you up.
    /// It also adds both scenes to Build Settings.
    /// </summary>
    public static class DreamSetup
    {
        const string DreamScenePath = "Assets/Sleepwalk/Scenes/DreamI.unity";

        [MenuItem("Sleepwalk/Castle/Build Dream Scene")]
        public static void Build()
        {
            // the apartment scene (currently open) is where waking up returns to
            Scene apartment = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(apartment.path))
            {
                EditorUtility.DisplayDialog("Dream scene", "Please open and SAVE your apartment scene first, then run this again.", "OK");
                return;
            }
            if (apartment.path == DreamScenePath)
            {
                EditorUtility.DisplayDialog("Dream scene", "You are already inside the DreamI scene. Open your apartment scene first.", "OK");
                return;
            }

            string[] kits = AssetDatabase.FindAssets("t:CastleKit");
            CastleKit kit = kits.Length > 0 ? AssetDatabase.LoadAssetAtPath<CastleKit>(AssetDatabase.GUIDToAssetPath(kits[0])) : null;
            if (kit == null)
            {
                EditorUtility.DisplayDialog("Dream scene", "There is no Castle Kit yet. Run Sleepwalk > Castle > Create Castle Kit first.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string apartmentPath = apartment.path;
            string apartmentName = Path.GetFileNameWithoutExtension(apartmentPath);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---- player with a camera ----
            GameObject playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(0f, 1f, 0f);
            playerGo.AddComponent<CharacterController>();
            PlayerController player = playerGo.AddComponent<PlayerController>();

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(playerGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, player.standEyeHeight, 0f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 72f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 160f;
            camGo.AddComponent<AudioListener>();
            player.cameraTransform = camGo.transform;

            InteractionSensor sensor = playerGo.AddComponent<InteractionSensor>();
            sensor.player = player;
            sensor.cameraTransform = camGo.transform;

            // ---- game flow, prompt overlay, dream manager ----
            GameObject game = new GameObject("Game");
            GameManager manager = game.AddComponent<GameManager>();
            manager.player = player;
            manager.playerCamera = cam;
            game.AddComponent<InteractionHud>();

            DreamManager dream = game.AddComponent<DreamManager>();
            dream.player = player;
            dream.playerCamera = cam;
            dream.kit = kit;
            dream.apartmentSceneName = apartmentName;

            // ---- save and register both scenes ----
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Sleepwalk/Scenes"));
            AssetDatabase.Refresh();
            EditorSceneManager.SaveScene(scene, DreamScenePath);
            RegisterScenes(apartmentPath, DreamScenePath);

            string missing = kit.FindMissing().Count > 0 ? "\n\nWARNING: the Castle Kit is missing " + kit.FindMissing().Count + " piece(s). Run Create Castle Kit again after importing them." : "";
            Debug.Log("[Sleepwalk] Dream scene created at " + DreamScenePath + "; it returns to '" + apartmentName + "'." + missing);
            EditorUtility.DisplayDialog("Dream scene",
                "Created " + DreamScenePath + "\nIt wakes you up in the scene '" + apartmentName + "'.\n\n" +
                "Your Apartment Controller's 'Dream Scene Name' must be: DreamI" + missing +
                "\n\nNow reopen your apartment scene and press Play.", "OK");
        }

        static void RegisterScenes(string apartmentPath, string dreamPath)
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            AddIfMissing(list, apartmentPath);
            AddIfMissing(list, dreamPath);
            EditorBuildSettings.scenes = list.ToArray();
        }

        static void AddIfMissing(System.Collections.Generic.List<EditorBuildSettingsScene> list, string path)
        {
            foreach (EditorBuildSettingsScene s in list) if (s.path == path) { s.enabled = true; return; }
            list.Add(new EditorBuildSettingsScene(path, true));
        }
    }
}
