using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Sleepwalk.Apartment;
using Sleepwalk.Core;
using Sleepwalk.Interaction;
using Sleepwalk.Player;

namespace Sleepwalk.EditorTools
{
    /// <summary>
    /// Menu: Sleepwalk > Set Up Apartment Interactions.
    /// Adds the interaction system to the scene you already have:
    ///   - places the 22 interaction points,
    ///   - finds the drawers, fridge door, fan and TV screen inside YOUR apartment model by matching their size and position,
    ///   - adds the aiming sensor to the player and the prompt/message overlay.
    /// It is safe to run again; it replaces what it made last time.
    /// </summary>
    public class ApartmentInteractionSetup : EditorWindow
    {
        const float WarnError = 0.35f;

        GameObject apartmentRoot;

        [MenuItem("Sleepwalk/Set Up Apartment Interactions")]
        static void Open()
        {
            GetWindow<ApartmentInteractionSetup>("Apartment Interactions");
        }

        void OnEnable()
        {
            if (apartmentRoot != null) return;
            ApartmentColliders colliders = UnityEngine.Object.FindFirstObjectByType<ApartmentColliders>();
            if (colliders != null) { apartmentRoot = colliders.gameObject; return; }
            ApartmentAtmosphere atmosphere = UnityEngine.Object.FindFirstObjectByType<ApartmentAtmosphere>();
            if (atmosphere != null) { apartmentRoot = atmosphere.gameObject; return; }
            apartmentRoot = GameObject.Find("Apartment");
        }

