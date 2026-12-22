// ============================================================================================================
//  Dream data types - PURE C# (no Unity code in this folder), so the castle logic can be tested outside Unity.
//  These mirror the original game's types.ts. Positions are in the ORIGINAL game's world coordinates
//  (x east, y up, z SOUTH); the Unity side flips z when it builds the scene.
// ============================================================================================================
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Sleepwalk.Dream
{
    public enum ItemId
    {
        Egg, SpiritBell, Painting, BlackSkull, CrownOfEyes, LeggedFish, GoldenArrow,
        KeyRed, KeyBlue, KeyGold, KeyEmerald, Thunderbolt, Candle, SmallAngelStatue, GoldenSword,
        JadeSickle, OfudaTalisman, KitsuneMask, GlassEye, RustedCompass, DistractionBell
    }

    public enum DoorType
    {
        DarkCloud, TrapDoor, StoneWall, SymbolDoor, BeetleDoor, WoodenExit,
        CoralSeal, BarnacleVault, BambooGate, PaperShoji, OniGate, ToriiExit
    }

    public enum EntityType
    {
        EyeSpider, StoneStatue, BlackSlug, CloudMan, HollowMonk, LanternGhost, UmbrellaSpirit,
        KappaStalker, TheListener, LongMan, AbyssalAngler, DrownedDiver
    }

    public enum RoomType
    {
        Start, Hallway, GrandHall, CloudBridge, StatueGallery, EggRoom, MouthRoom, PuzzleRoom, ChestRoom,
        ExitRoom, StairwellUp, StairwellDown, Catacomb, Belfry
    }

    public enum NeutralCreatureType { PorcelainMonk, MothOracle, ClockworkDeer }
    public enum ChestColor { Red, Blue, Gold, Emerald }
    public enum PickupPlacement { Floor, Shelf, Hover, Prop }
    public enum PropSupport { Barrel, Crate, Pedestal, Table }
    public enum Dir { North, South, East, West }

    /// <summary>Turns enum names into the original game's snake_case ids (EyeSpider -> "eye_spider").</summary>
    public static class DreamNames
    {
        static readonly Regex Boundary = new Regex("(?<=[a-z0-9])(?=[A-Z])", RegexOptions.Compiled);

        public static string Snake(string pascal)
        {
            return Boundary.Replace(pascal, "_").ToLowerInvariant();
        }

        public static string Id(this ItemId v) { return Snake(v.ToString()); }
        public static string Id(this DoorType v) { return Snake(v.ToString()); }
        public static string Id(this EntityType v) { return Snake(v.ToString()); }
        public static string Id(this RoomType v) { return Snake(v.ToString()); }
        public static string Id(this NeutralCreatureType v) { return Snake(v.ToString()); }
        public static string Id(this ChestColor v) { return Snake(v.ToString()); }
        public static string Id(this PickupPlacement v) { return Snake(v.ToString()); }
        public static string Id(this PropSupport v) { return Snake(v.ToString()); }
        public static string Id(this Dir v) { return Snake(v.ToString()); }
    }

    /// <summary>Double-precision position (the generator uses doubles so it matches the original exactly).</summary>
    public struct DVec3
    {
        public double X, Y, Z;
        public DVec3(double x, double y, double z) { X = x; Y = y; Z = z; }
    }

    public class RoomPortal
    {
        public Dir Dir;
        /// <summary>Which grid cell along the wall (along X for north/south walls, along Z for east/west walls).</summary>
        public int CellOffset;
        /// <summary>0 = ground floor, 1 = upper floor of a two-storey room.</summary>
        public int FloorOffset;
        public string TargetRoomId;
        public double WorldX, WorldY, WorldZ;
        /// <summary>A low iron portcullis you must crouch under.</summary>
        public bool IsCrouch;
    }

    public class RoomConnections
    {
        public string North, South, East, West;

        public string Get(Dir d)
        {
            switch (d)
            {
                case Dir.North: return North;
                case Dir.South: return South;
                case Dir.East: return East;
                default: return West;
            }
        }

        public void Set(Dir d, string id)
        {
            switch (d)
            {
                case Dir.North: North = id; break;
                case Dir.South: South = id; break;
                case Dir.East: East = id; break;
                default: West = id; break;
            }
        }
    }

    public class DreamRoom
    {
        public string Id;
        public RoomType Type;
        /// <summary>One of the 22 room templates (see CastleTemplates).</summary>
        public string Variant;
        /// <summary>Outward direction of the open-air balcony for lookouts and belfries.</summary>
        public Dir? LookoutDir;
        public int GridX, GridY, GridZ;
        public int SpanX, SpanY, SpanZ;
        public List<RoomPortal> Portals = new List<RoomPortal>();
        public double Elevation;
        public DVec3 Center;
        public DVec3 Size;
        public RoomConnections Connections = new RoomConnections();
        public bool IsCloud;
        public int Depth;
        /// <summary>Which part of the world this room belongs to (changes its colours).</summary>
        public AreaId Area = AreaId.OldMonastery;
    }

    public class DreamDoor
    {
        public string Id;
        public DoorType Type;
        public DVec3 Position;
        public double RotationY;
        public bool Unlocked;
        public string FromRoomId, ToRoomId;
        /// <summary>Three symbol indices 0..8 (symbol doors only).</summary>
        public int[] SymbolCode;
    }

    public class DreamPickup
    {
        public string Id;
        public ItemId ItemId;
        public DVec3 Position;
        public double? RotationY;
        public PickupPlacement Placement;
        public PropSupport? PropSupport;
        public bool Collected;
        public string RoomId;
    }

    public class DreamChest
    {
        public string Id;
        public ChestColor Color;
        public ItemId RequiredKey;
        public DVec3 Position;
        public double RotationY;
        public bool Opened;
        public ItemId RewardItemId;
        public string RoomId;
    }

    public class DreamMouth
    {
        public string Id;
        public int Index;
        public DVec3 Position;
        public double RotationY;
        public bool Fed;
        public string RoomId;
    }

    public class DreamStatue
    {
        public string Id;
        public DVec3 Position;
        public double RotationY;
        public bool IsEntity;
        public string RoomId;
    }

    public class SymbolClue
    {
        public string Id;
        public int SymbolIndex;
        public DVec3 Position;
        public double RotationY;
        public bool Discovered;
        public string RoomId;
    }

    public class EntitySpawn
    {
        public string Id;
        public EntityType Type;
        public DVec3 Position;
        public string RoomId;
    }

    public class DreamNeutralCreature
    {
        public string Id;
        public NeutralCreatureType Type;
        public string Name;
        public DVec3 Position;
        public double RotationY;
        public string RoomId;
        public ItemId GiftItemId;
        public bool Interacted;
    }

    /// <summary>Everything the castle generator produces for one Dream I run.</summary>
    public class GeneratedDream
    {
        public long Seed;
        public int DreamLevel = 1;
        public List<DreamRoom> Rooms = new List<DreamRoom>();
        public List<DreamDoor> Doors = new List<DreamDoor>();
        public List<DreamPickup> Pickups = new List<DreamPickup>();
        public List<DreamChest> Chests = new List<DreamChest>();
        public List<DreamMouth> Mouths = new List<DreamMouth>();
        public List<DreamStatue> Statues = new List<DreamStatue>();
        public List<SymbolClue> SymbolClues = new List<SymbolClue>();
        public List<EntitySpawn> EntitySpawns = new List<EntitySpawn>();
        public List<DreamNeutralCreature> NeutralCreatures = new List<DreamNeutralCreature>();
        public List<EntityType> SelectedEntityTypes = new List<EntityType>();
        /// <summary>Room-pair keys ("room_3|room_5", sorted) that have a crouch-under portcullis.</summary>
        public List<string> CrouchEdges = new List<string>();
        public DVec3 SpawnPoint;
        public string ExitDoorId;

        public DreamRoom FindRoom(string id)
        {
            for (int i = 0; i < Rooms.Count; i++) if (Rooms[i].Id == id) return Rooms[i];
            return null;
        }
    }

    /// <summary>The knobs the original game read from its mod config. Defaults are the original values.</summary>
    public class GenerationSettings
    {
        public int EntityLimit = 5;
        public EntityType[] EnabledTypes =
        {
            EntityType.EyeSpider, EntityType.CloudMan, EntityType.StoneStatue,
            EntityType.BlackSlug, EntityType.TheListener, EntityType.LongMan
        };
    }
}
