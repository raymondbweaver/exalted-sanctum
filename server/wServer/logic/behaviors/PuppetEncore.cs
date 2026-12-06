using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{

    internal struct EncoreVolley
    {
        public readonly int AfterMs, Id, Count;
        public readonly double Gap;
        public readonly double? First;
        public readonly double AimOffset;

        public EncoreVolley(int afterMs, int id, int count, double gap, double? first, double aimOffset = 0)
        {
            AfterMs = afterMs;
            Id = id;
            Count = count;
            Gap = gap;
            First = first;
            AimOffset = aimOffset;
        }
    }

    internal class EncoreVolleys : Behavior, IShootsProjectiles
    {
        private readonly EncoreVolley[] volleys;
        private readonly int firstMs, loopMs;
        private readonly double loopTurn;
        private readonly bool loop;

        public EncoreVolleys(EncoreVolley[] volleys, int firstMs = 0, bool loop = true, int loopMs = 0, double loopTurn = 0)
        {
            this.volleys = volleys;
            this.firstMs = firstMs;
            this.loop = loop;
            this.loopMs = loopMs;
            this.loopTurn = loopTurn;
        }

        public IEnumerable<int> ProjectileIds
        {
            get { foreach (var v in volleys) yield return v.Id; }
        }

        private sealed class Progress
        {
            public int Cool, Next, Laps;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Progress { Cool = firstMs };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var p = (Progress)state;
            p.Cool -= time.thisTickTimes;
            while (p.Cool <= 0 && p.Next < volleys.Length)
            {
                Fire(host, time, volleys[p.Next], p.Laps * loopTurn);
                p.Next++;
                if (p.Next < volleys.Length)
                    p.Cool += volleys[p.Next].AfterMs;
                else if (loop)
                {
                    p.Next = 0;
                    p.Laps++;
                    p.Cool += loopMs + volleys[0].AfterMs;
                }
            }
        }

        private void Fire(Entity host, RealmTime time, EncoreVolley v, double turn)
        {
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(v.Id);
            if (desc == null) return;
            Entity player = null;
            if (v.First == null)
            {
                player = host.GetNearestEntity(20, null);
                if (player == null) return;
            }
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
            double gap = v.Gap * Math.PI / 180;
            ShotStart.Fire(host, desc, pos =>
            {
                double first = v.First != null
                    ? (v.First.Value + turn) * Math.PI / 180
                    : Math.Atan2(player.Y - pos.Y, player.X - pos.X) + v.AimOffset * Math.PI / 180 - gap * (v.Count - 1) / 2;
                byte id = 0;
                for (int i = 0; i < v.Count; i++)
                {
                    Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float)(first + gap * i));
                    host.Owner.EnterWorld(prj);
                    if (i == 0) id = prj.ProjectileId;
                }
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = id,
                    OwnerId = host.Id,
                    Position = pos,
                    Angle = (float)first,
                    Damage = (short)dmg,
                    BulletType = (byte)desc.BulletType,
                    AngleIncrement = (float)gap,
                    NumShots = (byte)v.Count
                }, null);
            });
        }
    }

    internal class EncoreAwaken : Behavior
    {
        private readonly string[] pairs;

        public EncoreAwaken(params string[] pairs)
        {
            this.pairs = pairs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var world = host.Owner;
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                Entity statue = null;
                foreach (var e in world.Enemies.Values)
                    if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == pairs[i]) { statue = e; break; }
                if (statue == null) continue;
                var puppet = Entity.Resolve(host.Manager, pairs[i + 1]);
                puppet.Move(statue.X, statue.Y);
                world.LeaveWorld(statue);
                world.EnterWorld(puppet);
                world.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Flashing,
                    TargetId = puppet.Id,
                    PosA = new Position { X = 0.4f, Y = 10 },
                    Color = new ARGB(0xffffff11)
                }, null);
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class EncoreBomb : Behavior
    {
        private readonly double minRange, maxRange;
        private readonly int damage;
        private readonly float radius;
        private Cooldown coolDown;

        public EncoreBomb(double minRange, double maxRange, int damage, double radius, Cooldown coolDown)
        {
            this.minRange = minRange;
            this.maxRange = maxRange;
            this.damage = damage;
            this.radius = (float)radius;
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
                Entity target = null;
                foreach (var p in host.Owner.Players.Values)
                {
                    double d = p.Dist(host);
                    if (d >= minRange && d <= maxRange && (target == null || d < target.Dist(host))) target = p;
                }
                if (target != null)
                {
                    var at = new Position { X = target.X, Y = target.Y };
                    host.Owner.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.Throw,
                        Color = new ARGB(0xffff0000),
                        TargetId = host.Id,
                        PosA = at,
                        Duration = 1.6f
                    }, null);
                    ushort origin = host.ObjectType;
                    host.Owner.Timers.Add(new WorldTimer(1600, (w, t) =>
                    {
                        w.BroadcastPacket(new AOEPacket { Position = at, Radius = radius, Damage = (ushort)damage, OriginType = origin, Color = 0xff0000 }, null);
                        w.FoesAOE(at, radius, p => p.Damage(damage, null, false));
                    }));
                }
                cool = coolDown.Next(Random);
            }
            state = cool;
        }
    }

    internal class EncoreDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var encore = e.Host.Owner as PuppetEncore;
                if (encore != null) encore.PuppetMasterDied(e.Host);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
