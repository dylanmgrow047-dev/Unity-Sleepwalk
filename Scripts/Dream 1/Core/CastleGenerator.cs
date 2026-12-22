using System;
using System.Collections.Generic;
using System.Linq;

namespace Sleepwalk.Dream
{
    /// <summary>
    /// Builds a Dream I castle: lays out the rooms on the 8m grid, joins them with doorways, then places the doors,
    /// items, chests, floor mouths, creatures and monsters. This is a line-by-line port of the original game's
    /// castleGenerator.ts: the same seed gives exactly the same castle.
    /// </summary>
    public sealed class CastleGenerator
    {
        struct DirInfo
        {
            public Dir Dir, Opp;
            public DirInfo(Dir d, Dir o) { Dir = d; Opp = o; }
        }

        // The order matters: it feeds the shuffles, so it must match the original.
        static readonly DirInfo[] Dirs =
        {
            new DirInfo(Dir.North, Dir.South),
            new DirInfo(Dir.South, Dir.North),
            new DirInfo(Dir.East, Dir.West),
            new DirInfo(Dir.West, Dir.East),
        };

        static Dir Opposite(Dir d)
        {
            for (int i = 0; i < Dirs.Length; i++) if (Dirs[i].Dir == d) return Dirs[i].Opp;
            return d;
        }

        struct SequenceSpec
        {
            public string Variant; public int? Floor;
            public SequenceSpec(string variant, int? floor = null) { Variant = variant; Floor = floor; }
        }

        readonly SeededRng rng;
        readonly GenerationSettings settings;
        readonly long seed;
        readonly Dictionary<string, string> occ = new Dictionary<string, string>();
        readonly List<DreamRoom> rooms = new List<DreamRoom>();
        readonly Dictionary<string, string> parentMap = new Dictionary<string, string>();
        readonly Dictionary<string, List<string>> childrenMap = new Dictionary<string, List<string>>();

        // filled in while building
        readonly List<DreamDoor> doors = new List<DreamDoor>();
        readonly List<DreamPickup> pickups = new List<DreamPickup>();
        readonly List<SymbolClue> symbolClues = new List<SymbolClue>();
        readonly Dictionary<string, int> roomSlotIndex = new Dictionary<string, int>();
        List<DreamRoom> roundRobinQueue;
        int rrCursor;
        DreamRoom startRoom;

        CastleGenerator(long seed, GenerationSettings settings)
        {
            this.seed = seed;
            this.settings = settings ?? new GenerationSettings();
            rng = new SeededRng(seed);
        }

        /// <summary>Generate one castle straight from a seed.</summary>
        public static GeneratedDream Generate(long seed, GenerationSettings settings = null)
        {
            return new CastleGenerator(seed, settings).Build();
        }

        /// <summary>
        /// What the game calls to start Dream I: tries a few nearby seeds until the castle has all 3 eggs and 3 mouths.
        /// </summary>
        public static GeneratedDream GenerateDream1(long baseSeed, GenerationSettings settings = null)
        {
            for (int attempt = 0; attempt < 15; attempt++)
            {
                GeneratedDream candidate = Generate(baseSeed + attempt * 7919L, settings);
                int eggs = candidate.Pickups.Count(p => p.ItemId == ItemId.Egg);
                if (eggs >= 3 && candidate.Mouths.Count >= 3) return candidate;
            }
            return Generate(baseSeed, settings);
        }

        // ------------------------------------------------------------------------------------ grid helpers

        static string CellKey(int gx, int gy, int gz) { return gx + "," + gy + "," + gz; }

        static double Hypot(double a, double b) { return Math.Sqrt(a * a + b * b); }

        static CastleRoomTemplate Tpl(string variant) { return CastleTemplates.ByVariant(variant); }

        bool CanPlace(int gx, int gy, int gz, int sx, int sy, int sz)
        {
            if (gy < 0 || gy + sy > 2) return false;
            if (gx < -14 || gx + sx > 15 || gz < -14 || gz + sz > 15) return false;
            for (int x = gx; x < gx + sx; x++)
                for (int y = gy; y < gy + sy; y++)
                    for (int z = gz; z < gz + sz; z++)
                        if (occ.ContainsKey(CellKey(x, y, z))) return false;
            return true;
        }

