using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    internal interface IXolotlRoom
    {
        Position XolotlCentre { get; }

        void XolotlChant();

        void XolotlDied(Entity xolotl);
    }

    internal static class XolotlRoom
    {
        private const string Ring1 = "-6,-15, -5,-15, -4,-15, -3,-15, -2,-15, -1,-15, 0,-15, 1,-15, 2,-15, 3,-15, 4,-15, 5,-15, 6,-15, -10,-14, -9,-14, -8,-14, -7,-14, -6,-14, -5,-14, -4,-14, -3,-14, -2,-14, -1,-14, 0,-14, 1,-14, 2,-14, 3,-14, 4,-14, 5,-14, 6,-14, 7,-14, 8,-14, 9,-14, 10,-14, -12,-13, -11,-13, -10,-13, -9,-13, -8,-13, -7,-13, -6,-13, 6,-13, 7,-13, 8,-13, 9,-13, 10,-13, 11,-13, 12,-13, -13,-12, -12,-12, -11,-12, -10,-12, 10,-12, 11,-12, 12,-12, 13,-12, -13,-11, -12,-11, 12,-11, 13,-11, -14,-10, -13,-10, -12,-10, 12,-10, 13,-10, 14,-10, -14,-9, -13,-9, 13,-9, 14,-9, -14,-8, -13,-8, 13,-8, 14,-8, -14,-7, -13,-7, 13,-7, 14,-7, -15,-6, -14,-6, -13,-6, 13,-6, 14,-6, 15,-6, -15,-5, -14,-5, 14,-5, 15,-5, -15,-4, -14,-4, 14,-4, 15,-4, -15,-3, -14,-3, 14,-3, 15,-3, -15,-2, -14,-2, 14,-2, 15,-2, -15,-1, -14,-1, 14,-1, 15,-1, -15,0, -14,0, 14,0, 15,0, -15,1, -14,1, 14,1, 15,1, -15,2, -14,2, 14,2, 15,2, -15,3, -14,3, 14,3, 15,3, -15,4, -14,4, 14,4, 15,4, -15,5, -14,5, 14,5, 15,5, -15,6, -14,6, -13,6, 13,6, 14,6, 15,6, -14,7, -13,7, 13,7, 14,7, -14,8, -13,8, 13,8, 14,8, -14,9, -13,9, 13,9, 14,9, -14,10, -13,10, -12,10, 12,10, 13,10, 14,10, -13,11, -12,11, 12,11, 13,11, -13,12, -12,12, -11,12, -10,12, 10,12, 11,12, 12,12, 13,12, -12,13, -11,13, -10,13, -9,13, -8,13, -7,13, -6,13, 6,13, 7,13, 8,13, 9,13, 10,13, 11,13, 12,13, -10,14, -9,14, -8,14, -7,14, -6,14, -5,14, -4,14, -3,14, -2,14, -1,14, 0,14, 1,14, 2,14, 3,14, 4,14, 5,14, 6,14, 7,14, 8,14, 9,14, 10,14, -6,15, -5,15, -4,15, -3,15, -2,15, -1,15, 0,15, 1,15, 2,15, 3,15, 4,15, 5,15, 6,15";
        private const string Ring2 = "-5,-13, -4,-13, -3,-13, -2,-13, -1,-13, 0,-13, 1,-13, 2,-13, 3,-13, 4,-13, 5,-13, -9,-12, -8,-12, -7,-12, -6,-12, -5,-12, 5,-12, 6,-12, 7,-12, 8,-12, 9,-12, -11,-11, -10,-11, -9,-11, 9,-11, 10,-11, 11,-11, -11,-10, 11,-10, -12,-9, -11,-9, 11,-9, 12,-9, -12,-8, 12,-8, -12,-7, 12,-7, -12,-6, 12,-6, -13,-5, -12,-5, 12,-5, 13,-5, -13,-4, 13,-4, -13,-3, 13,-3, -13,-2, 13,-2, -13,-1, 13,-1, -13,0, 13,0, -13,1, 13,1, -13,2, 13,2, -13,3, 13,3, -13,4, 13,4, -13,5, -12,5, 12,5, 13,5, -12,6, 12,6, -12,7, 12,7, -12,8, 12,8, -12,9, -11,9, 11,9, 12,9, -11,10, 11,10, -11,11, -10,11, -9,11, 9,11, 10,11, 11,11, -9,12, -8,12, -7,12, -6,12, -5,12, 5,12, 6,12, 7,12, 8,12, 9,12, -5,13, -4,13, -3,13, -2,13, -1,13, 0,13, 1,13, 2,13, 3,13, 4,13, 5,13";

        private static readonly List<IntPoint>[] rings = { Parse(Ring1), Parse(Ring2) };

        private static List<IntPoint> Parse(string s)
        {
            var v = s.Split(',').Select(p => int.Parse(p.Trim())).ToArray();
            var list = new List<IntPoint>();
            for (int i = 0; i + 1 < v.Length; i += 2) list.Add(new IntPoint(v[i], v[i + 1]));
            return list;
        }

        internal static int RingSize(int ring)
        {
            return rings[ring - 1].Count;
        }

        internal static void Flood(World world, Position centre, int ring)
        {
            Flood(world, centre, ring, 0, 99);
        }

        internal static void Flood(World world, Position centre, int ring, double minDist, double maxDist)
        {
            ushort water;
            if (!world.Manager.GameData.IdToTileType.TryGetValue("ST Evil Water", out water)) return;
            int cx = (int)centre.X, cy = (int)centre.Y;
            foreach (var p in rings[ring - 1])
            {
                int x = cx + p.X, y = cy + p.Y;
                double d = Math.Sqrt(p.X * p.X + p.Y * p.Y);
                if (d < minDist || d > maxDist) continue;
                if (x < 0 || y < 0 || x >= world.Map.Width || y >= world.Map.Height) continue;
                var t = world.Map[x, y].Clone();
                if (t.TileId == water) continue;
                t.TileId = water;
                world.Map[x, y] = t;
            }
        }

        internal static IEnumerable<Position> TotemSpots(Position centre)
        {
            foreach (var dy in new[] { -7, 7 })
                foreach (var dx in new[] { -7, 7 })
                    yield return new Position { X = centre.X + dx, Y = centre.Y + dy };
        }

        internal static Entity Add(World world, string name, float x, float y)
        {
            Entity e = Entity.Resolve(world.Manager, name);
            e.Move(x, y);
            world.EnterWorld(e);
            return e;
        }

        internal static readonly HashSet<string> Helpers = new HashSet<string>
        {
            "Lightning Target", "Lightning Target 2", "Lightning Target 3", "Lightning Target T", "Lightning Target X", "Lightning Target N",
            "Lightning Target E", "Lightning Target S", "Lightning Target W", "Lightning Target NE", "Lightning Target NW", "Lightning Target SE",
            "Lightning Target SW", "Lightning Strike", "Lightning Totem"
        };

        internal static void ClearHelpers(World world, Entity except)
        {
            foreach (var e in new List<Entity>(world.Enemies.Values))
                if (e != except && e.ObjectDesc != null && Helpers.Contains(e.ObjectDesc.ObjectId)) world.LeaveWorld(e);
            world.Timers.Add(new WorldTimer(200, (w, t) =>
            {
                foreach (var e in new List<Entity>(w.Enemies.Values).Concat(w.StaticObjects.Values))
                {
                    if (e.ObjectDesc == null || (e.ObjectDesc.ObjectId != "Storm Generator" && e.ObjectDesc.ObjectId != "Dialogue Controller")) continue;
                    if (e.ObjectDesc.ObjectId == "Storm Generator")
                        w.BroadcastPacket(new wServer.networking.svrPackets.PlaySoundPacket { OwnerId = e.Id, SoundId = 0 }, null);
                    w.LeaveWorld(e);
                }
            }));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
