using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.logic.behaviors;
using wServer.realm;

namespace wServer.logic.plugins
{
    partial class PluginFight
    {
        private const int Tries = 400, Orders = 12;

        private static bool Flew(BossDef.Step s, List<bool> flights)
        {
            return s.On("whole") ? flights.Count > 0 && flights.All(f => f) : flights.Any(f => f);
        }

        private bool Pick(BossDef.Step s, PluginSum.Values v)
        {
            saved[s.Text("name")] = new SavedAims(new Position[0], 0, 0, host, false);
            var inside = s.Has("area") ? Rules?.FightArea(s.Text("area")) : null;
            if (s.Has("area") && inside == null) return false;
            Position? middle = null;
            if (s.Has("around") || inside == null)
            {
                var from = s.Has("around") ? Spots(s.At("around"), v).Take(1).ToList() : new List<Position> { Fx.Spot(homeX, homeY) };
                if (from.Count == 0) return false;
                middle = from[0];
            }
            var data = world.Manager.GameData;
            var grounds = s.Has("grounds") ? new HashSet<ushort>(s.Raw("grounds").Select(g => data.IdToTileType[(string)g])) : null;
            double within = s.Num("within", v), crowd = s.Num("crowd", v), apart = s.Num("apart", v);
            int count = s.Whole("count", v);
            var players = InRoom().Where(Seen).ToList();

            var places = new List<KeyValuePair<int, Position>>();
            for (int i = 0; i < Tries; i++)
            {
                Position p;
                if (middle != null)
                {
                    double angle = Behavior.Random.NextDouble() * 360, far = within * Math.Sqrt(Behavior.Random.NextDouble());
                    p = Fx.Spot(middle.Value.X + far * Shots.Cos(angle), middle.Value.Y + far * Shots.Sin(angle));
                }
                else p = Fx.Spot(inside.X0 + Behavior.Random.NextDouble() * (inside.X1 + 1 - inside.X0), inside.Y0 + Behavior.Random.NextDouble() * (inside.Y1 + 1 - inside.Y0));
                if (inside != null) p = Fx.Spot(Math.Max(inside.X0 + 0.5, Math.Min(inside.X1 + 0.5, p.X)), Math.Max(inside.Y0 + 0.5, Math.Min(inside.Y1 + 0.5, p.Y)));
                if (!HasGround(p) || !world.MoveMap.Walkable((int)p.X, (int)p.Y) || grounds != null && !grounds.Contains(world.Map[(int)p.X, (int)p.Y].TileId)) continue;
                places.Add(new KeyValuePair<int, Position>(players.Count(q => MathsUtils.Dist(q.X, q.Y, p.X, p.Y) <= crowd), p));
            }
            List<KeyValuePair<int, Position>> best = null;
            for (int i = 0; i < Orders && (best == null || best.Count < count || best.Any(p => p.Key > 0)); i++)
            {
                var picked = Apart(places.OrderBy(p => p.Key).ThenBy(p => Behavior.Random.Next()), count, apart);
                if (best == null || picked.Count > best.Count || picked.Count == best.Count && picked.Sum(p => p.Key) < best.Sum(p => p.Key)) best = picked;
            }
            saved[s.Text("name")] = new SavedAims(best.Select(p => p.Value), count, 0, host, false);
            return best.Count == count;
        }

        private static List<KeyValuePair<int, Position>> Apart(IEnumerable<KeyValuePair<int, Position>> places, int most, double apart)
        {
            var picked = new List<KeyValuePair<int, Position>>();
            foreach (var p in places)
            {
                if (picked.Count >= most) break;
                if (picked.All(q => MathsUtils.Dist(p.Value.X, p.Value.Y, q.Value.X, q.Value.Y) >= apart)) picked.Add(p);
            }
            return picked;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
