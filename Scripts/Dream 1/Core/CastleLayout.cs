using System;
using System.Collections.Generic;

namespace Sleepwalk.Dream
{
    /// <summary>What a stretch of castle wall (one 8m bay) is made of.</summary>
    public enum BayKind
    {
        SolidPlain, SolidTapestry, SolidTomb, SolidTorch,
        Window,
        Doorway, DoorwayPortcullis,
        LookoutParapet
    }

    /// <summary>One 8m wall bay on the edge of a room, at a given world position (original game coordinates).</summary>
    public sealed class CastleEdge
    {
        public string RoomId;
        public Dir Dir;
        public int CellOffset;
        public int FloorOffset;
        public BayKind Kind;
        /// <summary>The centre of the bay on the floor, in the original game's world coordinates (z is south).</summary>
        public DVec3 Position;
        /// <summary>Turn of the bay in the original game (north 0, south 180, east -90, west 90 degrees).</summary>
        public double YawDegrees;
    }

    /// <summary>
    /// Works out every wall bay of the castle and what kind it is. This is the tile-set heart of the castle:
    /// the rules are exactly the original game's (windows only where a wall faces open sky, tapestries in churches,
    /// tombs in dungeons, torches on odd bays, doorways wherever two rooms join...).
    /// </summary>
    public static class CastleLayout
    {
        static readonly Dir[] AllDirs = { Dir.North, Dir.South, Dir.East, Dir.West };

        /// <summary>Every grid cell that belongs to a room ("x,y,z").</summary>
        public static HashSet<string> OccupiedCells(GeneratedDream dream)
        {
            HashSet<string> set = new HashSet<string>();
            foreach (DreamRoom r in dream.Rooms)
                for (int dx = 0; dx < r.SpanX; dx++)
                    for (int dy = 0; dy < r.SpanY; dy++)
                        for (int dz = 0; dz < r.SpanZ; dz++)
                            set.Add((r.GridX + dx) + "," + (r.GridY + dy) + "," + (r.GridZ + dz));
            return set;
        }

        public static double YawFor(Dir d)
        {
            switch (d)
            {
                case Dir.North: return 0;
                case Dir.South: return 180;
                case Dir.West: return 90;
                default: return -90;
            }
        }

        public static List<CastleEdge> ResolveEdges(GeneratedDream dream)
        {
            HashSet<string> occupied = OccupiedCells(dream);
            List<CastleEdge> edges = new List<CastleEdge>();
            foreach (DreamRoom room in dream.Rooms)
            {
                if (room.IsCloud) continue;   // the cloud viaduct has no walls
                for (int fo = 0; fo < room.SpanY; fo++)
                {
                    for (int ci = 0; ci < room.SpanX; ci++)
                    {
                        edges.Add(MakeEdge(dream, room, Dir.North, ci, fo, occupied));
                        edges.Add(MakeEdge(dream, room, Dir.South, ci, fo, occupied));
                    }
                    for (int ci = 0; ci < room.SpanZ; ci++)
                    {
                        edges.Add(MakeEdge(dream, room, Dir.West, ci, fo, occupied));
                        edges.Add(MakeEdge(dream, room, Dir.East, ci, fo, occupied));
                    }
                }
            }
            return edges;
        }

