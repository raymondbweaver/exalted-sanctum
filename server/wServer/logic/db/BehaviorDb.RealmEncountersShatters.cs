using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const int AvatarHp = 125000;
        private const string Avatar = "New shtrs Defense System";

        private static IStateChildren[] ShtrsAll(IEnumerable<IStateChildren> list, params IStateChildren[] more)
        {
            var o = new List<IStateChildren>(list);
            o.AddRange(more);
            return o.ToArray();
        }

        private static IStateChildren[] ShtrsGate(double mark, string next)
        {
            return new IStateChildren[] { new HpFloor(mark - 1.5 / AvatarHp, next), new HpLessTransition(mark, next) };
        }

        private static Shoot ShtrsAt(int id, int count, double gap, double first, int ms)
        {
            return new Shoot(25, count, gap, id, fixedAngle: first + gap * (count - 1) / 2, coolDown: 999999, coolDownOffset: ms);
        }

        private static IEnumerable<IStateChildren> ShtrsBombSet(int ms)
        {
            for (int i = 0; i < 4; i++)
                yield return new TossObject("New Encounter Bomb", 10, 90 * i, coolDown: 999999, coolDownOffset: ms);
        }

        private static IStateChildren[] ShtrsCycle(string p, bool purple, string next)
        {
            int blaster = purple ? 23 : 1, wave = purple ? 24 : 2, tip = purple ? 25 : 3, spin = purple ? 27 : 0;
            var list = new List<IStateChildren> { new ConditionalEffect(ConditionEffectIndex.Armored) };
            for (int i = 0; i < 4; i++)
            {
                list.Add(ShtrsAt(wave, 12, 30, 195 + 15 * i, 1010 * i));
                if (i < 3) list.Add(ShtrsAt(tip, 12, 30, 195 + 15 * i, 1010 * i + 200));
            }
            list.Add(ShtrsAt(blaster, 6, 60, 180, 4030));
            for (int k = 0; k < 7; k++) list.Add(ShtrsAt(blaster, 6, 60, 225 + 45 * k, 4440 + 200 * k));
            int[] outAngles = { 180, 187, 194, 201, 208, 215, 222 }, backAngles = { 217, 204, 199, 192, 185, 180 };
            for (int k = 0; k < 7; k++) list.Add(ShtrsAt(spin, 8, 45, outAngles[k], 6060 + 200 * k));
            for (int k = 0; k < 6; k++) list.Add(ShtrsAt(spin, 8, 45, backAngles[k], 7670 + 200 * k));
            for (int k = 1; k < 7; k++) list.Add(ShtrsAt(spin, 8, 45, outAngles[k], 9280 + 200 * (k - 1)));
            list.Add(ShtrsAt(spin, 8, 45, 180, 10090));
            for (int k = 0; k < 6; k++) list.Add(ShtrsAt(spin, 8, 45, backAngles[k], 10690 + 200 * k));
            list.Add(ShtrsAt(blaster, 6, 60, 180, 12100));
            for (int k = 0; k < 7; k++) list.Add(ShtrsAt(blaster, 6, 60, 135 - 45 * k, 12500 + 200 * k));
            for (int k = 0; k < 3; k++) list.Add(ShtrsAt(blaster, 6, 60, 135 - 45 * k, 14520 + 200 * k));
            list.Add(ShtrsAt(blaster, 6, 60, 180, 15130));
            for (int k = 3; k < 7; k++) list.Add(ShtrsAt(blaster, 6, 60, 135 - 45 * k, 15130 + 200 * (k - 3)));
            list.Add(ShtrsAt(blaster, 6, 60, 180, 16130));
            for (int k = 0; k < 7; k++) list.Add(ShtrsAt(blaster, 6, 60, 225 + 45 * k, 16540 + 200 * k));
            foreach (int ms in new[] { 6060, 9080, 12100 })
                list.AddRange(ShtrsBombSet(ms));
            list.Add(new TimedTransition(18150, p + "Close"));
            return new IStateChildren[]
            {
                new State(p + "Waves", list.ToArray()),
                new State(p + "Close",
                    ShtrsAll(ShtrsBombSet(0),
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        ShtrsAt(spin, 8, 45, 180, 0),
                        new Flash(0xDC143C, 0.25, 10),
                        new TimedTransition(200, p + "Rest"))
                    ),
                new State(p + "Rest",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(2420, next)
                    )
            };
        }

        private static IEnumerable<IStateChildren> ShtrsRage()
        {
            yield return new ShootTurning(25, 24, 15, 27, startAngle: 195 + 172.5, turn: 15, coolDown: 4030, unseen: true);
            yield return new Shoot(25, 12, 30, 26, fixedAngle: 187.5 + 165, coolDown: 6060, coolDownOffset: 200);
            for (int id = 28; id <= 30; id++)
                yield return new ShootTurning(30, 4, 90, id, startAngle: 285 + 135, turn: 15, coolDown: 1210, coolDownOffset: 410 + 200 * (id - 28), unseen: true);
            for (int id = 4; id <= 19; id++)
                yield return new ShootTurning(30, 4, 90, id, startAngle: 285 + 135, turn: 15, coolDown: 1210, coolDownOffset: 1010, unseen: true);
        }

        private static State ShtrsInnerPillar()
        {
            var barrage = new List<IStateChildren> { new Flash(0xFF0000, 0.5, 8) };
            int[] angles = { 180, 200, 185, 195 };
            for (int k = 0, ms = 0; k < 8; ms += k % 2 == 0 ? 600 : 410, k++)
                barrage.Add(ShtrsAt(0, 10, 36, angles[k % 4], ms));
            foreach (int ms in new[] { 0, 1610, 3030 })
                barrage.Add(new Shoot(20, 1, projectileIndex: 2, coolDown: 999999, coolDownOffset: ms));
            return new State(
                new State("Watch",
                    new EntityNotExistsTransition(Avatar, 30, "Gone"),
                    new State("Dormant",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable)
                        ),
                    new State("Active",
                        new State("Barrage", ShtrsAll(barrage,
                            new State("BarrageShut",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(2220, "BarrageOpen")),
                            new State("BarrageOpen", new TimedTransition(1820, "Rings")))
                            ),
                        new State("Rings",
                            new Flash(0x0000FF, 0.5, 26),
                            ShtrsAt(0, 10, 36, 180, 0),
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new ShootTurning(20, 12, 30, 1, startAngle: 195 + 165, turn: 15, coolDown: 2010, unseen: true),
                            new State("RingsShut",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(1010, "RingsOpen")),
                            new State("RingsOpen", new TimedTransition(7260, "Quiet"))
                            ),
                        new State("Quiet",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(4030, "Barrage")
                            )
                        )
                    ),
                new State("Gone", new Suicide())
                );
        }

        private static State ShtrsOuterPillar(int n, double edgeA, double edgeB, double inward)
        {
            return new State(
                new State("Watch",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new EntityNotExistsTransition(Avatar, 30, "Gone"),
                    new EntitiesNotExistsTransition(30, "Leave", "New shtrs Pillar 1", "New shtrs Pillar 2", "New shtrs Pillar 3", "New shtrs Pillar 4"),
                    new State("Dormant"),
                    new State("Border",
                        new State("BorderWait", new TimedTransition(3020, "BorderWarn")),
                        new State("BorderWarn", new Flash(0xFF0000, 0.5, 8), new TimedTransition(200, "BorderShots")),
                        new State("BorderShots",
                            new Shoot(16, 1, projectileIndex: 1, fixedAngle: edgeA, coolDown: 1410),
                            new Shoot(16, 1, projectileIndex: 1, fixedAngle: edgeB, coolDown: 1410))
                        ),
                    new State("Phase5",
                        new EntityNotExistsTransition("New shtrs Pillar " + n, 30, "Inward")
                        ),
                    new State("Inward",
                        new Shoot(30, 3, 30, 0, coolDown: 2020),
                        new Shoot(30, 6, 10, 3, fixedAngle: inward, coolDown: 2020, coolDownOffset: 400)
                        )
                    ),
                new State("Leave",
                    new TimedTransition(1210, "Gone")
                    ),
                new State("Gone", new Suicide())
                );
        }

        private static IEnumerable<IStateChildren> ShtrsOrderOuter(string state)
        {
            foreach (string c in new[] { "1a", "2a", "3a", "4a" })
                yield return new OrderOnce(30, "New shtrs Pillar " + c, state);
        }

        private static State ShtrsOpen(string name, string line, double mark, string next)
        {
            return new State(name,
                ShtrsAll(ShtrsGate(mark, next),
                    ShtrsAll(ShtrsOrderOuter("Border"),
                        ShtrsAll(ShtrsCycle(name, false, name + "Waves"),
                            new Taunt(line))))
                );
        }

        private static IEnumerable<IStateChildren> SentryAttack(int i)
        {
            switch (i)
            {
                case 0:
                    yield return new ShootTurning(15, 4, 90, 7, startAngle: 0, turn: 12, coolDown: 200);
                    yield return new BombPattern(8, new[] { 3.0 }, 3, 180, 0xFF0000, 3000);
                    yield return new BombPattern(8, new[] { 8.0 }, 3, 180, 0xFF0000, 3000, startAngle: 22.5, coolDownOffset: 1500);
                    break;
                case 1:
                    yield return new Shoot(20, 30, 11.25, 3, angleOffset: 180, coolDown: 1500);
                    yield return new BombPattern(4, new[] { 6.0 }, 3, 150, 0xFFFFFF, 2500, turn: 45,
                        effect: ConditionEffectIndex.Petrified, effectMs: 1000);
                    break;
                case 2:
                    yield return new ShootTurning(20, 2, 180, 4, startAngle: 0, turn: 15, coolDown: 200);
                    yield return new ShootTurning(20, 2, 180, 5, startAngle: 60, turn: -15, coolDown: 200);
                    yield return new ShootTurning(20, 2, 180, 6, startAngle: 120, turn: 25, coolDown: 200);
                    break;
                case 3:
                    yield return new ShootTurning(20, 2, 180, 0, startAngle: 0, turn: 15, coolDown: 200);
                    yield return new ShootTurning(20, 2, 180, 1, startAngle: 90, turn: -15, coolDown: 200);
                    yield return new Shoot(15, 12, 30, 2, fixedAngle: 0, coolDown: 1200);
                    break;
                case 4:
                    yield return new ShootTurning(20, 4, 90, 8, startAngle: 0, turn: 3, coolDown: 200);
                    yield return new Shoot(15, 5, 10, 9, coolDown: 1200);
                    break;
                case 5:
                    yield return new ShootTurning(20, 8, 45, 13, startAngle: 0, turn: 2, coolDown: 600);
                    yield return new ShootTurning(20, 8, 45, 12, startAngle: 0, turn: 2, coolDown: 600, coolDownOffset: 200);
                    yield return new ShootTurning(20, 8, 45, 14, startAngle: 0, turn: 2, coolDown: 600, coolDownOffset: 400);
                    break;
                case 6:
                    yield return new ShootTurning(20, 3, 10, 10, startAngle: 0, turn: 20, coolDown: 600);
                    yield return new ShootTurning(20, 2, 10, 11, startAngle: 180, turn: 20, coolDown: 600);
                    break;
                case 7:
                    yield return new Shoot(15, 3, 8, 4, coolDown: 300);
                    for (int k = 0; k < 5; k++)
                        yield return new ShootVolleys(15, new[] { V(15, 1, 0, -30 + 15 * k), V(16, 1, 0, -30 + 15 * k), V(17, 1, 0, -30 + 15 * k) },
                            1500, 150 * k);
                    break;
                case 8:
                    yield return new Shoot(20, 12, 30, 23, fixedAngle: 0, coolDown: 800);
                    yield return new Shoot(15, 1, projectileIndex: 22, coolDown: 400);
                    yield return new BombPattern(2, new[] { 2.0, 4, 6, 8, 10 }, 3, 180, 0xFF0000, 1200, turn: 45);
                    break;
                default:
                    yield return new ShootVolleys(20, new[]
                    {
                        V(18, 9, 8, 0), V(19, 9, 8, 0), V(20, 9, 8, 4), V(21, 9, 8, 4),
                        V(18, 9, 8, 180), V(19, 9, 8, 180), V(20, 9, 8, 184), V(21, 9, 8, 184)
                    }, 1500);
                    break;
            }
        }

        private const int SentryAttacks = 10;

        private static State SentryBand(int band, int attackMs, double nextMark)
        {
            var names = new string[SentryAttacks];
            for (int i = 0; i < SentryAttacks; i++) names[i] = "B" + band + "A" + i;
            var children = new List<IStateChildren>();
            if (nextMark > 0) children.Add(new HpLessTransition(nextMark, "Break" + band));
            children.Add(new State("B" + band + "Pick", new RandomTransition(0, names)));
            for (int i = 0; i < SentryAttacks; i++)
            {
                var others = new List<string>(names);
                others.RemoveAt(i);
                children.Add(new State(names[i],
                    ShtrsAll(SentryAttack(i),
                        new State(names[i] + "Run", new TimedTransition(attackMs - 1000, names[i] + "Warn")),
                        new State(names[i] + "Warn", new Flash(0xFF0000, 0.2, 5), new RandomTransition(1000, others.ToArray())))
                    ));
            }
            return new State("Band" + band, children.ToArray());
        }

        private static State SentryBreak(int n)
        {
            return new State("Break" + n,
                new SetStyle("SetAlt" + n),
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new OrderOnce(30, "LH Spectral Sentry E", "Fly" + (n + 1)),
                new TimedTransition(5000, "Band" + (n + 1))
                );
        }

        private static State SpectralFly(int n, double speed, int circleMs)
        {
            return new State("Fly" + n,
                new Shoot(12, 3, 15, 0, coolDown: 1800),
                new Shoot(12, 3, 8, 1, coolDown: 1800, coolDownOffset: 600),
                new Shoot(12, 3, 25, 2, coolDown: 1800, coolDownOffset: 1200),
                new State("Circle" + n,
                    new Orbit(speed, 9, 20, "New LH Lost Sentry"),
                    new TimedTransition(circleMs, "Dash" + n)
                    ),
                new State("Dash" + n,
                    new SpectralDash(speed * 3, "New LH Lost Sentry"),
                    new TimedTransition((int)(18000 / (5.55 * 3 * speed + 0.74)), "Circle" + n)
                    )
                );
        }

        private _ RealmEncountersShatters = () => Behav()
            .Init(Avatar,
                new State(
                    new SpawnOnDeath("New Shatters Portal Spirit", 1),
                    new LayGroundOnDeath("New shtrs Defense System cleansed", 0),
                    new State("Alive",
                        new State("Open1",
                            ShtrsAll(ShtrsGate(0.8, "Shades"),
                                new State("Arrive",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new SpawnAt("New shtrs Pillar 1", -6.5, -6.5),
                                    new SpawnAt("New shtrs Pillar 2", 6.5, -6.5),
                                    new SpawnAt("New shtrs Pillar 3", 6.5, 6.5),
                                    new SpawnAt("New shtrs Pillar 4", -6.5, 6.5),
                                    new SpawnAt("New shtrs Pillar 1a", -12.5, -12.5),
                                    new SpawnAt("New shtrs Pillar 2a", 12.5, -12.5),
                                    new SpawnAt("New shtrs Pillar 3a", 12.5, 12.5),
                                    new SpawnAt("New shtrs Pillar 4a", -12.5, 12.5),
                                    new TimedTransition(200, "Asleep")
                                    ),
                                new State("Asleep",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new PlayerWithinTransition(12, "Awake")
                                    ),
                                new State("Awake",
                                    ShtrsAll(ShtrsOrderOuter("Border"),
                                        ShtrsAll(ShtrsCycle("P1", false, "P1Waves"),
                                            new Taunt("Do not think I will not be able to destroy you."))))
                                )
                            ),
                        new State("Shades",
                            ShtrsAll(ShtrsOrderOuter("Dormant"),
                                new HpFloor(0.6 - 1.5 / AvatarHp, "Blobs"),
                                new SetStyle("SetAlt1"),
                                new Taunt("Be consumed by shadow!"),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new SpawnAt("New shtrs shadowmans", 4, 0),
                                new SpawnAt("New shtrs shadowmans", 2.83, 2.83),
                                new SpawnAt("New shtrs shadowmans", 0, 4),
                                new SpawnAt("New shtrs shadowmans", -2.83, 2.83),
                                new SpawnAt("New shtrs shadowmans", -4, 0),
                                new SpawnAt("New shtrs shadowmans", -2.83, -2.83),
                                new SpawnAt("New shtrs shadowmans", 0, -4),
                                new SpawnAt("New shtrs shadowmans", 2.83, -2.83),
                                new State("ShadesSettle", new TimedTransition(1000, "ShadesWait")),
                                new State("ShadesWait", new EntityNotExistsTransition("New shtrs shadowmans", 30, "Open2")))
                            ),
                        ShtrsOpen("Open2", "You show some strength, but your conviction is lacking.", 0.6, "Blobs"),
                        new State("Blobs",
                            ShtrsAll(ShtrsOrderOuter("Dormant"),
                                new HpFloor(0.4 - 1.5 / AvatarHp, "Eyes"),
                                new SetStyle("SetAlt2"),
                                new Taunt("You shall be food for the ether."),
                                new Flash(0xC0C0C0, 0.5, 50),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new SpawnAt("New shtrs blobomb maker", -8.5, -8.5),
                                new SpawnAt("New shtrs blobomb maker", -8.5, 8.5),
                                new SpawnAt("New shtrs blobomb maker", 8.5, -8.5),
                                new SpawnAt("New shtrs blobomb maker", 8.5, 8.5),
                                new TimedTransition(5050, "Open3"))
                            ),
                        ShtrsOpen("Open3", "Do not test me, whelps!", 0.4, "Eyes"),
                        new State("Eyes",
                            ShtrsAll(ShtrsOrderOuter("Dormant"),
                                new HpFloor(0.2 - 1.5 / AvatarHp, "Pillars"),
                                new SetStyle("SetAlt3"),
                                new Taunt("EYE see you!"),
                                new Flash(0xC0C0C0, 0.5, 50),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new SpawnAt("New shtrs eyeswarmer", 0, 0), new SpawnAt("New shtrs eyeswarmer", 0, 0),
                                new SpawnAt("New shtrs eyeswarmer", 0, 0), new SpawnAt("New shtrs eyeswarmer", 0, 0),
                                new SpawnAt("New shtrs eyeswarmer", 0, 0), new SpawnAt("New shtrs eyeswarmer", 0, 0),
                                new SpawnAt("New shtrs eyeswarmer", 0, 0), new SpawnAt("New shtrs eyeswarmer", 0, 0),
                                new SpawnAt("New shtrs eyeswarmer", 0, 0), new SpawnAt("New shtrs eyeswarmer", 0, 0),
                                new SpawnAt("New shtrs eyeswarmer", 0, 0), new SpawnAt("New shtrs eyeswarmer", 0, 0),
                                new State("EyesSettle", new TimedTransition(1000, "EyesWait")),
                                new State("EyesWait", new EntityNotExistsTransition("New shtrs eyeswarmer", 40, "Open4")))
                            ),
                        ShtrsOpen("Open4", "I WILL NOT FALL!", 0.2, "Pillars"),
                        new State("Pillars",
                            ShtrsAll(ShtrsOrderOuter("Phase5"),
                                new Taunt("My kingdom is UNTOUCHABLE!"),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new EntitiesNotExistsTransition(30, "Rage", "New shtrs Pillar 1", "New shtrs Pillar 2", "New shtrs Pillar 3", "New shtrs Pillar 4"),
                                new State("PillarsWait", new TimedTransition(4040, "PillarsOne")),
                                new State("PillarsOne",
                                    new OrderOnce(20, "New shtrs Pillar 1", "Barrage"),
                                    new OrderOnce(20, "New shtrs Pillar 3", "Barrage"),
                                    new TimedTransition(8270, "PillarsTwo")),
                                new State("PillarsTwo",
                                    new OrderOnce(20, "New shtrs Pillar 2", "Barrage"),
                                    new OrderOnce(20, "New shtrs Pillar 4", "Barrage")))
                            ),
                        new State("Rage",
                            ShtrsAll(new IStateChildren[]
                                {
                                    new HpFloor(0.04, "Dying"),
                                    new HpLessTransition(0.05, "Dying"),
                                    new Taunt("Destroying me will only serve to bring you closer to your death."),
                                    new SetHpShare(0.3),
                                    new State("RageWake",
                                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                        new TimedTransition(3220, "RageAttack")
                                        ),
                                    new State("RageAttack",
                                        ShtrsAll(ShtrsRage(),
                                            new TimedTransition(20000, "RageRest"))
                                        ),
                                    new State("RageRest",
                                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                        new TimedTransition(2000, "FinalWaves")
                                        )
                                },
                                ShtrsCycle("Final", true, "RageAttack"))
                            )
                        ),
                    new State("Dying",
                        new Taunt("YOU KNOW NOT WHAT YOU HAVE DONE!"),
                        new SetStyle("SetAnimDestroy"),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new State("Crumbling", new TimedTransition(4030, "Crown")),
                        new State("Crown", ShtrsAt(1, 8, 45, 0, 0), new TimedTransition(200, "Dead")),
                        new State("Dead", new Suicide())
                        )
                    )
            )
            .Init("New shtrs Pillar 1", ShtrsInnerPillar())
            .Init("New shtrs Pillar 2", ShtrsInnerPillar())
            .Init("New shtrs Pillar 3", ShtrsInnerPillar())
            .Init("New shtrs Pillar 4", ShtrsInnerPillar())
            .Init("New shtrs Pillar 1a", ShtrsOuterPillar(1, 0, 90, 45))
            .Init("New shtrs Pillar 2a", ShtrsOuterPillar(2, 180, 90, 135))
            .Init("New shtrs Pillar 3a", ShtrsOuterPillar(3, 270, 180, 225))
            .Init("New shtrs Pillar 4a", ShtrsOuterPillar(4, 270, 0, 315))
            .Init("New Encounter Bomb",
                new State(
                    new State("Lit", new TimedTransition(1810, "Burst")),
                    new State("Burst",
                        ShtrsAt(0, 10, 36, 0, 0),
                        new TimedTransition(200, "Spent")
                        ),
                    new State("Spent", new Suicide())
                    )
            )
            .Init("New shtrs shadowmans",
                new State(
                    new State("Alive",
                        new SpawnOnDeath("New ShadowBombs", 1),
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new EntityNotExistsTransition(Avatar, 30, "Gone"),
                        new Shoot(15, 4, 90, 0, fixedAngle: 225 + 135, coolDown: 4040),
                        new Shoot(15, 4, 90, 0, fixedAngle: 180 + 135, coolDown: 4040, coolDownOffset: 2020),
                        new Shoot(15, 1, projectileIndex: 1, coolDown: 3030)
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("New ShadowBombs",
                new State(
                    new State("Alive",
                        new HpFloor(1.0 / 1500, "Fuse"),
                        new EntityNotExistsTransition(Avatar, 40, "Gone"),
                        new HpLessTransition(2.0 / 1500, "Fuse"),
                        new PlayerWithinTransition(1, "Fuse"),
                        new Prioritize(new Follow(0.5, 15, 0), new Wander(0.3))
                        ),
                    new State("Fuse",
                        new Flash(0xFFFFFF, 0.2, 4),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(600, "Burst")
                        ),
                    new State("Burst",
                        new SetStyle("SetAnimBoBlast"),
                        ShtrsAt(0, 24, 15, 0, 0),
                        new TimedTransition(200, "Spent")
                        ),
                    new State("Spent", new Transform("New ShadowBombs Deflated")),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("New ShadowBombs Deflated",
                new State(
                    new State("Lying", new TimedTransition(3840, "Fading")),
                    new State("Fading", new Flash(0xFFFFFF, 0.2, 4), new TimedTransition(1210, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("New shtrs blobomb maker",
                new State(
                    new State("Wave1", new SpawnAt("shtrs Blobomb", 0, 0), new TimedTransition(5050, "Wave2")),
                    new State("Wave2", new SpawnAt("shtrs Blobomb", 0, 0), new TimedTransition(5050, "Wave3")),
                    new State("Wave3", new SpawnAt("shtrs Blobomb", 0, 0), new TimedTransition(5050, "Wave4")),
                    new State("Wave4", new SpawnAt("shtrs Blobomb", 0, 0), new TimedTransition(1000, "Done")),
                    new State("Done", new Decay(0))
                    )
            )
            .Init("shtrs Blobomb",
                new State(
                    new State("Rising",
                        new SetStyle("SetAnimAppear"),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(1410, "Chase")
                        ),
                    new State("Chase",
                        new SetStyle("SetAlt1"),
                        new HpFloor(1.0 / 1500, "Fuse"),
                        new HpLessTransition(2.0 / 1500, "Fuse"),
                        new PlayerWithinTransition(1, "Fuse"),
                        new Prioritize(new Follow(0.5, 15, 0), new Wander(0.3))
                        ),
                    new State("Fuse",
                        new Flash(0xFFFFFF, 0.2, 4),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(810, "Burst")
                        ),
                    new State("Burst",
                        ShtrsAt(0, 18, 20, 0, 0),
                        new TimedTransition(200, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("New shtrs eyeswarmer",
                new State(
                    new State("Watch",
                        new EntityNotExistsTransition(Avatar, 40, "Gone"),
                        new State("Wake",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new CornerHop(0.77, 6.5, Avatar, CornerHop.First.Random),
                            new TimedTransition(1960, "Patrol")
                            ),
                        new State("Patrol",
                            new CornerHop(0.77, 6.5, Avatar, CornerHop.First.NotNearest),
                            new Shoot(12, 1, projectileIndex: 0, coolDown: 2020),
                            new HpLessTransition(0.5, "Shift")
                            ),
                        new State("Shift",
                            new SetStyle("SetAnimVoid Shift"),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(1010, "Late")
                            ),
                        new State("Late",
                            new CornerHop(0.77, 6.5, Avatar),
                            new Shoot(12, 1, projectileIndex: 0, coolDown: 2020)
                            )
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("New Shatters Portal Spirit",
                new State(
                    new State("Rising", new TimedTransition(3620, "Open")),
                    new State("Open", new SpawnAt("Shatters Portal", 0, 0), new Decay(200))
                    )
            )

            .Init("New LH Lost Sentry",
                new State(
                    new SpawnOnDeath("Lost Halls Portal", 1),
                    new State("Arrive",
                        new SpawnAt("LH Spectral Sentry E", 9, 0),
                        new TimedTransition(5250, "Opening shield")
                        ),
                    new State("Opening shield",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(5000, "Asleep")
                        ),
                    new State("Asleep",
                        new PlayerWithinTransition(12, "Band1")
                        ),
                    SentryBand(1, 10000, 0.75),
                    SentryBreak(1),
                    SentryBand(2, 8500, 0.5),
                    SentryBreak(2),
                    SentryBand(3, 7000, 0.25),
                    SentryBreak(3),
                    SentryBand(4, 5500, 0.05),
                    SentryBreak(4),
                    SentryBand(5, 5500, 0)
                    )
            )
            .Init("LH Spectral Sentry E",
                new State(
                    new State("Watch",
                        new EntityNotExistsTransition("New LH Lost Sentry", 40, "To the portal"),
                        SpectralFly(1, 0.4, 8000),
                        SpectralFly(2, 0.5, 6500),
                        SpectralFly(3, 0.6, 5000),
                        SpectralFly(4, 0.7, 4000),
                        SpectralFly(5, 0.8, 3000)
                        ),
                    new State("To the portal",
                        new SpectralDash(0.8, "Lost Halls Portal", across: false),
                        new TimedTransition(2500, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            ;
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
