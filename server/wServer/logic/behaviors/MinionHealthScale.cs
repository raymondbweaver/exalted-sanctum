using System;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal class MinionHealthScale : Behavior
    {
        internal const int Free = 8, StepFrom = 30, Percent = 33, StepPercent = 25;

        private readonly bool stepPast30;

        public MinionHealthScale(bool stepPast30 = false)
        {
            this.stepPast30 = stepPast30;
        }

        internal static int PercentOf(int players, bool stepPast30)
        {
            int past = Math.Max(0, players - Free), step = stepPast30 ? Math.Max(0, players - StepFrom) : 0;
            return 100 + Percent * (past - step) + StepPercent * step;
        }

        internal static void Scale(Enemy enemy, int players, bool stepPast30)
        {
            int max = (int)((long)enemy.BaseMaxHP * PercentOf(players, stepPast30) / 100);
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
            int players = Math.Max(1, host.Owner.Players.Count);
            if (state is int last && last == players) return;
            state = players;
            Scale(enemy, players, stepPast30);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
