using System.Collections.Generic;
using UnityEngine;

namespace Sleepwalk.Dream
{
    /// <summary>A castle (or a whole world of castles) that has been built into the scene.</summary>
    public sealed class CastleInstance
    {
        public GeneratedDream dream;
        public GameObject root;
        public Vector3 origin;
        public readonly List<RoomView> rooms = new List<RoomView>();

        /// <summary>Original game position (x, y, z-south) to a Unity world position.</summary>
        public Vector3 ToWorld(DVec3 p)
        {
            return origin + new Vector3((float)p.X, (float)p.Y, -(float)p.Z);
        }

        public RoomView FindRoom(string id)
        {
            for (int i = 0; i < rooms.Count; i++) if (rooms[i].room.Id == id) return rooms[i];
            return null;
        }
    }

    /// <summary>One built room: its objects, its size in the world, and the things needed to hide it when you are far away.</summary>
    public sealed class RoomView
    {
        public DreamRoom room;
        public Transform transform;
        public Renderer[] renderers;
        public Vector3 center;
        public float halfX, halfZ, minY, maxY;
        public float visibleRadius;
    }

    /// <summary>
    /// Turns a generated castle (pure data) into real objects: room shells, wall pieces from the kit, and invisible
    /// collision boxes. It places every piece at the position the original game used, and gives each area its colours.
    /// </summary>
    public static class CastleBuilder
    {
        public static CastleInstance Build(GeneratedDream dream, CastleKit kit, Vector3 origin, bool castShadows = true)
        {
            CastleInstance castle = new CastleInstance();
            castle.dream = dream;
            castle.origin = origin;
            castle.root = new GameObject("Castle (seed " + dream.Seed + ")");
            castle.root.transform.position = origin;

            CastleAppearance look = new CastleAppearance();
            Quaternion bayFix = Quaternion.Euler(kit.bayRotationFix);

            List<CastleEdge> edges = CastleLayout.ResolveEdges(dream);
            Dictionary<string, List<CastleEdge>> edgesByRoom = new Dictionary<string, List<CastleEdge>>();
            foreach (CastleEdge e in edges)
            {
                List<CastleEdge> list;
                if (!edgesByRoom.TryGetValue(e.RoomId, out list)) { list = new List<CastleEdge>(); edgesByRoom[e.RoomId] = list; }
                list.Add(e);
            }

            // one group per area keeps the Hierarchy tidy
            Dictionary<AreaId, Transform> areaGroups = new Dictionary<AreaId, Transform>();

            foreach (DreamRoom room in dream.Rooms)
            {
                Transform areaGroup;
                if (!areaGroups.TryGetValue(room.Area, out areaGroup))
                {
                    GameObject g = new GameObject("Area: " + Areas.Get(room.Area).Name);
                    g.transform.SetParent(castle.root.transform, false);
                    areaGroup = g.transform;
                    areaGroups[room.Area] = areaGroup;
                }
                AreaTheme theme = kit.GetTheme(room.Area);

                GameObject roomGo = new GameObject(room.Id + " (" + room.Variant + ")");
                roomGo.transform.SetParent(areaGroup, false);
                roomGo.transform.position = castle.ToWorld(room.Center);

                if (room.IsCloud)
                {
                    BuildCloudRoom(room, roomGo.transform, theme);
                }
                else
                {
                    GameObject shellPrefab = kit.GetShell(room.Variant);
                    if (shellPrefab != null)
                    {
                        GameObject shell = (GameObject)Object.Instantiate(shellPrefab, roomGo.transform);
                        shell.name = "Shell";
                        // keep whatever turn the imported model came with, then add the automatic "stand upright" fix
                        shell.transform.localPosition = Vector3.zero;
                        shell.transform.localRotation = Quaternion.Euler(kit.GetShellFix(room.Variant)) * shell.transform.localRotation;
                        look.Apply(shell, theme, true);   // the original showed ceilings and walls from both sides
                    }
                    else Debug.LogWarning("[Castle] No shell model for room type '" + room.Variant + "' (check the Castle Kit).");

                    List<CastleEdge> roomEdges;
                    if (edgesByRoom.TryGetValue(room.Id, out roomEdges))
                    {
                        foreach (CastleEdge e in roomEdges)
                        {
                            GameObject prefab = kit.GetBay(e.Kind);
                            if (prefab == null) continue;
                            GameObject bay = (GameObject)Object.Instantiate(prefab, roomGo.transform);
                            bay.name = e.Kind + " " + e.Dir + e.CellOffset;
                            Quaternion imported = bay.transform.rotation;           // the model's own turn (room group is not rotated)
                            // the original's yaw turns counter-clockwise from above; Unity's turns clockwise, so the sign flips
                            Quaternion yaw = Quaternion.Euler(0f, (float)-e.YawDegrees, 0f);
                            bay.transform.SetPositionAndRotation(castle.ToWorld(e.Position), yaw * bayFix * imported);
                            look.Apply(bay, theme, false);
                        }
                    }
                }

                RoomView view = new RoomView();
                view.room = room;
                view.transform = roomGo.transform;
                view.center = roomGo.transform.position;
                view.renderers = roomGo.GetComponentsInChildren<Renderer>();
                view.halfX = (float)(room.Size.X / 2);
                view.halfZ = (float)(room.Size.Z / 2);
                view.minY = view.center.y;
                view.maxY = view.center.y + (float)room.Size.Y;
                view.visibleRadius = Mathf.Sqrt(view.halfX * view.halfX + view.halfZ * view.halfZ) + 64f;
                castle.rooms.Add(view);
            }

            // ---- invisible collision for the floors and walls ----
            GameObject collisionRoot = new GameObject("Collision");
            collisionRoot.transform.SetParent(castle.root.transform, false);
            foreach (CollisionBox box in CastleCollision.Build(dream, edges))
            {
                GameObject go = new GameObject(box.Label);
                go.transform.SetParent(collisionRoot.transform, false);
                go.transform.position = castle.ToWorld(box.Center);
                BoxCollider col = go.AddComponent<BoxCollider>();
                col.size = new Vector3((float)box.Size.X, (float)box.Size.Y, (float)box.Size.Z);
            }

            if (!castShadows) DisableShadows(castle.root);
            return castle;
        }

