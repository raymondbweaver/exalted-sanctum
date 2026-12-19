using wServer.logic.behaviors;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ SpecPenWorld = () => Behav()
            .Init("SpecPen Door Switch", new State(new SpecPenDoorSwitch()));
    }
}

namespace wServer.logic.behaviors
{
    using System;
    using db;
    using wServer.realm;
    using wServer.realm.entities;
    using wServer.realm.worlds;

    internal class SpecPenDoorSwitch : Behavior
    {
        internal const double Reach = 5.5;

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e == null || host.Owner == null || state as string == "off") return;
            var pen = host.Owner as SpectralPenitentiary;
            if (pen != null && pen.IsOff(e))
            {
                state = "off";
                return;
            }
            if (e.MaxHP > 1 && e.HP <= 1)
            {
                state = "off";
                if (pen != null) pen.SwitchOff(e);
                else
                {
                    e.AltTextureIndex = 1;
                    e.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = -1 });
                }
                return;
            }
            bool open = false;
            foreach (var p in host.Owner.Players.Values)
                if ((p.X - host.X) * (p.X - host.X) + (p.Y - host.Y) * (p.Y - host.Y) <= Reach * Reach) open = true;
            if (state is bool && (bool)state == open) return;
            state = open;
            e.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = open ? 0 : -1 });
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