        static CastleEdge MakeEdge(GeneratedDream dream, DreamRoom room, Dir dir, int ci, int fo, HashSet<string> occupied)
        {
            double unit = CastleConstants.GridUnit;
            bool isNS = dir == Dir.North || dir == Dir.South;
            double halfX = room.SpanX * unit / 2, halfZ = room.SpanZ * unit / 2;
            double x = isNS ? room.Center.X - halfX + (ci + 0.5) * unit : (dir == Dir.West ? room.Center.X - halfX : room.Center.X + halfX);
            double z = isNS ? (dir == Dir.North ? room.Center.Z - halfZ : room.Center.Z + halfZ) : room.Center.Z - halfZ + (ci + 0.5) * unit;
            double y = room.Elevation + fo * CastleConstants.FloorHeight;

            CastleEdge edge = new CastleEdge
            {
                RoomId = room.Id, Dir = dir, CellOffset = ci, FloorOffset = fo,
                Position = new DVec3(x, y, z), YawDegrees = YawFor(dir),
            };

            // 1. a doorway where two rooms join
            RoomPortal portal = null;
            foreach (RoomPortal p in room.Portals)
                if (p.Dir == dir && p.CellOffset == ci && p.FloorOffset == fo) { portal = p; break; }
            if (portal != null)
            {
                edge.Kind = portal.IsCrouch ? BayKind.DoorwayPortcullis : BayKind.Doorway;
                return edge;
            }

            // 2. the open-air balcony wall of a lookout or belfry
            string variant = room.Variant ?? room.Type.Id();
            if ((variant == "cliffside_lookout" || variant == "bell_belfry") && room.LookoutDir.HasValue && room.LookoutDir.Value == dir)
            {
                edge.Kind = BayKind.LookoutParapet;
                return edge;
            }

            // 3. a real window, only where the wall faces open sky (no room in the next two cells outward)
            int sx = room.SpanX, sz = room.SpanZ;
            int ny = room.GridY + fo;
            int dxOut = dir == Dir.East ? 1 : dir == Dir.West ? -1 : 0;
            int dzOut = dir == Dir.South ? 1 : dir == Dir.North ? -1 : 0;
            int nx = isNS ? room.GridX + ci : (dir == Dir.West ? room.GridX - 1 : room.GridX + sx);
            int nz = isNS ? (dir == Dir.North ? room.GridZ - 1 : room.GridZ + sz) : room.GridZ + ci;
            bool facesOpenSky = !occupied.Contains(nx + "," + ny + "," + nz) &&
                                !occupied.Contains((nx + dxOut) + "," + ny + "," + (nz + dzOut));

            int wallSpan = isNS ? sx : sz;
            bool isCenterBay = ci == wallSpan / 2 || (wallSpan >= 5 && (ci == 1 || ci == wallSpan - 2));
            bool hasPortalOnWall = false;
            foreach (RoomPortal p in room.Portals)
                if (p.Dir == dir && p.FloorOffset == fo) { hasPortalOnWall = true; break; }

            if (facesOpenSky && isCenterBay && !hasPortalOnWall) { edge.Kind = BayKind.Window; return edge; }

            // 4. solid wall, dressed according to the room
            bool tapestryRoom = variant == "colossal_cathedral" || variant == "grand_nave_hall" || variant == "sanctuary_apse";
            bool tombRoom = variant == "dungeon_cellblock" || variant == "sacrificial_hall" || variant == "cistern_vault";
            if (tombRoom && fo == 0 && ci % 2 == 0) edge.Kind = BayKind.SolidTomb;
            else if (tapestryRoom && ci % 2 == 0) edge.Kind = BayKind.SolidTapestry;
            else if (ci % 2 == 1) edge.Kind = BayKind.SolidTorch;
            else edge.Kind = BayKind.SolidPlain;
            return edge;
        }
    }

    /// <summary>An axis-aligned invisible collision box (original game coordinates, so z is south).</summary>
    public struct CollisionBox
    {
        public DVec3 Center;
        public DVec3 Size;
        public string Label;
        public CollisionBox(string label, double cx, double cy, double cz, double sx, double sy, double sz)
        {
            Label = label; Center = new DVec3(cx, cy, cz); Size = new DVec3(sx, sy, sz);
        }
    }

    /// <summary>
    /// The solid shapes of the castle: floors, wall bays, doorway flanks and lintels, portcullises, parapets and the
    /// cloud viaduct. The Unity builder turns each into a BoxCollider. Because this is built from the same edge list as
    /// the visible walls, what you see is what you bump into.
    /// </summary>
    public static class CastleCollision
    {
        public const double DoorOpeningHeight = 4.55;
        public const double PortcullisBottom = 1.3;
        public const double ParapetHeight = 2.6;