        DreamRoom CommitRoom(CastleRoomTemplate tpl, int gx, int gy, int gz, int depth, RoomType? overrideType = null)
        {
            string id = "room_" + rooms.Count;
            double widthX = tpl.SpanX * CastleConstants.GridUnit;
            double widthZ = tpl.SpanZ * CastleConstants.GridUnit;
            double heightY = tpl.SpanY * CastleConstants.FloorHeight;
            double elevation = gy * CastleConstants.FloorHeight;
            DreamRoom room = new DreamRoom
            {
                Id = id,
                Type = overrideType ?? tpl.Type,
                Variant = tpl.Variant,
                GridX = gx, GridY = gy, GridZ = gz,
                SpanX = tpl.SpanX, SpanY = tpl.SpanY, SpanZ = tpl.SpanZ,
                Elevation = elevation,
                Center = new DVec3(gx * CastleConstants.GridUnit + widthX / 2, elevation, gz * CastleConstants.GridUnit + widthZ / 2),
                Size = new DVec3(widthX, heightY, widthZ),
                IsCloud = tpl.IsCloud,
                Depth = depth,
            };

            for (int x = gx; x < gx + tpl.SpanX; x++)
                for (int y = gy; y < gy + tpl.SpanY; y++)
                    for (int z = gz; z < gz + tpl.SpanZ; z++)
                        occ[CellKey(x, y, z)] = id;

            rooms.Add(room);
            childrenMap[id] = new List<string>();
            return room;
        }

        /// <summary>World position of the middle of a doorway on a room's wall.</summary>
        public static DVec3 PortalWorldPos(DreamRoom room, Dir dir, int cellOffset, int floorOffset)
        {
            double minX = room.GridX * CastleConstants.GridUnit;
            double minZ = room.GridZ * CastleConstants.GridUnit;
            double y = (room.GridY + floorOffset) * CastleConstants.FloorHeight;
            double unit = CastleConstants.GridUnit;
            if (dir == Dir.North) return new DVec3(minX + (cellOffset + 0.5) * unit, y, minZ);
            if (dir == Dir.South) return new DVec3(minX + (cellOffset + 0.5) * unit, y, minZ + room.SpanZ * unit);
            if (dir == Dir.West) return new DVec3(minX, y, minZ + (cellOffset + 0.5) * unit);
            return new DVec3(minX + room.SpanX * unit, y, minZ + (cellOffset + 0.5) * unit);
        }

        void LinkRooms(DreamRoom a, Dir dir, int aCellOff, int aFloorOff, DreamRoom b, int bCellOff, int bFloorOff)
        {
            Dir opp = Opposite(dir);
            DVec3 pos = PortalWorldPos(a, dir, aCellOff, aFloorOff);
            a.Portals.Add(new RoomPortal
            {
                Dir = dir, CellOffset = aCellOff, FloorOffset = aFloorOff, TargetRoomId = b.Id,
                WorldX = pos.X, WorldY = pos.Y, WorldZ = pos.Z,
            });
            b.Portals.Add(new RoomPortal
            {
                Dir = opp, CellOffset = bCellOff, FloorOffset = bFloorOff, TargetRoomId = a.Id,
                WorldX = pos.X, WorldY = pos.Y, WorldZ = pos.Z,
            });
            if (a.Connections.Get(dir) == null) a.Connections.Set(dir, b.Id);
            if (b.Connections.Get(opp) == null) b.Connections.Set(opp, a.Id);
        }

