using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.logic.plugins;

namespace wServer.realm.plugins
{
    public sealed partial class PluginWorld
    {
        internal PluginArea FightArea(string name)
        {
            PluginArea a;
            return def.Areas.TryGetValue(name, out a) ? a : null;
        }

        internal List<Position> SavedPoints(string enemy, string name, double forward = 0, double side = 0)
        {
            foreach (var e in Enemies.Values.Where(e => !e.isDead && string.Equals(e.ObjectDesc?.ObjectId, enemy, StringComparison.OrdinalIgnoreCase)))
            {
                var points = e.Fight != null ? e.Fight.Saved(name, forward, side) : SavedAims.Of(e, name)?.Spots(e, -1, 0, 0, forward, side).ToList();
                if (points != null && points.Count > 0) return points;
            }
            return new List<Position>();
        }

        partial void PointsOfFight(PluginAction a, List<PluginSpot> found) { found.AddRange(SavedPoints(a.SavedBy, a.Saved, a.Forward, a.Side).Select(p => new PluginSpot { X = p.X, Y = p.Y })); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
