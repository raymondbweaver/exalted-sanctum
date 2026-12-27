using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal static class SpecPenHealth
    {
        private const string Key = "SpecPenHealth";
        private const int HardFrom = 100000;
        private const int MinionPerMille = 165, MinionFrom = 8, CheckMs = 1000;
        private enum Rule { None, Boss, Minion }

        private static readonly Dictionary<ushort, Rule> rules = new Dictionary<ushort, Rule>();
        private static readonly object gate = new object();
        private sealed class Clock { public int Left; }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, Clock> clocks =
            new System.Runtime.CompilerServices.ConditionalWeakTable<World, Clock>();

        private static readonly string[] Unlabelled = { "SpecPen Door Switch", "SpecPen Garden Gravestone", "SpecPen Garden Gravestone L", "SpecPen Spectral Rat" };
        private static readonly string[] Caged = { "SpecPen Shackled Shanker", "SpecPen Shackled Siphoner", "SpecPen Shackled Slugger" };

        internal static void Tick(World w, RealmTime time)
        {
            var clock = clocks.GetOrCreateValue(w);
            if ((clock.Left -= time.thisTickTimes) > 0) return;
            clock.Left = CheckMs;
            int players = Math.Max(1, w.Players.Count);
            foreach (var e in w.Enemies.Values)
            {
                if (e.ObjectDesc == null || e.BaseMaxHP <= 0) continue;
                object had;
                int done = e.StateStorage.TryGetValue(Key, out had) ? (int)had : 0;
                if (SpecPenHard.Is(e))
                {
                    if (done == players + HardFrom) continue;
                    e.StateStorage[Key] = players + HardFrom;
                    e.StateStorage[HeroicHealthScale.Key] = true;
                    Set(e, HardHp(e.BaseMaxHP, players));
                    continue;
                }
                if (done == players || done < 0) continue;
                var rule = RuleOf(e.ObjectDesc);
                if (rule == Rule.None || (done == 0 && Array.IndexOf(Caged, e.ObjectDesc.ObjectId) >= 0 && SpecPenCells.Shut(e)))
                {
                    e.StateStorage[Key] = -1;
                    continue;
                }
                e.StateStorage[Key] = players;
                if (rule == Rule.Boss) HeroicHealthScale.Scale(e, HeroicHealthScale.DungeonBossShare, players);
                else Set(e, MinionHp(e.BaseMaxHP, players));
            }
        }

        internal static int MinionHp(int baseHp, int players)
        {
            return (int)((long)baseHp * (1000 + MinionPerMille * Math.Max(0, players - MinionFrom)) / 1000);
        }

        internal static int HardHp(int baseHp, int players)
        {
            return BehaviorMath.ScaledMaxHp((int)Math.Round(baseHp * SpecPenHard.HpTimes), HeroicHealthScale.DungeonBossShare, players);
        }

        private static void Set(Enemy e, int max)
        {
            if (max == e.MaxHP || e.MaxHP <= 0) return;
            e.HP = (int)Math.Max(1, (long)e.HP * max / e.MaxHP);
            e.MaxHP = max;
            e.UpdateCount++;
        }

        private static Rule RuleOf(db.ObjectDesc d)
        {
            lock (gate)
            {
                Rule r;
                if (rules.TryGetValue(d.ObjectType, out r)) return r;
                var labels = d.Labels ?? new string[0];
                if (labels.Contains("HPSCALEONENTRY") || labels.Contains("CHEST")) r = Rule.None;
                else if (labels.Contains("BOSSFIGHT")) r = Rule.Boss;
                else if (labels.Contains("MINION") || d.ObjectId.Contains("Tutorial Object") || Unlabelled.Contains(d.ObjectId)) r = Rule.Minion;
                else r = Rule.None;
                rules[d.ObjectType] = r;
                return r;
            }
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