        /// <summary>Attach a template onto a free wall of an existing room.</summary>
        DreamRoom TryAttachTemplate(CastleRoomTemplate tpl, List<DreamRoom> preferredParents, int? targetFloor)
        {
            // never add random doorways to the start room, so the starting courtyard is identical every run
            List<DreamRoom> basePool = preferredParents != null && preferredParents.Count > 0
                ? preferredParents
                : rooms.Where(r => r.Type != RoomType.Start).ToList();
            List<DreamRoom> candidates = rng.Shuffle(basePool.Count > 0 ? basePool : rooms);

            foreach (DreamRoom parent in candidates)
            {
                int psx = parent.SpanX, psy = parent.SpanY, psz = parent.SpanZ, pgy = parent.GridY;

                List<int> floorOffsets = new List<int>();
                if (targetFloor.HasValue)
                {
                    int fo = targetFloor.Value - pgy;
                    if (fo >= 0 && fo < psy)
                    {
                        CastleRoomTemplate pTpl = Tpl(parent.Variant ?? "gatehouse_courtyard");
                        if (fo == 0 || pgy == 1 || (pTpl != null && pTpl.HasUpperAccess)) floorOffsets.Add(fo);
                    }
                }
                else
                {
                    floorOffsets.Add(0);
                    CastleRoomTemplate pTpl = Tpl(parent.Variant ?? "gatehouse_courtyard");
                    if (psy == 2 && pTpl != null && pTpl.HasUpperAccess) floorOffsets.Add(1);
                }

                foreach (int fo in rng.Shuffle(floorOffsets))
                {
                    int worldFloorY = pgy + fo;
                    int childGy = tpl.SpanY == 2 ? 0 : worldFloorY;
                    int bFloorOff = worldFloorY - childGy;
                    if (bFloorOff < 0 || bFloorOff >= tpl.SpanY) continue;

                    foreach (DirInfo d in rng.Shuffle(Dirs))
                    {
                        bool alongX = d.Dir == Dir.North || d.Dir == Dir.South;
                        int wallLen = alongX ? psx : psz;
                        int childWallLen = alongX ? tpl.SpanX : tpl.SpanZ;
                        List<int> offsetList = new List<int>();
                        for (int i = 0; i < wallLen; i++) offsetList.Add(i);

                        foreach (int aOff in rng.Shuffle(offsetList))
                        {
                            // avoid two portals on the same cell edge
                            if (parent.Portals.Any(p => p.Dir == d.Dir && p.CellOffset == aOff && p.FloorOffset == fo)) continue;

                            int bOff = childWallLen / 2;   // integer division = Math.floor for positive numbers
                            int cgx, cgz;
                            if (d.Dir == Dir.North) { cgx = parent.GridX + aOff - bOff; cgz = parent.GridZ - tpl.SpanZ; }
                            else if (d.Dir == Dir.South) { cgx = parent.GridX + aOff - bOff; cgz = parent.GridZ + psz; }
                            else if (d.Dir == Dir.West) { cgx = parent.GridX - tpl.SpanX; cgz = parent.GridZ + aOff - bOff; }
                            else { cgx = parent.GridX + psx; cgz = parent.GridZ + aOff - bOff; }

                            if (!CanPlace(cgx, childGy, cgz, tpl.SpanX, tpl.SpanY, tpl.SpanZ)) continue;

                            DreamRoom child = CommitRoom(tpl, cgx, childGy, cgz, parent.Depth + 1);
                            LinkRooms(parent, d.Dir, aOff, fo, child, bOff, bFloorOff);
                            parentMap[child.Id] = parent.Id;
                            childrenMap[parent.Id].Add(child.Id);
                            return child;
                        }
                    }
                }
            }
            return null;
        }

        // ------------------------------------------------------------------------------------ the whole castle

