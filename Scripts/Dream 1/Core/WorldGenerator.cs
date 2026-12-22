using System;
using System.Collections.Generic;
using System.Linq;

namespace Sleepwalk.Dream
{
    /// <summary>One castle inside the world (the central monastery, or an area built around it).</summary>
    public sealed class WorldRegion
    {
        public AreaId Area;
        public GeneratedDream Dream;
        public string Prefix;
        /// <summary>How far this castle was moved from where it was generated (grid cells / floors).</summary>
        public int OffsetX, OffsetY, OffsetZ;
        /// <summary>True when you can walk from the central castle into it.</summary>
        public bool Connected;
        /// <summary>The corridor room that joins it to the centre (null if not connected).</summary>
        public string LinkRoomId;
    }

    /// <summary>The whole expanded world: a central castle with a themed castle in each direction.</summary>
    public sealed class GeneratedWorld
    {
        public long Seed;
        public readonly List<WorldRegion> Regions = new List<WorldRegion>();
        public readonly List<DreamRoom> Links = new List<DreamRoom>();
        /// <summary>Everything of every castle plus the corridors in one list, ready for the builder.</summary>
        public GeneratedDream Merged;

        public WorldRegion Find(AreaId area)
        {
            for (int i = 0; i < Regions.Count; i++) if (Regions[i].Area == area) return Regions[i];
            return null;
        }
    }

    /// <summary>
    /// Builds the expanded world. The central Old Monastery is exactly the original castle for the seed.
    /// Each other area is another full castle generated from a seed of its own, moved into place and joined to the centre
    /// by a 4-cell corridor at a doorway on the side facing it. Every area keeps the same rooms but has its own colours.
    /// </summary>
    public static class WorldGenerator
    {
        const int CorridorLength = 4;

        sealed class Gate
        {
            public DreamRoom Room;
            public int Cell;
            public double Score;
        }

        public static GeneratedWorld Generate(long seed, GenerationSettings settings = null, bool includeAreas = true)
        {
            GeneratedWorld world = new GeneratedWorld { Seed = seed };

            GeneratedDream hub = CastleGenerator.GenerateDream1(seed, settings);
            foreach (DreamRoom r in hub.Rooms) r.Area = AreaId.OldMonastery;
            world.Regions.Add(new WorldRegion { Area = AreaId.OldMonastery, Dream = hub, Prefix = "", Connected = true });

            if (includeAreas)
            {
                HashSet<string> worldCells = CastleLayout.OccupiedCells(hub);
                HashSet<string> hubFree = WalkableWithoutKeys(hub);

                AreaId[] sideAreas = { AreaId.ClockTower, AreaId.CliffsideCaves, AreaId.OldHouse, AreaId.Catacombs };
                for (int k = 0; k < sideAreas.Length; k++)
                    AddSideArea(world, hub, hubFree, sideAreas[k], seed + (k + 1) * 104729L, settings, worldCells);

                AddSunkenCity(world, seed + 5 * 104729L, settings, worldCells);
            }

            world.Merged = Merge(world, hub);
            return world;
        }

        // ------------------------------------------------------------------------------------ side areas

