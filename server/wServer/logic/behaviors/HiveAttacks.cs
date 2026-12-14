using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class HiveThrow : Behavior
    {
        private readonly ushort? child;
        private readonly int damage, flightMs;
        private readonly float radius;
        private readonly ConditionEffectIndex effect;
        private readonly int effectMs;
        private readonly double range;
        private readonly uint color;
        private readonly Cooldown coolDown;
        private readonly int coolDownOffset;

        public HiveThrow(double radius, int damage, ConditionEffectIndex effect, int effectMs, int flightMs, double range, Cooldown coolDown,
            int coolDownOffset = 0)
        {
            this.radius = (float) radius;
            this.damage = damage;
            this.effect = effect;
            this.effectMs = effectMs;
            this.flightMs = flightMs;
            this.range = range;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
            color = 0xffff0000;
        }

        public HiveThrow(string child, int flightMs, double range, Cooldown coolDown, int coolDownOffset = 0)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.flightMs = flightMs;
            this.range = range;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
            color = 0xffffc600;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = coolDownOffset;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool > 0)
            {
                state = cool;
                return;
            }
            Entity player = host.GetNearestEntity(range, null);
            if (host.HasConditionEffect(ConditionEffects.Stunned) || player == null)
            {
                state = 0;
                return;
            }
            World w = host.Owner;
            var target = new Position { X = player.X, Y = player.Y };
            w.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(color),
                TargetId = host.Id,
                PosA = target,
                PosB = new Position { X = host.X, Y = host.Y },
                Duration = flightMs / 1000f,
            }, null);
            ushort origin = host.ObjectType;
            Entity thrower = host;
            ushort? egg = child;
            w.Timers.Add(new WorldTimer(flightMs, (world, t) =>
            {
                if (world == null) return;
                if (egg != null)
                {
                    Entity entity = Entity.Resolve(world.Manager, egg.Value);
                    entity.Move(target.X, target.Y);
                    world.EnterWorld(entity);
                    return;
                }
                world.BroadcastPacket(new AOEPacket
                {
                    Position = target,
                    Radius = radius,
                    Damage = (ushort) damage,
                    Effects = effect,
                    EffectDuration = effectMs / 1000f,
                    OriginType = origin
                }, null);
                world.FoesAOE(target, radius, p =>
                {
                    p.Damage(damage, thrower as Character, false);
                    (p as Entity)?.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = effectMs });
                });
            }));
            state = cool + coolDown.Next(Random);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