        GeneratedDream Build()
        {
            // 1. fixed starting courtyard (3x3, open sky, one centred north archway) leading to the entry cathedral
            startRoom = CommitRoom(Tpl("gatehouse_courtyard"), -1, 0, -1, 0, RoomType.Start);
            for (int sx0 = -1; sx0 < 2; sx0++)
                for (int sz0 = -1; sz0 < 2; sz0++)
                    occ[CellKey(sx0, 1, sz0)] = "__start_sky__";

            DreamRoom entryRoom = CommitRoom(Tpl("colossal_cathedral"), -3, 0, -7, 1);
            LinkRooms(startRoom, Dir.North, 1, 0, entryRoom, 3, 0);
            parentMap[entryRoom.Id] = startRoom.Id;
            childrenMap[startRoom.Id].Add(entryRoom.Id);

            // 2. the curated room sequence (always the same rooms; the seed decides where they attach)
            SequenceSpec[] sequence =
            {
                new SequenceSpec("long_corridor", 0),
                new SequenceSpec("spiral_tower", 0),
                new SequenceSpec("grand_nave_hall", 0),
                new SequenceSpec("cliffside_lookout", 1),
                new SequenceSpec("mezzanine_library", 0),
                new SequenceSpec("ruined_viaduct", 1),
                new SequenceSpec("dungeon_cellblock", 0),
                new SequenceSpec("barrel_cellar", 0),
                new SequenceSpec("vaulted_rotunda", 0),
                new SequenceSpec("refectory_banquet", 0),
                new SequenceSpec("weeping_cloister", 1),
                // objective rooms: 3 egg shrines, 3 mouth halls, 1 exit
                new SequenceSpec("reliquary_sanctuary"),
                new SequenceSpec("reliquary_sanctuary"),
                new SequenceSpec("reliquary_sanctuary"),
                new SequenceSpec("sacrificial_hall"),
                new SequenceSpec("sacrificial_hall"),
                new SequenceSpec("sacrificial_hall"),
                new SequenceSpec("sanctuary_apse"),
            };

            foreach (SequenceSpec spec in sequence)
            {
                CastleRoomTemplate tpl = Tpl(spec.Variant);
                DreamRoom placed = TryAttachTemplate(tpl, null, spec.Floor);
                if (placed == null && spec.Floor.HasValue) placed = TryAttachTemplate(tpl, null, null);
                if (placed == null && (tpl.SpanX >= 6 || tpl.SpanZ >= 6)) placed = TryAttachTemplate(Tpl("mezzanine_library"), null, null);
            }

            // lookouts and belfries open toward an outer wall with no doorway
            foreach (DreamRoom r in rooms)
            {
                if (r.Variant == "cliffside_lookout" || r.Variant == "bell_belfry")
                {
                    Dir[] all = { Dir.North, Dir.South, Dir.East, Dir.West };
                    List<Dir> openDirs = all.Where(d => !r.Portals.Any(p => p.Dir == d)).ToList();
                    r.LookoutDir = openDirs.Count > 0 ? openDirs[0] : Dir.North;
                }
            }

            // objective rooms (guarantee 3 egg rooms, 3 mouth rooms and an exit)
            List<DreamRoom> nonStartNonCloud = rooms.Where(r => r.Id != startRoom.Id && !r.IsCloud).ToList();
            List<DreamRoom> eggRooms = nonStartNonCloud.Where(r => r.Type == RoomType.EggRoom).Take(3).ToList();
            if (eggRooms.Count < 3)
            {
                List<DreamRoom> candidates = rng.Shuffle(nonStartNonCloud.Where(r =>
                    r.Type != RoomType.EggRoom && r.Type != RoomType.MouthRoom && r.Type != RoomType.ExitRoom).ToList());
                while (eggRooms.Count < 3 && candidates.Count > 0)
                {
                    DreamRoom promote = candidates[candidates.Count - 1];
                    candidates.RemoveAt(candidates.Count - 1);
                    promote.Type = RoomType.EggRoom;
                    promote.Variant = "reliquary_sanctuary";
                    eggRooms.Add(promote);
                }
            }
            List<DreamRoom> mouthRooms = nonStartNonCloud.Where(r => r.Type == RoomType.MouthRoom).Take(3).ToList();
            if (mouthRooms.Count < 3)
            {
                List<DreamRoom> candidates = rng.Shuffle(nonStartNonCloud.Where(r =>
                    r.Type != RoomType.EggRoom && r.Type != RoomType.MouthRoom && r.Type != RoomType.ExitRoom).ToList());
                while (mouthRooms.Count < 3 && candidates.Count > 0)
                {
                    DreamRoom promote = candidates[candidates.Count - 1];
                    candidates.RemoveAt(candidates.Count - 1);
                    promote.Type = RoomType.MouthRoom;
                    promote.Variant = "sacrificial_hall";
                    mouthRooms.Add(promote);
                }
            }
            List<DreamRoom> statueRooms = nonStartNonCloud.Where(r => r.Type == RoomType.StatueGallery).ToList();
            DreamRoom exitRoom = nonStartNonCloud.FirstOrDefault(r => r.Type == RoomType.ExitRoom);
            if (exitRoom == null)
            {
                exitRoom = nonStartNonCloud
                    .Where(r => r.Type != RoomType.EggRoom && r.Type != RoomType.MouthRoom)
                    .OrderByDescending(r => r.Depth)      // stable, like the original's sort
                    .FirstOrDefault();
                if (exitRoom == null) exitRoom = nonStartNonCloud[nonStartNonCloud.Count - 1];
                exitRoom.Type = RoomType.ExitRoom;
                exitRoom.Variant = "sanctuary_apse";
            }

            // 3. puzzle doors that lock whole branches (so nothing can ever be unreachable)
            HashSet<string> lockedSubtrees = new HashSet<string>();
            List<DoorType> puzzleDoorTypes = rng.Shuffle(new List<DoorType>
            {
                DoorType.DarkCloud, DoorType.StoneWall, DoorType.BeetleDoor, DoorType.SymbolDoor, DoorType.TrapDoor
            }).Take(3).ToList();

            List<DreamRoom> gatedCandidates = rng.Shuffle(eggRooms.Where(r => parentMap.ContainsKey(r.Id) && r.Depth >= 2).ToList());
            List<DreamDoor> gatedDoors = new List<DreamDoor>();

            for (int i = 0; i < Math.Min(puzzleDoorTypes.Count, gatedCandidates.Count); i++)
            {
                DreamRoom targetRoom = gatedCandidates[i];
                string parentId = parentMap[targetRoom.Id];
                RoomPortal portal = targetRoom.Portals.FirstOrDefault(p => p.TargetRoomId == parentId);
                if (portal == null) continue;
                double rotY = (portal.Dir == Dir.East || portal.Dir == Dir.West) ? Math.PI / 2 : 0;
                DoorType doorType = puzzleDoorTypes[i];

                DreamDoor door = new DreamDoor
                {
                    Id = "door_" + doors.Count,
                    Type = doorType,
                    Position = new DVec3(portal.WorldX, portal.WorldY, portal.WorldZ),
                    RotationY = rotY,
                    Unlocked = false,
                    FromRoomId = parentId,
                    ToRoomId = targetRoom.Id,
                };
                if (doorType == DoorType.SymbolDoor)
                {
                    List<int> nine = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8 };
                    int[] code = rng.Shuffle(nine).Take(3).ToArray();
                    Array.Sort(code);
                    door.SymbolCode = code;
                }
                doors.Add(door);
                foreach (string id in Subtree(targetRoom.Id)) lockedSubtrees.Add(id);
                gatedDoors.Add(door);
            }