        // ---------------------------------------------------------------------------------------------

        /// <summary>The floating Ruined Cloud Viaduct: a stone island, cloud puffs and a ledge at every doorway.</summary>
        static void BuildCloudRoom(DreamRoom room, Transform parent, AreaTheme theme)
        {
            Color stone = CastleAppearance.Tinted(new Color(0.56f, 0.53f, 0.47f), theme);
            Color cloud = new Color(0.96f, 0.97f, 0.99f);
            Piece(parent, "Island", PrimitiveType.Cube, new Vector3(0f, -0.5f, 0f), new Vector3(6.6f, 0.9f, 6.6f), stone);
            Vector3[] puffs = { new Vector3(-3.2f, -0.9f, 3.2f), new Vector3(3.2f, -0.9f, 3.2f), new Vector3(-3.2f, -0.9f, -3.2f), new Vector3(3.2f, -0.9f, -3.2f), new Vector3(0f, -1.6f, 0f) };
            foreach (Vector3 p in puffs) Piece(parent, "Cloud", PrimitiveType.Sphere, p, Vector3.one * 3.6f, cloud);
            // four broken pillars (height values from the original; z mirrored for Unity)
            float[][] pillars = { new[] { -2.9f, 2.9f, 3.8f }, new[] { 2.9f, 2.9f, 5.1f }, new[] { -2.9f, -2.9f, 2.9f }, new[] { 2.9f, -2.9f, 4.4f } };
            foreach (float[] p in pillars) Piece(parent, "Pillar", PrimitiveType.Cube, new Vector3(p[0], p[2] / 2f, -p[1]), new Vector3(0.72f, p[2], 0.72f), stone);

            foreach (RoomPortal portal in room.Portals)
            {
                float lx = (float)(portal.WorldX - room.Center.X);
                float lz = (float)(portal.WorldZ - room.Center.Z);
                bool isNS = portal.Dir == Dir.North || portal.Dir == Dir.South;
                float inward = (portal.Dir == Dir.North || portal.Dir == Dir.West) ? 1.6f : -1.6f;
                float bx = isNS ? lx : lx + inward;
                float bz = isNS ? lz + inward : lz;
                Piece(parent, "Ledge", PrimitiveType.Cube, new Vector3(bx, -0.4f, -bz),
                    isNS ? new Vector3(4.6f, 0.8f, 3.2f) : new Vector3(3.2f, 0.8f, 4.6f), stone);
            }
        }

        static void Piece(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.Destroy(c);      // collision comes from the shared collision list
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material.color = color;
        }

        static void DisableShadows(GameObject root)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    /// <summary>Hides far-away rooms so the huge castle stays fast (same idea as the original game).</summary>
    public sealed class RoomCuller : MonoBehaviour
    {
        public CastleInstance castle;
        public Transform viewer;
        float timer;

        void Update()
        {
            if (castle == null || viewer == null) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = 0.25f;

            Vector3 p = viewer.position;
            foreach (RoomView room in castle.rooms)
            {
                float dx = p.x - room.center.x;
                float dz = p.z - room.center.z;
                bool visible = dx * dx + dz * dz <= room.visibleRadius * room.visibleRadius;
                for (int i = 0; i < room.renderers.Length; i++)
                    if (room.renderers[i] != null && room.renderers[i].enabled != visible) room.renderers[i].enabled = visible;
            }
        }
    }
}