        static void AddSideArea(GeneratedWorld world, GeneratedDream hub, HashSet<string> hubFree, AreaId area, long baseSeed,
            GenerationSettings settings, HashSet<string> worldCells)
        {
            AreaInfo info = Areas.Get(area);
            Dir side = info.Side.Value;
            Dir opposite = Opposite(side);

            List<Gate> hubGates = FindGates(hub, side, hubFree, CastleLayout.OccupiedCells(hub)).Take(8).ToList();
            if (hubGates.Count == 0) return;

            for (int attempt = 0; attempt < 40; attempt++)
            {
                GeneratedDream raw = CastleGenerator.GenerateDream1(baseSeed + attempt * 7919L, settings);
                HashSet<string> rawCells = CastleLayout.OccupiedCells(raw);
                HashSet<string> rawFree = WalkableWithoutKeys(raw);
                List<Gate> regionGates = FindGates(raw, opposite, rawFree, rawCells).Take(8).ToList();

                foreach (Gate hg in hubGates)
                {
                    foreach (Gate rg in regionGates)
                    {
                        int dx, dz, corridorX, corridorZ;
                        bool alongZ = side == Dir.North || side == Dir.South;
                        Layout(side, hg, rg, out dx, out dz, out corridorX, out corridorZ);

                        if (!Fits(raw, dx, 0, dz, worldCells, corridorX, corridorZ, alongZ)) continue;

                        // success: place the castle and the corridor
                        GeneratedDream region = DreamTransform.Clone(raw, info.Prefix, dx, 0, dz, area);
                        DreamRoom gateRoom = region.FindRoom(info.Prefix + rg.Room.Id);
                        DreamRoom hubRoom = hg.Room;

                        DreamRoom link = MakeLink("link_" + info.Prefix.TrimEnd('_'), alongZ, corridorX, corridorZ, area, hubRoom.Depth + 1);
                        AddPortal(hubRoom, side, hg.Cell, link);
                        AddPortal(link, opposite, 0, hubRoom);
                        AddPortal(link, side, 0, gateRoom);
                        AddPortal(gateRoom, opposite, rg.Cell, link);

                        foreach (string cell in CastleLayout.OccupiedCells(region)) worldCells.Add(cell);
                        foreach (string cell in CorridorCells(alongZ, corridorX, corridorZ)) worldCells.Add(cell);

                        world.Links.Add(link);
                        world.Regions.Add(new WorldRegion
                        {
                            Area = area, Dream = region, Prefix = info.Prefix, OffsetX = dx, OffsetY = 0, OffsetZ = dz,
                            Connected = true, LinkRoomId = link.Id,
                        });
                        return;
                    }
                }
            }
        }

        /// <summary>Works out where to move the new castle so its gate faces ours across a 4-cell corridor.</summary>
        static void Layout(Dir side, Gate hg, Gate rg, out int dx, out int dz, out int corridorX, out int corridorZ)
        {
            DreamRoom h = hg.Room, q = rg.Room;
            switch (side)
            {
                case Dir.South:
                    corridorX = h.GridX + hg.Cell; corridorZ = h.GridZ + h.SpanZ;
                    dx = corridorX - (q.GridX + rg.Cell); dz = corridorZ + CorridorLength - q.GridZ;
                    break;
                case Dir.North:
                    corridorX = h.GridX + hg.Cell; corridorZ = h.GridZ - CorridorLength;
                    dx = corridorX - (q.GridX + rg.Cell); dz = corridorZ - (q.GridZ + q.SpanZ);
                    break;
                case Dir.East:
                    corridorX = h.GridX + h.SpanX; corridorZ = h.GridZ + hg.Cell;
                    dx = corridorX + CorridorLength - q.GridX; dz = corridorZ - (q.GridZ + rg.Cell);
                    break;
                default: // West
                    corridorX = h.GridX - CorridorLength; corridorZ = h.GridZ + hg.Cell;
                    dx = corridorX - (q.GridX + q.SpanX); dz = corridorZ - (q.GridZ + rg.Cell);
                    break;
            }
        }

        static IEnumerable<string> CorridorCells(bool alongZ, int cx, int cz)
        {
            for (int i = 0; i < CorridorLength; i++)
                yield return alongZ ? cx + ",0," + (cz + i) : (cx + i) + ",0," + cz;
        }

        /// <summary>The moved castle and the corridor must not touch anything that is already there.</summary>
        static bool Fits(GeneratedDream raw, int dx, int dy, int dz, HashSet<string> worldCells, int corridorX, int corridorZ, bool alongZ)
        {
            HashSet<string> shifted = new HashSet<string>();
            foreach (DreamRoom r in raw.Rooms)
                for (int x = 0; x < r.SpanX; x++)
                    for (int y = 0; y < r.SpanY; y++)
                        for (int z = 0; z < r.SpanZ; z++)
                        {
                            string key = (r.GridX + x + dx) + "," + (r.GridY + y + dy) + "," + (r.GridZ + z + dz);
                            if (worldCells.Contains(key)) return false;
                            shifted.Add(key);
                        }
            foreach (string cell in CorridorCells(alongZ, corridorX, corridorZ))
                if (worldCells.Contains(cell) || shifted.Contains(cell)) return false;
            return true;
        }

