using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Sleepwalk.Apartment;
using Sleepwalk.Core;
using Sleepwalk.Menus;
using Sleepwalk.Player;

namespace Sleepwalk.EditorTools
{
    /// <summary>
    /// Menu: Sleepwalk > Build Apartment Scene.
    /// Makes a complete, playable apartment scene: the apartment model, collision, lights, the player and the menus.
    /// </summary>
    public class ApartmentSceneBuilder : EditorWindow
    {
        const string ScenePath = "Assets/Sleepwalk/Scenes/Apartment.unity";

        GameObject apartmentModel;

        [MenuItem("Sleepwalk/Build Apartment Scene")]
        static void Open()
        {
            GetWindow<ApartmentSceneBuilder>("Apartment Builder");
        }

        void OnEnable()
        {
            if (apartmentModel == null) apartmentModel = FindApartmentModel();
        }

        static GameObject FindApartmentModel()
        {
            foreach (string guid in AssetDatabase.FindAssets("scene_apartment"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".glb") && !path.EndsWith(".gltf")) continue;
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go != null) return go;
            }
            return null;
        }

        void OnGUI()
        {
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Drag the baked apartment model (scene_apartment.glb) into the slot below, then press Build.\n" +
                "This creates a new scene saved at " + ScenePath + ".", MessageType.Info);
            apartmentModel = (GameObject)EditorGUILayout.ObjectField("Apartment model", apartmentModel, typeof(GameObject), false);
            EditorGUILayout.Space();

            using (new EditorGUI.DisabledScope(apartmentModel == null))
            {
                if (GUILayout.Button("Build Apartment Scene", GUILayout.Height(34))) Build();
            }
            if (apartmentModel == null)
                EditorGUILayout.HelpBox("No model found yet. Is scene_apartment.glb in your project (and glTFast installed)?", MessageType.Warning);
        }

        void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---- Apartment: model + collision + lights/atmosphere ----
            GameObject apartment = new GameObject("Apartment");
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(apartmentModel, apartment.transform);
            model.name = "Apartment Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            ApartmentColliders colliders = apartment.AddComponent<ApartmentColliders>();
            colliders.Rebuild();

            // ---- Player (feet at the root) with a camera child ----
            GameObject playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(-3.2f, 0.02f, -1.8f);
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

            ApartmentAtmosphere atmosphere = apartment.AddComponent<ApartmentAtmosphere>();
            atmosphere.Rebuild();
            atmosphere.Apply();

            // ---- Game flow + menus ----
            GameObject game = new GameObject("Game");
            GameManager manager = game.AddComponent<GameManager>();
            manager.player = player;
            manager.playerCamera = cam;
            manager.titleMenu = game.AddComponent<TitleMenu>();
            manager.pauseMenu = game.AddComponent<PauseMenu>();

            // ---- Save the scene and add it to the build ----
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Sleepwalk/Scenes"));
            AssetDatabase.Refresh();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            Selection.activeGameObject = playerGo;
            EditorUtility.DisplayDialog("Apartment built",
                "Scene saved to " + ScenePath + ".\n\nPress Play. Click ENTER APARTMENT to start walking.", "OK");
        }
    }
}