        void OnGUI()
        {
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "1. Open your apartment scene.\n" +
                "2. Drag your APARTMENT object (the one that holds the apartment model) from the Hierarchy into the slot below.\n" +
                "3. Press Set Up. Read the report that appears (and in the Console).\n\n" +
                "The apartment object should sit at position 0,0,0 with scale 1, like the original apartment.", MessageType.Info);
            apartmentRoot = (GameObject)EditorGUILayout.ObjectField("Apartment object", apartmentRoot, typeof(GameObject), true);
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(apartmentRoot == null))
            {
                if (GUILayout.Button("Set Up Apartment Interactions", GUILayout.Height(34))) SetUp();
            }
        }

        // ---------------------------------------------------------------------------------------------

        void SetUp()
        {
            Transform root = apartmentRoot.transform;
            StringBuilder report = new StringBuilder();
            int warnings = 0;

            if (root.position.sqrMagnitude > 0.0001f || !Mathf.Approximately(root.lossyScale.x, 1f))
            {
                report.AppendLine("WARNING: the apartment object is not at 0,0,0 / scale 1. Positions may be off.");
                warnings++;
            }

            ApartmentController controller = apartmentRoot.GetComponent<ApartmentController>();
            if (controller == null) controller = Undo.AddComponent<ApartmentController>(apartmentRoot);
            Undo.RecordObject(controller, "Set up apartment interactions");

            // ---- atmosphere (lights) ----
            controller.atmosphere = UnityEngine.Object.FindFirstObjectByType<ApartmentAtmosphere>();
            if (controller.atmosphere == null)
            {
                report.AppendLine("WARNING: no ApartmentAtmosphere found, so light switches will not change any lights. Add it first (Step 2 of the earlier guide).");
                warnings++;
            }

            // ---- interaction points ----
            Transform oldHolder = root.Find("Interaction Points");
            if (oldHolder != null) Undo.DestroyObjectImmediate(oldHolder.gameObject);
            GameObject holder = new GameObject("Interaction Points");
            Undo.RegisterCreatedObjectUndo(holder, "Create interaction points");
            holder.transform.SetParent(root, false);
            foreach (ApartmentController.PointDef def in ApartmentController.PointTable)
            {
                GameObject go = new GameObject(def.id);
                go.transform.SetParent(holder.transform, false);
                go.transform.position = root.position + def.position;
                ApartmentPoint point = go.AddComponent<ApartmentPoint>();
                point.id = def.id;
                point.maxDistance = def.range;
            }
            report.AppendLine("Created " + ApartmentController.PointTable.Length + " interaction points.");

            // ---- find the moving parts inside the model ----
            Transform[] allTransforms = root.GetComponentsInChildren<Transform>(true);

            List<DrawerBinding> drawerList = new List<DrawerBinding>();
            foreach (ApartmentWiringData.DrawerPart dp in ApartmentWiringData.Drawers)
            {
                float err;
                Transform t = FindBest(root, allTransforms, dp.part, null, out err);
                DrawerBinding b = new DrawerBinding();
                b.flag = dp.flag;
                b.target = t;
                b.slide = dp.slide;
                drawerList.Add(b);
                warnings += Log(report, dp.part.label, t, err);
            }
            controller.drawers = drawerList.ToArray();

            {
                float err;
                controller.fridgeDoor = FindBest(root, allTransforms, ApartmentWiringData.FridgeDoor, null, out err);
                controller.fridgeHinge = root.position + ApartmentWiringData.FridgeDoor.extra;
                warnings += Log(report, ApartmentWiringData.FridgeDoor.label, controller.fridgeDoor, err);
            }
            {
                float err;

                controller.fanBlades =
                    FindBest(
                        root,
                        allTransforms,
                        ApartmentWiringData.CeilingFan,
                        "Rotating_fan",
                        out err
                    );

                // Find or create a dedicated pivot object.
                Transform fanPivot = root.Find("Fan Pivot");

                if (fanPivot == null)
                {
                    GameObject pivotObject = new GameObject("Fan Pivot");
                    Undo.RegisterCreatedObjectUndo(
                        pivotObject,
                        "Create ceiling fan pivot"
                    );

                    fanPivot = pivotObject.transform;
                    fanPivot.SetParent(root, false);
                }

                // The wiring data stores the fan center relative to the apartment.
                fanPivot.localPosition =
                    ApartmentWiringData.CeilingFan.extra;

                fanPivot.localRotation = Quaternion.identity;

                controller.fanPivot = fanPivot;

                warnings += Log(
                    report,
                    ApartmentWiringData.CeilingFan.label,
                    controller.fanBlades,
                    err
                );

                report.AppendLine(
                    "Fan Pivot -> " + fanPivot.name +
                    " at " + fanPivot.localPosition
                );
            }
            {
                float err;
                Transform screen = FindBest(root, allTransforms, ApartmentWiringData.TvScreen, null, out err);
                controller.tvScreen = screen != null ? screen.GetComponent<Renderer>() : null;
                if (screen != null && controller.tvScreen == null) { controller.tvScreen = screen.GetComponentInChildren<Renderer>(); }
                warnings += Log(report, ApartmentWiringData.TvScreen.label, screen, err);
            }
            {
                float err;
                controller.easterEgg = FindBest(root, allTransforms, ApartmentWiringData.KitchenEgg, null, out err);
                warnings += Log(report, ApartmentWiringData.KitchenEgg.label, controller.easterEgg, err);
            }

            EditorUtility.SetDirty(controller);

            // ---- sensor on the player, overlay on the game object ----
            PlayerController player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            if (player == null)
            {
                report.AppendLine("WARNING: no PlayerController found, so nothing can aim at anything. Add the player first.");
                warnings++;
            }
            else
            {
                InteractionSensor sensor = player.GetComponent<InteractionSensor>();
                if (sensor == null) sensor = Undo.AddComponent<InteractionSensor>(player.gameObject);
                Undo.RecordObject(sensor, "Set up sensor");
                sensor.player = player;
                sensor.cameraTransform = player.cameraTransform;
                if (player.cameraTransform == null)
                {
                    report.AppendLine("WARNING: the player's Camera Transform slot is empty. Drag the camera into it.");
                    warnings++;
                }
                EditorUtility.SetDirty(sensor);
            }

            GameManager manager = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            GameObject hudHost = manager != null ? manager.gameObject : GameObject.Find("Interaction HUD");
            if (hudHost == null)
            {
                hudHost = new GameObject("Interaction HUD");
                Undo.RegisterCreatedObjectUndo(hudHost, "Create HUD");
            }
            if (hudHost.GetComponent<InteractionHud>() == null) Undo.AddComponent<InteractionHud>(hudHost);

            EditorSceneManager.MarkSceneDirty(apartmentRoot.scene);

            string summary = warnings == 0
                ? "All set. Save the scene (Ctrl+S) and press Play."
                : warnings + " warning(s) - read the list below.";
            Debug.Log("[Sleepwalk] Apartment interactions set up. " + summary + "\n" + report);
            EditorUtility.DisplayDialog("Apartment interactions", summary + "\n\n" + report, "OK");
        }

        static int Log(StringBuilder report, string label, Transform found, float err)
        {
            if (found == null)
            {
                report.AppendLine("NOT FOUND: " + label + " (it will not move).");
                return 1;
            }
            if (err > WarnError)
            {
                report.AppendLine("UNSURE: " + label + " -> " + found.name + " (match is rough; check it).");
                return 1;
            }
            report.AppendLine("OK: " + label + " -> " + found.name);
            return 0;
        }

        /// <summary>
        /// Looks through everything under the apartment for the object whose combined bounding box best matches
        /// the recorded one (same centre, same size). If a name hint is given and a node contains it, that wins.
        /// </summary>
        static Transform FindBest(Transform root, Transform[] all, ApartmentWiringData.Part part, string nameHint, out float bestError)
        {
            Vector3 center = root.position + part.center;
            Transform best = null;
            int bestDepth = int.MaxValue;
            bestError = float.MaxValue;

            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (t == root) continue;
                if (t.GetComponent<ApartmentPoint>() != null || t.name == "Interaction Points") continue;

                Renderer[] renderers = t.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0) continue;

                Bounds b = renderers[0].bounds;
                for (int r = 1; r < renderers.Length; r++) b.Encapsulate(renderers[r].bounds);

                float err = Vector3.Distance(b.center, center) + Vector3.Distance(b.size, part.size);
                if (nameHint != null && t.name.Contains(nameHint) && Vector3.Distance(b.center, center) < 0.5f) err = 0f;

                int depth = Depth(t, root);
                if (err < bestError - 0.005f || (Mathf.Abs(err - bestError) <= 0.005f && depth < bestDepth))
                {
                    best = t;
                    bestError = err;
                    bestDepth = depth;
                }
            }
            return best;
        }

        static int Depth(Transform t, Transform root)
        {
            int d = 0;
            while (t != null && t != root) { d++; t = t.parent; }
            return d;
        }
    }
}
