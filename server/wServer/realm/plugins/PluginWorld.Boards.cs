using System.Collections.Generic;
using System.Linq;
using db;
using wServer.realm.entities;

namespace wServer.realm.plugins
{
    partial class PluginWorld
    {
        private sealed partial class Board
        {
            public PluginBoard Def;
            public readonly List<PluginSpot> Places = new List<PluginSpot>();
            public int Owner, Last, Next;
            public long HeldUntil, LastUntil, NextUntil;
            public int Best;
            public readonly List<int> Near = new List<int>(), Asked = new List<int>();
            public bool Changed;
            public readonly Dictionary<int, int> ToldFrom = new Dictionary<int, int>();
        }

        private static bool Outdated(Board b, Player p, int answered)
        {
            int from;
            return b.Changed || b.ToldFrom.TryGetValue(p.Id, out from) && answered < from;
        }

        private void NoteChanges()
        {
            foreach (var b in boards.Values.Where(b => b.Changed))
            {
                b.Changed = false;
                b.ToldFrom.Clear();
                foreach (var p in Players.Values.Where(p => p.Owner == this)) b.ToldFrom[p.Id] = p.LastTickSent + 1;
            }
        }

        private string MayNot(Player p, PluginDevice d, Board b, int answered)
        {
            if (Outdated(b, p, answered)) return "It has just changed. Look again.";
            int me = p.AccountId;
            var near = NearBoard(b);
            if (b.Def.HoldMs == 0) return d.Turns && b.LastUser == me && near.Any(o => o.AccountId != me) ? "It is someone else's turn." : null;
            if (b.Owner == me) return null;
            string no = b.Owner != 0 ? b.Def.Busy
                : b.Next != 0 && b.Next != me && clock < b.NextUntil && near.Any(o => o.AccountId == b.Next) ? b.Def.Rest
                : b.Last == me && clock < b.LastUntil && near.Any(o => o.AccountId != me) ? b.Def.Rest : null;
            if (no != null && !b.Asked.Contains(me)) b.Asked.Add(me);
            return no;
        }

        private void Taken(string name, Board b, Player p)
        {
            b.Changed = true;
            if (b.Def.HoldMs == 0 || b.Owner == p.AccountId) return;
            b.Owner = p.AccountId;
            b.HeldUntil = clock + b.Def.HoldMs;
            b.Next = 0;
            b.Waiting = false;
            b.Asked.Remove(p.AccountId);
            var table = tables.Values.FirstOrDefault(t => t.Def.Board == name);
            b.Best = table == null ? 0 : table.Def.Score[table.State];
            Fire(PluginEvent.Taken, name, p);
        }

        private void Progress(string name, Player by)
        {
            var b = boards[name];
            if (b.Owner != 0 && (by == null || by.AccountId == b.Owner)) b.HeldUntil = clock + b.Def.HoldMs;
        }

        private List<Player> NearBoard(Board b)
        {
            float far = b.Def.Near * b.Def.Near;
            return Players.Values.Where(p => p.Owner == this && b.Places.Any(s => (p.X - s.X) * (p.X - s.X) + (p.Y - s.Y) * (p.Y - s.Y) <= far)).ToList();
        }

        private void TickBoards()
        {
            foreach (var one in boards.Where(b => b.Value.Def != null && b.Value.Def.HoldMs > 0).ToList())
            {
                var b = one.Value;
                var near = NearBoard(b).Select(p => p.AccountId).ToList();
                b.Near.RemoveAll(a => !near.Contains(a));
                b.Near.AddRange(near.Where(a => !b.Near.Contains(a)).ToList());
                b.Asked.RemoveAll(a => !near.Contains(a));
                if (b.Next != 0 && (clock >= b.NextUntil || !near.Contains(b.Next))) b.Next = 0;
                if (b.Waiting && CanBeUsed(one.Key)) Offer(one.Key, b);
                if (b.Owner != 0 && (clock >= b.HeldUntil || !near.Contains(b.Owner))) ReleaseBoard(one.Key);
            }
        }

        private void ReleaseBoard(string name)
        {
            var b = boards[name];
            if (b.Owner == 0) return;
            b.Last = b.Owner;
            b.LastUntil = clock + b.Def.RestMs;
            b.Owner = 0;
            if (b.Def.OfferWaits)
            {
                Fire(PluginEvent.Released, name, null);
                b.Waiting = b.Owner == 0;
                if (b.Waiting && CanBeUsed(name)) Offer(name, b);
                return;
            }
            int next = Next(b);
            Fire(PluginEvent.Released, name, null);
            Offered(name, next);
        }

        private int Next(Board b)
        {
            b.Next = b.Def.PriorityMs == 0 ? 0 : b.Asked.Concat(b.Near).FirstOrDefault(a => a != b.Last && MayBeOffered(b, a));
            b.NextUntil = clock + b.Def.PriorityMs;
            b.Asked.Remove(b.Next);
            return b.Next;
        }

        private void Offered(string name, int next)
        {
            var p = next == 0 ? null : Players.Values.FirstOrDefault(x => x.AccountId == next && x.Owner == this);
            if (p != null) Fire(PluginEvent.Offered, name, p);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
