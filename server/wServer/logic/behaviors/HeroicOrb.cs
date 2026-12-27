using System;
using db;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal class HeroicOrb : Behavior
    {
        private const float Reach = 1f;
        private const int EffectMs = 10000, GoneMs = 2000, ArmMs = 1000, GrowMs = 100, FullMs = 300;

        private readonly ConditionEffectIndex effect;

        public HeroicOrb(ConditionEffectIndex effect)
        {
            this.effect = effect;
        }

        private sealed class OrbState
        {
            public int Age, Left = -1;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new OrbState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as OrbState;
            if (s == null) state = s = new OrbState();
            s.Age += time.thisTickTimes;
            int size = s.Age >= FullMs ? 65 : s.Age >= GrowMs ? 60 : 15;
            if (host.Size != size)
            {
                host.Size = size;
                host.UpdateCount++;
            }
            if (s.Left >= 0)
            {
                if ((s.Left -= time.thisTickTimes) <= 0) host.Owner.LeaveWorld(host);
                return;
            }
            if (s.Age < ArmMs) return;
            var player = host.GetNearestEntity(Reach, true) as Player;
            if (player == null) return;
            player.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = EffectMs });
            host.SetPresentationStyle("active", time);
            s.Left = GoneMs;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
