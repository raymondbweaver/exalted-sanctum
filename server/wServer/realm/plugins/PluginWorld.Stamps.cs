using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.realm.entities;

namespace wServer.realm.plugins
{
    partial class PluginWorld
    {
        private const int MaxStamps = 32;

        private sealed class Laid
        {
            public string Name;
            public PluginStamp Def;
            public int X, Y;
            public long Until;
            public bool Lies;
            public string Fight;
            public Entity Host;

            public HashSet<IntPoint> Under;

            public IEnumerable<IntPoint> Squares { get { return Under ?? Def.Squares.Select(q => new IntPoint(X + (int)q.X, Y + (int)q.Y)); } }
        }

        private sealed class StampedSquare
        {
            public ushort Ground;
            public readonly List<Laid> On = new List<Laid>();
        }

        private readonly List<Laid> stamps = new List<Laid>();
        private readonly Dictionary<int, StampedSquare> layers = new Dictionary<int, StampedSquare>();
        private readonly Dictionary<string, PluginSpot> points = new Dictionary<string, PluginSpot>();

        partial void PointsOfFight(PluginAction a, List<PluginSpot> found);

        private void Stamp(PluginAction a)
        {
            var at = new List<PluginSpot>();
            if (a.Warned) at.AddRange(warnedAt);
            else if (a.SavedBy != null) PointsOfFight(a, at);
            else at.Add(a.Saved == null ? a.At : points[a.Saved]);
            var host = a.Fight == null ? null : a.Warned && warnedBy.ObjectDesc.ObjectId == a.Fight ? Living(warnedBy) : Enemies.Values.FirstOrDefault(e => !e.isDead && e.ObjectDesc != null && e.ObjectDesc.ObjectId == a.Fight);
            if (at.Count == 0 || a.Fight != null && host == null) { Fire(PluginEvent.StampSkipped, a.Subject, null); return; }
            foreach (var p in at) Stamp(a.Subject, p, a.Fight, host);
        }

        private void Stamp(string name, PluginSpot at, string fight, Entity host)
        {
            var d = def.Stamps[name];
            var s = new Laid { Name = name, Def = d, X = (int)Math.Floor(at.X) - (d.Width - 1) / 2, Y = (int)Math.Floor(at.Y) - (d.Height - 1) / 2, Until = clock + d.DeferMs, Fight = fight, Host = host };
            bool room = stamps.Count < MaxStamps;
            if (room && Fits(s)) { stamps.Add(s); Lay(s); }
            else if (!room || d.DeferMs == 0) Fire(PluginEvent.StampSkipped, name, null);
            else
            {
                stamps.Add(s);
                Fire(PluginEvent.StampDeferred, name, null);
            }
        }

        private bool Fits(Laid s)
        {
            bool thing = s.Def.State.Object != null;
            var its = s.Squares.ToList();
            foreach (var q in its)
            {
                int x = q.X, y = q.Y;
                for (int ry = y - s.Def.Ring; ry <= y + s.Def.Ring; ry++)
                    for (int rx = x - s.Def.Ring; rx <= x + s.Def.Ring; rx++)
                        if (!Free(rx, ry)) return false;
                if (Stood(x, y, s.Def.Margin) || def.Tiles.Values.Any(t => t.Area.Contains(x, y))) return false;
                if (thing && (Map[x, y].ObjType != 0 || Enemies.Values.Any(e => !e.isDead && Stands(e, x, y, x, y, s.Def.Margin)) || StaticObjects.Values.Any(e => Stands(e, x, y, x, y, 0)))) return false;
            }
            return true;
        }

        private void Lay(Laid s)
        {
            var changed = new List<IntPoint>();
            foreach (var q in s.Squares) if (LaySquare(s, q)) changed.Add(q);
            s.Lies = true;
            s.Until = clock + s.Def.Ms;
            Told(changed);
            Fire(PluginEvent.Stamped, s.Name, null);
        }

        private bool LaySquare(Laid s, IntPoint q)
        {
            int i = q.Y * Map.Width + q.X;
            StampedSquare l;
            if (!layers.TryGetValue(i, out l)) layers[i] = l = new StampedSquare { Ground = Map[q.X, q.Y].TileId };
            l.On.Add(s);
            return Put(q.X, q.Y, s.Def.State);
        }

        private bool LiftSquare(Laid s, IntPoint q)
        {
            int i = q.Y * Map.Width + q.X;
            var l = layers[i];
            l.On.Remove(s);
            if (l.On.Count == 0) layers.Remove(i);
            var top = l.On.LastOrDefault(o => o.Def.State.Ground != null);
            return Put(q.X, q.Y, new PluginTileState { Ground = top == null ? Manager.GameData.TileTypeToId[l.Ground] : top.Def.State.Ground, SetsObject = s.Def.State.Object != null });
        }

        private bool TakeUp(Laid s)
        {
            if (!stamps.Remove(s)) return false;
            if (!s.Lies) return true;
            var changed = new List<IntPoint>();
            foreach (var q in s.Squares) if (LiftSquare(s, q)) changed.Add(q);
            Told(changed);
            return true;
        }

        private void EndStamps(Func<Laid, bool> which)
        {
            foreach (var s in stamps.Where(which).ToList())
            {
                bool lay = s.Lies;
                if (TakeUp(s)) Fire(lay ? PluginEvent.StampEnded : PluginEvent.StampSkipped, s.Name, null);
            }
        }

        private void FightOver(string enemy)
        {
            EndStamps(s => s.Fight == enemy);
            PutDown(c => c.Fight == enemy);
        }

        private void FightOver(Room room)
        {
            var area = def.Areas[room.Def.Area];
            EndStamps(s => s.Squares.Any(q => area.Contains(q.X, q.Y)));
            PutDown(c => c.Under.Any(q => area.Contains(q.X, q.Y)));
        }

        private void TickStamps()
        {
            TickLeft();
            TickFootprints();
            if (stamps.Count == 0) return;
            EndStamps(s => s.Host != null && (s.Host.Owner != this || !Enemies.ContainsKey(s.Host.Id)));
            foreach (var s in stamps.Where(s => !s.Lies).ToList())
                if (stamps.Contains(s) && Fits(s)) Lay(s);
            EndStamps(s => clock >= s.Until);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
