using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const double FungalBossShare = 0.5;
        private const uint FungalOrange = 0xFF7D0C, FungalAmber = 0xFFA60F, FungalGold = 0xFFC518, FungalRed = 0xFF0000;

        private static ILootDef[] FungalLeaderLoot()
        {
            return new ILootDef[] { new Threshold(0.01, new ItemLoot("Magic Mushroom", 0.05), new ItemLoot("Fungal Breastplate", 0.004)) };
        }

        private static State FungalShift(int ms, string next, params IStateChildren[] more)
        {
            var l = new System.Collections.Generic.List<IStateChildren> { new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(ms, next) };
            l.AddRange(more);
            return new State("Shift", l.ToArray());
        }

        private _ FungalCavern = () => Behav()
            .Init("GC Crystal",
                new State(new CrystalHealthScale(), new SpawnOnDeath("GC Destroyed Crystal Explo", 1)),
                new Threshold(0.01, new ItemLoot("Ring of Decades", 0.002))
            )
            .Init("GC Destroyed Crystal Explo", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true), new FungalRing(0, 12, 30, 0), new Decay(200)))
            .Init(FungalCavernDrill, new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true), new FungalDrillStyle()))

            .Init("GC Mushroom Slammer Melee",
                new State(
                    new MinionHealthScale(),
                    new Prioritize(new Follow(NestTps(4.0), 12, 0.3), new Wander(NestTps(1.0))),
                    new FungalSlam(2.0, 200, FungalOrange, 1600),
                    new FungalSlam(2.5, 160, FungalAmber, 1600, 400),
                    new FungalSlam(3.0, 120, FungalGold, 1600, 800)
                    )
            )
            .Init("GC Mushroom Slammer Mage",
                new State(
                    new MinionHealthScale(),
                    new Prioritize(new Follow(NestTps(2.5), 12, 3), new Wander(NestTps(1.0))),
                    new FungalLob(3, 150, FungalGold, -3.0, 1.5, 1800, 0),
                    new FungalLob(3, 100, FungalOrange, 0, 0, 1800, 600),
                    new FungalLob(3, 150, FungalAmber, 2.1, 0, 1800, 1200)
                    )
            )
            .Init("GC Mushroom Slammer Leader",
                new State(
                    new MinionHealthScale(),
                    new State("Calm",
                        new Prioritize(new StayCloseToSpawn(NestTps(1.25), 1), new Wander(NestTps(1.25))),
                        new ShootTurning(26, 4, 90, 1, startAngle: 7.5, turn: 22.5, coolDown: 600),
                        new ShootTurning(26, 5, 72, 3, turn: -36, coolDown: 800),
                        new Shoot(12, 5, 40, 2, coolDown: 1200),
                        new HpLessTransition(0.5, "Shift")
                        ),
                    FungalShift(400, "Rage", new Shoot(14, 3, 18, 0, coolDownOffset: 200, coolDown: 9999)),
                    new State("Rage",
                        new Prioritize(new Follow(NestTps(4.0), 14, 0.5), new Wander(NestTps(1.0))),
                        new State("Four", new Shoot(14, 4, 18, 0, coolDownOffset: 200, coolDown: 9999), new TimedTransition(600, "Five")),
                        new State("Three", new Shoot(14, 3, 18, 0, coolDown: 9999), new TimedTransition(200, "Four")),
                        new State("Five", new Shoot(14, 5, 18, 0, coolDown: 9999), new TimedTransition(800, "Slams")),
                        new State("Slams",
                            new FungalSlam(2, 300, FungalOrange, 9999),
                            new FungalSlam(3, 300, FungalOrange, 9999, 400),
                            new FungalSlam(4, 300, FungalOrange, 9999, 800),
                            new TimedTransition(1200, "Three")
                            )
                        )
                    ),
                FungalLeaderLoot()
            )

            .Init("GC Mushroom Circler Melee",
                new State(
                    new MinionHealthScale(),
                    new Prioritize(new StayBack(NestTps(2.15), 3), new Follow(NestTps(2.15), 13, 6), new Wander(NestTps(2.15))),
                    new Shoot(12.4, 2, 12, 2, coolDown: 2400),
                    new FungalDash(8.25, 3.3, 2400, 0, 12.4),
                    new Shoot(12.4, 3, 8, 0, coolDownOffset: 1200, coolDown: 2400)
                    )
            )
            .Init("GC Mushroom Circler Mage",
                new State(
                    new MinionHealthScale(),
                    new State("Ring",
                        new Swirl(NestTps(2.75), 1.1, 23, false),
                        new ShootTurning(23, 5, 72, 0, turn: 76, coolDown: 600),
                        new TimedTransition(2400, "Keep")
                        ),
                    new State("Keep",
                        new Prioritize(new StayBack(NestTps(2.75), 10), new Follow(NestTps(7.0), 20, 13)),
                        new Shoot(13, 5, 30, 0, coolDown: 800),
                        new TimedTransition(5400, "Ring")
                        )
                    )
            )
            .Init("GC Mushroom Circler Leader",
                new State(
                    new MinionHealthScale(),
                    new HpFloor(0.60, "Shift"),
                    new State("Calm",
                        new Follow(NestTps(0.75), 16, 1),
                        new FungalSwing(0, 4, new double[] { 56, 56, 48, 40, 32, 24, 16, 8, 0, 0, 8, 16, 24, 32, 40, 48 }, 400),
                        new ShootTurning(27, 3, 120, 1, startAngle: 130, turn: 40, coolDown: 1600),
                        new HpLessTransition(0.6001, "Shift")
                        ),
                    new State("Angry",
                        new ShootTurning(27, 3, 120, 1, startAngle: 130, turn: 40, coolDown: 1600),
                        FungalShift(2000, "First", new Follow(NestTps(8.0), 16, 0.7)),
                        new State("First", new Follow(NestTps(8.0), 16, 0.7), new TimedTransition(800, "Blast")),
                        new State("Run", new Follow(NestTps(8.0), 16, 0.7), new TimedTransition(2600, "Blast")),
                        new State("Blast",
                            new FungalFlash(FungalRed, 0.4, 1, 9999),
                            new FungalSlam(3.5, 200, FungalRed, 9999, 400),
                            new FungalSlam(3.5, 200, FungalRed, 9999, 1000),
                            new TimedTransition(1200, "Run")
                            )
                        )
                    ),
                FungalLeaderLoot()
            )

            .Init("GC Mushroom Passive Melee",
                new State(
                    new MinionHealthScale(),
                    new Prioritize(new Follow(NestTps(4.25), 11.5, 1), new Wander(NestTps(2.0))),
                    new FungalBurst(0, 3, 15, 5, 200, 90, 3200, 0, 9, true)
                    )
            )
            .Init("GC Mushroom Passive Mage",
                new State(
                    new MinionHealthScale(),
                    new Prioritize(new Follow(NestTps(2.5), 12, 8), new Wander(NestTps(3.0))),
                    new Shoot(8.5, 2, 9, 0, coolDown: 1200),
                    new Shoot(8.5, 2, 9, 1, coolDown: 1200),
                    new Shoot(8.5, 2, 9, 2, coolDown: 1200),
                    new Shoot(8.5, 2, 9, 3, coolDown: 1200),
                    new Shoot(8.5, 2, 9, 4, coolDown: 1200)
                    )
            )
            .Init("GC Mushroom Passive Leader",
                new State(
                    new MinionHealthScale(),
                    new HpFloor(0.40, "Shift"),
                    new Follow(NestTps(0.9), 11, 1),
                    new State("Calm",
                        new ShootTurning(29, 3, 120, 0, turn: 15, coolDown: 400),
                        new Shoot(12, 3, 120, 1, coolDown: 1600),
                        new HpLessTransition(0.4001, "Shift")
                        ),
                    FungalShift(2000, "Fast", new ShootTurning(29, 3, 120, 0, turn: 15, coolDown: 200)),
                    new State("Fast",
                        new ShootTurning(29, 3, 120, 0, turn: 15, coolDown: 200),
                        new Shoot(12, 3, 120, 1, coolDown: 1200)
                        )
                    ),
                FungalLeaderLoot()
            )

            .Init("GC Mushroom Coward Melee",
                new State(
                    new MinionHealthScale(),
                    new State("In", new Follow(NestTps(4.0), 12, 4), new PlayerWithinTransition(7.5, "Burst")),
                    new State("Burst",
                        new Shoot(8, 6, 12, 2, coolDown: 9999),
                        new Shoot(8, 4, 15, 1, coolDownOffset: 400, coolDown: 9999),
                        new Shoot(8, 3, 20, 0, coolDownOffset: 800, coolDown: 9999),
                        new TimedTransition(1000, "Off")
                        ),
                    new State("Off", new StayBack(NestTps(4.0), 10), new TimedTransition(1500, "Wait")),
                    new State("Wait", new TimedTransition(3500, "In"))
                    )
            )
            .Init("GC Mushroom Coward Mage",
                new State(
                    new MinionHealthScale(),
                    new Prioritize(new StayBack(NestTps(1.0), 8), new Follow(NestTps(1.0), 14, 8)),
                    new Shoot(13.6, 1, 0, 0, coolDown: 400),
                    new Shoot(13.6, 5, 18, 1, coolDown: 1000)
                    )
            )
            .Init("GC Mushroom Coward Leader",
                new State(
                    new MinionHealthScale(),
                    new Prioritize(new StayBack(NestTps(1.0), 8), new Follow(NestTps(1.0), 14, 8)),
                    new State("Rings",
                        new State("R6", new Shoot(12, 6, 60, 0, coolDown: 800), new TimedTransition(1600, "R9")),
                        new State("R9", new Shoot(12, 9, 40, 0, coolDown: 800), new TimedTransition(1600, "R12")),
                        new State("R12", new Shoot(12, 12, 30, 0, coolDown: 800), new TimedTransition(1600, "R9b")),
                        new State("R9b", new Shoot(12, 9, 40, 0, coolDown: 800), new TimedTransition(1600, "R6")),
                        new HpLessTransition(0.5, "Shift")
                        ),
                    FungalShift(1500, "Spiral", new ShootTurning(12, 8, 45, 1, turn: 15, coolDown: 300)),
                    new State("Spiral", new ShootTurning(12, 8, 45, 2, turn: 15, coolDown: 300), new TimedTransition(2400, "Waves")),
                    new State("Waves",
                        new Shoot(12, 3, 15, 3, coolDown: 1200),
                        new Shoot(12, 3, 15, 4, angleOffset: 40, coolDownOffset: 400, coolDown: 1200),
                        new Shoot(12, 3, 15, 5, angleOffset: -40, coolDownOffset: 800, coolDown: 1200)
                        )
                    ),
                FungalLeaderLoot()
            )

            .Init("GC Mushroom Charger Melee",
                new State(
                    new MinionHealthScale(),
                    new Prioritize(new Follow(NestTps(5.75), 10, 1), new Wander(NestTps(2.0))),
                    new Shoot(8, 1, 0, 0, coolDown: 1000),
                    new Shoot(8, 2, 20, 1, coolDown: 1000),
                    new Shoot(8, 2, 40, 2, coolDown: 1000)
                    )
            )
            .Init("GC Mushroom Charger Mage",
                new State(
                    new MinionHealthScale(),
                    new Wander(NestTps(1.0)),
                    new FungalFlash(FungalRed, 0.2, 2, 1800),
                    new FungalLine(0, 4, 0.5, 1800, 400, 11.7),
                    new FungalDash(10, 6.75, 1800, 1000, 11.7)
                    )
            )
            .Init("GC Mushroom Charger Leader",
                new State(
                    new MinionHealthScale(),
                    new State("Lunging",
                        new FungalFlash(FungalRed, 0.25, 4, 2400),
                        new FungalDash(6.8, 4, 2400, 1000, 12),
                        new HpLessTransition(0.5, "Shift"),
                        new State("LungeWait", new TimedTransition(1000, "LungeVs")),
                        new State("LungeVs",
                            new Shoot(12, 2, 60, 0, coolDown: 200),
                            new Shoot(12, 4, 20, 1, coolDownOffset: 400, coolDown: 9999),
                            new TimedTransition(1200, "LungeRest")
                            ),
                        new State("LungeRest", new TimedTransition(1200, "LungeVs"))
                        ),
                    FungalShift(2000, "Rage"),
                    new State("Rage",
                        new FungalFlash(FungalRed, 0.2, 2, 1200),
                        new Shoot(12, 12, 30, 2, coolDownOffset: 400, coolDown: 1200),
                        new Shoot(12, 2, 60, 0, coolDownOffset: 400, coolDown: 2400),
                        new FungalDash(6.8, 4, 1200, 800, 12)
                        )
                    ),
                FungalLeaderLoot()
            )

            .Init("GC Mushroom Spiral Melee",
                new State(
                    new MinionHealthScale(),
                    new Prioritize(new Follow(NestTps(3.25), 8, 1), new Wander(NestTps(0.75))),
                    new State("Crosses", new ShootTurning(30, 4, 90, 0, startAngle: 330, turn: 15, coolDown: 200), new TimedTransition(1300, "Still")),
                    new State("Still", new TimedTransition(1500, "Crosses"))
                    )
            )
            .Init("GC Mushroom Spiral Mage",
                new State(
                    new MinionHealthScale(),
                    new Wander(NestTps(2.4)),
                    new ShootTurning(14, 3, 120, 1, startAngle: 45, turn: -15, coolDown: 200),
                    new ShootTurning(14, 3, 120, 0, startAngle: 15, turn: 15, coolDown: 400)
                    )
            )
            .Init("GC Mushroom Spiral Leader",
                new State(
                    new MinionHealthScale(),
                    new State("Spores",
                        new Prioritize(new StayCloseToSpawn(NestTps(0.75), 2), new Wander(NestTps(0.75))),
                        new HpLessTransition(0.5, "Crosses"),
                        new State("Forth", new ShootTurning(30, 2, 180, 1, startAngle: 240, turn: 10, coolDown: 200), new TimedTransition(10700, "Back")),
                        new State("Back", new ShootTurning(30, 2, 180, 1, startAngle: 260, turn: -10, coolDown: 200), new TimedTransition(10700, "Forth"))
                        ),
                    new State("Crosses",
                        new State("Guarded", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(3000, "Open")),
                        new State("Open"),
                        new ShootTurning(30, 4, 90, 3, startAngle: 60, turn: 15, coolDown: 400),
                        new ShootTurning(30, 4, 90, 4, startAngle: 65, turn: 15, coolDownOffset: 200, coolDown: 400),
                        new ShootTurning(30, 4, 90, 5, startAngle: 70, turn: 15, coolDownOffset: 400, coolDown: 400)
                        )
                    ),
                FungalLeaderLoot()
            )

            .Init("GC Cavecrawler Bat",
                new State(
                    new MinionHealthScale(),
                    new Prioritize(new Follow(NestTps(6.0), 9, 1), new Wander(NestTps(3.5))),
                    new Shoot(12, 3, 12, 0, coolDown: 1000),
                    new Shoot(12, 1, 0, 1, coolDown: 800)
                    )
            )
            .Init("GC Cavecrawler Webslinger",
                new State(
                    new MinionHealthScale(),
                    new State("Threads", new Wander(NestTps(1.0)), new Shoot(12, 3, 60, 0, coolDown: 600), new TimedTransition(4000, "Flash")),
                    new State("Flash", new FungalFlash(FungalRed, 0.2, 1, 9999), new TimedTransition(200, "Lunge")),
                    new State("Lunge",
                        new FungalDash(8.8, 5.3, 9999, 0, 12),
                        new ShootTurning(12, 3, 60, 1, startAngle: -40, turn: -40, coolDown: 200),
                        new TimedTransition(2000, "Threads")
                        )
                    )
            )
            .Init("GC Red Worm", new State(new MinionHealthScale(), new FungalWorm(FungalWorm.Colour.Red)))
            .Init("GC Blue Worm", new State(new MinionHealthScale(), new FungalWorm(FungalWorm.Colour.Blue)))
            .Init("GC Yellow Worm", new State(new MinionHealthScale(), new FungalWorm(FungalWorm.Colour.Yellow)))
            .Init("GC Red Worm Body", new State(new MinionHealthScale()))
            .Init("GC Red Worm Tail", new State(new MinionHealthScale()))
            .Init("GC Blue Worm Body", new State(new MinionHealthScale()))
            .Init("GC Blue Worm Tail", new State(new MinionHealthScale()))
            .Init("GC Yellow Worm Body", new State(new MinionHealthScale()))
            .Init("GC Yellow Worm Tail", new State(new MinionHealthScale()))

            .Init("GC Boss",
                new State(new MotherFight(), new HeroicHealthScale(FungalBossShare)),
                new Threshold(0.001,
                    new ItemLoot("Potion of Life", 0.5),
                    new ItemLoot("Greater Potion of Attack", 0.2),
                    new ItemLoot("Greater Potion of Defense", 0.2),
                    new ItemLoot("Greater Potion of Speed", 0.2),
                    new ItemLoot("Greater Potion of Dexterity", 0.2),
                    new ItemLoot("Greater Potion of Vitality", 0.2),
                    new ItemLoot("Greater Potion of Wisdom", 0.2),
                    new ItemLoot("Sword Rune", 0.02),
                    new ItemLoot("Crystallized Worm Spellblade", 0.01),
                    new ItemLoot("Cave Dweller Trap", 0.01),
                    new ItemLoot("Crystal Shield", 0.01),
                    new ItemLoot("Sporous Spray Spell", 0.01),
                    new ItemLoot("Tome of the Mushroom Tribes", 0.01),
                    new TierLoot(11, ItemType.Weapon, 0.1),
                    new TierLoot(12, ItemType.Weapon, 0.08),
                    new TierLoot(13, ItemType.Weapon, 0.03),
                    new TierLoot(12, ItemType.Armor, 0.08),
                    new TierLoot(13, ItemType.Armor, 0.03),
                    new TierLoot(6, ItemType.Ability, 0.05),
                    new TierLoot(6, ItemType.Ring, 0.05))
            )
            .Init("GC Boss Body", new State(new HeroicHealthScale(FungalBossShare)))
            .Init("GC Boss Body Weakpoint", new State(new HeroicHealthScale(FungalBossShare)))
            .Init("GC Boss Tail", new State(new HeroicHealthScale(FungalBossShare)))
            .Init("GC Boss Body Bomb", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true), new FungalRing(0, 12, 30, 270, 195), new Decay(400)))
            .Init("GC Boss Support",
                new State(
                    new HeroicHealthScale(FungalBossShare),
                    new HpFloor(0.049, "Retreat"),
                    new State("Rising",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new State("Small", new TimedTransition(400, "Grown")),
                        new State("Grown", new ChangeSize(60, 200)),
                        new TimedTransition(5000, "Crosses")
                        ),
                    new State("Crosses",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new ShootTurning(30, 4, 90, 0, startAngle: 345, turn: 30, coolDown: 800),
                        new ShootTurning(30, 4, 90, 2, startAngle: 300, turn: -30, coolDown: 600),
                        new HpLessTransition(0.5, "Angry")
                        ),
                    new State("Angry",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new ShootTurning(30, 4, 90, 0, startAngle: 345, turn: 30, coolDown: 800),
                        new ShootTurning(30, 4, 90, 2, startAngle: 300, turn: -30, coolDown: 600),
                        new Shoot(30, 3, 25, 1, coolDown: 800),
                        new HpLessTransition(0.0495, "Retreat")
                        ),
                    new State("Retreat",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new State("Wait", new TimedTransition(200, "Shrink")),
                        new State("Shrink", new ChangeSize(-5, 75)),
                        new TimedTransition(5000, "Gone")
                        ),
                    new State("Gone", new Decay(0))
                    )
            )
            .Init("GC Boss Child", new State(new ChildFight(), new HeroicHealthScale(FungalBossShare)))
            .Init("GC Boss Child Body", new State(new HeroicHealthScale(FungalBossShare)))
            .Init("GC Boss Child Tail", new State(new HeroicHealthScale(FungalBossShare)));

        private const string FungalCavernDrill = "GC Drill";
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
