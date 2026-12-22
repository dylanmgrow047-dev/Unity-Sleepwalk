using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Sleepwalk.Dream
{
    /// <summary>
    /// Writes a GeneratedDream as JSON in the same shape as the original game (camelCase keys).
    /// Used by the automated tests to compare this C# generator against the original TypeScript one,
    /// and handy for dumping a castle to look at.
    /// </summary>
    public static class DreamJson
    {
        public static string ToJson(GeneratedDream d)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append('{');
            Prop(sb, "seed", d.Seed); sb.Append(',');
            Prop(sb, "dreamLevel", d.DreamLevel); sb.Append(',');
            Key(sb, "rooms"); List(sb, d.Rooms, Room); sb.Append(',');
            Key(sb, "doors"); List(sb, d.Doors, Door); sb.Append(',');
            Key(sb, "pickups"); List(sb, d.Pickups, Pickup); sb.Append(',');
            Key(sb, "chests"); List(sb, d.Chests, Chest); sb.Append(',');
            Key(sb, "mouths"); List(sb, d.Mouths, Mouth); sb.Append(',');
            Key(sb, "statues"); List(sb, d.Statues, Statue); sb.Append(',');
            Key(sb, "symbolClues"); List(sb, d.SymbolClues, Clue); sb.Append(',');
            Key(sb, "entitySpawns"); List(sb, d.EntitySpawns, Spawn); sb.Append(',');
            Key(sb, "neutralCreatures"); List(sb, d.NeutralCreatures, Neutral); sb.Append(',');
            Key(sb, "selectedEntityTypes"); sb.Append('[');
            for (int i = 0; i < d.SelectedEntityTypes.Count; i++) { if (i > 0) sb.Append(','); Str(sb, d.SelectedEntityTypes[i].Id()); }
            sb.Append("],");
            Key(sb, "crouchEdges"); sb.Append('[');
            for (int i = 0; i < d.CrouchEdges.Count; i++) { if (i > 0) sb.Append(','); Str(sb, d.CrouchEdges[i]); }
            sb.Append("],");
            Key(sb, "spawnPoint"); Vec(sb, d.SpawnPoint); sb.Append(',');
            Prop(sb, "exitDoorId", d.ExitDoorId);
            sb.Append('}');
            return sb.ToString();
        }

        delegate void Writer<T>(StringBuilder sb, T item);

        static void List<T>(StringBuilder sb, List<T> items, Writer<T> write)
        {
            sb.Append('[');
            for (int i = 0; i < items.Count; i++) { if (i > 0) sb.Append(','); write(sb, items[i]); }
            sb.Append(']');
        }

        static void Room(StringBuilder sb, DreamRoom r)
        {
            sb.Append('{');
            Prop(sb, "id", r.Id); sb.Append(',');
            Prop(sb, "type", r.Type.Id()); sb.Append(',');
            Prop(sb, "variant", r.Variant); sb.Append(',');
            if (r.LookoutDir.HasValue) { Prop(sb, "lookoutDir", r.LookoutDir.Value.Id()); sb.Append(','); }
            Prop(sb, "gridX", r.GridX); sb.Append(',');
            Prop(sb, "gridY", r.GridY); sb.Append(',');
            Prop(sb, "gridZ", r.GridZ); sb.Append(',');
            Prop(sb, "spanX", r.SpanX); sb.Append(',');
            Prop(sb, "spanY", r.SpanY); sb.Append(',');
            Prop(sb, "spanZ", r.SpanZ); sb.Append(',');
            Key(sb, "portals"); List(sb, r.Portals, Portal); sb.Append(',');
            Prop(sb, "elevation", r.Elevation); sb.Append(',');
            Key(sb, "center"); Vec(sb, r.Center); sb.Append(',');
            Key(sb, "size"); Vec(sb, r.Size); sb.Append(',');
            Key(sb, "connections"); sb.Append('{');
            bool first = true;
            foreach (Dir dir in new[] { Dir.North, Dir.South, Dir.East, Dir.West })
            {
                string id = r.Connections.Get(dir);
                if (id == null) continue;
                if (!first) sb.Append(',');
                first = false;
                Prop(sb, dir.Id(), id);
            }
            sb.Append("},");
            Prop(sb, "isCloud", r.IsCloud); sb.Append(',');
            Prop(sb, "depth", r.Depth);
            sb.Append('}');
        }

        static void Portal(StringBuilder sb, RoomPortal p)
        {
            sb.Append('{');
            Prop(sb, "dir", p.Dir.Id()); sb.Append(',');
            Prop(sb, "cellOffset", p.CellOffset); sb.Append(',');
            Prop(sb, "floorOffset", p.FloorOffset); sb.Append(',');
            Prop(sb, "targetRoomId", p.TargetRoomId); sb.Append(',');
            Prop(sb, "worldX", p.WorldX); sb.Append(',');
            Prop(sb, "worldY", p.WorldY); sb.Append(',');
            Prop(sb, "worldZ", p.WorldZ);
            if (p.IsCrouch) { sb.Append(','); Prop(sb, "isCrouch", true); }
            sb.Append('}');
        }

        static void Door(StringBuilder sb, DreamDoor d)
        {
            sb.Append('{');
            Prop(sb, "id", d.Id); sb.Append(',');
            Prop(sb, "type", d.Type.Id()); sb.Append(',');
            Key(sb, "position"); Vec(sb, d.Position); sb.Append(',');
            Prop(sb, "rotationY", d.RotationY); sb.Append(',');
            Prop(sb, "unlocked", d.Unlocked); sb.Append(',');
            Prop(sb, "fromRoomId", d.FromRoomId); sb.Append(',');
            Prop(sb, "toRoomId", d.ToRoomId);
            if (d.SymbolCode != null)
            {
                sb.Append(','); Key(sb, "symbolCode"); sb.Append('[');
                for (int i = 0; i < d.SymbolCode.Length; i++) { if (i > 0) sb.Append(','); sb.Append(d.SymbolCode[i]); }
                sb.Append(']');
            }
            sb.Append('}');
        }

        static void Pickup(StringBuilder sb, DreamPickup p)
        {
            sb.Append('{');
            Prop(sb, "id", p.Id); sb.Append(',');
            Prop(sb, "itemId", p.ItemId.Id()); sb.Append(',');
            Key(sb, "position"); Vec(sb, p.Position); sb.Append(',');
            if (p.RotationY.HasValue) { Prop(sb, "rotationY", p.RotationY.Value); sb.Append(','); }
            Prop(sb, "placement", p.Placement.Id()); sb.Append(',');
            if (p.PropSupport.HasValue) { Prop(sb, "propSupport", p.PropSupport.Value.Id()); sb.Append(','); }
            Prop(sb, "collected", p.Collected); sb.Append(',');
            Prop(sb, "roomId", p.RoomId);
            sb.Append('}');
        }

        static void Chest(StringBuilder sb, DreamChest c)
        {
            sb.Append('{');
            Prop(sb, "id", c.Id); sb.Append(',');
            Prop(sb, "color", c.Color.Id()); sb.Append(',');
            Prop(sb, "requiredKey", c.RequiredKey.Id()); sb.Append(',');
            Key(sb, "position"); Vec(sb, c.Position); sb.Append(',');
            Prop(sb, "rotationY", c.RotationY); sb.Append(',');
            Prop(sb, "opened", c.Opened); sb.Append(',');
            Prop(sb, "rewardItemId", c.RewardItemId.Id()); sb.Append(',');
            Prop(sb, "roomId", c.RoomId);
            sb.Append('}');
        }

        static void Mouth(StringBuilder sb, DreamMouth m)
        {
            sb.Append('{');
            Prop(sb, "id", m.Id); sb.Append(',');
            Prop(sb, "index", m.Index); sb.Append(',');
            Key(sb, "position"); Vec(sb, m.Position); sb.Append(',');
            Prop(sb, "rotationY", m.RotationY); sb.Append(',');
            Prop(sb, "fed", m.Fed); sb.Append(',');
            Prop(sb, "roomId", m.RoomId);
            sb.Append('}');
        }

        static void Statue(StringBuilder sb, DreamStatue s)
        {
            sb.Append('{');
            Prop(sb, "id", s.Id); sb.Append(',');
            Key(sb, "position"); Vec(sb, s.Position); sb.Append(',');
            Prop(sb, "rotationY", s.RotationY); sb.Append(',');
            Prop(sb, "roomId", s.RoomId); sb.Append(',');
            Prop(sb, "isEntity", s.IsEntity);
            sb.Append('}');
        }

        static void Clue(StringBuilder sb, SymbolClue c)
        {
            sb.Append('{');
            Prop(sb, "id", c.Id); sb.Append(',');
            Prop(sb, "symbolIndex", c.SymbolIndex); sb.Append(',');
            Key(sb, "position"); Vec(sb, c.Position); sb.Append(',');
            Prop(sb, "rotationY", c.RotationY); sb.Append(',');
            Prop(sb, "discovered", c.Discovered); sb.Append(',');
            Prop(sb, "roomId", c.RoomId);
            sb.Append('}');
        }

        static void Spawn(StringBuilder sb, EntitySpawn e)
        {
            sb.Append('{');
            Prop(sb, "id", e.Id); sb.Append(',');
            Prop(sb, "type", e.Type.Id()); sb.Append(',');
            Prop(sb, "roomId", e.RoomId); sb.Append(',');
            Key(sb, "position"); Vec(sb, e.Position);
            sb.Append('}');
        }

        static void Neutral(StringBuilder sb, DreamNeutralCreature n)
        {
            sb.Append('{');
            Prop(sb, "id", n.Id); sb.Append(',');
            Prop(sb, "type", n.Type.Id()); sb.Append(',');
            Prop(sb, "name", n.Name); sb.Append(',');
            Key(sb, "position"); Vec(sb, n.Position); sb.Append(',');
            Prop(sb, "rotationY", n.RotationY); sb.Append(',');
            Prop(sb, "roomId", n.RoomId); sb.Append(',');
            Prop(sb, "giftItemId", n.GiftItemId.Id()); sb.Append(',');
            Prop(sb, "interacted", n.Interacted);
            sb.Append('}');
        }

        // ---- tiny JSON helpers ----
        static void Key(StringBuilder sb, string k) { Str(sb, k); sb.Append(':'); }
        static void Prop(StringBuilder sb, string k, string v) { Key(sb, k); Str(sb, v); }
        static void Prop(StringBuilder sb, string k, long v) { Key(sb, k); sb.Append(v.ToString(CultureInfo.InvariantCulture)); }
        static void Prop(StringBuilder sb, string k, int v) { Key(sb, k); sb.Append(v.ToString(CultureInfo.InvariantCulture)); }
        static void Prop(StringBuilder sb, string k, bool v) { Key(sb, k); sb.Append(v ? "true" : "false"); }
        static void Prop(StringBuilder sb, string k, double v) { Key(sb, k); Num(sb, v); }
        static void Num(StringBuilder sb, double v) { sb.Append(v.ToString("R", CultureInfo.InvariantCulture)); }

        static void Str(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\');
                sb.Append(c);
            }
            sb.Append('"');
        }

        static void Vec(StringBuilder sb, DVec3 v)
        {
            sb.Append("{\"x\":"); Num(sb, v.X);
            sb.Append(",\"y\":"); Num(sb, v.Y);
            sb.Append(",\"z\":"); Num(sb, v.Z);
            sb.Append('}');
        }
    }
}