            List<DreamRoom> freeRooms = rooms.Where(r =>
                !lockedSubtrees.Contains(r.Id) && r.Id != startRoom.Id && !r.IsCloud &&
                r.Type != RoomType.EggRoom && r.Type != RoomType.MouthRoom && r.Type != RoomType.ExitRoom &&
                r.Variant != "spiral_tower" && r.Variant != "bell_belfry").ToList();
            List<DreamRoom> safeFreeRooms = freeRooms.Count > 0
                ? freeRooms
                : rooms.Where(r => r.Id != startRoom.Id && !r.IsCloud).ToList();

            // items are spread round-robin through every room so no wing is ever empty
            roundRobinQueue = rng.Shuffle(safeFreeRooms);
            rrCursor = 0;

            foreach (DreamDoor door in gatedDoors)
            {
                if (door.Type == DoorType.DarkCloud)
                {
                    PlaceItemOnProp(ItemId.Thunderbolt, NextDistributedRoom());
                }
                else if (door.Type == DoorType.BeetleDoor)
                {
                    PlaceItemOnProp(ItemId.GoldenSword, NextDistributedRoom());
                }
                else if (door.Type == DoorType.StoneWall)
                {
                    DreamRoom freeSt = statueRooms.FirstOrDefault(r => !lockedSubtrees.Contains(r.Id)) ?? NextDistributedRoom();
                    PlaceItemOnProp(ItemId.SmallAngelStatue, freeSt);
                }
                else if (door.Type == DoorType.TrapDoor)
                {
                    for (int c = 0; c < 3; c++) PlaceItemOnProp(ItemId.Candle, NextDistributedRoom());
                }
                else if (door.Type == DoorType.SymbolDoor && door.SymbolCode != null)
                {
                    for (int s = 0; s < 3; s++)
                    {
                        DreamRoom clueRoom = NextDistributedRoom();
                        symbolClues.Add(new SymbolClue
                        {
                            Id = "clue_" + symbolClues.Count,
                            SymbolIndex = door.SymbolCode[s],
                            Position = new DVec3(clueRoom.Center.X, clueRoom.Elevation + 2.2, clueRoom.Center.Z - clueRoom.Size.Z / 2 + 0.55),
                            RotationY = 0,
                            Discovered = false,
                            RoomId = clueRoom.Id,
                        });
                    }
                }
            }

            // ordinary exploration supplies
            ItemId[] normalPoolSource =
            {
                ItemId.SpiritBell, ItemId.Painting, ItemId.GlassEye, ItemId.RustedCompass,
                ItemId.DistractionBell, ItemId.SpiritBell, ItemId.Painting
            };
            foreach (ItemId normalItem in rng.Shuffle(normalPoolSource)) PlaceItemOnProp(normalItem, NextDistributedRoom());

            // 3 dream eggs hovering above the altars
            foreach (DreamRoom er in eggRooms)
            {
                pickups.Add(new DreamPickup
                {
                    Id = "pickup_" + pickups.Count,
                    ItemId = ItemId.Egg,
                    Position = new DVec3(er.Center.X, er.Elevation + 2.05, er.Center.Z),
                    Placement = PickupPlacement.Hover,
                    Collected = false,
                    RoomId = er.Id,
                });
            }

            // 3 floor mouths
            List<DreamMouth> mouths = new List<DreamMouth>();
            for (int index = 0; index < mouthRooms.Count; index++)
            {
                DreamRoom mr = mouthRooms[index];
                mouths.Add(new DreamMouth
                {
                    Id = "mouth_" + index,
                    Index = index,
                    Position = new DVec3(mr.Center.X, mr.Elevation, mr.Center.Z),
                    RotationY = rng.Next() * Math.PI * 2,
                    Fed = false,
                    RoomId = mr.Id,
                });
            }

