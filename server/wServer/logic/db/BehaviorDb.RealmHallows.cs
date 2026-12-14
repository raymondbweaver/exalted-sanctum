using System;
using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static IStateChildren[] SkullArms(int coolDown)
        {
            return Enumerable.Range(0, 5).Select(k => (IStateChildren)new ShootTurning(18, 3, 120, 2 + k, startAngle: 113 + 13 * k, turn: 83,
                coolDown: coolDown)).ToArray();
        }

        private static State SkullPhase(string name, string next, double radius, params IStateChildren[] attacks)
        {
            var children = new List<IStateChildren>(attacks)
            {
                new SkullCircle(radius, 2.0),
                new State(name + " shut", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(3040, name + " open")),
                new State(name + " open", new TimedTransition(9060, next))
            };
            return new State(name, children.ToArray());
        }

        private class SkullCircle : Behavior
        {
            private readonly float radius, tilesPerSec;

            public SkullCircle(double radius, double tilesPerSec)
            {
                this.radius = (float) radius;
                this.tilesPerSec = (float) tilesPerSec;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                double a = Random.NextDouble() * 2 * Math.PI;
                state = new[] { host.X + radius * (float) Math.Cos(a), host.Y + radius * (float) Math.Sin(a) };
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var c = state as float[];
                if (c == null || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
                float dx, dy;
                BehaviorMath.OrbitStep(host.X, host.Y, c[0], c[1], radius, tilesPerSec, time.thisTickTimes, false, 0, 0, out dx, out dy);
                host.ValidateAndMove(host.X + dx, host.Y + dy);
                host.UpdateCount++;
            }
        }

        private class SkullCharge : Behavior
        {
            private readonly ushort target;
            private readonly float distance, tilesPerSec;
            private readonly int everyMs, lifeMs;

            private class Mark
            {
                public Entity E;
                public int Left;
            }

            private class ChargeState
            {
                public int Cool;
                public readonly List<Mark> Marks = new List<Mark>();
            }

            public SkullCharge(string target, double distance, double tilesPerSec, int everyMs, int lifeMs)
            {
                this.target = BehaviorDb.InitGameData.IdToObjectType[target];
                this.distance = (float) distance;
                this.tilesPerSec = (float) tilesPerSec;
                this.everyMs = everyMs;
                this.lifeMs = lifeMs;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = new ChargeState { Cool = Cooldown.OnEntry(0, time) };
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var s = state as ChargeState;
                if (s == null || host.Owner == null) return;
                foreach (Mark m in s.Marks) m.Left -= time.thisTickTimes;
                foreach (Mark m in s.Marks.Where(k => k.Left <= 0 && k.E.Owner != null).ToList()) m.E.Owner.LeaveWorld(m.E);
                s.Marks.RemoveAll(k => k.Left <= 0 || k.E.Owner == null);

                if (Cooldown.Elapse(ref s.Cool, time))
                {
                    s.Cool = Cooldown.Rearm(s.Cool, everyMs, time);
                    Entity player = host.GetNearestEntity(20, null);
                    double a = player != null && (player.X.CompareTo(host.X) != 0 || player.Y.CompareTo(host.Y) != 0)
                        ? Math.Atan2(player.Y - host.Y, player.X - host.X) : Random.NextDouble() * 2 * Math.PI;
                    Entity e = wServer.realm.Entity.Resolve(host.Manager, target);
                    e.Move(host.X + distance * (float) Math.Cos(a), host.Y + distance * (float) Math.Sin(a));
                    host.Owner.EnterWorld(e);
                    s.Marks.Add(new Mark { E = e, Left = lifeMs });
                }

                if (s.Marks.Count == 0 || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
                Mark next = s.Marks[0];
                float dx = next.E.X - host.X, dy = next.E.Y - host.Y;
                float len = (float) Math.Sqrt(dx * dx + dy * dy), step = tilesPerSec * time.thisTickTimes / 1000f;
                if (len <= step)
                {
                    host.ValidateAndMove(next.E.X, next.E.Y);
                    next.E.Owner.LeaveWorld(next.E);
                    s.Marks.RemoveAt(0);
                }
                else host.ValidateAndMove(host.X + dx / len * step, host.Y + dy / len * step);
                host.UpdateCount++;
            }
        }

        private static State SkullKnightDying()
        {
            return new State("Dying",
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new State("Fading",
                    new SkullDeathRing(7, 9, 40, 800),
                    new TimedTransition(1000, "Dead")
                    ),
                new State("Dead", new Suicide())
                );
        }

        private class SkullDeathRing : Behavior, IShootsProjectiles
        {
            private readonly int projectile, count, delayMs;
            private readonly double gap;

            public SkullDeathRing(int projectile, int count, double gap, int delayMs)
            {
                this.projectile = projectile;
                this.count = count;
                this.gap = gap;
                this.delayMs = delayMs;
            }

            public IEnumerable<int> ProjectileIds { get { yield return projectile; } }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = Cooldown.OnEntry(delayMs, time);
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                if (!(state is int) || host.Owner == null) return;
                int left = (int) state;
                if (!Cooldown.Elapse(ref left, time))
                {
                    state = left;
                    return;
                }
                state = null;
                ShootVolleys.Fire(host, time, p => 0.0, projectile, count, gap);
            }
        }

        private static State HorsemanRides(string n, double below, string stand)
        {
            var children = new List<IStateChildren>
            {
                new State("Gallop " + n,
                    new Shoot(15, 3, 45, 0, coolDown: 750, coolDownOffset: 750),
                    new TimedTransition(5600, "Trot " + n)
                    ),
                new State("Trot " + n,
                    new Shoot(15, 1, projectileIndex: 1, coolDown: 1200),
                    new TimedTransition(5600, "Gallop " + n)
                    )
            };
            if (stand != null) children.Add(new HpLessTransition(below, stand));
            return new State("Ride " + n, children.ToArray());
        }

        private static State HorsemanStand(string name, string next)
        {
            return new State(name,
                new Flash(0xFFFFFF, 0.1, 15),
                new Shoot(15, 3, 45, 0, coolDown: 999999),
                new ShootTurning(11, 8, 45, 2, startAngle: 22.5, turn: 20, coolDown: 600),
                new Shoot(15, 1, projectileIndex: 1, coolDown: 1200),
                new TimedTransition(5000, next)
                );
        }

        private _ RealmHallows = () => Behav()
            .Init("Skull Knight",
                new State(
                    new State("Alive",
                        OneHp(75000),
                        new State("Waiting",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new PlayerWithinTransition(12, "Wake")
                            ),
                        new State("Wake",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Taunt("I am the collective vengeance of the fallen."),
                            new TimedTransition(3220, "Waves")
                            ),
                        new State("Fight",
                            new HpLessTransition(0.22, "Death"),
                            SkullPhase("Waves", "Large", 0.65,
                                new ShootTurning(13, 12, 30, 0, startAngle: 243, turn: 12.5, coolDown: 600),
                                new Shoot(15, 2, 27, 10, coolDown: 400),
                                new ShootTurning(15, 3, 120, 7, startAngle: 99, turn: 33, coolDown: 3600),
                                new ShootTurning(15, 3, 120, 7, startAngle: 110, turn: 33, coolDown: 3600, coolDownOffset: 400),
                                new ShootTurning(15, 3, 120, 7, startAngle: 121, turn: 33, coolDown: 3600, coolDownOffset: 800)
                                ),
                            SkullPhase("Large", "Huge", 0.65,
                                new Shoot(15, 9, 40, 1, coolDown: 600),
                                new State("Large 1",
                                    new ShootTurning(15, 4, 10, 0, startAngle: 355, coolDown: 400),
                                    new ShootTurning(15, 5, 10, 0, startAngle: 360, coolDown: 400, coolDownOffset: 200),
                                    new TimedTransition(2040, "Large 2")
                                    ),
                                new State("Large 2",
                                    new ShootTurning(15, 4, 10, 0, startAngle: 220, coolDown: 400),
                                    new ShootTurning(15, 5, 10, 0, startAngle: 225, coolDown: 400, coolDownOffset: 200),
                                    new TimedTransition(2040, "Large 3")
                                    ),
                                new State("Large 3",
                                    new ShootTurning(15, 4, 10, 0, startAngle: 85, coolDown: 400),
                                    new ShootTurning(15, 5, 10, 0, startAngle: 90, coolDown: 400, coolDownOffset: 200),
                                    new TimedTransition(2040, "Large 1")
                                    )
                                ),
                            SkullPhase("Huge", "Waves", 2.0,
                                SkullArms(600).Concat(new IStateChildren[]
                                {
                                    new ShootTurning(15, 3, 120, 0, startAngle: 212, turn: -17, coolDown: 400, coolDownOffset: 200)
                                }).ToArray())
                            ),
                        new State("Death",
                            new Taunt("Join me in death!"),
                            new Flash(0xFF0000, 0.6, 5),
                            new ChangeSize(2, 170),
                            new SkullCharge("Skull Knight Target", 6.5, 4.2, 1410, 3200),
                            new State("Death shut",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(3040, "Death open")
                                ),
                            new State("Death open",
                                SkullArms(1000).Concat(new IStateChildren[]
                                {
                                    new ShootTurning(15, 12, 30, 9, startAngle: 55, turn: 9, coolDown: 600),
                                    new Shoot(12, 4, 25, 8, coolDown: 400),
                                    new Shoot(12, 3, 25, 8, coolDown: 400, coolDownOffset: 200)
                                }).ToArray())
                            )
                        ),
                    SkullKnightDying()
                    )
            )
            .Init("Skull Knight Target", LegionAnchor("Skull Knight"))
            .Init("Sinister Scarecrow",
                new State(
                    new SpawnUpTo("Sinister Crow", 4, 6, 3030, adoptRange: 8),
                    new State("Disguise",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(8, "Awake")
                        ),
                    new State("Awake",
                        new Shoot(10, 4, 21, 0, coolDown: 1410),
                        new Shoot(13, 4, 21, 1, coolDown: 1410),
                        new NoPlayerWithinTransition(10, "Disguise"),
                        new HpLessTransition(0.7, "Pumpkins"),
                        new State("Open", new TimedTransition(600, "Still")),
                        new State("Still",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(200, "Open")
                            )
                        ),
                    new State("Pumpkins",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Order(12, "Sinister Pumpkin", "Burst"),
                        new TimedTransition(3430, "Doom")
                        ),
                    new State("Doom",
                        new Shoot(10, 4, 21, 0, coolDown: 1410),
                        new Shoot(13, 4, 21, 1, coolDown: 1410),
                        new State("X",
                            new Shoot(14, 4, 90, 2, fixedAngle: 45, coolDown: 400),
                            new TimedTransition(1410, "Plus")
                            ),
                        new State("Plus",
                            new Shoot(14, 4, 90, 2, fixedAngle: 0, coolDown: 400),
                            new TimedTransition(1410, "X")
                            )
                        )
                    ),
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
                    new ItemLoot("Potion of Vitality", 0.1),
                    new ItemLoot("Potion of Wisdom", 0.1),
                    new ItemLoot("Potion of Dexterity", 0.1),
                    new ItemLoot("Mace of the Pumpkin Effigy", 0.01))
            )
            .Init("Sinister Crow",
                new State(
                    new EntityNotExistsTransition("Sinister Scarecrow", 30, "Free"),
                    new State("Perch",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(1600, "Fly")
                        ),
                    new State("Fly",
                        new Prioritize(new Orbit(0.47, 3, 12, "Sinister Scarecrow"), new Wander(0.3)),
                        new Shoot(8, 2, 15, 0, coolDown: 1410),
                        new TimedTransition(2000, "Rest")
                        ),
                    new State("Rest",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Shoot(8, 2, 15, 0, coolDown: 1410),
                        new TimedTransition(800, "Fly")
                        ),
                    new State("Free",
                        new Prioritize(new StayCloseToSpawn(0.47, 6), new Wander(0.3)),
                        new Shoot(8, 2, 15, 0, coolDown: 1410)
                        )
                    )
            )
            .Init("Sinister Pumpkin",
                new State(
                    new State("Field"),
                    new State("Burst",
                        new Flash(0xFF0000, 0.28, 5),
                        new Spawn("Sinister Crow", maxChildren: 3, initialSpawn: 1, coolDown: 999999),
                        new ChangeSize(6, 150),
                        new State("Swell", new TimedTransition(2000, "Pick")),
                        new State("Pick", new RandomTransition(0, "Three", "Four")),
                        new State("Three",
                            new Shoot(7, 3, 120, 0, fixedAngle: 0, coolDown: 999999),
                            new TimedTransition(200, "Burst gone")
                            ),
                        new State("Four",
                            new Shoot(7, 4, 90, 0, fixedAngle: 0, coolDown: 999999),
                            new TimedTransition(200, "Burst gone")
                            ),
                        new State("Burst gone", new Suicide())
                        )
                    )
            );
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
