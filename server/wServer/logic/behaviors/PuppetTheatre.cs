using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal class PuppetThrow : Behavior
    {
        private readonly double range;
        private readonly float radius;
        private readonly int damage, flightMs, conditionMs;
        private readonly uint color;
        private readonly ConditionEffectIndex condition;
        private Cooldown coolDown;
        private readonly int coolDownOffset;

        public PuppetThrow(double range, int damage, uint color, Cooldown coolDown, ConditionEffectIndex condition = ConditionEffectIndex.Dead,
            int conditionMs = 0, double radius = 2.7, int flightMs = 1600, int coolDownOffset = 0)
        {
            this.range = range;
            this.damage = damage;
            this.color = color;
            this.coolDown = coolDown.Normalize();
            this.condition = condition;
            this.conditionMs = conditionMs;
            this.radius = (float)radius;
            this.flightMs = flightMs;
            this.coolDownOffset = coolDownOffset;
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
                Entity player = host.HasConditionEffect(ConditionEffects.Stunned) ? null : host.GetNearestEntity(range, null);
                if (player != null)
                {
                    var target = new Position { X = player.X, Y = player.Y };
                    var world = host.Owner;
                    world.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.Throw,
                        Color = new ARGB(color),
                        TargetId = host.Id, PosB = new Position { X = host.X, Y = host.Y },
                        PosA = target,
                        Duration = flightMs / 1000f
                    }, null);
                    ushort origin = host.ObjectType;
                    world.Timers.Add(new WorldTimer(flightMs, (w, t) =>
                    {
                        w.BroadcastPacket(new AOEPacket
                        {
                            Position = target,
                            Radius = radius,
                            Damage = (ushort)damage,
                            Effects = conditionMs > 0 ? condition : 0,
                            EffectDuration = conditionMs / 1000f,
                            OriginType = origin,
                            Color = (int)(color & 0xffffff)
                        }, null);
                        w.FoesAOE(target, radius, p =>
                        {
                            if (damage > 0) p.Damage(damage, null, false);
                            var pl = p as Player;
                            if (pl != null && conditionMs > 0)
                                pl.ApplyConditionEffect(new ConditionEffect { Effect = condition, DurationMS = conditionMs });
                        });
                    }));
                }
                cool = coolDown.Next(Random);
            }
            state = cool;
        }
    }

    internal class PuppetSelfBlast : Behavior
    {
        private readonly float radius;
        private readonly int damage;
        private Cooldown coolDown;

        public PuppetSelfBlast(double radius, int damage, Cooldown coolDown)
        {
            this.radius = (float)radius;
            this.damage = damage;
            this.coolDown = coolDown.Normalize();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(0, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (Cooldown.Elapse(ref cool, time))
            {
                if (host.GetNearestEntity(8, null) != null)
                {
                    var at = new Position { X = host.X, Y = host.Y };
                    host.Owner.BroadcastPacket(new AOEPacket { Position = at, Radius = radius, Damage = (ushort)damage, OriginType = host.ObjectType }, null);
                    host.Owner.FoesAOE(at, radius, p => p.Damage(damage, null, false));
                }
                cool = coolDown.Next(Random);
            }
            state = cool;
        }
    }

    internal class PuppetWall : Behavior, IShootsProjectiles
    {
        private readonly double range;
        private readonly int projectileId;
        private Cooldown coolDown;

        public PuppetWall(double range, int projectileId, Cooldown coolDown)
        {
            this.range = range;
            this.projectileId = projectileId;
            this.coolDown = coolDown.Normalize();
        }

        public System.Collections.Generic.IEnumerable<int> ProjectileIds { get { yield return projectileId; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(0, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (Cooldown.Elapse(ref cool, time))
            {
                Entity player = host.HasConditionEffect(ConditionEffects.Stunned) ? null : host.GetNearestEntity(range, null);
                var desc = host.ObjectDesc.ProjectileById(projectileId);
                if (player != null && desc != null)
                {
                    double a = Random.NextDouble() * 2 * Math.PI;
                    double dx = Math.Cos(a), dy = Math.Sin(a), px = -dy, py = dx;
                    double cx = player.X - 4 * dx, cy = player.Y - 4 * dy;
                    for (int k = -2; k <= 2; k++)
                    {
                        var pos = new Position { X = (float)(cx + k * 0.5 * (dx + px)), Y = (float)(cy + k * 0.5 * (dy + py)) };
                        int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage + 1));
                        var prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float)a);
                        host.Owner.EnterWorld(prj);
                        host.Owner.BroadcastPacket(new MultiShootPacket
                        {
                            BulletId = prj.ProjectileId,
                            OwnerId = host.Id,
                            Position = pos,
                            Angle = (float)a,
                            Damage = (short)dmg,
                            BulletType = (byte)desc.BulletType,
                            AngleIncrement = 0,
                            NumShots = 1
                        }, null);
                    }
                }
                cool = coolDown.Next(Random);
            }
            state = cool;
        }
    }

    internal class PuppetSummon : Behavior
    {
        private readonly ushort[] kinds;
        private readonly int maxAlive;
        private Cooldown coolDown;
        private readonly bool first;

        public PuppetSummon(string[] kinds, int maxAlive, Cooldown coolDown, bool first = false)
        {
            this.kinds = Array.ConvertAll(kinds, k => BehaviorDb.InitGameData.IdToObjectType[k]);
            this.maxAlive = maxAlive;
            this.coolDown = coolDown.Normalize();
            this.first = first;
        }

        private sealed class Made
        {
            public int Cool;
            public readonly List<Entity> Alive = new List<Entity>();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Made { Cool = first ? 0 : coolDown.Next(Random) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var made = (Made)state;
            made.Alive.RemoveAll(e => e.Owner == null);
            if (!Cooldown.Elapse(ref made.Cool, time)) return;
            made.Cool = coolDown.Next(Random);
            if (made.Alive.Count >= maxAlive || host.GetNearestEntity(15, null) == null) return;
            var child = Entity.Resolve(host.Manager, kinds[Random.Next(kinds.Length)]);
            child.Move(host.X, host.Y);
            host.Owner.EnterWorld(child);
            made.Alive.Add(child);
        }
    }

    internal class PuppetHold : Behavior
    {
        private readonly double share;

        public PuppetHold(double share)
        {
            this.share = share;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e == null) return;
            int hold = (int)(e.MaxHP * share);
            if (e.HP < hold)
            {
                e.HP = hold;
                e.UpdateCount++;
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class PuppetBurst : Behavior
    {
        private static readonly int[] Delays = { 0, 0, 800, 800, 1800, 1800, 2800 };
        private static readonly string[] Names = { "Assassin Puppet", "Rogue Puppet", "Assassin Puppet", "Rogue Puppet", "Assassin Puppet", "Rogue Puppet", "Rogue Puppet" };
        private readonly ushort[] kinds;

        public PuppetBurst()
        {
            kinds = Array.ConvertAll(Names, k => BehaviorDb.InitGameData.IdToObjectType[k]);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var world = host.Owner;
            float x = host.X, y = host.Y;
            var manager = host.Manager;
            for (int i = 0; i < Delays.Length; i++)
            {
                ushort kind = kinds[i];
                world.Timers.Add(new WorldTimer(Delays[i] + 1, (w, t) =>
                {
                    var e = Entity.Resolve(manager, kind);
                    e.Move(x, y);
                    w.EnterWorld(e);
                }));
            }
            world.LeaveWorld(host);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class TheatreDeath : Behavior
    {
        private readonly Action<PuppetTheatre, Entity> onDeath;

        public TheatreDeath(Action<PuppetTheatre, Entity> onDeath)
        {
            this.onDeath = onDeath;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var theatre = e.Host.Owner as PuppetTheatre;
                if (theatre != null) onDeath(theatre, e.Host);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
