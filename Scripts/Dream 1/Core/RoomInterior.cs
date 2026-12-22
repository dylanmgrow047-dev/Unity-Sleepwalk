using System;
using System.Collections.Generic;

namespace Sleepwalk.Dream
{
    public enum InteriorKind { Bookshelf, Pew, Desk, Table, Barrel, Crate, Candelabra, Pulpit, Astrolabe, Dais, Brazier }

    /// <summary>One piece of furniture inside a room. x/z are relative to the room centre; y is height above the room's base.</summary>
    public sealed class RoomInteriorProp
    {
        public InteriorKind Kind;
        public double X, Y, Z, RotY, W, H, D;

        public RoomInteriorProp(InteriorKind kind, double x, double y, double z, double rotY, double w, double h, double d)
        {
            Kind = kind; X = x; Y = y; Z = z; RotY = rotY; W = w; H = h; D = d;
        }
    }

    /// <summary>
    /// Where the furniture goes in each room. This is the single source of truth: the castle builder uses it to place
    /// furniture models, and the item placer uses it to keep pickups from spawning inside furniture.
    /// Rules (from the original game): nothing blocks a doorway (4.6m+ clear), nothing overlaps the staircases,
    /// and nothing overlaps anything else (0.7m gap).
    /// </summary>
    public static class RoomInterior
    {
        public static List<RoomInteriorProp> GetProps(DreamRoom room)
        {
            List<RoomInteriorProp> placed = new List<RoomInteriorProp>();
            if (room.IsCloud) return placed;

            double halfX = room.SpanX * CastleConstants.GridUnit / 2.0;
            double halfZ = room.SpanZ * CastleConstants.GridUnit / 2.0;
            string variant = room.Variant;

            bool hasMezzanine = room.SpanY == 2 &&
                (variant == "colossal_cathedral" || variant == "grand_nave_hall" ||
                 variant == "mezzanine_library" || variant == "vaulted_rotunda");
            bool isSpiral = variant == "spiral_tower" || variant == "bell_belfry";

            Action<RoomInteriorProp> tryPlace = delegate (RoomInteriorProp p)
            {
                bool isRot90 = Math.Abs(Math.Sin(p.RotY)) > 0.7;
                double hx = (isRot90 ? p.D : p.W) / 2.0;
                double hz = (isRot90 ? p.W : p.D) / 2.0;

                // 1. stay inside the walls (0.65m margin)
                if (p.X - hx < -halfX + 0.65 || p.X + hx > halfX - 0.65) return;
                if (p.Z - hz < -halfZ + 0.65 || p.Z + hz > halfZ - 0.65) return;

                // 2. never block a doorway on the same floor
                int propFloor = p.Y >= CastleConstants.FloorHeight * 0.5 ? 1 : 0;
                double wx = room.Center.X + p.X;
                double wz = room.Center.Z + p.Z;
                double clearR = Math.Max(hx, hz) + 3.8;
                foreach (RoomPortal portal in room.Portals)
                {
                    if (portal.FloorOffset != propFloor) continue;
                    if (Hypot(wx - portal.WorldX, wz - portal.WorldZ) < clearR) return;
                }

                // 3. never overlap the grand staircase or the spiral shaft
                if (hasMezzanine && propFloor == 0 && p.Z - hz < -halfZ + 7.6 && p.X - hx < -halfX + 18.5) return;
                if (isSpiral && Hypot(p.X, p.Z) < 5.4) return;

                // 4. never overlap the central altar / mouth / start pedestal
                if ((room.Type == RoomType.EggRoom || room.Type == RoomType.MouthRoom || room.Type == RoomType.Start) &&
                    p.Kind != InteriorKind.Brazier && Hypot(p.X, p.Z) < 4.8) return;

                // 5. never overlap another prop (0.7m buffer)
                foreach (RoomInteriorProp other in placed)
                {
                    if (Math.Abs(other.Y - p.Y) > 2.5) continue;
                    bool oRot90 = Math.Abs(Math.Sin(other.RotY)) > 0.7;
                    double ohx = (oRot90 ? other.D : other.W) / 2.0;
                    double ohz = (oRot90 ? other.W : other.D) / 2.0;
                    if (Math.Abs(p.X - other.X) < hx + ohx + 0.7 && Math.Abs(p.Z - other.Z) < hz + ohz + 0.7) return;
                }

                placed.Add(p);
            };

            Func<InteriorKind, double, double, double, double, double, double, double, RoomInteriorProp> P =
                (k, x, y, z, rot, w, h, d) => new RoomInteriorProp(k, x, y, z, rot, w, h, d);
            double pi = Math.PI;
            double fh = CastleConstants.FloorHeight;

            // Start courtyard: 4 corner braziers
            if (room.Type == RoomType.Start)
            {
                double[][] spots = { new[] { -6.5, -6.5 }, new[] { 6.5, -6.5 }, new[] { -6.5, 6.5 }, new[] { 6.5, 6.5 } };
                foreach (double[] s in spots) tryPlace(P(InteriorKind.Brazier, s[0], 0, s[1], 0, 1.2, 1.8, 1.2));
            }

            // Colossal cathedral & grand nave: pews, pulpit, candelabras, upper bookshelves
            if (variant == "colossal_cathedral" || variant == "grand_nave_hall")
            {
                foreach (double px in new[] { -10.0, -4.0, 4.0, 10.0 })
                {
                    tryPlace(P(InteriorKind.Pew, px, 0, -5.2, 0, 4.2, 1.25, 0.75));
                    tryPlace(P(InteriorKind.Pew, px, 0, 5.2, pi, 4.2, 1.25, 0.75));
                }
                tryPlace(P(InteriorKind.Pulpit, 0, 0, -2.4, 0, 1.0, 1.55, 0.85));
                double[][] cand = { new[] { -14.0, -3.4 }, new[] { 14.0, -3.4 }, new[] { -14.0, 3.4 }, new[] { 14.0, 3.4 } };
                foreach (double[] c in cand) tryPlace(P(InteriorKind.Candelabra, c[0], 0, c[1], 0, 0.7, 2.3, 0.7));
                tryPlace(P(InteriorKind.Bookshelf, -6, fh, halfZ - 1.25, pi, 3.0, 3.5, 0.8));
                tryPlace(P(InteriorKind.Bookshelf, 6, fh, halfZ - 1.25, pi, 3.0, 3.5, 0.8));
            }

            // Mezzanine library
            if (variant == "mezzanine_library")
            {
                foreach (double bx in new[] { -8.5, -3.5, 3.5, 8.5 })
                {
                    tryPlace(P(InteriorKind.Bookshelf, bx, 0, halfZ - 1.25, pi, 3.0, 3.8, 0.8));
                    tryPlace(P(InteriorKind.Bookshelf, bx, fh, halfZ - 1.25, pi, 3.0, 3.4, 0.8));
                }
                tryPlace(P(InteriorKind.Desk, -4.8, 0, 1.8, 0, 2.2, 1.1, 1.2));
                tryPlace(P(InteriorKind.Desk, 4.8, 0, -1.6, pi, 2.2, 1.1, 1.2));
                tryPlace(P(InteriorKind.Candelabra, 0, 0, 0, 0, 0.7, 2.3, 0.7));
            }

            // Vaulted rotunda
            if (variant == "vaulted_rotunda")
            {
                tryPlace(P(InteriorKind.Dais, 0, 0, 0, 0, 5.4, 0.28, 5.4));
                tryPlace(P(InteriorKind.Desk, 0, 0.28, 0, 0, 2.2, 1.1, 1.2));
                for (int i = 0; i < 6; i++)
                {
                    double a = (i / 6.0) * pi * 2;
                    tryPlace(P(InteriorKind.Candelabra, Math.Cos(a) * 5.2, 0, Math.Sin(a) * 5.2, 0, 0.7, 2.3, 0.7));
                }
            }

            // Reliquary egg room
            if (room.Type == RoomType.EggRoom)
            {
                double[][] spots = { new[] { -5.6, -5.6 }, new[] { 5.6, -5.6 }, new[] { -5.6, 5.6 }, new[] { 5.6, 5.6 } };
                foreach (double[] s in spots) tryPlace(P(InteriorKind.Candelabra, s[0], 0, s[1], 0, 0.7, 2.3, 0.7));
                tryPlace(P(InteriorKind.Pew, 0, 0, 6.4, pi, 4.2, 1.25, 0.75));
            }

            // Mouth room: 4 braziers
            if (room.Type == RoomType.MouthRoom)
            {
                double[][] spots = { new[] { -4.8, -4.8 }, new[] { 4.8, -4.8 }, new[] { -4.8, 4.8 }, new[] { 4.8, 4.8 } };
                foreach (double[] s in spots) tryPlace(P(InteriorKind.Brazier, s[0], 0, s[1], 0, 1.0, 1.4, 1.0));
            }

            // Barrel cellar
            if (variant == "barrel_cellar")
            {
                double[][] spots =
                {
                    new[] { -7.2, -3.5 }, new[] { -5.6, -4.1 }, new[] { 6.8, 3.6 },
                    new[] { 5.2, 4.2 }, new[] { -6.5, 3.9 }, new[] { 0.0, -4.5 }
                };
                foreach (double[] s in spots) tryPlace(P(InteriorKind.Barrel, s[0], 0, s[1], 0, 1.0, 1.15, 1.0));
                tryPlace(P(InteriorKind.Crate, 6.8, 0, -3.8, 0, 1.0, 1.0, 1.0));
                tryPlace(P(InteriorKind.Crate, 5.4, 0, -4.0, 0, 1.0, 1.0, 1.0));
                tryPlace(P(InteriorKind.Bookshelf, 0, 0, halfZ - 1.25, pi, 3.0, 3.2, 0.8));
            }

            // Refectory hall
            if (variant == "refectory_banquet")
            {
                foreach (double tx in new[] { -9.5, 0.0, 9.5 }) tryPlace(P(InteriorKind.Table, tx, 0, 0, 0, 6.4, 1.0, 3.6));
                tryPlace(P(InteriorKind.Bookshelf, -11, 0, halfZ - 1.25, pi, 3.0, 3.4, 0.8));
                tryPlace(P(InteriorKind.Bookshelf, 11, 0, halfZ - 1.25, pi, 3.0, 3.4, 0.8));
            }

            // Dungeon cellblock
            if (variant == "dungeon_cellblock")
            {
                tryPlace(P(InteriorKind.Desk, 0, 0, 3.6, pi, 2.2, 1.1, 1.2));
                tryPlace(P(InteriorKind.Crate, -8, 0, 4.0, 0, 1.0, 1.0, 1.0));
                tryPlace(P(InteriorKind.Crate, 8, 0, 4.0, 0, 1.0, 1.0, 1.0));
            }

            // Long corridors
            if (variant == "long_corridor" || variant == "north_corridor")
            {
                if (room.SpanX > room.SpanZ)
                {
                    tryPlace(P(InteriorKind.Bookshelf, -6, 0, -halfZ + 1.15, 0, 2.6, 3.2, 0.8));
                    tryPlace(P(InteriorKind.Bookshelf, 6, 0, halfZ - 1.15, pi, 2.6, 3.2, 0.8));
                    tryPlace(P(InteriorKind.Candelabra, 0, 0, -halfZ + 1.2, 0, 0.7, 2.3, 0.7));
                }
                else
                {
                    tryPlace(P(InteriorKind.Bookshelf, -halfX + 1.15, 0, -6, pi / 2, 2.6, 3.2, 0.8));
                    tryPlace(P(InteriorKind.Bookshelf, halfX - 1.15, 0, 6, -pi / 2, 2.6, 3.2, 0.8));
                    tryPlace(P(InteriorKind.Candelabra, -halfX + 1.2, 0, 0, 0, 0.7, 2.3, 0.7));
                }
            }

            // Cliffside lookout
            if (variant == "cliffside_lookout")
            {
                tryPlace(P(InteriorKind.Astrolabe, 0, 0, 0, 0, 1.5, 2.1, 1.5));
                tryPlace(P(InteriorKind.Pew, -6.5, 0, 0, pi / 2, 3.6, 1.25, 0.75));
                tryPlace(P(InteriorKind.Pew, 6.5, 0, 0, -pi / 2, 3.6, 1.25, 0.75));
                tryPlace(P(InteriorKind.Candelabra, -10.5, 0, -4.2, 0, 0.7, 2.3, 0.7));
                tryPlace(P(InteriorKind.Candelabra, 10.5, 0, -4.2, 0, 0.7, 2.3, 0.7));
            }

            // Cloisters & sanctuary apse
            if (variant == "weeping_cloister" || variant == "great_cloister" || variant == "sanctuary_apse")
            {
                tryPlace(P(InteriorKind.Pew, -4.8, 0, -3.6, 0, 3.6, 1.25, 0.75));
                tryPlace(P(InteriorKind.Pew, 4.8, 0, 3.6, pi, 3.6, 1.25, 0.75));
                tryPlace(P(InteriorKind.Desk, 0, 0, halfZ - 2.4, pi, 2.2, 1.1, 1.2));
                tryPlace(P(InteriorKind.Candelabra, -6.4, 0, 4.0, 0, 0.7, 2.3, 0.7));
                tryPlace(P(InteriorKind.Candelabra, 6.4, 0, -4.0, 0, 0.7, 2.3, 0.7));
            }

            return placed;
        }

        static double Hypot(double a, double b) { return Math.Sqrt(a * a + b * b); }
    }
}
