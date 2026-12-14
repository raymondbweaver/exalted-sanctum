#region

using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

#endregion

namespace wServer.logic.behaviors
{
    public class TossObject : Behavior
    {

        private const int TossMs = 1600;

        private readonly ushort child;
        private readonly int coolDownOffset;
        private readonly bool randomToss;
        private readonly double range;
        private double? angle;
        private Cooldown coolDown;
        private readonly ushort? picture;

        public TossObject(string child, double range = 5, double? angle = null,
            Cooldown coolDown = new Cooldown(), int coolDownOffset = 0, bool randomToss = false, string picture = null)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            if (picture != null) this.picture = BehaviorDb.InitGameData.IdToObjectType[picture];
            this.range = range;
            this.angle = angle * Math.PI / 180;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
            this.randomToss = randomToss;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(coolDownOffset, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;

            if (Cooldown.Elapse(ref cool, time))
            {
                if (host.HasConditionEffect(ConditionEffects.Stunned)) return;

                double? tossAngle = randomToss ? Random.Next(0, 360) * Math.PI / 180 : angle;
                Entity en = null;
                if (tossAngle == null)
                    en = host.GetNearestEntity(range, null);
                if (tossAngle == null && en == null) return;

                Position target = tossAngle == null ?
                new Position
                {
                    X = en.X,
                    Y = en.Y
                } :
                new Position
                {
                    X = host.X + (float)(range * Math.Cos(tossAngle.Value)),
                    Y = host.Y + (float)(range * Math.Sin(tossAngle.Value)),
                };
                host.Owner.BroadcastPacket(picture != null ? new ShowEffectPacket
                {
                    EffectType = EffectType.BeachBall,
                    Color = new ARGB(picture.Value),
                    TargetId = host.Id,
                    PosA = target,
                    PosB = new Position { X = host.X, Y = host.Y },
                    Duration = TossMs / 1000f
                } : new ShowEffectPacket
                {
                    EffectType = EffectType.Throw,
                    Color = new ARGB(0xffffc600),
                    TargetId = host.Id, PosB = new Position { X = host.X, Y = host.Y },
                    PosA = target,
                    Duration = TossMs / 1000f
                }, null);
                host.Owner.Timers.Add(new WorldTimer(TossMs, (world, t) =>
                {
                    Entity entity = Entity.Resolve(world.Manager, child);
                    entity.Move(target.X, target.Y);
                    if (entity is Enemy && host is Enemy)
                        (entity as Enemy).Terrain = (host as Enemy).Terrain;
                    world.EnterWorld(entity);
                }));
                cool = Cooldown.Rearm(cool, coolDown.Next(Random), time);
            }

            state = cool;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