            // the wooden exit door
            string exitDoorId = "door_" + doors.Count;
            doors.Add(new DreamDoor
            {
                Id = exitDoorId,
                Type = DoorType.WoodenExit,
                Position = new DVec3(exitRoom.Center.X, exitRoom.Elevation, exitRoom.Center.Z - exitRoom.Size.Z / 2 + 1.8),
                RotationY = 0,
                Unlocked = false,
                FromRoomId = exitRoom.Id,
                ToRoomId = exitRoom.Id,
            });

            // 2 relic chests with their matching keys
            List<ChestColor> chestColors = rng.Shuffle(new List<ChestColor> { ChestColor.Red, ChestColor.Blue, ChestColor.Gold, ChestColor.Emerald });
            List<ItemId> chestRewards = rng.Shuffle(new List<ItemId> { ItemId.GlassEye, ItemId.RustedCompass, ItemId.DistractionBell, ItemId.SpiritBell });
            List<DreamChest> chests = new List<DreamChest>();
            List<DreamRoom> chestRooms = rng.Shuffle(safeFreeRooms).Take(2).ToList();
            for (int i = 0; i < chestRooms.Count; i++)
            {
                DreamRoom cr = chestRooms[i];
                ChestColor color = chestColors[i];
                ItemId reqKey = KeyFor(color);
                chests.Add(new DreamChest
                {
                    Id = "chest_" + i,
                    Color = color,
                    RequiredKey = reqKey,
                    Position = new DVec3(cr.Center.X, cr.Elevation, cr.Center.Z),
                    RotationY = 0,
                    Opened = false,
                    RewardItemId = chestRewards[i],
                    RoomId = cr.Id,
                });
                PlaceItemOnProp(reqKey, NextDistributedRoom());
            }

            // 3 neutral dream creatures
            List<DreamNeutralCreature> neutralCreatures = new List<DreamNeutralCreature>();
            List<DreamRoom> neutralCandidates = rng.Shuffle(safeFreeRooms).Take(3).ToList();
            NeutralTemplate[] neutralTemplates =
            {
                new NeutralTemplate(NeutralCreatureType.PorcelainMonk, "Porcelain Bell-Keeper", ItemId.DistractionBell),
                new NeutralTemplate(NeutralCreatureType.MothOracle, "Lunar Moth Oracle", ItemId.Painting),
                new NeutralTemplate(NeutralCreatureType.ClockworkDeer, "Cloud-Antlered Stag", ItemId.RustedCompass),
            };
            for (int idx = 0; idx < neutralCandidates.Count; idx++)
            {
                DreamRoom nr = neutralCandidates[idx];
                NeutralTemplate nt = neutralTemplates[idx % neutralTemplates.Length];
                double[] anchor = SafeItemAnchor(nr, 4 + idx);
                neutralCreatures.Add(new DreamNeutralCreature
                {
                    Id = "neutral_" + idx,
                    Type = nt.Type,
                    Name = nt.Name,
                    Position = new DVec3(anchor[0], nr.Elevation, anchor[1]),
                    RotationY = rng.Next() * Math.PI * 2,
                    RoomId = nr.Id,
                    GiftItemId = nt.Gift,
                    Interacted = false,
                });
            }

            // decorative statues in the cloister and the cathedral
            List<DreamStatue> statues = new List<DreamStatue>();
            foreach (DreamRoom r in rooms)
            {
                if (r.Variant == "weeping_cloister" || r.Variant == "colossal_cathedral")
                {
                    double[][] offsets =
                    {
                        new[] { -r.Size.X * 0.3, -r.Size.Z * 0.25 }, new[] { r.Size.X * 0.3, -r.Size.Z * 0.25 },
                        new[] { -r.Size.X * 0.3, r.Size.Z * 0.25 }, new[] { r.Size.X * 0.3, r.Size.Z * 0.25 },
                    };
                    foreach (double[] o in offsets)
                    {
                        statues.Add(new DreamStatue
                        {
                            Id = "statue_" + statues.Count,
                            Position = new DVec3(r.Center.X + o[0], r.Elevation, r.Center.Z + o[1]),
                            RotationY = o[0] > 0 ? -Math.PI / 2 : Math.PI / 2,
                            RoomId = r.Id,
                            IsEntity = false,
                        });
                    }
                }
            }

