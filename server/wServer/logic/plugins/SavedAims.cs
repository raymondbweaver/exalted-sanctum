using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.logic.behaviors;
using wServer.realm;

namespace wServer.logic.plugins
{
    internal sealed class SavedAims
    {
        private readonly List<Position> points;
        private readonly List<double> angles;
        private readonly Position? origin;

        internal SavedAims(IEnumerable<Position> from, int most, double apart, Entity host, bool bearings, Position? frame = null)
        {
            origin = frame;
            points = new List<Position>();
            foreach (var p in from)
            {
                if (points.Count >= most) break;
                if (points.All(q => MathsUtils.Dist(p.X, p.Y, q.X, q.Y) >= apart)) points.Add(p);
            }
            if (frame != null) angles = points.Select(p => Math.Atan2(p.Y - frame.Value.Y, p.X - frame.Value.X) * 180 / Math.PI).ToList();
            else if (bearings) angles = points.Select(p => Shots.Angle(host, p)).ToList();
        }

        internal int Count { get { return points.Count; } }

        private IEnumerable<int> Which(int index) { return index < 0 ? Enumerable.Range(0, points.Count) : index < points.Count ? new[] { index } : new int[0]; }

        internal IEnumerable<Position> Spots(Entity host, int index, double angle, double distance, double forward = 0, double side = 0)
        {
            bool off = Math.Abs(forward) + Math.Abs(side) > 1e-9;
            if (off && angles == null) yield break;
            foreach (int i in Which(index))
            {
                double turn = angles == null ? angle : angles[i] + angle;
                var at = angles == null ? points[i] : origin ?? Fx.Spot(host.X, host.Y);
                double along = distance + forward;
                yield return Fx.Spot(at.X + along * Shots.Cos(turn) - side * Shots.Sin(turn), at.Y + along * Shots.Sin(turn) + side * Shots.Cos(turn));
            }
        }

        internal Position? First(Entity host, double forward = 0, double side = 0)
        {
            if (points.Count == 0) return null;
            if (Math.Abs(forward) + Math.Abs(side) > 1e-9) return Spots(host, 0, 0, 0, forward, side).Cast<Position?>().FirstOrDefault();
            if (origin != null) return Spots(host, 0, 0, 1).First();
            return Spots(host, 0, 0, angles == null ? 0 : 1).First();
        }

        internal IEnumerable<double> Angles(Position from, int index)
        {
            return Which(index).Select(i => angles == null ? Math.Atan2(points[i].Y - from.Y, points[i].X - from.X) * 180 / Math.PI : angles[i]);
        }

        private static string Key(string name) { return "saved aims " + name; }
        internal static SavedAims Of(Entity host, string name) { return Foe.Held<SavedAims>(host, Key(name)); }
        internal void Keep(Entity host, string name) { host.StateStorage[Key(name)] = this; }
        internal static void Drop(Entity host, string name) { host.StateStorage.Remove(Key(name)); }
    }

    internal sealed class WallDash
    {
        internal const double Longest = 40, Stride = 0.4;

        private readonly double dx, dy;
        private double left;
        private int squareX, squareY;

        internal bool Moved { get; private set; }

        internal WallDash(Entity host, Position to, double past)
        {
            double x = to.X - host.X, y = to.Y - host.Y, far = Math.Sqrt(x * x + y * y);
            squareX = (int)host.X;
            squareY = (int)host.Y;
            if (far < 0.01) return;
            dx = x / far;
            dy = y / far;
            left = Math.Min(Longest, far + past);
        }

        internal bool Go(Entity host, double tiles, Action<Position> passed)
        {
            double x = host.X, y = host.Y;
            for (tiles = Math.Min(tiles, left); tiles > 1e-6;)
            {
                double step = Math.Min(Stride, tiles);
                if (!Free(host.Owner, x, y, x + dx * step, y + dy * step)) { left = 0; break; }
                x += dx * step;
                y += dy * step;
                tiles -= step;
                left -= step;
                if ((int)x == squareX && (int)y == squareY) continue;
                passed(Fx.Spot(squareX + 0.5, squareY + 0.5));
                squareX = (int)x;
                squareY = (int)y;
            }
            if (Math.Abs(x - host.X) + Math.Abs(y - host.Y) > 1e-6)
            {
                Moved = true;
                host.Move((float)x, (float)y);
                host.UpdateCount++;
            }
            return left <= 1e-6;
        }

        private static bool Free(World world, double x, double y, double nx, double ny)
        {
            int ox = (int)x, oy = (int)y, tx = (int)nx, ty = (int)ny;
            if (nx < 0 || ny < 0) return false;
            if (ox == tx && oy == ty) return true;
            var map = world.MoveMap;
            return map.Walkable(tx, ty) && (ox == tx || oy == ty || map.Walkable(ox, ty) || map.Walkable(tx, oy));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
