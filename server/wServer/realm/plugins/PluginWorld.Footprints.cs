using System;
using System.Collections.Generic;
using System.Linq;
using db;

namespace wServer.realm.plugins
{
    partial class PluginWorld
    {
        private const int MaxCarried = 8;

        private sealed class Carried
        {
            public string Name;
            public PluginFootprint Def;
            public Entity Host;
            public Laid Laid;
            public readonly HashSet<IntPoint> Passed = new HashSet<IntPoint>();

            public string Fight { get { return Def.On; } }
            public HashSet<IntPoint> Under { get { return Laid.Under; } }
        }

        private readonly HashSet<string> carrying = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<Carried> carried = new List<Carried>();

        private bool Here(Entity e) { return e.Owner == this && Enemies.TryGetValue(e.Id, out var now) && now == e && !now.isDead; }
        private Entity Living(Entity e) { return Here(e) ? e : null; }

        private void PutDown(Func<Carried, bool> which)
        {
            foreach (var name in carried.Where(which).Select(c => c.Name).ToList()) carrying.Remove(name);
            TickFootprints();
        }

        private void TickFootprints()
        {
            if (carrying.Count == 0 && carried.Count == 0) return;
            var changed = new HashSet<IntPoint>();
            foreach (var c in carried.Where(c => !carrying.Contains(c.Name) || !Here(c.Host)).ToList())
            {
                foreach (var q in c.Under) if (LiftSquare(c.Laid, q)) changed.Add(q);
                carried.Remove(c);
            }
            foreach (var name in carrying)
            {
                var d = def.Footprints[name];
                foreach (var e in Enemies.Values.Where(e => !e.isDead && e.ObjectDesc != null && e.ObjectDesc.ObjectId == d.On && !carried.Any(c => c.Host == e && c.Name == name)).ToList())
                {
                    if (carried.Count >= MaxCarried) { Complain("no more than " + MaxCarried + " enemies carry a footprint at once; the others go without"); break; }
                    carried.Add(new Carried { Name = name, Def = d, Host = e, Laid = new Laid { Name = name, Def = d.Shape, Lies = true, Under = new HashSet<IntPoint>() } });
                }
            }
            foreach (var c in carried) Step(c, changed);
            Told(changed.ToList());
        }

        private void Step(Carried c, HashSet<IntPoint> changed)
        {
            var shape = c.Def.Shape;
            int left = (int)Math.Floor(c.Host.X) - (shape.Width - 1) / 2, top = (int)Math.Floor(c.Host.Y) - (shape.Height - 1) / 2;
            var over = new HashSet<IntPoint>(shape.Squares.Select(q => new IntPoint(left + (int)q.X, top + (int)q.Y)));
            c.Passed.IntersectWith(over);
            foreach (var q in c.Under.Where(q => !over.Contains(q)).ToList())
            {
                c.Under.Remove(q);
                if (LiftSquare(c.Laid, q)) changed.Add(q);
            }
            foreach (var q in over)
            {
                if (c.Under.Contains(q) || c.Passed.Contains(q) || !Free(q.X, q.Y) || def.Tiles.Values.Any(t => t.Area.Contains(q.X, q.Y))) continue;
                if (c.Def.Occupied != PluginOccupied.Change && Stood(q.X, q.Y, shape.Margin))
                {
                    if (c.Def.Occupied == PluginOccupied.Skip) c.Passed.Add(q);
                    continue;
                }
                c.Under.Add(q);
                if (LaySquare(c.Laid, q)) changed.Add(q);
            }
        }

        private List<PluginSpot> warnedAt = new List<PluginSpot>();
        private Entity warnedBy;

        internal void Warned(Entity by, string name, List<Position> circles)
        {
            var at = circles.Select(p => new PluginSpot { X = p.X, Y = p.Y }).ToList();
            fromFights.Enqueue(() =>
            {
                warnedAt = at;
                warnedBy = by;
                Fire(PluginEvent.Warned, by.ObjectDesc.ObjectId + "|" + name, null);
            });
        }

        private sealed partial class Board { public bool Waiting; }

        private bool CanBeUsed(string board) { return devices.Any(d => def.Devices[d.Value].Board == board && (GetEntity(d.Key) as wServer.realm.entities.Portal)?.Usable == true); }

        private bool MayBeOffered(Board b, int account)
        {
            if (b.Def.OfferIf.Count == 0) return true;
            var p = Players.Values.FirstOrDefault(x => x.AccountId == account && x.Owner == this);
            return p != null && b.Def.OfferIf.All(c => Holds(c, p));
        }

        private void Offer(string name, Board b)
        {
            b.Waiting = false;
            Offered(name, Next(b));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
