using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Sleepwalk.Dream.EditorTools
{
    /// <summary>
    /// Menu: Sleepwalk > Castle > Create Castle Kit.
    /// Looks through your project for the room models (room_*.glb) and the wall pieces (bay_*.glb) by file name and
    /// fills in a CastleKit asset for you. It also works out whether your importer left the models lying on their side
    /// (or turned some other way) and records the turn needed to stand them up. Run it again any time you add or
    /// replace models.
    /// </summary>
    public static class CastleKitCreator
    {
        const string KitPath = "Assets/Sleepwalk/Data/CastleKit.asset";

        [MenuItem("Sleepwalk/Castle/Create Castle Kit")]
        public static void Create()
        {
            CastleKit kit = AssetDatabase.LoadAssetAtPath<CastleKit>(KitPath);
            if (kit == null)
            {
                Directory.CreateDirectory(Path.Combine(Application.dataPath, "Sleepwalk/Data"));
                kit = ScriptableObject.CreateInstance<CastleKit>();
                AssetDatabase.CreateAsset(kit, KitPath);
            }

            Undo.RecordObject(kit, "Fill castle kit");
            var oldFixes = new Dictionary<string, Vector3>();
            foreach (CastleKit.ShellEntry old in kit.roomShells) oldFixes[old.variant] = old.rotationFix;

            kit.roomShells.Clear();
            foreach (CastleRoomTemplate t in CastleTemplates.All)
            {
                if (t.IsCloud) continue;
                GameObject shell = FindModel("room_" + t.Variant);
                if (shell == null) continue;
                CastleKit.ShellEntry entry = new CastleKit.ShellEntry();
                entry.variant = t.Variant;
                entry.prefab = shell;
                Vector3 kept;
                entry.rotationFix = oldFixes.TryGetValue(t.Variant, out kept) ? kept : Vector3.zero;
                kit.roomShells.Add(entry);
            }
            kit.bayPlain = FindModel("bay_solid_plain");
            kit.bayTapestry = FindModel("bay_solid_tapestry");
            kit.bayTomb = FindModel("bay_solid_tomb");
            kit.bayTorch = FindModel("bay_solid_torch");
            kit.bayWindow = FindModel("bay_window");
            kit.doorwayOpen = FindModel("bay_doorway_open");
            kit.doorwayPortcullis = FindModel("bay_doorway_portcullis");
            kit.lookoutParapet = FindModel("bay_lookout_parapet");
            kit.EnsureThemes();

            StringBuilder msg = new StringBuilder();
            if (!kit.lockOrientation) DetectOrientation(kit, msg);
            else msg.AppendLine("Orientation: kept your own numbers (Lock Orientation is ticked).");

            EditorUtility.SetDirty(kit);
            AssetDatabase.SaveAssets();
            Selection.activeObject = kit;
            EditorGUIUtility.PingObject(kit);

            List<string> missing = kit.FindMissing();
            if (missing.Count == 0) msg.Insert(0, "The Castle Kit is complete (21 room shells and 8 wall pieces).\n\n");
            else
            {
                msg.Insert(0, "Kit saved at " + KitPath + ", but these are still missing:\n" + string.Join("\n", missing.ConvertAll(m => " - " + m).ToArray()) +
                              "\n\nImport those .glb files into your project and run this again.\n\n");
            }
            Debug.Log("[Sleepwalk] " + msg);
            EditorUtility.DisplayDialog("Castle Kit", msg.ToString(), "OK");
        }

        // ---------------------------------------------------------------------------------------------
        //  orientation detection
        // ---------------------------------------------------------------------------------------------

        static void DetectOrientation(CastleKit kit, StringBuilder msg)
        {
            // ---- wall pieces: every bay is 8m wide and 6.8m tall with its pivot on the floor ----
            Vector3 bayFix = Vector3.zero;
            bool bayFound = false;
            if (kit.bayPlain != null)
            {
                Bounds b;
                if (Measure(kit.bayPlain, out b))
                {
                    Quaternion q;
                    if (FindBayRotation(b, out q)) { bayFix = Normalize(q.eulerAngles); bayFound = true; }
                }
            }
            kit.bayRotationFix = bayFix;
            if (!bayFound) msg.AppendLine("Walls: could not work out the orientation from the model's size. Set 'Bay Rotation Fix' by hand if they look wrong.");
            else if (bayFix == Vector3.zero) msg.AppendLine("Walls: already upright.");
            else msg.AppendLine("Walls: were turned " + bayFix + " - fixed automatically.");

            // ---- room shells: size must match the room's grid size ----
            int fixedCount = 0, unsure = 0;
            foreach (CastleKit.ShellEntry e in kit.roomShells)
            {
                CastleRoomTemplate t = CastleTemplates.ByVariant(e.variant);
                Bounds b;
                if (t == null || !Measure(e.prefab, out b)) { unsure++; continue; }
                Quaternion q;
                if (FindShellRotation(b, t, out q)) { e.rotationFix = Normalize(q.eulerAngles); if (e.rotationFix != Vector3.zero) fixedCount++; }
                else unsure++;
            }
            msg.AppendLine("Room shells: " + fixedCount + " needed turning upright (done)" + (unsure > 0 ? ", " + unsure + " could not be measured (check them by hand)." : "."));
        }

        /// <summary>The world-space box around a model exactly as the castle builder will place it (rotation kept, position zero).</summary>
        static bool Measure(GameObject prefab, out Bounds bounds)
        {
            bounds = new Bounds();
            GameObject tmp = (GameObject)Object.Instantiate(prefab);
            tmp.transform.position = Vector3.zero;
            Renderer[] rs = tmp.GetComponentsInChildren<Renderer>();
            bool ok = rs.Length > 0;
            if (ok)
            {
                bounds = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) bounds.Encapsulate(rs[i].bounds);
            }
            Object.DestroyImmediate(tmp);
            return ok;
        }

        /// <summary>The 24 ways to turn something by whole quarter-turns.</summary>
        static List<Quaternion> QuarterTurns()
        {
            List<Quaternion> list = new List<Quaternion>();
            for (int x = 0; x < 4; x++)
                for (int y = 0; y < 4; y++)
                    for (int z = 0; z < 4; z++)
                    {
                        Quaternion q = Quaternion.Euler(x * 90f, y * 90f, z * 90f);
                        bool duplicate = false;
                        foreach (Quaternion e in list) if (Mathf.Abs(Quaternion.Dot(e, q)) > 0.999f) { duplicate = true; break; }
                        if (!duplicate) list.Add(q);
                    }
            return list;
        }

        static Bounds Turn(Bounds b, Quaternion q)
        {
            Vector3 c = b.center, e = b.extents;
            Bounds r = new Bounds(q * (c + new Vector3(-e.x, -e.y, -e.z)), Vector3.zero);
            for (int i = 1; i < 8; i++)
            {
                Vector3 corner = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                r.Encapsulate(q * corner);
            }
            return r;
        }

        static bool FindBayRotation(Bounds b, out Quaternion best)
        {
            best = Quaternion.identity;
            float bestAngle = float.MaxValue;
            foreach (Quaternion q in QuarterTurns())
            {
                Bounds r = Turn(b, q);
                bool sizeOk = Mathf.Abs(r.size.x - 8f) < 0.5f && Mathf.Abs(r.size.y - 6.8f) < 0.5f;
                bool standingOnFloor = r.center.y > 1f;                 // the piece rises from the floor
                if (!sizeOk || !standingOnFloor) continue;
                float angle = Quaternion.Angle(Quaternion.identity, q);
                if (angle < bestAngle) { bestAngle = angle; best = q; }
            }
            return bestAngle < float.MaxValue;
        }

        static bool FindShellRotation(Bounds b, CastleRoomTemplate t, out Quaternion best)
        {
            best = Quaternion.identity;
            float bestAngle = float.MaxValue;
            float wantX = t.SpanX * 8f, wantZ = t.SpanZ * 8f;
            foreach (Quaternion q in QuarterTurns())
            {
                Bounds r = Turn(b, q);
                bool sizeOk = Mathf.Abs(r.size.x - wantX) < 1f && Mathf.Abs(r.size.z - wantZ) < 1f && r.size.y > 5f && r.size.y < 16f;
                bool standingOnFloor = r.center.y > 0.5f;
                if (!sizeOk || !standingOnFloor) continue;
                float angle = Quaternion.Angle(Quaternion.identity, q);
                if (angle < bestAngle) { bestAngle = angle; best = q; }
            }
            return bestAngle < float.MaxValue;
        }

        static Vector3 Normalize(Vector3 e)
        {
            return new Vector3(Wrap(e.x), Wrap(e.y), Wrap(e.z));
        }

        static float Wrap(float a)
        {
            a = Mathf.Round(a / 90f) * 90f;
            while (a > 180f) a -= 360f;
            while (a <= -180f) a += 360f;
            return a == 0f ? 0f : a;
        }

        /// <summary>Finds a model whose file name (without .glb) is exactly the given name.</summary>
        static GameObject FindModel(string fileName)
        {
            foreach (string guid in AssetDatabase.FindAssets(fileName))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != fileName) continue;
                string ext = Path.GetExtension(path).ToLowerInvariant();
                if (ext != ".glb" && ext != ".gltf" && ext != ".fbx" && ext != ".prefab") continue;
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go != null) return go;
            }
            return null;
        }
    }
}