        public static List<CollisionBox> Build(GeneratedDream dream, List<CastleEdge> edges)
        {
            List<CollisionBox> boxes = new List<CollisionBox>();
            double fh = CastleConstants.FloorHeight;
            double t = CastleConstants.WallThickness;
            double unit = CastleConstants.GridUnit;
            double doorW = CastleConstants.DoorwayWidth;
            double flankW = (unit - doorW) / 2;
            double flankOff = (doorW + flankW) / 2;

            foreach (DreamRoom room in dream.Rooms)
            {
                if (room.IsCloud) { CloudBoxes(room, boxes); continue; }
                // the floor of the room (1m thick, top surface at the room's elevation)
                boxes.Add(new CollisionBox(room.Id + " floor", room.Center.X, room.Elevation - 0.5, room.Center.Z,
                    room.SpanX * unit, 1.0, room.SpanZ * unit));
            }

            foreach (CastleEdge e in edges)
            {
                bool alongX = e.Dir == Dir.North || e.Dir == Dir.South;
                double px = e.Position.X, py = e.Position.Y, pz = e.Position.Z;
                string label = e.RoomId + " " + e.Dir.Id() + e.CellOffset + "/" + e.FloorOffset + " " + e.Kind;

                // helper: a box along the wall; "along" = position along the wall, width = length along the wall
                Action<double, double, double, double, double> add = (along, width, y0, y1, thick) =>
                {
                    double cy = (y0 + y1) / 2, h = y1 - y0;
                    if (alongX) boxes.Add(new CollisionBox(label, px + along, py + cy, pz, width, h, thick));
                    else boxes.Add(new CollisionBox(label, px, py + cy, pz + along, thick, h, width));
                };

                switch (e.Kind)
                {
                    case BayKind.Doorway:
                    case BayKind.DoorwayPortcullis:
                        add(-flankOff, flankW, 0, fh, t);                  // left flank wall
                        add(flankOff, flankW, 0, fh, t);                   // right flank wall
                        add(0, doorW, DoorOpeningHeight, fh, t);           // wall above the doorway
                        if (e.Kind == BayKind.DoorwayPortcullis)
                            add(0, doorW, PortcullisBottom, DoorOpeningHeight, t);   // the lowered gate: you must crouch under it
                        break;
                    case BayKind.LookoutParapet:
                        add(0, unit, 0, ParapetHeight, t);                 // low wall you cannot climb over
                        add(-unit / 2 + 0.36, 0.72, ParapetHeight, fh, t); // end pier
                        add(0, unit, fh - 0.76, fh, t);                    // beam across the top
                        break;
                    default:
                        add(0, unit, 0, fh, t);                            // solid wall or window
                        break;
                }
            }
            return boxes;
        }

        static void CloudBoxes(DreamRoom room, List<CollisionBox> boxes)
        {
            double cx = room.Center.X, cy = room.Elevation, cz = room.Center.Z;
            // the floating central island (top surface at the room's elevation)
            boxes.Add(new CollisionBox(room.Id + " cloud island", cx, cy - 0.5, cz, 6.6, 0.9, 6.6));
            // a stone ledge at every doorway so you can step onto the bridge
            foreach (RoomPortal p in room.Portals)
            {
                double lx = p.WorldX - cx, lz = p.WorldZ - cz;
                bool isNS = p.Dir == Dir.North || p.Dir == Dir.South;
                double inward = (p.Dir == Dir.North || p.Dir == Dir.West) ? 1.6 : -1.6;
                double bx = isNS ? lx : lx + inward;
                double bz = isNS ? lz + inward : lz;
                boxes.Add(new CollisionBox(room.Id + " ledge " + p.Dir.Id(), cx + bx, cy - 0.4, cz + bz,
                    isNS ? 4.6 : 3.2, 0.8, isNS ? 3.2 : 4.6));
            }
        }
    }
}