        // ------------------------------------------------------------------------------------ the area below

        static void AddSunkenCity(GeneratedWorld world, long seed, GenerationSettings settings, HashSet<string> worldCells)
        {
            AreaInfo info = Areas.Get(AreaId.SunkenCity);
            GeneratedDream raw = CastleGenerator.GenerateDream1(seed, settings);
            // three floors down, straight under the central castle (the two never share a grid cell)
            GeneratedDream region = DreamTransform.Clone(raw, info.Prefix, 0, -3, 0, AreaId.SunkenCity);
            foreach (string cell in CastleLayout.OccupiedCells(region)) worldCells.Add(cell);
            // NOT connected yet: it needs a staircase down, which arrives with the stairs step
            world.Regions.Add(new WorldRegion { Area = AreaId.SunkenCity, Dream = region, Prefix = info.Prefix, OffsetY = -3, Connected = false });
        }

        // ------------------------------------------------------------------------------------ gates

        /// <summary>
        /// Rooms with a free wall cell on the given side that the player can walk to from the start without any key,
        /// ground floor only. The most outward-facing rooms come first.
        /// </summary>
        static List<Gate> FindGates(GeneratedDream d, Dir side, HashSet<string> reachable, HashSet<string> cells)
        {
            List<Gate> gates = new List<Gate>();
            foreach (DreamRoom r in d.Rooms)
            {
                if (r.IsCloud || r.Elevation != 0 || !reachable.Contains(r.Id)) continue;
                if (r.Type != RoomType.Hallway && r.Type != RoomType.GrandHall && r.Type != RoomType.StatueGallery && r.Type != RoomType.Catacomb) continue;

                bool alongX = side == Dir.North || side == Dir.South;
                int len = alongX ? r.SpanX : r.SpanZ;
                for (int ci = 0; ci < len; ci++)
                {
                    bool taken = false;
                    foreach (RoomPortal p in r.Portals)
                        if (p.Dir == side && p.CellOffset == ci && p.FloorOffset == 0) { taken = true; break; }
                    if (taken) continue;

                    int ox, oz;
                    OutsideCell(r, side, ci, out ox, out oz);
                    if (cells.Contains(ox + ",0," + oz)) continue;

                    double score = side == Dir.North ? -r.GridZ : side == Dir.South ? r.GridZ + r.SpanZ : side == Dir.West ? -r.GridX : r.GridX + r.SpanX;
                    gates.Add(new Gate { Room = r, Cell = ci, Score = score });
                }
            }
            return gates.OrderByDescending(g => g.Score).ThenBy(g => g.Room.Id, StringComparer.Ordinal).ThenBy(g => g.Cell).ToList();
        }

        static void OutsideCell(DreamRoom r, Dir side, int ci, out int x, out int z)
        {
            switch (side)
            {
                case Dir.North: x = r.GridX + ci; z = r.GridZ - 1; break;
                case Dir.South: x = r.GridX + ci; z = r.GridZ + r.SpanZ; break;
                case Dir.West: x = r.GridX - 1; z = r.GridZ + ci; break;
                default: x = r.GridX + r.SpanX; z = r.GridZ + ci; break;
            }
        }