            // 2 of the unlocked doorways become low portcullises you crouch under
            HashSet<string> doorEdgeKeys = new HashSet<string>(doors.Select(d => EdgeKey(d.FromRoomId, d.ToRoomId)));
            List<string> crouchCandidates = new List<string>();
            foreach (DreamRoom r in rooms)
            {
                if (r.IsCloud || r.Type == RoomType.Start) continue;
                foreach (RoomPortal p in r.Portals)
                {
                    string key = EdgeKey(r.Id, p.TargetRoomId);
                    if (!doorEdgeKeys.Contains(key) && !crouchCandidates.Contains(key)) crouchCandidates.Add(key);
                }
            }
            List<string> crouchEdges = rng.Shuffle(crouchCandidates).Take(2).ToList();
            HashSet<string> crouchSet = new HashSet<string>(crouchEdges);
            foreach (DreamRoom r in rooms)
                foreach (RoomPortal p in r.Portals)
                    if (crouchSet.Contains(EdgeKey(r.Id, p.TargetRoomId))) p.IsCrouch = true;

            // monsters
            EntityType[] pool = settings.EnabledTypes != null && settings.EnabledTypes.Length > 0
                ? settings.EnabledTypes
                : new[] { EntityType.EyeSpider, EntityType.CloudMan, EntityType.StoneStatue, EntityType.BlackSlug, EntityType.TheListener, EntityType.LongMan };
            int clampedLimit = Math.Max(0, Math.Min(pool.Length, (int)Math.Round((double)settings.EntityLimit, MidpointRounding.AwayFromZero)));
            List<EntityType> selectedEntityTypes = rng.Shuffle(pool).Take(clampedLimit).ToList();
            List<DreamRoom> spawnCandidates = rng.Shuffle(rooms.Where(r => r.Depth >= 2 && !r.IsCloud).ToList());
            List<EntitySpawn> entitySpawns = new List<EntitySpawn>();
            for (int idx = 0; idx < selectedEntityTypes.Count; idx++)
            {
                DreamRoom r = spawnCandidates.Count > 0 ? spawnCandidates[idx % Math.Max(1, spawnCandidates.Count)] : rooms[rooms.Count - 1];
                entitySpawns.Add(new EntitySpawn
                {
                    Id = "entity_" + idx,
                    Type = selectedEntityTypes[idx],
                    RoomId = r.Id,
                    Position = new DVec3(r.Center.X, r.Elevation, r.Center.Z),
                });
            }

            GeneratedDream dream = new GeneratedDream
            {
                Seed = seed,
                DreamLevel = 1,
                SpawnPoint = new DVec3(startRoom.Center.X, startRoom.Elevation + 1.7, startRoom.Center.Z + 2),
                ExitDoorId = exitDoorId,
            };
            dream.Rooms.AddRange(rooms);
            dream.Doors.AddRange(doors);
            dream.Pickups.AddRange(pickups);
            dream.Chests.AddRange(chests);
            dream.Mouths.AddRange(mouths);
            dream.Statues.AddRange(statues);
            dream.SymbolClues.AddRange(symbolClues);
            dream.EntitySpawns.AddRange(entitySpawns);
            dream.NeutralCreatures.AddRange(neutralCreatures);
            dream.SelectedEntityTypes.AddRange(selectedEntityTypes);
            dream.CrouchEdges.AddRange(crouchEdges);
            return dream;
        }

        // ------------------------------------------------------------------------------------ helpers for Build

        struct NeutralTemplate
        {
            public NeutralCreatureType Type; public string Name; public ItemId Gift;
            public NeutralTemplate(NeutralCreatureType type, string name, ItemId gift) { Type = type; Name = name; Gift = gift; }
        }

        static ItemId KeyFor(ChestColor c)
        {
            switch (c)
            {
                case ChestColor.Red: return ItemId.KeyRed;
                case ChestColor.Blue: return ItemId.KeyBlue;
                case ChestColor.Gold: return ItemId.KeyGold;
                default: return ItemId.KeyEmerald;
            }
        }

        static string EdgeKey(string a, string b)
        {
            return string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a;
        }

        HashSet<string> Subtree(string rootId)
        {
            HashSet<string> res = new HashSet<string> { rootId };
            Stack<string> stack = new Stack<string>();
            stack.Push(rootId);
            while (stack.Count > 0)
            {
                string curr = stack.Pop();
                List<string> kids;
                if (!childrenMap.TryGetValue(curr, out kids)) continue;
                foreach (string ch in kids) { res.Add(ch); stack.Push(ch); }
            }
            return res;
        }

        DreamRoom NextDistributedRoom()
        {
            DreamRoom r = roundRobinQueue.Count > 0 ? roundRobinQueue[rrCursor % roundRobinQueue.Count] : startRoom;
            rrCursor++;
            return r;
        }

