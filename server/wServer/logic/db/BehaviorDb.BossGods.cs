using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static readonly string[] SpriteForms = { "Darkness", "Magic", "Ice", "Fire", "Nature" };
        private static readonly Dictionary<string, string> SpriteFormStyle = new Dictionary<string, string>
        {
            { "Darkness", "" }, { "Fire", "SetAlt1" }, { "Nature", "SetAlt2" }, { "Magic", "SetAlt3" }, { "Ice", "SetAlt4" },
        };

        private static IStateChildren[] SpriteFormShots(string form)
        {
            const double r = 12;
            switch (form)
            {
                case "Darkness":
                    return new IStateChildren[]
                    {
                        new Shoot(r, 4, 10, 0, coolDown: 1000),
                        new Shoot(r, projectileIndex: 1, predictive: 1, coolDown: 1000, coolDownOffset: 1000),
                    };
                case "Magic":
                    return new IStateChildren[]
                    {
                        new Shoot(r, 4, 15, 2, coolDown: 1000),
                        new Shoot(r, projectileIndex: 3, predictive: 1, coolDown: 1400),
                    };
                case "Ice":
                    return new IStateChildren[]
                    {
                        new Shoot(r, 4, 8, 4, coolDown: 200),
                        new Shoot(r, 2, 180, 5, coolDown: 1200),
                    };
                case "Fire":
                    return new IStateChildren[]
                    {
                        new ShootTurning(r, 4, 30, 6, startAngle: 5, turn: 20, coolDown: 400),
                        new Shoot(r, projectileIndex: 7, coolDown: 1000),
                        new Shoot(r, projectileIndex: 8, coolDown: 1000),
                        new Shoot(r, projectileIndex: 9, coolDown: 1000),
                    };
                default:
                    return new IStateChildren[]
                    {
                        new SpriteGodOffsetShot(r, 10, 4, 20, 1.5, 800),
                        new Shoot(r, projectileIndex: 11, angleOffset: 180, coolDown: 600),
                    };
            }
        }

        private static State SpriteForm(string form)
        {
            var parts = new List<IStateChildren> { new SetStyle(SpriteFormStyle[form]) };
            parts.AddRange(SpriteFormShots(form));
            parts.Add(new HpAtMostTransition(0.5, form + " change"));
            return new State(form, parts.ToArray());
        }

        private static State SpriteChange(string form)
        {
            var others = new List<string>();
            foreach (var f in SpriteForms) if (f != form) others.Add(f + " 2");
            return new State(form + " change",
                new Flash(0xFFFFFF, 0.1, 10),
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new RandomTransition(400, others.ToArray()));
        }

        private static State SpriteSecondForm(string form)
        {
            var fight = new List<IStateChildren>(SpriteFormShots(form));
            fight.Add(new State(form + " 2 guard", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(200, form + " 2 armoured")));
            fight.Add(new State(form + " 2 armoured", new ConditionalEffect(ConditionEffectIndex.Armored, true)));
            return new State(form + " 2",
                new SetStyle(SpriteFormStyle[form]),
                new State(form + " 2 wait", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(400, form + " 2 fight")),
                new State(form + " 2 fight", fight.ToArray()));
        }

        private static State NativeSpriteGod()
        {
            var changed = new List<IStateChildren>();
            foreach (var f in SpriteForms) { changed.Add(SpriteChange(f)); changed.Add(SpriteSecondForm(f)); }
            var parts = new List<IStateChildren>
            {
                new Prioritize(new StayCloseToSpawn(Tps(2), 2), new Wander(Tps(2))),
                new HpFloor(0.5, "Changed"),
                new State("Pick", new RandomTransition(0, SpriteForms)),
            };
            foreach (var f in SpriteForms) parts.Add(SpriteForm(f));
            parts.Add(new State("Changed", changed.ToArray()));
            return new State(parts.ToArray());
        }

        private static IStateChildren[] With(IStateChildren[] list, params IStateChildren[] more)
        {
            var o = new IStateChildren[list.Length + more.Length];
            list.CopyTo(o, 0);
            more.CopyTo(o, list.Length);
            return o;
        }

        private _ BossGods = () => Behav()
            .Init("Native Sprite God",
                NativeSpriteGod(),
                new Threshold(0.01,
                    new TierLoot(6, ItemType.Weapon, 0.2),
                    new TierLoot(5, ItemType.Armor, 0.2),
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(8, ItemType.Weapon, 0.05),
                    new TierLoot(3, ItemType.Ability, 0.1),
                    new TierLoot(4, ItemType.Ability, 0.05),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Armor, 0.07),
                    new TierLoot(8, ItemType.Armor, 0.04),
                    new TierLoot(3, ItemType.Ring, 0.07),
                    new TierLoot(4, ItemType.Ring, 0.04),
                    new ItemLoot("Potion of Attack", 0.25),
                    new ItemLoot("Sprite Star Pet Stone", 0.001)
                    )
            )
            ;
    }
}

namespace wServer.logic.transitions
{
    internal class HpAtMostTransition : Transition
    {

        private readonly double share;

        public HpAtMostTransition(double share, string targetState)
            : base(targetState)
        {
            this.share = share;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            return enemy != null && enemy.MaxHP > 0 && enemy.HP <= (int) (share * enemy.MaxHP);
        }
    }
}

namespace wServer.logic.behaviors
{
    internal class SpriteGodOffsetShot : Behavior, IShootsProjectiles
    {

        private readonly double radius, gap, spread;
        private readonly int projectile, count, coolDown;

        public SpriteGodOffsetShot(double radius, int projectile, int count, double gap, double spread, int coolDown)
        {
            this.radius = radius;
            this.projectile = projectile;
            this.count = count;
            this.gap = gap * Math.PI / 180;
            this.spread = spread;
            this.coolDown = coolDown;
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectile; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(0, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int left = (int) state;
            if (!Cooldown.Elapse(ref left, time)) { state = left; return; }
            Entity player = host.GetNearestEntity(radius, null);
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(projectile);
            if (player == null || desc == null || host.HasConditionEffect(ConditionEffects.Stunned)) { state = 0; return; }
            double aim = Math.Atan2(player.Y - host.Y, player.X - host.X), first = aim - gap * (count - 1) / 2;
            double at = Random.NextDouble() * 2 * Math.PI, off = spread * Math.Sqrt(Random.NextDouble());
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
            ShotStart.FireOffset(host, desc, Math.Cos(at) * off, Math.Sin(at) * off, pos =>
            {
                byte firstId = 0;
                for (int i = 0; i < count; i++)
                {
                    Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float) (first + gap * i));
                    host.Owner.EnterWorld(prj);
                    if (i == 0) firstId = prj.ProjectileId;
                }
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = firstId, OwnerId = host.Id, Position = pos, Angle = (float) first, Damage = (short) dmg,
                    BulletType = (byte) desc.BulletType, AngleIncrement = (float) gap, NumShots = (byte) count,
                }, null);
            });
            state = Cooldown.Rearm(left, coolDown, time);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