        /// <summary>The rooms you can reach from the start on foot on the ground floor without opening any locked door.</summary>
        public static HashSet<string> WalkableWithoutKeys(GeneratedDream d)
        {
            HashSet<string> locked = new HashSet<string>();
            foreach (DreamDoor door in d.Doors)
                if (!door.Unlocked && door.FromRoomId != door.ToRoomId) locked.Add(EdgeKey(door.FromRoomId, door.ToRoomId));

            HashSet<string> seen = new HashSet<string>();
            DreamRoom start = d.Rooms.FirstOrDefault(r => r.Type == RoomType.Start);
            if (start == null) return seen;
            Stack<DreamRoom> stack = new Stack<DreamRoom>();
            seen.Add(start.Id);
            stack.Push(start);
            while (stack.Count > 0)
            {
                DreamRoom r = stack.Pop();
                foreach (RoomPortal p in r.Portals)
                {
                    if (p.FloorOffset != 0 || locked.Contains(EdgeKey(r.Id, p.TargetRoomId))) continue;
                    DreamRoom t = d.FindRoom(p.TargetRoomId);
                    if (t == null || t.IsCloud || r.IsCloud || t.Elevation != 0 || r.Elevation != 0) continue;
                    if (seen.Add(t.Id)) stack.Push(t);
                }
            }
            return seen;
        }

        // ------------------------------------------------------------------------------------ small helpers

        static string EdgeKey(string a, string b) { return string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a; }

        static Dir Opposite(Dir d)
        {
            switch (d)
            {
                case Dir.North: return Dir.South;
                case Dir.South: return Dir.North;
                case Dir.East: return Dir.West;
                default: return Dir.East;
            }
        }

        static DreamRoom MakeLink(string id, bool alongZ, int gx, int gz, AreaId area, int depth)
        {
            CastleRoomTemplate tpl = CastleTemplates.ByVariant(alongZ ? "north_corridor" : "long_corridor");
            double wx = tpl.SpanX * CastleConstants.GridUnit, wz = tpl.SpanZ * CastleConstants.GridUnit;
            return new DreamRoom
            {
                Id = id, Type = RoomType.Hallway, Variant = tpl.Variant,
                GridX = gx, GridY = 0, GridZ = gz, SpanX = tpl.SpanX, SpanY = tpl.SpanY, SpanZ = tpl.SpanZ,
                Elevation = 0,
                Center = new DVec3(gx * CastleConstants.GridUnit + wx / 2, 0, gz * CastleConstants.GridUnit + wz / 2),
                Size = new DVec3(wx, tpl.SpanY * CastleConstants.FloorHeight, wz),
                Depth = depth, Area = area,
            };
        }

        static void AddPortal(DreamRoom room, Dir dir, int cell, DreamRoom target)
        {
            DVec3 pos = CastleGenerator.PortalWorldPos(room, dir, cell, 0);
            room.Portals.Add(new RoomPortal
            {
                Dir = dir, CellOffset = cell, FloorOffset = 0, TargetRoomId = target.Id,
                WorldX = pos.X, WorldY = pos.Y, WorldZ = pos.Z,
            });
            if (room.Connections.Get(dir) == null) room.Connections.Set(dir, target.Id);
        }

        static GeneratedDream Merge(GeneratedWorld world, GeneratedDream hub)
        {
            GeneratedDream m = new GeneratedDream { Seed = world.Seed, DreamLevel = 1, SpawnPoint = hub.SpawnPoint, ExitDoorId = hub.ExitDoorId };
            foreach (WorldRegion region in world.Regions)
            {
                GeneratedDream d = region.Dream;
                m.Rooms.AddRange(d.Rooms); m.Doors.AddRange(d.Doors); m.Pickups.AddRange(d.Pickups); m.Chests.AddRange(d.Chests);
                m.Mouths.AddRange(d.Mouths); m.Statues.AddRange(d.Statues); m.SymbolClues.AddRange(d.SymbolClues);
                m.EntitySpawns.AddRange(d.EntitySpawns); m.NeutralCreatures.AddRange(d.NeutralCreatures); m.CrouchEdges.AddRange(d.CrouchEdges);
            }
            m.Rooms.AddRange(world.Links);
            m.SelectedEntityTypes.AddRange(hub.SelectedEntityTypes);
            return m;
        }
    }
}
