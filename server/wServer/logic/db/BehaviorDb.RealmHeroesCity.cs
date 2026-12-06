using System;
using System.Collections.Generic;
using System.Linq;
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
        private class GraverobberRounds : CycleBehavior
        {
            private readonly ushort anchor;
            private readonly float speed;

            public GraverobberRounds(double speed)
            {
                anchor = InitGameData.IdToObjectType["Graverobber Anchor"];
                this.speed = (float) speed;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = null;
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                Status = CycleStatus.NotStarted;
                if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
                var corners = host.GetNearestEntities(15, anchor).ToArray();
                if (corners.Length < 2) return;
                double cx = corners.Average(e => e.X), cy = corners.Average(e => e.Y);
                double mine = Math.Atan2(host.Y - cy, host.X - cx);
                Entity next = corners.OrderBy(e =>
                {
                    double d = Math.Atan2(e.Y - cy, e.X - cx) - mine;
                    while (d <= 0.01) d += 2 * Math.PI;
                    return d;
                }).First();
                double dx = next.X - host.X, dy = next.Y - host.Y, len = Math.Sqrt(dx * dx + dy * dy);
                if (len < 0.01) return;
                double step = Math.Min(len, speed * (time.thisTickTimes / 1000f));
                host.ValidateAndMove((float) (host.X + dx / len * step), (float) (host.Y + dy / len * step));
                host.UpdateCount++;
                Status = CycleStatus.InProgress;
            }
        }

        private class ReactorRing : CycleBehavior, IShootsProjectiles
        {
            private readonly double radius, gap;
            private readonly int count, period;

            public ReactorRing(double radius, int count, int period)
            {
                this.radius = radius;
                this.count = count;
                this.period = period;
                gap = 2 * Math.PI / count;
            }

            public IEnumerable<int> ProjectileIds { get { yield return 0; } }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = Cooldown.OnEntry(0, time);
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                int cool = (int) state;
                Status = CycleStatus.InProgress;
                if (Cooldown.Elapse(ref cool, time))
                {
                    ProjectileDesc desc = host.ObjectDesc.ProjectileById(0);
                    if (desc == null || host.HasConditionEffect(ConditionEffects.Stunned) || host.GetNearestEntity(radius, null) == null)
                        cool = 200;
                    else
                    {
                        int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
                        double first = Random.NextDouble() * gap;
                        ShotStart.Fire(host, desc, pos =>
                        {
                            byte prjId = 0;
                            for (int i = 0; i < count; i++)
                            {
                                Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float) (first + gap * i));
                                host.Owner.EnterWorld(prj);
                                if (i == 0) prjId = prj.ProjectileId;
                            }
                            host.Owner.BroadcastPacket(new MultiShootPacket
                            {
                                BulletId = prjId, OwnerId = host.Id, Position = pos, Angle = (float) first, Damage = (short) dmg,
                                BulletType = (byte) desc.BulletType, AngleIncrement = (float) gap, NumShots = (byte) count,
                            }, null);
                        });
                        cool = Cooldown.Rearm(cool, period, time);
                        Status = CycleStatus.Completed;
                    }
                }
                state = cool;
            }
        }

        private _ RealmHeroesCity = () => Behav()
            .Init("Death Knight",
                new State(
                    new SpawnOnDeath("Adv Undead Lair Portal", PortalHero),
                    new State("Shielded",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new State("Dormant",
                            new PlayerWithinTransition(10, "Rising")
                            ),
                        new State("Rising",
                            new FlashRepeat(0x222222, 1, 1, 1200),
                            new TimedTransition(6000, "Fight")
                            )
                        ),
                    new State("Fight",
                        new Shoot(25, 1, 0, 0, coolDown: 2000),
                        new Shoot(16, 1, 0, 1, coolDown: 3000),
                        new Shoot(16, 1, 0, 2, coolDown: 3000),
                        new Shoot(16, 1, 0, 3, coolDown: 3000),
                        new Shoot(16, 1, 0, 4, coolDown: 3000),
                        new NoPlayerWithinTransition(25, "Dormant")
                        )
                    )
            )

            .Init("Graverobber Lantern Holder",
                new State(
                    new SpawnOnDeath("Haunted Cemetery Portal", PortalHero),
                    new State("Asleep",
                        new Prioritize(new StayCloseToSpawn(0.05, 1), new Wander(0.05)),
                        new PlayerWithinTransition(10, "Stream"),
                        new AnyHitTransition("Stream")
                        ),
                    new State("Stream",
                        new Prioritize(new StayCloseToSpawn(0.05, 1), new Wander(0.05)),
                        new Shoot(12, 1, 0, 0, coolDown: 300),
                        new HpLessTransition(0.3, "Shut")
                        ),
                    new State("Last stand",
                        new ConditionalEffect(ConditionEffectIndex.Armored, true),
                        new ShootTurning(12, 2, 180, 0, startAngle: 90, turn: -10, coolDown: 300),
                        new State("Shut",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "Open")
                            ),
                        new State("Open")
                        )
                    )
            )
            .Init("Graverobber Lookout",
                new State(
                    new State("Rounds",
                        new GraverobberRounds(3.0),
                        new PlayerWithinTransition(10, "Alert"),
                        new AnyHitTransition("Alert")
                        ),
                    new State("Alert",
                        new Taunt("They've found us!", "Alert, we've been spotted!", "On your feet!", "Quickly now!"),
                        new Prioritize(new StayCloseToSpawn(0.41, 6), new Wander(0.41)),
                        new Shoot(12, 12, 30, 0, coolDown: 1500),
                        new HpLessTransition(0.3, "Shut")
                        ),
                    new State("Hold",
                        new ConditionalEffect(ConditionEffectIndex.Armored, true),
                        new Shoot(12, 3, 15, 1, coolDown: 800),
                        new State("Shut",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "Open")
                            ),
                        new State("Open")
                        )
                    )
            )
            .Init("Graverobber Digger",
                new State(
                    new State("Dig",
                        new PlayerWithinTransition(10, "Dig up"),
                        new AnyHitTransition("Dig up")
                        ),
                    new State("Dig up",
                        new Prioritize(new StayCloseToSpawn(0.3, 5), new Wander(0.3)),
                        new Shoot(12, 5, 72, 0, coolDown: 1500),
                        new HpLessTransition(0.3, "Bury")
                        ),
                    new State("Bury",
                        new ConditionalEffect(ConditionEffectIndex.Armored, true),
                        new ReturnToSpawn(true, 0.5),
                        new Shoot(12, 5, 72, 0, coolDown: 1500),
                        new Grenade(2, 60, 9, coolDown: 2000, armorPiercing: true),
                        new Shoot(9, 1, 0, 1, coolDown: 1000)
                        )
                    )
            )

            .Init("AI Alien Reactor Adept",
                new State(
                    new Spawn("AI Reactor Indicator Adept", 1, 1, coolDown: 999999),
                    new ReactorRing(30, 12, 1410)
                    )
            )
            .Init("AI Alien Reactor Veteran",
                new State(
                    new Spawn("AI Reactor Indicator Veteran", 1, 1, coolDown: 999999),
                    new ReactorRing(30, 12, 1410)
                    )
            )
            .Init("AI Reactor Indicator Adept",
                new State(
                    new State("Mark", new EntityNotExistsTransition("AI Alien Reactor Adept", 2, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("AI Reactor Indicator Veteran",
                new State(
                    new State("Mark", new EntityNotExistsTransition("AI Alien Reactor Veteran", 2, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("AI Alien Soldier",
                new State(
                    new Prioritize(new StayCloseToSpawn(0.77, 12), new Follow(0.77, 12, 1), new Wander(0.3)),
                    new Shoot(8, 1, 0, 0, coolDown: 1000)
                    )
            )
            .Init("AI Alien Caster",
                new State(
                    new Prioritize(new StayCloseToSpawn(0.77, 12), new Follow(0.77, 12, 5), new Wander(0.3)),
                    new Shoot(11, 1, 0, 0, coolDown: 810)
                    )
            )
            .Init("AI Alien Elite",
                new State(
                    new Prioritize(new StayCloseToSpawn(0.77, 12), new Follow(0.77, 12, 1), new Wander(0.3)),
                    new Shoot(8, 1, 0, 0, coolDown: 1210)
                    )
            )

            .Init("New Candy Gnome",
                new State(
                    new SpawnOnDeath("Candyland Portal", 1),
                    new State("Amble",
                        new Prioritize(new StayCloseToSpawn(0.38, 3), new Wander(0.38)),
                        new PlayerWithinTransition(10, "Run")
                        ),
                    new State("Spotted",
                        new NoPlayerWithinTransition(20, "Vanish"),
                        new State("Run",
                            new StayBack(1.14, 20),
                            new TimedTransition(2000, "Pause")
                            ),
                        new State("Pause",
                            new TimedTransition(1000, "Run")
                            )
                        ),
                    new State("Vanish", new Suicide())
                    )
            )

            .AddLoot("Death Knight",
                new Threshold(0.0001,
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(9, ItemType.Weapon, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.04),
                    new TierLoot(4, ItemType.Ability, 0.04),
                    new TierLoot(7, ItemType.Armor, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04),
                    new TierLoot(3, ItemType.Ring, 0.03),
                    new TierLoot(4, ItemType.Ring, 0.02),
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(9, ItemType.Armor, 0.03),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new ItemLoot("Wine Cellar Incantation", 0.002),
                    new ItemLoot("Potion of Attack", 0.1),
                    new ItemLoot("Potion of Speed", 0.1),
                    new ItemLoot("Potion of Defense", 0.1),
                    new ItemLoot("Potion of Wisdom", 0.1),
                    new ItemLoot("MysticST2", 0.01),
                    new ItemLoot("Skull of Restless Souls", 0.0005)))
            .AddLoot("Graverobber Lantern Holder",
                new Threshold(0.0001,
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(9, ItemType.Weapon, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.04),
                    new TierLoot(4, ItemType.Ability, 0.04),
                    new TierLoot(7, ItemType.Armor, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04),
                    new TierLoot(3, ItemType.Ring, 0.03),
                    new TierLoot(4, ItemType.Ring, 0.02),
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(9, ItemType.Armor, 0.03),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new ItemLoot("Wine Cellar Incantation", 0.002),
                    new ItemLoot("Potion of Attack", 0.1),
                    new ItemLoot("Potion of Defense", 0.1),
                    new ItemLoot("Potion of Wisdom", 0.1),
                    new ItemLoot("MysticST1", 0.01),
                    new ItemLoot("Skull of Restless Souls", 0.0005)))
            .AddLoot("AI Alien Reactor Adept",
                new Threshold(0.0001,
                    new OneOfLoot(0.1, "Potion of Attack", "Potion of Defense", "Potion of Speed", "Potion of Vitality",
                        "Potion of Wisdom", "Potion of Dexterity"),
                    new ItemLoot("Fitted Protective Matrix", 0.01),
                    new ItemLoot("Magic Protective Matrix", 0.01),
                    new ItemLoot("Heavy Protective Matrix", 0.01)))
            .AddLoot("AI Alien Soldier",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Potion of Attack", "Potion of Defense", "Potion of Speed", "Potion of Vitality",
                        "Potion of Wisdom", "Potion of Dexterity"),
                    new ItemLoot("Fitted Protective Matrix", 0.002),
                    new ItemLoot("Magic Protective Matrix", 0.002),
                    new ItemLoot("Heavy Protective Matrix", 0.002)))
            .AddLoot("AI Alien Caster",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Potion of Attack", "Potion of Defense", "Potion of Speed", "Potion of Vitality",
                        "Potion of Wisdom", "Potion of Dexterity"),
                    new ItemLoot("Fitted Protective Matrix", 0.002),
                    new ItemLoot("Magic Protective Matrix", 0.002),
                    new ItemLoot("Heavy Protective Matrix", 0.002)))
            .AddLoot("AI Alien Elite",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Potion of Attack", "Potion of Defense", "Potion of Speed", "Potion of Vitality",
                        "Potion of Wisdom", "Potion of Dexterity"),
                    new ItemLoot("Fitted Protective Matrix", 0.002),
                    new ItemLoot("Magic Protective Matrix", 0.002),
                    new ItemLoot("Heavy Protective Matrix", 0.002)))
            .AddLoot("New Candy Gnome",
                new Threshold(0.0001,
                    new OneOfLoot(0.3, "Red Gumball", "Purple Gumball", "Blue Gumball", "Green Gumball", "Yellow Gumball"),
                    new ItemLoot("Rock Candy", 0.1)));
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
