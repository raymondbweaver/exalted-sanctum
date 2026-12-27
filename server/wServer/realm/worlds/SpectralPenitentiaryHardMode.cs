using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public partial class SpectralPenitentiary
    {
        internal const int WestLimitMs = 110080, EastLimitMs = 100100, SouthLimitMs = EastLimitMs;
        private const int PartyLimitMs = 57880, PartyPlayers = 23;

        internal static int LimitMs(Branch b, int players)
        {
            int alone = b == Branch.West ? WestLimitMs : b == Branch.East ? EastLimitMs : SouthLimitMs;
            return alone - (EastLimitMs - PartyLimitMs) * (Math.Min(PartyPlayers, Math.Max(1, players)) - 1) / (PartyPlayers - 1);
        }

        private sealed class HardEnd
        {
            public string Loot;
            public int EndMs;
            public bool AtOneHp;
        }

        private static readonly Dictionary<string, HardEnd> HardEnds = new Dictionary<string, HardEnd>
        {
            { "SpecPen Groundskeeper Gretch", new HardEnd { Loot = "SpecPen Gretch HM Loot", EndMs = 5400 } },
            { "SpecPen Doctor Lobotomik", new HardEnd { Loot = "SpecPen Lobotomik HM Loot", EndMs = 10190 } },
            { "SpecPen Griefkeeper Zole", new HardEnd { Loot = "SpecPen Zole HM Loot", EndMs = 7390, AtOneHp = true } },
            { Murcian, new HardEnd { Loot = "SpecPen Murcian HM Loot", EndMs = 18400 } }
        };
        private const int HardLootMs = 1000;

        private bool limitRuns, objectiveDone, scolded, hard;
        private int limitClock, hardBranches;
        private Entity ending;

        internal bool Hard { get { return hard; } }
        internal bool Scolded { get { return scolded; } }
        internal int HardBranches { get { return hardBranches; } }
        internal int LimitLeft { get { return !limitRuns || current == null ? -1 : Limit() - limitClock; } }
        internal int? ShortLimit { get; set; }

        private int Limit() { return ShortLimit ?? LimitMs(current.Branch, Players.Count); }

        private void HardModeReset()
        {
            limitRuns = objectiveDone = scolded = hard = false;
            limitClock = 0;
        }

        private void LimitStarts()
        {
            if (limitRuns || objectiveDone || scolded) return;
            limitRuns = true;
            limitClock = 0;
        }

        private void ObjectiveDone()
        {
            if (objectiveDone) return;
            objectiveDone = true;
            bool inTime = limitRuns;
            limitRuns = false;
            if (inTime) SetHard();
        }

        internal void SetHard()
        {
            hard = true;
            if (boss != null && !bossDead) SpecPenHard.Mark(boss);
        }

        private void HardModeTick(RealmTime time)
        {
            if (current == null) return;
            if (limitRuns && !bossDead)
            {
                limitClock += time.thisTickTimes;
                if (limitClock >= Limit())
                {
                    limitRuns = false;
                    scolded = true;
                    Scold();
                }
            }
            WatchEnd(boss);
            WatchEnd(murcian);
        }

        private void Scold()
        {
            if (current.Branch == Branch.West) Lobotomik("Er- boss? I think the subjects got lost along the way...");
            else if (current.Branch == Branch.East) Voice("#Griefkeeper Zole", "Grr... what's taking so long? Just pick a cell and start brooding already!");
        }

        private void WatchEnd(Entity e)
        {
            HardEnd end;
            var enemy = e as Enemy;
            if (enemy == null || enemy == ending || enemy.Owner != this || !SpecPenHard.Is(enemy) || !HardEnds.TryGetValue(enemy.ObjectDesc.ObjectId, out end)) return;
            int at = end.AtOneHp ? 1 : Math.Max(1, enemy.MaxHP / 100);
            if (enemy.HP > at) return;
            ending = enemy;
            Timers.Add(new WorldTimer(end.EndMs - HardLootMs, (w, t) =>
            {
                if (enemy.Owner != this) return;
                if (enemy.HP > at) { ending = null; return; }
                var loot = Place(end.Loot, enemy.X, enemy.Y);
                loot.StateStorage[HeroicHealthScale.Key] = true;
                Timers.Add(new WorldTimer(HardLootMs, (w2, t2) => { if (loot.Owner == this) LeaveWorld(loot); }));
            }));
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
