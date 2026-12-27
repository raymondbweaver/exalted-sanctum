using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {

        private static IEnumerable<IStateChildren> TundraRing(string child, double radius, int count, double startDeg)
        {
            for (int i = 0; i < count; i++)
            {
                double a = (startDeg + 360.0 * i / count) * Math.PI / 180;
                yield return new SpawnAt(child, radius * Math.Cos(a), radius * Math.Sin(a));
            }
        }

        private static IStateChildren[] TundraJoin(params IEnumerable<IStateChildren>[] parts)
        {
            var all = new List<IStateChildren>();
            foreach (IEnumerable<IStateChildren> part in parts) all.AddRange(part);
            return all.ToArray();
        }

        private static IStateChildren[] RotCysts()
        {
            var tosses = new IStateChildren[6];
            for (int i = 0; i < tosses.Length; i++)
                tosses[i] = new StepToss("Ravenous Rot Cyst", 1, 7, 13, coolDown: 5040, coolDownOffset: 200);
            return tosses;
        }

        private const string TundraMonolith = "Sentient Monolith";
        private const string TundraPurple = "Sentient Monolith Siphon 1", TundraGreen = "Sentient Monolith Siphon 2";
        private const string TundraBlue = "Sentient Monolith Siphon 3", TundraOrange = "Sentient Monolith Siphon 4";
        private const string TundraProtector = "Sentient Monolith Protector", TundraGiga = "Sentient Monolith Giga Protector";
        private static readonly string[] TundraAttacks = { "Shotgun", "Stars", "Meteors", "Crystals", "Bolts" };

        private static MonolithSpot MS(int id, double turn, int count = 1, double gap = 0) { return new MonolithSpot(id, turn, 0, 0, count, gap); }

        private static Behavior[] TundraRunes(int leadMs)
        {
            return new Behavior[]
            {
                new MonolithShots(MonolithShots.Ring(13, 3, 3), 1000, 0, offsetMs: leadMs, volleys: 1),
                new MonolithShots(MonolithShots.Ring(12, 7, 4), 1000, 30, offsetMs: leadMs + 200, volleys: 1),
                new MonolithShots(MonolithShots.Ring(12, 11, 5), 1000, 36, offsetMs: leadMs + 200, volleys: 1),
                new MonolithShots(MonolithShots.Ring(12, 15, 6), 1000, 30, offsetMs: leadMs + 200, volleys: 1),
                new MonolithShots(MonolithShots.Ring(0, 3, 3), 600, 0, 10, offsetMs: leadMs + 800),
                new MonolithShots(MonolithShots.Ring(0, 7, 4), 400, 30, -7, offsetMs: leadMs + 800),
                new MonolithShots(MonolithShots.Ring(0, 11, 5), 400, 36, 6, offsetMs: leadMs + 800),
                new MonolithShots(MonolithShots.Ring(0, 15, 6), 400, 30, -5, offsetMs: leadMs + 800)
            };
        }

        private static State TundraAttack(string name)
        {
            var others = new List<string>();
            foreach (string a in TundraAttacks) if (a != name) others.Add(a);
            return new State("After " + name, new RandomTransition(0, others.ToArray()));
        }

        private static IStateChildren[] TundraAttackWindows()
        {
            var bolts = new List<MonolithSpot>();
            for (int i = 0; i < 4; i++)
                for (int id = 9; id <= 11; id++) bolts.Add(MS(id, -10 * i, 3, 120));
            var states = new List<IStateChildren>
            {
                new State("Pick", new RandomTransition(0, TundraAttacks)),
                new State("Shotgun",
                    new SetStyle("Attack1"),
                    new MonolithShots(MonolithShots.Shotgun(), 1000, 40, 40, offsetMs: 2800, volleys: 16),
                    new TimedTransition(18150, "After Shotgun")
                    ),
                new State("Stars",
                    new SetStyle("Attack2"),
                    new MonolithShots(MonolithShots.StarWarnings(), 1210, 0, offsetMs: 2830, volleys: 10),
                    new MonolithStarRain(3830, 4),
                    new TimedTransition(18150, "After Stars")
                    ),
                new State("Meteors",
                    new SetStyle("Attack3"),
                    new MonolithMeteorWaves(2840, 6),
                    new TimedTransition(18150, "After Meteors")
                    ),
                new State("Crystals",
                    new SetStyle("Attack4"),
                    new MonolithShots(new[] { MS(3, 0, 2), MS(3, 15, 2), MS(3, 30, 2) }, 1010, 43, -32, offsetMs: 2820, volleys: 16),
                    new TimedTransition(18150, "After Crystals")
                    ),
                new State("Bolts",
                    new SetStyle("Attack4"),
                    new MonolithShots(bolts.ToArray(), 1610, 75, 60, MonolithShots.Aim.Player, offsetMs: 810, volleys: 9, agoMs: 800),
                    new TimedTransition(15110, "After Bolts")
                    )
            };
            foreach (string a in TundraAttacks) states.Add(TundraAttack(a));
            return states.ToArray();
        }

        private static State TundraSiphon(uint colour, double fanDeg, double ringDeg, int offsetMs)
        {
            return new State(
                new State("Alive",
                    new EntityNotExistsTransition(TundraMonolith, 40, "Gone"),
                    new State("Up",
                        new MonolithShots(new[] { MS(0, 0, 10, 26) }, 1610, fanDeg, offsetMs: offsetMs, range: 20),
                        new Shoot(20, 3, 17, 0, coolDown: 1610, coolDownOffset: offsetMs),
                        new MonolithTether(colour, false, TundraMonolith),
                        new HpLessTransition(2.0 / 15000, "Down")
                        ),
                    new State("Down",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new State("Off", new TimedTransition(42800, "Waking")),
                        new State("Waking", new Flash(0xFFFFFF, 0.5, 4), new TimedTransition(2200, "Mend"))
                        ),
                    new State("Mend", new HpRaise(1), new TimedTransition(0, "Up")),
                    new State("Final",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new MonolithShots(new[] { MS(0, 0, 15, 24) }, 2020, ringDeg, offsetMs: offsetMs + 800)
                        )
                    ),
                new State("Gone",
                    new MonolithShots(new[] { MS(0, 0, 8, 45) }, 1000, 0, volleys: 1),
                    new State("Going", new TimedTransition(200, "Dead")),
                    new State("Dead", new Suicide())
                    )
                );
        }

        private _ RealmEncountersTundra = () => Behav()
            .Init(TundraMonolith,
                new State(
                    new SpawnOnDeath("GC Gigantic Cave Portal", 1),
                    new State("Alive",
                        new State("Waking",
                            new SpawnAt(TundraPurple, -9.9, -9.9), new SpawnAt(TundraGreen, 9.9, -9.9),
                            new SpawnAt(TundraBlue, 9.9, 9.9), new SpawnAt(TundraOrange, -9.9, 9.9),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new PlayerWithinTransition(16, "Pick")
                            ),
                        new State("Fight", TundraJoin(new IStateChildren[]
                        {
                            new HpLessTransition(0.10, "Final"),
                            new If(new MonolithPillarIs(TundraGreen),
                                new ConditionalEffect(ConditionEffectIndex.Armored), new SpawnAt(TundraGiga, 0, 0)),
                            new If(new MonolithPillarIs(TundraOrange), new ConditionalEffect(ConditionEffectIndex.ArmorBrokenImmune)),
                            new If(new MonolithPillarIs(TundraPurple), TundraRunes(0)),
                            new If(new MonolithPillarIs(TundraBlue), new MonolithLasers()),
                            new MonolithKeepCount(TundraProtector, 32, 14, 1000)
                        }, TundraAttackWindows())),
                        new State("Final", TundraJoin(new IStateChildren[]
                        {
                            new SetStyle(""),
                            new Order(40, TundraPurple, "Final"), new Order(40, TundraGreen, "Final"),
                            new Order(40, TundraBlue, "Final"), new Order(40, TundraOrange, "Final"),
                            new Order(40, TundraProtector, "Final"),
                            new MonolithTether(0x800808, false, TundraPurple, TundraGreen, TundraBlue, TundraOrange),
                            new MonolithShots(new[] { MS(8, 0, 4, 90) }, 1000, 135, offsetMs: 4830, volleys: 1),
                            new MonolithShots(new[] { MS(1, 0, 4, 90) }, 200, 140, 5, offsetMs: 5430),
                            OneHp(175000),
                            new State("Shielded",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(10070, "Open")
                                ),
                            new State("Open")
                        }, TundraRunes(7890)))
                        ),
                    Dying(fadeMs: 200)
                    )
            )
            .Init(TundraPurple, TundraSiphon(0x00C224F6, 108, 57, 400))
            .Init(TundraGreen, TundraSiphon(0x0024F667, 198, 147, 0))
            .Init(TundraBlue, TundraSiphon(0x0024B1F6, 288, 237, 0))
            .Init(TundraOrange, TundraSiphon(0x00F64024, 18, 327, 400))
            .Init(TundraGiga,
                new State(
                    new State("Guard",
                        new Orbit(0.06, 7, 20, TundraMonolith, speedVariance: 0, radiusVariance: 0, reverse: true),
                        new MonolithShots(new[] { MS(0, 0, 4, 19), MS(0, 180, 4, 19) }, 1210, 0, 90, MonolithShots.Aim.Random),
                        new MonolithPillarTransition(TundraGreen, false, "Fall"),
                        new EntityNotExistsTransition(TundraMonolith, 40, "Gone")
                        ),
                    new State("Fall",
                        new Flash(0xFF0000, 0.2, 6),
                        new ConditionalEffect(ConditionEffectIndex.Stunned, ignoreImmunity: true),
                        new TimedTransition(1400, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init(TundraProtector,
                new State(
                    new If(new MonolithPillarIs(TundraOrange),
                        new ConditionalEffect(ConditionEffectIndex.StunImmune), new ConditionalEffect(ConditionEffectIndex.StasisImmune)),
                    new Shoot(2, 1, projectileIndex: 0, fixedAngle: 90, coolDown: 400),
                    new State("Alive",
                        new EntityNotExistsTransition(TundraMonolith, 40, "Gone"),
                        new State("Coming", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(3000, "Lead")),
                        new State("Lead",
                            new Orbit(0.68, 2.8, 40, TundraGiga, radiusVariance: 1.0),
                            new EntityNotExistsTransition(TundraGiga, 40, "Edge")
                            ),
                        new State("Edge",
                            new Orbit(0.97, 14, 40, TundraMonolith, radiusVariance: 2.8),
                            new EntityExistsTransition(TundraGiga, 40, "Lead")
                            ),
                        new State("Final",
                            new State("Closing", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(3000, "Ringing")),
                            new State("Ringing", new Orbit(0.97, 3.9, 40, TundraMonolith, radiusVariance: 1.7))
                            )
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Sentient Monolith Explosion",
                new State(
                    new BirthEffect(EffectType.CircleTelegraph, 1.6, 0.75),
                    new State("Warn", new TimedTransition(1610, "Fall")),
                    new State("Fall", new EffectOnEntry(EffectType.Meteor, 0.8, 1.0, 0xFFFFFF), new TimedTransition(410, "Burst")),
                    new State("Burst",
                        new MonolithShots(new[] { MS(0, 0, 12, 30) }, 1000, 270, volleys: 1),
                        new TimedTransition(600, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )

            .Init("Aerial Warship",
                new State(
                    new State("Alive",
                        OneHp(100000),
                        new State("Moored",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new SpawnAt("Aerial Warship Anchor", 0, 0),
                            new PlayerWithinTransition(12, "Volley")
                            ),
                        new State("Sailing",
                            new Orbit(0.25, 5, 20, "Aerial Warship Anchor"),
                            new Reproduce("Aerial Warship Crew", 16, 3, coolDown: 12000),
                            new State("Volley",
                                new Shoot(14, 3, 12, 2, coolDown: 1200),
                                new ShootVolleys(15, new[] { V(3, 3, 15, 90), V(3, 3, 15, -90) }, 2000, 600),
                                new Shoot(16, 1, projectileIndex: 5, coolDown: 800, coolDownOffset: 400),
                                new TimedTransition(6000, "Barrage")
                                ),
                            new State("Barrage",
                                new Grenade(2.5, 130, 10, coolDown: 1500),
                                new Grenade(3.5, 150, 12, coolDown: 2500),
                                new TossObject("Aerial Warship Bomb", 8, coolDown: 2000, randomToss: true),
                                new Shoot(12, 6, 60, 4, coolDown: 3000, coolDownOffset: 1000),
                                new TimedTransition(6000, "Fire")
                                ),
                            new State("Fire",
                                new Shoot(14, 3, 20, 1, coolDown: 1000),
                                new Shoot(11, 10, 36, 0, coolDown: 1600, coolDownOffset: 800),
                                new TimedTransition(6000, "Volley")
                                )
                            )
                        ),
                    Dying(fadeMs: 800)
                    )
            )
            .Init("Aerial Warship Anchor", LegionAnchor("Aerial Warship"))
            .Init("Aerial Warship Bomb",
                new State(
                    new State("Fuse", new TimedTransition(1500, "Burst")),
                    new State("Burst",
                        new Shoot(10, 8, 45, 0, fixedAngle: 22.5, coolDown: 999999),
                        new TimedTransition(400, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Aerial Warship Crew",
                new State(
                    new State("Fight",
                        new Prioritize(new StayCloseToSpawn(0.35, 10, true), new Follow(0.35, 12, 2), new Wander(0.2)),
                        new Shoot(9, 1, projectileIndex: 0, coolDown: 1200),
                        new EntityNotExistsTransition("Aerial Warship", 40, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )

            .Init("Ravenous Rot",
                new State(
                    new State("Alive", TundraJoin(TundraRing("Ravenous Rot Path", 7, 6, 30), new IStateChildren[]
                    {
                        OneHp(180000),
                        new Reproduce("Ravenous Rot Overgrowth", 12, 2, coolDown: 15000),
                        new State("Arrival",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(13300, "Gorge")
                            ),
                        new State("Gorge", TundraJoin(RotCysts(), new IStateChildren[]
                        {
                            new ShootVolleys(15, new[] { V(0, 3, 12), V(1, 3, 12), V(2, 3, 12) }, 1200),
                            new Shoot(10, 4, 90, 5, coolDown: 1800, coolDownOffset: 600),
                            new DamageTakenTransition(0.15, "Rest", "Rest", "Shell"),
                            new RandomTransition(17300, "Rest", "Rest", "Shell")
                        })),
                        new State("Bloom",
                            new ShootTurning(15, 12, 30, 4, turn: 15, coolDown: 1500),
                            new Shoot(20, 3, 25, 6, coolDown: 2000, coolDownOffset: 500),
                            new DamageTakenTransition(0.15, "Rest", "Rest", "Shell"),
                            new RandomTransition(12400, "Rest", "Rest", "Shell")
                            ),
                        new State("Rest",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new RandomTransition(3000, "Gorge", "Bloom")
                            ),
                        new State("Shell",
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new State("Surge",
                                new ShootTurning(16, 6, 60, 3, turn: 30, coolDown: 2000),
                                new DamageTakenTransition(0.15, "Shell cut"),
                                new TimedTransition(15000, "Shell shut")
                                ),
                            new State("Shell cut",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(3000, "Shell rest")
                                ),
                            new State("Shell shut",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(5000, "Shell rest")
                                )
                            ),
                        new State("Shell rest",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new RandomTransition(3000, "Gorge", "Bloom")
                            )
                    })),
                    Dying(fadeMs: 800)
                    )
            )
            .Init("Ravenous Rot Cyst",
                new State(
                    new State("Ripe", new SetStyle("Active"), new TimedTransition(4800, "Burst")),
                    new State("Burst",
                        new Shoot(10, 8, 45, 0, fixedAngle: 0, coolDown: 999999),
                        new TimedTransition(200, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Ravenous Rot Path",
                new State(
                    new State("Writhe",
                        new Shoot(12, 1, projectileIndex: 0, coolDown: 2000),
                        new EntityNotExistsTransition("Ravenous Rot", 30, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Ravenous Rot Overgrowth",
                new State(
                    new State("Rooted",
                        new Shoot(16, 3, 15, 0, coolDown: 1600),
                        new Shoot(8, 6, 60, 1, coolDown: 3000, coolDownOffset: 1000),
                        new Shoot(8, 8, 45, 2, coolDown: 3000, coolDownOffset: 2000),
                        new EntityNotExistsTransition("Ravenous Rot", 30, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            ;
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
