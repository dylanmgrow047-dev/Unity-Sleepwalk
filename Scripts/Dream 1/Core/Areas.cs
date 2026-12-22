using System;

namespace Sleepwalk.Dream
{
    /// <summary>The regions of the expanded world (Rogue Legacy style: a hub with a themed area in every direction).</summary>
    public enum AreaId
    {
        OldMonastery,    // the centre: the original castle
        ClockTower,      // north, purple
        CliffsideCaves,  // south, green
        OldHouse,        // east, light brown
        Catacombs,       // west, dark grey
        SunkenCity       // below, dark blue
    }

    /// <summary>Name, place and colours of one area. All colours are red/green/blue from 0 to 1.</summary>
    public sealed class AreaInfo
    {
        public AreaId Id;
        public string Name;
        /// <summary>Added in front of every room/item id of that area so ids stay unique ("ct_room_3").</summary>
        public string Prefix;
        /// <summary>Which side of the central castle it sits on (null for the centre and for the area below).</summary>
        public Dir? Side;
        public bool IsBelow;
        /// <summary>Multiplies the colours of every stone/wood surface in the area.</summary>
        public double[] Tint;
        public double[] Sky;
        /// <summary>How strong the sunlight is in this area (1 = the original).</summary>
        public double SunScale;

        public AreaInfo(AreaId id, string name, string prefix, Dir? side, bool below, double[] tint, double[] sky, double sun)
        {
            Id = id; Name = name; Prefix = prefix; Side = side; IsBelow = below; Tint = tint; Sky = sky; SunScale = sun;
        }
    }

    public static class Areas
    {
        public static readonly AreaInfo[] All =
        {
            new AreaInfo(AreaId.OldMonastery,   "Old Monastery",   "",    null,       false, new[] { 1.00, 1.00, 1.00 }, new[] { 0.741, 0.847, 0.933 }, 1.00),
            new AreaInfo(AreaId.ClockTower,     "Clock Tower",     "ct_", Dir.North,  false, new[] { 0.78, 0.62, 0.95 }, new[] { 0.52, 0.42, 0.72 },    0.80),
            new AreaInfo(AreaId.CliffsideCaves, "Cliffside Caves", "cc_", Dir.South,  false, new[] { 0.60, 0.85, 0.62 }, new[] { 0.42, 0.58, 0.46 },    0.75),
            new AreaInfo(AreaId.OldHouse,       "Old House",       "oh_", Dir.East,   false, new[] { 0.90, 0.74, 0.52 }, new[] { 0.80, 0.66, 0.50 },    0.90),
            new AreaInfo(AreaId.Catacombs,      "Dark Catacombs",  "dc_", Dir.West,   false, new[] { 0.50, 0.50, 0.55 }, new[] { 0.24, 0.25, 0.29 },    0.45),
            new AreaInfo(AreaId.SunkenCity,     "Sunken City",     "sc_", null,       true,  new[] { 0.38, 0.52, 0.88 }, new[] { 0.10, 0.20, 0.40 },    0.50),
        };

        public static AreaInfo Get(AreaId id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return All[0];
        }
    }
}
