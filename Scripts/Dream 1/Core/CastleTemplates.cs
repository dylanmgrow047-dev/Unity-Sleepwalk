using System.Collections.Generic;

namespace Sleepwalk.Dream
{
    /// <summary>Grid sizes of the castle. Each grid cell is 8m x 8m, and each floor is 6.8m tall.</summary>
    public static class CastleConstants
    {
        public const double GridUnit = 8.0;
        public const double FloorHeight = 6.8;
        public const double WallThickness = 0.85;
        public const double DoorwayWidth = 4.2;
    }

    /// <summary>One of the 22 castle room templates (its size in grid cells and what kind of room it is).</summary>
    public sealed class CastleRoomTemplate
    {
        public string Variant;
        public string Label;
        public RoomType Type;
        public int SpanX, SpanZ;
        /// <summary>1 = one floor (6.8m), 2 = a double-height cathedral or tower (13.6m).</summary>
        public int SpanY;
        public bool IsCloud;
        /// <summary>Whether doorways can be placed on the upper floor of this room.</summary>
        public bool HasUpperAccess;

        public CastleRoomTemplate(string variant, string label, RoomType type, int spanX, int spanZ, int spanY,
            bool isCloud = false, bool hasUpperAccess = false)
        {
            Variant = variant; Label = label; Type = type; SpanX = spanX; SpanZ = spanZ; SpanY = spanY;
            IsCloud = isCloud; HasUpperAccess = hasUpperAccess;
        }
    }

    public static class CastleTemplates
    {
        /// <summary>The 22 room templates. Variant names match the room GLB file names (room_&lt;variant&gt;.glb).</summary>
        public static readonly CastleRoomTemplate[] All =
        {
            new CastleRoomTemplate("gatehouse_courtyard", "Gatehouse Courtyard", RoomType.Start, 3, 3, 1),
            new CastleRoomTemplate("colossal_cathedral", "Colossal Cathedral", RoomType.GrandHall, 6, 6, 2, false, true),
            new CastleRoomTemplate("grand_nave_hall", "Grand Nave Hall", RoomType.GrandHall, 9, 3, 2, false, true),
            new CastleRoomTemplate("great_cloister", "Great Cloister", RoomType.Hallway, 5, 3, 1),
            new CastleRoomTemplate("vaulted_rotunda", "Vaulted Rotunda", RoomType.GrandHall, 3, 3, 2, false, true),
            new CastleRoomTemplate("curved_gallery", "Curved Gallery", RoomType.Hallway, 2, 2, 1),
            new CastleRoomTemplate("spiral_tower", "Spiral Stair Tower", RoomType.StairwellUp, 2, 2, 2, false, true),
            new CastleRoomTemplate("long_corridor", "East-West Corridor", RoomType.Hallway, 4, 1, 1),
            new CastleRoomTemplate("north_corridor", "North-South Corridor", RoomType.Hallway, 1, 4, 1),
            new CastleRoomTemplate("mezzanine_library", "Mezzanine Library", RoomType.GrandHall, 4, 3, 2, false, true),
            new CastleRoomTemplate("reliquary_sanctuary", "Reliquary Sanctuary", RoomType.EggRoom, 3, 3, 1),
            new CastleRoomTemplate("sacrificial_hall", "Sacrificial Pit Hall", RoomType.MouthRoom, 3, 3, 1),
            new CastleRoomTemplate("cliffside_lookout", "Cliffside Lookout", RoomType.Belfry, 4, 2, 1),
            new CastleRoomTemplate("dungeon_cellblock", "Dungeon Cellblock", RoomType.Catacomb, 4, 2, 1),
            new CastleRoomTemplate("barrel_cellar", "Barrel Cellar", RoomType.Hallway, 3, 2, 1),
            new CastleRoomTemplate("refectory_banquet", "Refectory Hall", RoomType.Hallway, 5, 2, 1),
            new CastleRoomTemplate("cistern_vault", "Cistern Vault", RoomType.Catacomb, 3, 3, 1),
            new CastleRoomTemplate("bell_belfry", "High Bell Belfry", RoomType.Belfry, 2, 2, 2, false, true),
            new CastleRoomTemplate("collapsed_nave", "Collapsed Nave", RoomType.Hallway, 4, 3, 1),
            new CastleRoomTemplate("weeping_cloister", "Weeping Cloister", RoomType.StatueGallery, 4, 2, 1),
            new CastleRoomTemplate("ruined_viaduct", "Ruined Cloud Viaduct", RoomType.CloudBridge, 3, 2, 1, true),
            new CastleRoomTemplate("sanctuary_apse", "Sanctuary Apse", RoomType.ExitRoom, 3, 3, 2),
        };

        public static CastleRoomTemplate ByVariant(string variant)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Variant == variant) return All[i];
            return null;
        }
    }
}
