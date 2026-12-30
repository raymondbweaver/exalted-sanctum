using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.realm.entities;

namespace wServer.realm.plugins
{
    partial class PluginWorld
    {
        private const int OffReach = 12;

        private readonly Dictionary<string, string> tileStates = new Dictionary<string, string>();

        private sealed class LeftSquares
        {
            public List<IntPoint> Squares;
            public bool Defer;
            public float Margin;
        }

        private readonly Dictionary<string, LeftSquares> left = new Dictionary<string, LeftSquares>();

        private void SetTiles(string name, string state, PluginOccupied occupied = PluginOccupied.Change, float margin = 0)
        {
            if (tileStates[name] == state && !left.ContainsKey(name)) return;
            tileStates[name] = state;
            left.Remove(name);
            var tiles = def.Tiles[name];
            var to = tiles.States[state];
            var changed = new List<IntPoint>();
            var stood = new List<IntPoint>();
            for (int y = tiles.Area.Y0; y <= tiles.Area.Y1; y++)
                for (int x = tiles.Area.X0; x <= tiles.Area.X1; x++)
                {
                    if (occupied != PluginOccupied.Change && Stood(x, y, margin)) stood.Add(new IntPoint(x, y));
                    else if (Put(x, y, to)) changed.Add(new IntPoint(x, y));
                }
            if (stood.Count > 0) left[name] = new LeftSquares { Squares = stood, Defer = occupied == PluginOccupied.Defer, Margin = margin };
            if (changed.Count == 0) return;
            foreach (var p in Players.Values.Where(p => p.Owner == this))
            {
                p.SquaresChanged(changed);
                if (tiles.Area.Contains(p.X, p.Y) && !Free((int)p.X, (int)p.Y)) MoveOff(p);
            }
        }

        private bool Put(int x, int y, PluginTileState to)
        {
            var data = Manager.GameData;
            int ground = to.Ground == null ? -1 : data.IdToTileType[to.Ground];
            ushort obj = to.Object == null ? (ushort)0 : data.IdToObjectType[to.Object];
            var was = Map[x, y];
            if ((ground < 0 || was.TileId == ground) && (!to.SetsObject || was.ObjType == obj)) return false;
            var next = was.Clone();
            if (ground >= 0) next.TileId = (ushort)ground;
            if (to.SetsObject && was.ObjType != obj)
            {
                next.ObjType = obj;
                next.ObjId = obj == 0 ? 0 : GetNextEntityId();
                next.ObjectDesc = obj == 0 ? null : data.ObjectDescs[obj];
                next.Name = null;
            }
            Map[x, y] = next;
            return true;
        }

        private void TickLeft()
        {
            foreach (var l in left.Where(l => l.Value.Defer).ToList())
            {
                var to = def.Tiles[l.Key].States[tileStates[l.Key]];
                var now = l.Value.Squares.Where(s => !Stood(s.X, s.Y, l.Value.Margin)).ToList();
                if (now.Count == 0) continue;
                l.Value.Squares.RemoveAll(now.Contains);
                if (l.Value.Squares.Count == 0) left.Remove(l.Key);
                Told(now.Where(s => Put(s.X, s.Y, to)).ToList());
            }
        }

        private void Told(List<IntPoint> changed)
        {
            if (changed.Count > 0) foreach (var p in Players.Values.Where(p => p.Owner == this)) p.SquaresChanged(changed);
        }

        private static bool Stands(Entity e, int x0, int y0, int x1, int y1, float margin)
        {
            float dx = Math.Max(0, Math.Max(x0 - e.X, e.X - (x1 + 1))), dy = Math.Max(0, Math.Max(y0 - e.Y, e.Y - (y1 + 1)));
            float d = dx * dx + dy * dy;
            return d <= 0f || d < margin * margin;
        }

        private bool Stood(int x, int y, float margin) { return Players.Values.Any(p => p.Owner == this && Stands(p, x, y, x, y, margin)); }

        private bool Free(int x, int y) { return x >= 0 && y >= 0 && x < Map.Width && y < Map.Height && MoveMap.Walkable(x, y) && (Hidden == null || !Hidden.At(x, y)); }

        private void MoveOff(Player p)
        {
            int px = (int)p.X, py = (int)p.Y;
            IntPoint? best = null;
            double bestDistance = double.MaxValue;
            for (int y = py - OffReach; y <= py + OffReach; y++)
                for (int x = px - OffReach; x <= px + OffReach; x++)
                {
                    if (!Free(x, y)) continue;
                    double d = MathsUtils.DistSqr(x, y, px, py) + (ShutBetween(p.X, p.Y, x + 0.5f, y + 0.5f) == null ? 0 : 1e6);
                    if (d >= bestDistance) continue;
                    bestDistance = d;
                    best = new IntPoint(x, y);
                }
            if (best == null) { Complain("a wall came where " + p.Name + " stands, with no free square near"); return; }
            p.ServerTeleport(best.Value.X + 0.5f, best.Value.Y + 0.5f);
        }

        private void MoveTo(Player p, PluginSpot spot)
        {
            p.ServerTeleport(spot.X, spot.Y);
            if (!Free((int)spot.X, (int)spot.Y)) MoveOff(p);
        }

        internal override string ArrivalRefusal(Player player, float x, float y)
        {
            if (!Free((int)Math.Floor(x), (int)Math.Floor(y))) return "The way there is closed.";
            return ShutBetween(player.X, player.Y, x, y);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
