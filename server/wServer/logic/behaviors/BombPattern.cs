using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class BombPattern : Behavior
    {
        private readonly int count, damage, delayMs, effectMs, coolDownOffset;
        private readonly double[] ranges;
        private readonly double startAngle, turn, maxRange;
        private readonly float radius;
        private readonly ConditionEffectIndex effect;
        private readonly Cooldown coolDown;
        private readonly Tuple<int, bool> look;
        private readonly bool aimed;

        private sealed class PatternState
        {
            public int Cool;
            public double Angle;
        }

        public BombPattern(int count, double[] ranges, double radius, int damage, int color, Cooldown coolDown, double startAngle = 0,
            double turn = 0, int delayMs = 1500, ConditionEffectIndex effect = ConditionEffectIndex.Nothing, int effectMs = 0,
            int coolDownOffset = 0, bool armorPierce = false, double maxRange = 20, bool aimed = false)
        {
            this.aimed = aimed;
            this.count = Math.Max(1, count);
            this.ranges = ranges;
            this.radius = (float) radius;
            this.damage = damage;
            look = Tuple.Create(color, armorPierce);
            this.coolDown = coolDown.Normalize();
            this.startAngle = startAngle * Math.PI / 180;
            this.turn = turn * Math.PI / 180;
            this.delayMs = delayMs;
            this.effect = effect;
            this.effectMs = effectMs;
            this.coolDownOffset = coolDownOffset;
            this.maxRange = maxRange;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new PatternState { Cool = Cooldown.OnEntry(coolDownOffset, time), Angle = startAngle };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var ps = state as PatternState;
            if (ps == null) return;
            if (!Cooldown.Elapse(ref ps.Cool, time)) return;
            Entity player = host.Owner == null ? null : host.GetNearestEntity(maxRange, null);
            if (host.HasConditionEffect(ConditionEffects.Stunned) || host.Owner == null || player == null)
            {
                ps.Cool = 200;
                return;
            }
            double baseAngle = ps.Angle;
            double[] reach = ranges;
            if (aimed)
            {
                baseAngle += Math.Atan2(player.Y - host.Y, player.X - host.X);
                reach = new[] { Math.Sqrt((player.X - host.X) * (player.X - host.X) + (player.Y - host.Y) * (player.Y - host.Y)) };
            }
            foreach (Position at in Spots(host, baseAngle, reach))
                Throw(host, at);
            ps.Angle += turn;
            ps.Cool = Cooldown.Rearm(ps.Cool, coolDown.Next(Random), time);
        }

        private IEnumerable<Position> Spots(Entity host, double angle, double[] ranges)
        {
            for (int i = 0; i < count; i++)
            {
                double a = angle + i * 2 * Math.PI / count;
                foreach (double r in ranges)
                    yield return new Position { X = host.X + (float) (r * Math.Cos(a)), Y = host.Y + (float) (r * Math.Sin(a)) };
            }
        }

        private void Throw(Entity host, Position at)
        {
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(0xff000000 | (uint) look.Item1),
                TargetId = host.Id, PosB = new Position { X = host.X, Y = host.Y },
                PosA = at,
                Duration = delayMs != 1500 ? delayMs / 1000f : 0
            }, null);
            host.Owner.Timers.Add(new WorldTimer(delayMs, (w, t) =>
            {
                if (w == null || w.Players == null) return;
                SanctuaryBlast.Burst(w, at, radius, damage, effect, effectMs, host, 0, look);
            }));
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