        /// <summary>A spot in the room that is clear of doorways, stairs, pillars and furniture. Returns world x,z.</summary>
        double[] SafeItemAnchor(DreamRoom room, int slotIdx)
        {
            int sx = room.SpanX, sy = room.SpanY;
            double widthX = room.Size.X;
            double halfX = widthX / 2, halfZ = room.Size.Z / 2;
            double rx = Math.Max(1.8, halfX - 3.0);
            double rz = Math.Max(1.8, halfZ - 3.0);
            string variant = room.Variant;
            bool hasMezzanine = sy == 2 &&
                (variant == "colossal_cathedral" || variant == "grand_nave_hall" ||
                 variant == "mezzanine_library" || variant == "vaulted_rotunda");
            bool isSpiral = variant == "spiral_tower" || variant == "bell_belfry";

            double[][] candidates =
            {
                new[] { rx * 0.65, rz * 0.55 }, new[] { -rx * 0.65, rz * 0.55 },
                new[] { rx * 0.65, -rz * 0.55 }, new[] { -rx * 0.65, -rz * 0.55 },
                new[] { 0.0, rz * 0.65 }, new[] { rx * 0.7, 0.0 },
                new[] { 0.0, -rz * 0.65 }, new[] { -rx * 0.7, 0.0 },
                new[] { rx * 0.4, rz * 0.35 }, new[] { -rx * 0.35, rz * 0.4 },
                new[] { rx * 0.75, rz * 0.72 }, new[] { -rx * 0.75, rz * 0.72 },
            };

            int colCount = hasMezzanine ? Math.Max(2, sx - 1) : 0;
            List<RoomInteriorProp> props = RoomInterior.GetProps(room);
            for (int attempt = 0; attempt < candidates.Length; attempt++)
            {
                double[] c = candidates[(slotIdx + attempt) % candidates.Length];
                double ox = c[0], oz = c[1];
                double wx = room.Center.X + ox, wz = room.Center.Z + oz;

                if (hasMezzanine && ox < -halfX + 19.2 && oz < -halfZ + 9.2) continue;      // under the grand staircase
                if (isSpiral && Hypot(ox, oz) < 6.2) continue;                               // inside the spiral shaft
                if (hasMezzanine)
                {
                    bool nearPillar = false;
                    for (int ci = 0; ci < colCount; ci++)
                    {
                        double colLocalX = -halfX + 4.4 + (ci * (widthX - 8.8)) / Math.Max(1, sx - 2);
                        if (Hypot(ox - colLocalX, oz - (-halfZ + 4.1)) < 1.8 || Hypot(ox - colLocalX, oz - (halfZ - 4.1)) < 1.8)
                        { nearPillar = true; break; }
                    }
                    if (nearPillar) continue;
                }

                bool nearPortal = room.Portals.Any(p => p.FloorOffset == 0 && Hypot(wx - p.WorldX, wz - p.WorldZ) < 3.6);
                if (nearPortal) continue;
                bool nearProp = props.Any(pr => pr.Y < 2 && Math.Abs(ox - pr.X) < pr.W / 2 + 1.1 && Math.Abs(oz - pr.Z) < pr.D / 2 + 1.1);
                if (nearProp) continue;
                return new[] { wx, wz };
            }

            double safeFallZ = isSpiral ? halfZ - 1.6 : Math.Min(3.4, halfZ * 0.45);
            double safeFallX = isSpiral ? halfX - 1.6 : (slotIdx % 2 == 0 ? 2.2 : -2.2);
            return new[] { room.Center.X + safeFallX, room.Center.Z + safeFallZ };
        }

        void PlaceItemOnProp(ItemId itemId, DreamRoom room)
        {
            PropSupport[] propTypes = { PropSupport.Pedestal, PropSupport.Table, PropSupport.Barrel, PropSupport.Crate };
            int slotIdx;
            roomSlotIndex.TryGetValue(room.Id, out slotIdx);
            roomSlotIndex[room.Id] = slotIdx + 1;
            PropSupport chosenProp = propTypes[(pickups.Count + slotIdx) % propTypes.Length];
            double[] anchor = SafeItemAnchor(room, slotIdx);
            pickups.Add(new DreamPickup
            {
                Id = "pickup_" + pickups.Count,
                ItemId = itemId,
                Position = new DVec3(anchor[0], room.Elevation + 1.12, anchor[1]),
                RotationY = rng.Next() * Math.PI * 2,
                Placement = PickupPlacement.Prop,
                PropSupport = chosenProp,
                Collected = false,
                RoomId = room.Id,
            });
        }
    }
}
