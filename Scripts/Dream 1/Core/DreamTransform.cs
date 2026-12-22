using System.Collections.Generic;

namespace Sleepwalk.Dream
{
    /// <summary>
    /// Copies a whole generated castle and moves it somewhere else in the world (by whole grid cells and floors),
    /// giving every id a prefix so several castles can live side by side without clashing.
    /// </summary>
    public static class DreamTransform
    {
        public static GeneratedDream Clone(GeneratedDream src, string prefix, int dxCells, int dyFloors, int dzCells, AreaId area)
        {
            double sx = dxCells * CastleConstants.GridUnit;
            double sy = dyFloors * CastleConstants.FloorHeight;
            double sz = dzCells * CastleConstants.GridUnit;
            Shifter shift = new Shifter(sx, sy, sz);

            GeneratedDream d = new GeneratedDream { Seed = src.Seed, DreamLevel = src.DreamLevel };

            foreach (DreamRoom r in src.Rooms)
            {
                DreamRoom n = new DreamRoom
                {
                    Id = prefix + r.Id, Type = r.Type, Variant = r.Variant, LookoutDir = r.LookoutDir,
                    GridX = r.GridX + dxCells, GridY = r.GridY + dyFloors, GridZ = r.GridZ + dzCells,
                    SpanX = r.SpanX, SpanY = r.SpanY, SpanZ = r.SpanZ,
                    Elevation = r.Elevation + sy,
                    Center = shift.Apply(r.Center), Size = r.Size,
                    IsCloud = r.IsCloud, Depth = r.Depth, Area = area,
                };
                foreach (RoomPortal p in r.Portals)
                {
                    n.Portals.Add(new RoomPortal
                    {
                        Dir = p.Dir, CellOffset = p.CellOffset, FloorOffset = p.FloorOffset, TargetRoomId = prefix + p.TargetRoomId,
                        WorldX = p.WorldX + sx, WorldY = p.WorldY + sy, WorldZ = p.WorldZ + sz, IsCrouch = p.IsCrouch,
                    });
                }
                foreach (Dir dir in new[] { Dir.North, Dir.South, Dir.East, Dir.West })
                {
                    string c = r.Connections.Get(dir);
                    if (c != null) n.Connections.Set(dir, prefix + c);
                }
                d.Rooms.Add(n);
            }

            foreach (DreamDoor o in src.Doors)
                d.Doors.Add(new DreamDoor
                {
                    Id = prefix + o.Id, Type = o.Type, Position = shift.Apply(o.Position), RotationY = o.RotationY, Unlocked = o.Unlocked,
                    FromRoomId = prefix + o.FromRoomId, ToRoomId = prefix + o.ToRoomId,
                    SymbolCode = o.SymbolCode == null ? null : (int[])o.SymbolCode.Clone(),
                });
            foreach (DreamPickup o in src.Pickups)
                d.Pickups.Add(new DreamPickup
                {
                    Id = prefix + o.Id, ItemId = o.ItemId, Position = shift.Apply(o.Position), RotationY = o.RotationY,
                    Placement = o.Placement, PropSupport = o.PropSupport, Collected = o.Collected, RoomId = prefix + o.RoomId,
                });
            foreach (DreamChest o in src.Chests)
                d.Chests.Add(new DreamChest
                {
                    Id = prefix + o.Id, Color = o.Color, RequiredKey = o.RequiredKey, Position = shift.Apply(o.Position), RotationY = o.RotationY,
                    Opened = o.Opened, RewardItemId = o.RewardItemId, RoomId = prefix + o.RoomId,
                });
            foreach (DreamMouth o in src.Mouths)
                d.Mouths.Add(new DreamMouth
                {
                    Id = prefix + o.Id, Index = o.Index, Position = shift.Apply(o.Position), RotationY = o.RotationY, Fed = o.Fed, RoomId = prefix + o.RoomId,
                });
            foreach (DreamStatue o in src.Statues)
                d.Statues.Add(new DreamStatue
                {
                    Id = prefix + o.Id, Position = shift.Apply(o.Position), RotationY = o.RotationY, IsEntity = o.IsEntity, RoomId = prefix + o.RoomId,
                });
            foreach (SymbolClue o in src.SymbolClues)
                d.SymbolClues.Add(new SymbolClue
                {
                    Id = prefix + o.Id, SymbolIndex = o.SymbolIndex, Position = shift.Apply(o.Position), RotationY = o.RotationY,
                    Discovered = o.Discovered, RoomId = prefix + o.RoomId,
                });
            foreach (EntitySpawn o in src.EntitySpawns)
                d.EntitySpawns.Add(new EntitySpawn { Id = prefix + o.Id, Type = o.Type, Position = shift.Apply(o.Position), RoomId = prefix + o.RoomId });
            foreach (DreamNeutralCreature o in src.NeutralCreatures)
                d.NeutralCreatures.Add(new DreamNeutralCreature
                {
                    Id = prefix + o.Id, Type = o.Type, Name = o.Name, Position = shift.Apply(o.Position), RotationY = o.RotationY,
                    RoomId = prefix + o.RoomId, GiftItemId = o.GiftItemId, Interacted = o.Interacted,
                });

            d.SelectedEntityTypes.AddRange(src.SelectedEntityTypes);
            foreach (string edge in src.CrouchEdges)
            {
                string[] parts = edge.Split('|');
                string a = prefix + parts[0], b = prefix + parts[1];
                d.CrouchEdges.Add(string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a);
            }
            d.SpawnPoint = shift.Apply(src.SpawnPoint);
            d.ExitDoorId = src.ExitDoorId == null ? null : prefix + src.ExitDoorId;
            return d;
        }

        struct Shifter
        {
            double x, y, z;
            public Shifter(double x, double y, double z) { this.x = x; this.y = y; this.z = z; }
            public DVec3 Apply(DVec3 v) { return new DVec3(v.X + x, v.Y + y, v.Z + z); }
        }
    }
}
