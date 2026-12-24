using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static IStateChildren[] VeteranJoin(params IEnumerable<IStateChildren>[] parts)
        {
            var all = new List<IStateChildren>();
            foreach (IEnumerable<IStateChildren> part in parts) all.AddRange(part);
            return all.ToArray();
        }

        private const string VeteranLimonCtrl = "Daughter of Limon Controller";

        private static Prioritize VeteranLimonChase()
        {
            return new Prioritize(new StayCloseToSpawn(0.45, 10, true), new Follow(0.45, 14, 1));
        }

        private static Orbit VeteranLimonCircle()
        {
            return new Orbit(0.4, 6, 20, VeteranLimonCtrl);
        }

        private static State[] VeteranLimonBox(string prefix)
        {
            return new[]
            {
                new State(prefix + "1", new MoveTo(4, 0, 0.2), new TimedTransition(2500, prefix + "2")),
                new State(prefix + "2", new MoveTo(0, 4, 0.2), new TimedTransition(2500, prefix + "3")),
                new State(prefix + "3", new MoveTo(-4, 0, 0.2), new TimedTransition(2500, prefix + "4")),
                new State(prefix + "4", new MoveTo(0, -4, 0.2), new TimedTransition(2500, prefix + "1"))
            };
        }

        private static IStateChildren[] VeteranLimonRectangles()
        {
            var shots = new List<IStateChildren>();
            for (int i = 0; i < 4; i++)
            {
                shots.Add(new Shoot(14, 9, 3, 3, fixedAngle: 90 * i, coolDown: 2000));
                shots.Add(new Shoot(14, 9, 3, 3, fixedAngle: 45 + 90 * i, coolDown: 2000, coolDownOffset: 1000));
            }
            return shots.ToArray();
        }

        private static IStateChildren[] VeteranLimonStars()
        {
            var tosses = new List<IStateChildren>();
            for (int i = 0; i < 5; i++)
                tosses.Add(new InvisiToss("Daughter of Limon Star", 0.5, -90 + 72 * i, coolDown: 1000));
            return tosses.ToArray();
        }

        private static IStateChildren[] VeteranLimonLasers()
        {
            return new IStateChildren[]
            {
                new InvisiToss("Daughter of Limon Laser", 4.8, 168, coolDown: 6400),
                new InvisiToss("Daughter of Limon Laser", 5.5, -65.3, coolDown: 6400, coolDownOffset: 1600),
                new InvisiToss("Daughter of Limon Laser", 8.25, -96.3, coolDown: 6400, coolDownOffset: 3200),
                new InvisiToss("Daughter of Limon Laser", 7.8, -150.8, coolDown: 6400, coolDownOffset: 4800)
            };
        }

        private static State VeteranLimonDying()
        {
            return new State("Dying",
                new Taunt("Fine, have it your way."),
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new Order(30, VeteranLimonCtrl, "Idle"),
                new State("Fading", new TimedTransition(1800, "Burst")),
                new State("Burst", new Shoot(14, 24, 15, 3, fixedAngle: 0, coolDown: 999999), new TimedTransition(200, "Dead")),
                new State("Dead", new Suicide())
                );
        }

        private static readonly string[] VeteranHeads = { "Baneserpent Head 1", "Baneserpent Head 2", "Baneserpent Head 3" };

        private sealed class VeteranHeadsDown : ConditionalBehavior
        {
            private readonly ushort[] heads;
            private readonly int count;

            public VeteranHeadsDown(int count)
            {
                this.count = count;
                heads = VeteranHeads.Select(h => InitGameData.IdToObjectType[h]).ToArray();
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                int down = 0;
                foreach (ushort head in heads)
                    foreach (Entity e in host.GetNearestEntities(10, head))
                        for (State s = e.CurrentState; s != null; s = s.Parent)
                            if (s.Name == "Down")
                            {
                                down++;
                                break;
                            }
                Result = down == count;
            }
        }

        private static State[] VeteranBaneArmour()
        {
            string[] names = { "Armored", "Bare", "Broken", "Shattered" };
            var states = new State[4];
            for (int n = 0; n < 4; n++)
            {
                var children = new List<IStateChildren>();
                if (n == 0) children.Add(new ConditionalEffect(ConditionEffectIndex.Armored));
                if (n >= 2) children.Add(new ConditionalEffect(ConditionEffectIndex.ArmorBroken));
                if (n == 3) children.Add(new ConditionalEffect(ConditionEffectIndex.Weak));
                for (int m = 0; m < 4; m++)
                    if (m != n) children.Add(new ConditionalTransition(new VeteranHeadsDown(m), names[m]));
                states[n] = new State(names[n], children.ToArray());
            }
            return states;
        }

        private static State VeteranBaneHead()
        {
            var cycle = new List<IStateChildren>();
            int[] rise = { 19200, 19200, 19200, 24500 };
            for (int i = 1; i <= 4; i++)
            {
                cycle.Add(new State("Rise" + i, new TimedTransition(rise[i - 1], "Dive" + i)));
                cycle.Add(new State("Dive" + i,
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Grenade(2, 170, 10, coolDown: 999999),
                    new TimedTransition(1000, "Rise" + (i % 4 + 1))));
            }
            return new State(
                new State("Live",
                    new EntityNotExistsTransition("Adult Baneserpent", 20, "Gone"),
                    new State("Up", VeteranJoin(new IStateChildren[]
                    {
                        new HpLessTransition(2.0 / 15000, "Down"),
                        new Shoot(14, 3, 15, 0, coolDown: 2000),
                        new Shoot(14, 1, projectileIndex: 1, coolDown: 3000, coolDownOffset: 1000),
                        new Shoot(14, 8, 45, 2, coolDown: 5000, coolDownOffset: 2500),
                        new Shoot(14, 1, projectileIndex: 3, coolDown: 4000, coolDownOffset: 1500)
                    }, cycle)),
                    new State("Down",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(10000, "Recover")
                        ),
                    new State("Recover",
                        new Heal(0, "Self", coolDown: 999999),
                        new TimedTransition(0, "Up")
                        )
                    ),
                new State("Gone", new Decay(0))
                );
        }

        private static State VeteranBaneNeck()
        {
            return new State(
                new State("Live", new EntityNotExistsTransition("Adult Baneserpent", 20, "Gone")),
                new State("Gone", new Decay(0))
                );
        }

        private const string VeteranEngine = "New Train Encounter", VeteranBody = "New Train Encounter Body", VeteranTail = "New Train Encounter Tail";
        private const string VeteranSplit = "New Train Encounter Bullet Split";
        private static readonly string[] VeteranTinkerers = { "New KSW Tinkerer 1", "New KSW Tinkerer 2", "New KSW Tinkerer 3", "New KSW Tinkerer 4" };

        private const double VeteranTrainSpeed = 0.41;
        private const int VeteranTrainGap = 600;
        private const int VeteranTrackLeg = 4300, VeteranLongLeg = 6700, VeteranShortLeg = 5400;

        private static State VeteranLeg(string name, float dx, float dy, Transition next, IEnumerable<IStateChildren> more)
        {
            return new State(name, VeteranJoin(new IStateChildren[] { new MoveTo(dx, dy, VeteranTrainSpeed), next }, more));
        }

        private static State[] VeteranCarLoop(string sfx, bool tail, System.Func<double, IStateChildren[]> fire)
        {
            var track = new List<IStateChildren>(fire(-141.3));
            if (!tail) track.Add(new InvisiToss(VeteranBody, 0, 0, coolDown: 999999));
            return new[]
            {
                VeteranLeg("Track" + sfx, -10, -8, new TimedTransition(VeteranTrackLeg, "E" + sfx), track),
                VeteranLeg("E" + sfx, 20, 0, new TimedTransition(VeteranLongLeg, "S" + sfx), fire(0)),
                VeteranLeg("S" + sfx, 0, 16, new TimedTransition(VeteranShortLeg, "W" + sfx), fire(90)),
                VeteranLeg("W" + sfx, -20, 0, new TimedTransition(VeteranLongLeg, "N" + sfx), fire(180)),
                VeteranLeg("N" + sfx, 0, -16, new TimedTransition(VeteranShortLeg, "E" + sfx), fire(-90))
            };
        }

        private static State[] VeteranCarHold(string sfx, bool tail)
        {
            if (tail) return new[] { new State("Hold" + sfx, new TimedTransition(VeteranTrainGap, "Track" + sfx)) };
            return new[]
            {
                new State("Hold" + sfx,
                    new ConditionalTransition(new EntityCountGreaterThan(VeteranBody, 40, 7), "Tailward" + sfx),
                    new TimedTransition(VeteranTrainGap, "Track" + sfx)),
                new State("Tailward" + sfx, new Transform(VeteranTail))
            };
        }

        private static IStateChildren[] VeteranBodyFire(double heading)
        {
            return new IStateChildren[]
            {
                new Shoot(12, 2, 180, 30, fixedAngle: heading, coolDown: 1600),
                new Shoot(12, 2, 180, 13, fixedAngle: heading, coolDown: 1600, coolDownOffset: 800),
                new Shoot(12, 2, 180, 31, fixedAngle: heading, coolDown: 3200, coolDownOffset: 400),
                new Shoot(12, 2, 180, 32, fixedAngle: heading, coolDown: 3200, coolDownOffset: 400),
                new Shoot(12, 2, 180, 33, fixedAngle: heading, coolDown: 3200, coolDownOffset: 2000),
                new Shoot(12, 2, 180, 34, fixedAngle: heading, coolDown: 3200, coolDownOffset: 2000)
            };
        }

        private static IStateChildren[] VeteranBodyFireLate(double heading)
        {
            return VeteranJoin(VeteranBodyFire(heading), new IStateChildren[]
            {
                new ShootVolleys(12, new[]
                {
                    new ShootVolleys.Volley(19), new ShootVolleys.Volley(18, 2, 10), new ShootVolleys.Volley(17, 2, 20),
                    new ShootVolleys.Volley(16, 2, 30)
                }, 2400, 1200)
            });
        }

        private static IStateChildren[] VeteranTailFire(double heading)
        {
            return new IStateChildren[]
            {
                new Shoot(12, 2, 180, 13, fixedAngle: heading, coolDown: 1600),
                new Shoot(12, 2, 180, 15, fixedAngle: heading, coolDown: 1600, coolDownOffset: 800)
            };
        }

        private static IStateChildren[] VeteranTailFireLate(double heading)
        {
            return VeteranJoin(VeteranTailFire(heading), new IStateChildren[] { new Shoot(10, 8, 45, 91, fixedAngle: 0, coolDown: 1600, coolDownOffset: 400) });
        }

        private static State VeteranCar(bool tail)
        {
            System.Func<double, IStateChildren[]> early = tail ? (System.Func<double, IStateChildren[]>) VeteranTailFire : VeteranBodyFire;
            System.Func<double, IStateChildren[]> late = tail ? (System.Func<double, IStateChildren[]>) VeteranTailFireLate : VeteranBodyFireLate;
            var live = new IStateChildren[]
            {
                new EntityNotExistsTransition(VeteranEngine, 40, "Removed"),
                new State("Train", VeteranJoin(VeteranCarHold("", tail), VeteranCarLoop("", tail, early))),
                new State("Late", VeteranJoin(VeteranCarHold("L", tail), VeteranCarLoop("L", tail, late))),
                new State("Parked"),
                new State("Halt"),
                new State("Explode",
                    new Shoot(10, 12, 30, 91, fixedAngle: 0, coolDown: 999999),
                    new State("Burn", new TimedTransition(800, "Boom")),
                    new State("Boom", new Suicide())
                    )
            };
            return new State(
                new State("Live", live),
                new State("Removed", new Decay(0))
                );
        }

        private static IStateChildren[] VeteranTrainLine()
        {
            var tosses = new List<IStateChildren> { new InvisiToss(VeteranBody, 0, 0, coolDown: 999999) };
            for (int i = 1; i <= 6; i++)
                tosses.Add(new InvisiToss(VeteranBody, 1.8 * i, 180, coolDown: 999999));
            tosses.Add(new InvisiToss(VeteranTail, 12.6, 180, coolDown: 999999));
            tosses.Add(new Order(40, VeteranBody, "Parked"));
            tosses.Add(new Order(40, VeteranTail, "Parked"));
            return tosses.ToArray();
        }

        private static IStateChildren[] VeteranCarsOrder(string state)
        {
            return new IStateChildren[] { new Order(40, VeteranBody, state), new Order(40, VeteranTail, state) };
        }

        private static IStateChildren[] VeteranEngineFire(double heading)
        {
            return new IStateChildren[]
            {
                new Shoot(14, 3, 20, 97, fixedAngle: heading, coolDown: 1600),
                new Shoot(14, 4, 15, 98, fixedAngle: heading, coolDown: 1600, coolDownOffset: 800)
            };
        }

        private static State[] VeteranEngineLoop(string sfx)
        {
            var gears = new IStateChildren[]
            {
                new Shoot(14, 12, 30, 0, fixedAngle: 0, coolDown: 1000),
                new Shoot(14, 8, 45, 6, fixedAngle: 22.5, coolDown: 2000),
                new Shoot(14, 8, 45, 7, fixedAngle: 22.5, coolDown: 2000),
                new Shoot(14, 8, 45, 8, fixedAngle: 22.5, coolDown: 2000),
                new Shoot(14, 8, 45, 9, fixedAngle: 22.5, coolDown: 2000),
                new State("EG" + sfx + "Shield", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(3000, "EG" + sfx + "Open")),
                new State("EG" + sfx + "Open")
            };
            var stars = new List<IStateChildren> { new Shoot(14, 6, 60, 21, fixedAngle: 0, coolDown: 2000) };
            for (int i = 0; i < 6; i++)
                stars.Add(new InvisiToss(VeteranSplit, 8, 60 * i, coolDown: 2000));
            stars.Add(new State("ES" + sfx + "Shield", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(3000, "ES" + sfx + "Open")));
            stars.Add(new State("ES" + sfx + "Open"));

            var track = new List<IStateChildren>(VeteranEngineFire(-141.3)) { new InvisiToss(VeteranBody, 0, 0, coolDown: 999999) };
            return new[]
            {
                VeteranLeg("Track" + sfx, -10, -8, new TimedTransition(VeteranTrackLeg, "E" + sfx), track),
                VeteranLeg("E" + sfx, 20, 0, new TimedTransition(VeteranLongLeg, "S" + sfx), VeteranEngineFire(0)),
                VeteranLeg("S" + sfx, 0, 16, new TimedTransition(VeteranShortLeg, "W" + sfx), VeteranEngineFire(90)),
                VeteranLeg("W" + sfx, -20, 0, new TimedTransition(VeteranLongLeg, "N" + sfx), VeteranEngineFire(180)),
                VeteranLeg("N" + sfx, 0, -16, new RandomTransition(VeteranShortLeg, "EG" + sfx, "ES" + sfx), VeteranEngineFire(-90)),
                VeteranLeg("EG" + sfx, 20, 0, new TimedTransition(VeteranLongLeg, "S" + sfx), gears),
                VeteranLeg("ES" + sfx, 20, 0, new TimedTransition(VeteranLongLeg, "S" + sfx), stars)
            };
        }

        private static IStateChildren[] VeteranSiegeLayout()
        {
            return new IStateChildren[]
            {
                new InvisiToss("New KSW Tinkerer 1", 6.12, -101.3, coolDown: 999999),
                new InvisiToss("New KSW Tinkerer 2", 11.83, 149.5, coolDown: 999999),
                new InvisiToss("New KSW Tinkerer 3", 6.12, 101.3, coolDown: 999999),
                new InvisiToss("New KSW Tinkerer 4", 11.83, -149.5, coolDown: 999999),
                new InvisiToss("New Train Cart 1", 13.26, -123.9, coolDown: 999999),
                new InvisiToss("New Train Cart 1", 13.26, -123.9, coolDown: 999999),
                new InvisiToss("New Train Cart 1", 13.66, -126.4, coolDown: 999999),
                new InvisiToss("New Train Cart 2", 11.81, 111.4, coolDown: 999999),
                new InvisiToss("New Train Cart 2", 13.48, 54.7, coolDown: 999999),
                new InvisiToss("New Train Cart 2", 13.48, 54.7, coolDown: 999999)
            };
        }

        private static State[] VeteranSiegeAttacks()
        {
            var spiral = new State("Spiral",
                new ShootTurning(16, 2, 180, 30, turn: 12, coolDown: 200),
                new RandomTransition(9000, "Spiral", "Arrows", "Arms"));

            var arrows = new List<IStateChildren>
            {
                new ShootTurning(14, 5, 72, 9, startAngle: -90, turn: 18, coolDown: 1600),
                new RandomTransition(9000, "Spiral", "Arrows", "Arms")
            };
            double[] wing = { 6, 12, 18 };
            for (int i = 0; i < 3; i++)
            {
                arrows.Add(new ShootTurning(14, 5, 72, 8 - i, startAngle: -90 - wing[i], turn: 18, coolDown: 1600));
                arrows.Add(new ShootTurning(14, 5, 72, 8 - i, startAngle: -90 + wing[i], turn: 18, coolDown: 1600));
            }
            for (int i = 0; i < 8; i++)
                arrows.Add(new Grenade(2, 120, 6, 45 * i, coolDown: 4000));

            var arms = new List<IStateChildren> { new RandomTransition(9000, "Spiral", "Arrows", "Arms") };
            for (int id = 108; id <= 125; id++)
                if (id != 112 && id != 113 && id != 118 && id != 119 && id != 123)
                    arms.Add(new Shoot(20, 8, 45, id, fixedAngle: 0, coolDown: 8850));
            for (int id = 6; id <= 9; id++)
                arms.Add(new Shoot(14, 5, 72, id, fixedAngle: 36, coolDown: 1600));

            return new[] { spiral, new State("Arrows", arrows.ToArray()), new State("Arms", arms.ToArray()) };
        }

        private static State VeteranTinkerer(int n, double outward)
        {
            return new State(
                new SpawnOnDeath("New KSW Tinkerer Turret " + n, 1),
                new State("Live",
                    new EntityNotExistsTransition(VeteranEngine, 40, "Gone"),
                    new Shoot(14, 7, 8, 0, fixedAngle: outward, coolDown: 800),
                    new Shoot(14, 1, projectileIndex: 1, coolDown: 2000, coolDownOffset: 1000)
                    ),
                new State("Gone", new Decay(0))
                );
        }

        private static State VeteranTinkererTurret()
        {
            return new State(
                new State("Stand", new EntityNotExistsTransition(VeteranEngine, 40, "Gone")),
                new State("Gone", new Decay(0))
                );
        }

        private static State VeteranCart(double outward)
        {
            return new State(
                new State("Ride",
                    new EntityNotExistsTransition(VeteranEngine, 40, "Gone"),
                    new BackAndForth(0.3, 8),
                    new Shoot(14, 3, 15, 0, fixedAngle: outward, coolDown: 1600),
                    new Shoot(14, 1, projectileIndex: 1, fixedAngle: outward + 180, coolDown: 1600, coolDownOffset: 800),
                    new State("Arrive", new TimedTransition(1000, "Watch")),
                    new State("Watch", new EntitiesNotExistsTransition(40, "Gone", VeteranTinkerers))
                    ),
                new State("Gone", new Decay(0))
                );
        }

        private _ RealmEncountersVeteran = () => Behav()
            .Init("Daughter of Limon",
                new State(
                    new SpawnOnDeath("Puppet Encore Portal", 1),
                    new State("Alive",
                        OneHp(80000),
                        new InvisiToss(VeteranLimonCtrl, 0, 0, coolDown: 999999),
                        new State("Waiting",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new PlayerWithinTransition(15, "Greet")
                            ),
                        new State("Greet",
                            new Taunt("Has my mother sent you to discipline me? How infuriating."),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Order(30, VeteranLimonCtrl, "Subs"),
                            new RandomTransition(4000, "Rectangles", "Boomerangs", "Accel", "Decel", "Eight")
                            ),
                        new State("Fight",
                            new HpLessTransition(0.2, "Rage"),
                            new Order(30, VeteranLimonCtrl, "Subs"),
                            new State("Pick",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new RandomTransition(2000, "Rectangles", "Boomerangs", "Accel", "Decel", "Eight")
                                ),
                            new State("Rectangles", VeteranJoin(new IStateChildren[]
                            {
                                VeteranLimonChase(),
                                new TimedTransition(10000, "Pick")
                            }, VeteranLimonRectangles())),
                            new State("Boomerangs",
                                VeteranLimonCircle(),
                                new Shoot(14, 2, 15, 0, coolDown: 1200),
                                new Shoot(14, 2, 15, 0, angleOffset: 180, coolDown: 1200),
                                new TimedTransition(10000, "Pick")
                                ),
                            new State("Accel", VeteranJoin(new IStateChildren[]
                            {
                                new Shoot(14, 10, 36, 1, coolDown: 1000),
                                new TimedTransition(10000, "Pick")
                            }, VeteranLimonBox("AccelBox"))),
                            new State("Decel", VeteranJoin(new IStateChildren[]
                            {
                                new Shoot(14, 10, 36, 2, coolDown: 1000),
                                new TimedTransition(10000, "Pick")
                            }, VeteranLimonBox("DecelBox"))),
                            new State("Eight",
                                VeteranLimonCircle(),
                                new ShootTurning(14, 2, 180, 4, turn: 18, coolDown: 200),
                                new ShootTurning(14, 2, 180, 4, turn: -18, coolDown: 200),
                                new TimedTransition(10000, "Pick")
                                )
                            ),
                        new State("Rage",
                            new Taunt("I'm done playing!"),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Order(30, VeteranLimonCtrl, "Lasers"),
                            new TimedTransition(3000, "Fury")
                            ),
                        new State("Fury", VeteranJoin(new IStateChildren[]
                        {
                            VeteranLimonChase(),
                            new Order(30, VeteranLimonCtrl, "Lasers"),
                            new ShootTurning(14, 2, 180, 0, turn: 15, coolDown: 400)
                        }, VeteranLimonRectangles()))
                        ),
                    VeteranLimonDying()
                    )
            )
            .Init("Daughter of Limon Controller",
                new State(
                    new State("Live",
                        new EntityNotExistsTransition("Daughter of Limon", 40, "Gone"),
                        new State("Idle"),
                        new State("Subs",
                            new State("Lines", VeteranJoin(new IStateChildren[] { new RandomTransition(12000, "Lines", "Portals", "Cross") }, VeteranLimonStars())),
                            new State("Portals",
                                new TossObject("Daughter of Limon Portal", 4, coolDown: 2400, randomToss: true),
                                new TossObject("Daughter of Limon Portal", 8, coolDown: 2400, coolDownOffset: 1200, randomToss: true),
                                new RandomTransition(12000, "Lines", "Portals", "Cross")
                                ),
                            new State("Cross", VeteranJoin(new IStateChildren[] { new RandomTransition(12000, "Lines", "Portals", "Cross") }, VeteranLimonLasers()))
                            ),
                        new State("Lasers", VeteranLimonLasers())
                        ),
                    new State("Gone", new Decay(0))
                    )
            )
            .Init("Daughter of Limon Star",
                new State(
                    new Orbit(0.5, 20, 25, VeteranLimonCtrl, 0, 0),
                    new Shoot(10, 1, projectileIndex: 0, fixedAngle: 0, coolDown: 200),
                    new Decay(4000)
                    )
            )
            .Init("Daughter of Limon Laser",
                new State(
                    new ChangeSize(10, 100),
                    new Shoot(25, 4, 90, 0, fixedAngle: 45, coolDown: 999999),
                    new Shoot(25, 4, 90, 1, fixedAngle: 45, coolDownOffset: 1000, coolDown: 999999),
                    new Decay(1600)
                    )
            )
            .Init("Daughter of Limon Portal",
                new State(
                    new Shoot(12, 16, 22.5, 0, fixedAngle: 0, coolDownOffset: 600, coolDown: 999999),
                    new Decay(1200)
                    )
            )

            .Init("Adult Baneserpent",
                new State(
                    new State("Alive", VeteranJoin(new IStateChildren[]
                    {
                        OneHp(110000),
                        new InvisiToss("Baneserpent Head 1", 4, -90, coolDown: 999999),
                        new InvisiToss("Baneserpent Head 2", 4.03, 150.3, coolDown: 999999),
                        new InvisiToss("Baneserpent Head 3", 4.03, 29.7, coolDown: 999999),
                        new InvisiToss("Baneserpent Neck 1", 2, -90, coolDown: 999999),
                        new InvisiToss("Baneserpent Neck 2", 1.97, 149.5, coolDown: 999999),
                        new InvisiToss("Baneserpent Neck 3", 1.97, 30.5, coolDown: 999999),
                        new Shoot(16, 3, 12, 0, coolDown: 2000),
                        new Shoot(16, 8, 45, 1, coolDown: 3000, coolDownOffset: 1000),
                        new Shoot(16, 2, 20, 2, coolDown: 2500, coolDownOffset: 500),
                        new Shoot(16, 1, projectileIndex: 3, coolDown: 4000, coolDownOffset: 2000)
                    }, VeteranBaneArmour())),
                    Dying()
                    )
            )
            .Init("Baneserpent Head 1", VeteranBaneHead())
            .Init("Baneserpent Head 2", VeteranBaneHead())
            .Init("Baneserpent Head 3", VeteranBaneHead())
            .Init("Baneserpent Neck 1", VeteranBaneNeck())
            .Init("Baneserpent Neck 2", VeteranBaneNeck())
            .Init("Baneserpent Neck 3", VeteranBaneNeck())

            .Init(VeteranEngine,
                new State(
                    new State("Station", VeteranJoin(new IStateChildren[]
                    {
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(20, "Phase1")
                    }, VeteranTrainLine())),
                    new State("Phase1", VeteranJoin(new IStateChildren[]
                    {
                        new HpLessTransition(0.5, "Clear"),
                        new State("Depart", VeteranJoin(VeteranCarsOrder("Removed"), new IStateChildren[] { new TimedTransition(400, "Track1") }))
                    }, VeteranEngineLoop("1"))),
                    new State("Clear", VeteranJoin(new IStateChildren[]
                    {
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(400, "ToMiddle")
                    }, VeteranCarsOrder("Removed"))),
                    new State("ToMiddle",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(false, VeteranTrainSpeed),
                        new TimedTransition(4500, "Deploy")
                        ),
                    new State("Deploy", VeteranJoin(new IStateChildren[]
                    {
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(1000, "Siege")
                    }, VeteranTrainLine(), VeteranSiegeLayout())),
                    new State("Siege", VeteranJoin(new IStateChildren[]
                    {
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Order(40, VeteranBody, "Parked"),
                        new Order(40, VeteranTail, "Parked"),
                        new EntitiesNotExistsTransition(40, "Freed", VeteranTinkerers)
                    }, VeteranSiegeAttacks())),
                    new State("Freed", VeteranJoin(new IStateChildren[]
                    {
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(3000, "Clear3")
                    }, VeteranCarsOrder("Removed"))),
                    new State("Clear3",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(200, "Track3")
                        ),
                    new State("Phase3", VeteranJoin(new IStateChildren[]
                    {
                        new HpLessTransition(0.15, "Wreck")
                    }, VeteranCarsOrder("Late"), VeteranEngineLoop("3"))),
                    new State("Wreck", VeteranJoin(new IStateChildren[]
                    {
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(false, VeteranTrainSpeed),
                        new TimedTransition(6900, "Flare")
                    }, VeteranCarsOrder("Halt"))),
                    new State("Flare", VeteranJoin(new IStateChildren[]
                    {
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Flash(0xFFFF0000, 0.4, 10),
                        new TimedTransition(4000, "Blow")
                    }, VeteranCarsOrder("Halt"))),
                    new State("Blow", VeteranJoin(new IStateChildren[]
                    {
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(1600, "Wrecked")
                    }, VeteranCarsOrder("Explode"))),
                    new State("Wrecked", new Suicide())
                    )
            )
            .Init(VeteranBody, VeteranCar(false))
            .Init(VeteranTail, VeteranCar(true))
            .Init("New KSW Tinkerer 1", VeteranTinkerer(1, 0))
            .Init("New KSW Tinkerer 2", VeteranTinkerer(2, 180))
            .Init("New KSW Tinkerer 3", VeteranTinkerer(3, 0))
            .Init("New KSW Tinkerer 4", VeteranTinkerer(4, 180))
            .Init("New KSW Tinkerer Turret 1", VeteranTinkererTurret())
            .Init("New KSW Tinkerer Turret 2", VeteranTinkererTurret())
            .Init("New KSW Tinkerer Turret 3", VeteranTinkererTurret())
            .Init("New KSW Tinkerer Turret 4", VeteranTinkererTurret())
            .Init("New Train Cart 1", VeteranCart(-90))
            .Init("New Train Cart 2", VeteranCart(90))
            .Init(VeteranSplit,
                new State(
                    new Shoot(10, 3, 120, 0, fixedAngle: 0, coolDownOffset: 2000, coolDown: 999999),
                    new Decay(2400)
                    )
            )
            ;
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
