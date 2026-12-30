using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm.entities;

namespace wServer.logic
{
    public partial class DamageCounter
    {
        private sealed class LinkedCredit
        {
            public double Applied;
            public double Absorbed;
        }

        private Dictionary<int, LinkedCredit> linked;
        private Dictionary<int, float> entries;

        internal Dictionary<int, double> ByAccount()
        {
            var all = new Dictionary<int, double>();
            foreach (var h in (Parent ?? this).hitters) all[h.Key.AccountId] = all.GetValueOrDefault(h.Key.AccountId) + h.Value;
            if ((Parent ?? this).linked != null) foreach (var l in (Parent ?? this).linked) all[l.Key] = all.GetValueOrDefault(l.Key) + l.Value.Applied + l.Value.Absorbed;
            return all;
        }

        internal void Link(Dictionary<int, double> source, int loss, int kept, double allowance)
        {
            double all = source.Values.Sum();
            if (all <= 0) return;
            if (linked == null) linked = new Dictionary<int, LinkedCredit>();
            foreach (var s in source)
            {
                LinkedCredit l;
                if (!linked.TryGetValue(s.Key, out l)) linked[s.Key] = l = new LinkedCredit();
                l.Applied += loss * s.Value / all;
                l.Absorbed = Math.Max(l.Absorbed, Math.Min(allowance, l.Absorbed + kept * s.Value / all));
            }
        }

        private void TakeLinked(DamageCounter from)
        {
            if (from.linked == null) return;
            if (linked == null) linked = new Dictionary<int, LinkedCredit>();
            foreach (var f in from.linked)
            {
                LinkedCredit l;
                if (!linked.TryGetValue(f.Key, out l)) linked[f.Key] = l = new LinkedCredit();
                l.Applied += f.Value.Applied;
                l.Absorbed += f.Value.Absorbed;
            }
        }

        private void AddLinked(List<Tuple<Player, int>> dat)
        {
            if (linked == null || enemy.Owner == null) return;
            foreach (var p in enemy.Owner.Players.Values)
            {
                LinkedCredit l;
                if (p.Owner == null || !linked.TryGetValue(p.AccountId, out l)) continue;
                int credit = (int)(l.Applied + l.Absorbed + 1e-6), at = dat.FindIndex(d => d.Item1 == p);
                if (credit == 0) continue;
                if (at < 0) dat.Add(Tuple.Create(p, credit));
                else dat[at] = Tuple.Create(p, dat[at].Item2 + credit);
            }
        }

        internal void KeepEntries() { if (entries == null) entries = new Dictionary<int, float>(); }

        internal void Enter(int account, long health)
        {
            if (entries != null && enemy.MaxHP > 0) entries.TryAdd(account, Math.Clamp(health / (float)enemy.MaxHP, 0f, 1f));
        }

        internal float EntryOf(int account)
        {
            float at;
            return entries != null && entries.TryGetValue(account, out at) ? at : 1f;
        }

        internal DamageCounter Afresh()
        {
            var next = new DamageCounter(enemy);
            if (entries != null) next.KeepEntries();
            return next;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
