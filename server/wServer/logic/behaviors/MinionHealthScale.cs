using System;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal class MinionHealthScale : Behavior
    {
        internal const int Free = 8, StepFrom = 30, Percent = 33, StepPercent = 25;

        private readonly bool stepPast30;
        private readonly int percent;

        public MinionHealthScale(bool stepPast30 = true, int percent = Percent)
        {
            this.stepPast30 = stepPast30;
            this.percent = percent;
        }

        internal static int PercentOf(int players, bool stepPast30, int percent = Percent)
        {
            int past = Math.Max(0, players - Free), step = stepPast30 ? Math.Max(0, players - StepFrom) : 0;
            return 100 + percent * (past - step) + StepPercent * step;
        }

        internal static void Scale(Enemy enemy, int players, bool stepPast30, int percent = Percent)
        {
            ScaleTo(enemy, PercentOf(players, stepPast30, percent));
        }

        internal static void ScaleTo(Enemy enemy, int percent)
        {
            int max = (int)((long)enemy.BaseMaxHP * percent / 100);
            if (max == enemy.MaxHP || enemy.MaxHP <= 0) return;
            enemy.HP = (int)Math.Max(1, (long)enemy.HP * max / enemy.MaxHP);
            enemy.MaxHP = max;
            enemy.UpdateCount++;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null || host.Owner == null) return;
            host.StateStorage[HeroicHealthScale.Key] = true;
            int players = PartyHealth.PlayersIn(host.Owner);
            if (state is int last && last == players) return;
            state = players;
            Scale(enemy, players, stepPast30, percent);
        }
    }

    internal class CrystalHealthScale : Behavior
    {
        private const int CountMs = 30000;

        internal static int PercentOf(int players)
        {
            int percent = 100;
            for (int n = 2; n <= players; n++) percent += n <= 5 ? 10 : n <= 15 ? 15 : n <= 30 ? 20 : 25;
            return percent;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null || host.Owner == null) return;
            host.StateStorage[HeroicHealthScale.Key] = true;
            int cool = state == null ? 0 : (int)state - time.thisTickTimes;
            if (cool <= 0)
            {
                cool = CountMs;
                MinionHealthScale.ScaleTo(enemy, PercentOf(PartyHealth.PlayersIn(host.Owner)));
            }
            state = cool;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
