using System;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static double NestTps(double tilesPerSecond)
        {
            return Math.Max(0, (tilesPerSecond - 0.74) / 5.55);
        }

        private const double SwarmRange = 0.4, LarvaRange = 0.5;

        private static ILootDef[] NestKillerLoot()
        {
            return new ILootDef[] { new ItemLoot("EH Royal Jelly", 0.01) };
        }

        private static ILootDef[] NestSoldierLoot()
        {
            return new ILootDef[]
            {
                new Threshold(0.01,
                    new ItemLoot("Potion of Dexterity", 0.1),
                    new ItemLoot("EH Royal Jelly", 0.05),
                    new ItemLoot("HuntressST0", 0.004),
                    new ItemLoot("HuntressST2", 0.004),
                    new ItemLoot("HuntressST3", 0.004),
                    new TierLoot(10, ItemType.Weapon, 0.05),
                    new TierLoot(10, ItemType.Armor, 0.05))
            };
        }

        private _ TheNest = () => Behav()
            .Init("EH King Bee",
                new State(
                    new KingBeeFight(),
                    new NestDeath(true),
                    new SpawnOnDeath("Realm Portal", 1.0)
                ),
                new Threshold(0.001,
                    new ItemLoot("Greater Potion of Life", 0.5),
                    new ItemLoot("Greater Potion of Dexterity", 0.5),
                    new ItemLoot("Amber Honeycomb x5", 1),
                    new ItemLoot("Sword Rune", 0.02),
                    new ItemLoot("EH Queen's Stinger Dagger", 0.01),
                    new ItemLoot("EH Hivemaster Helm", 0.01),
                    new ItemLoot("Hivemind Mace", 0.01),
                    new ItemLoot("Blueprint_107", 0.01),
                    new ItemLoot("Blueprint_126", 0.01),
                    new ItemLoot("Combcutter Kunai Blueprint", 0.01),
                    new ItemLoot("Swarmlord's Sigil Blueprint", 0.01),
                    new ItemLoot("Killer Bee Queen Pet Stone", 0.002),
                    new TierLoot(11, ItemType.Weapon, 0.1),
                    new TierLoot(12, ItemType.Weapon, 0.08),
                    new TierLoot(12, ItemType.Armor, 0.08),
                    new TierLoot(13, ItemType.Armor, 0.03),
                    new TierLoot(6, ItemType.Ability, 0.05),
                    new TierLoot(6, ItemType.Ring, 0.05))
            )
            .Init("EH Queen Blue Hive", new State(new QueenHive()))
            .Init("EH Queen Red Hive", new State(new QueenHive()))
            .Init("EH Queen Yellow Hive", new State(new QueenHive()))
            .Init("EH QBH Corpse", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                new Shoot(100, 15, 24, 0, fixedAngle: 90, coolDownOffset: 1200, coolDown: 600)))
            .Init("EH QRH Corpse", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                new Shoot(100, 15, 24, 0, fixedAngle: 90, coolDownOffset: 1200, coolDown: 600)))
            .Init("EH QYH Corpse", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                new Shoot(100, 15, 24, 0, fixedAngle: 90, coolDownOffset: 1200, coolDown: 600)))
            .Init("EH QLB Yellow", Beehemoth(), BeehemothLoot("Yellow"))
            .Init("EH QLB Red", Beehemoth(), BeehemothLoot("Red"))
            .Init("EH QLB Blue", Beehemoth(), BeehemothLoot("Blue"))

            .Init("EH Beekeeper",
                new State(
                    new BeekeeperFight(),
                    new HeroicHealthScale(0.5),
                    new NestDeath(false)
                ),
                new Threshold(0.001,
                    new ItemLoot("Potion of Life", 0.5),
                    new ItemLoot("Potion of Defense", 0.5),
                    new ItemLoot("Sword Rune", 0.02),
                    new ItemLoot("Beekeeper's Flamethrower", 0.01),
                    new ItemLoot("Hivemind Mace", 0.01),
                    new ItemLoot("EH Hivemaster Helm", 0.01),
                    new ItemLoot("Blueprint_231", 0.01),
                    new ItemLoot("Blueprint_77", 0.01),
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(11, ItemType.Weapon, 0.08),
                    new TierLoot(12, ItemType.Weapon, 0.05),
                    new TierLoot(10, ItemType.Armor, 0.1),
                    new TierLoot(11, ItemType.Armor, 0.08),
                    new TierLoot(12, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new TierLoot(6, ItemType.Ability, 0.03),
                    new TierLoot(5, ItemType.Ring, 0.05))
            )
            .Init("EH Beekeeper Flame", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                new Shoot(100, projectileIndex: 0, fixedAngle: 90, coolDown: 200), new Decay(10200)))
            .Init("EH Beekeeper Flame Short", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                new Shoot(100, projectileIndex: 0, fixedAngle: 90, coolDown: 200), new Decay(5200)))
            .Init("EH Beekeeper Flame H", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                new Shoot(100, projectileIndex: 0, fixedAngle: 90, coolDown: 200), new Decay(5200)))
            .Init("EH Secret Bullet Spawner", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                new Shoot(100, projectileIndex: 1, fixedAngle: 0, coolDown: 1400),
                new Shoot(100, projectileIndex: 1, fixedAngle: 180, coolDown: 1400), new Decay(7000)))
            .Init("EH SLBY", Experimental())
            .Init("EH SLBR", Experimental())
            .Init("EH SLBB", Experimental())
            .Init("EH Secret Fat Bees", SecretBee(), NestKillerLoot())
            .Init("EH Secret Red Fat Bees", SecretBee(), NestKillerLoot())
            .Init("EH Secret Blue Fat Bees", SecretBee(), NestKillerLoot())

            .Init("EH Small Bees",
                new State(
                    new Prioritize(new Follow(NestTps(7.4), acquireRange: 10, range: SwarmRange), new Wander(NestTps(3))), BeeHop(),
                    new Shoot(100, projectileIndex: 0, fixedAngle: 0, coolDown: 1000)))
            .Init("EH Fat Bees", KillerBee(1400), NestKillerLoot())
            .Init("EH Red Fat Bees", KillerBee(1200), NestKillerLoot())
            .Init("EH Blue Fat Bees", KillerBee(1200), NestKillerLoot())
            .Init("EH Queen Blue Bees",
                new State(
                    new Prioritize(new Follow(NestTps(6), acquireRange: 12, range: 1), new Wander(NestTps(3))),
                    new Shoot(10, 3, 90, 0, coolDown: 2500),
                    new State("angry", new TimedTransition(4800, "calm")),
                    new State("calm", new NestCalm("EH Blue Fat Bees"))))
            .Init("EH Queen Yellow Bees",
                new State(
                    new Prioritize(new Follow(NestTps(6), acquireRange: 12, range: 1), new Wander(NestTps(3))),
                    new Shoot(10, 3, 90, 0, coolDown: 2500),
                    new State("angry", new TimedTransition(2800, "calm")),
                    new State("calm", new NestCalm("EH Fat Bees"))))
            .Init("EH Blue Maggots", NestLarva())
            .Init("EH Red Maggots", NestLarva())
            .Init("EH Yellow Maggots", NestLarva())
            .Init("EH Maggot Egg1", Egg())
            .Init("EH Maggot Egg2", Egg())
            .Init("EH Maggot Egg3", Egg())
            .Init("EH Mini Hive",
                new State(
                    new NestMinionHealth(),
                    new SpawnOnDeath("EH Fake Hive", 1.0),
                    new NestHiveLitter.OnDeath(),
                    new Grenade(2, 50, range: 12, coolDown: 4000, flightMs: 1600, effect: ConditionEffectIndex.ArmorBroken, effectMs: 3000),
                    new State("calm",
                        new NestHiveLitter(2, 1, false),
                        new Shoot(18, 1, projectileIndex: 1, coolDown: 2000),
                        new Shoot(18, 9, 22.5, 0, coolDown: 10000, coolDownOffset: 5200),
                        new HpLessTransition(0.66, "angry")),
                    new State("angry",
                        new NestHiveLitter(3, 2, true),
                        new State("swarm",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(1500, "armored")),
                        new State("armored",
                            new ConditionalEffect(ConditionEffectIndex.Armored, true),
                            new Shoot(18, 3, 9, 1, coolDown: 2000),
                            new Shoot(18, 18, 22.5, 0, coolDown: 2000),
                            new HpLessTransition(0.20, "furious"))),
                    new State("furious",
                        new NestHiveLitter(3, 2, true),
                        new SoldierBee.CallSoldiers(),
                        new State("swarm2",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(1500, "spiral")),
                        new State("spiral",
                            new ConditionalEffect(ConditionEffectIndex.Armored, true),
                            new ConditionalEffect(ConditionEffectIndex.StunImmune, true),
                            new Shoot(18, 5, 9, 1, coolDown: 2000),
                            new Shoot(18, 18, 22.5, 0, coolDown: 2000),
                            new Shoot(18, 10, 36, 2, coolDown: 400)))
                ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Defense", 0.1),
                    new ItemLoot("EH Royal Jelly", 0.05),
                    new ItemLoot("HuntressST1", 0.004),
                    new ItemLoot("HuntressST2", 0.004),
                    new ItemLoot("HuntressST3", 0.004))
            )
            .Init("EH Large Yellow Bee", new State(new SoldierBee('Y'), new NestMinionHealth()), NestSoldierLoot())
            .Init("EH Large Red Bee", new State(new SoldierBee('R'), new NestMinionHealth()), NestSoldierLoot())
            .Init("EH Large Blue Bee", new State(new SoldierBee('B'), new NestMinionHealth()), NestSoldierLoot())
            .AddLoot("Corrupted Bramblethorn", new PortalDrop("The Epic Hive Portal", 1));

        private static NestScatter BeeHop() { return new NestScatter(200, 200, 6, 1000); }

        private static State KillerBee(int coolDown)
        {
            return new State(
                new Prioritize(new Follow(NestTps(6), acquireRange: 12, range: 1), new Wander(NestTps(3))), BeeHop(),
                new Shoot(9, projectileIndex: 0, coolDown: coolDown));
        }

        private static State SecretBee()
        {
            return new State(
                new Prioritize(new Follow(NestTps(6), acquireRange: 16, range: 1), new Wander(NestTps(3))),
                new Shoot(10, 2, 15, 0, coolDown: 1200));
        }

        private static State NestLarva()
        {
            return new State(
                new Prioritize(new Follow(NestTps(7.6), acquireRange: 10, range: LarvaRange), new Wander(NestTps(3))), new NestScatter(200, 500, 4, 1000),
                new Shoot(8, 5, 72, 0, fixedAngle: 216 + 144, coolDown: 600),
                new State("young",
                    new Shoot(8, 4, 90, 0, fixedAngle: 180 + 135, coolDown: 600, coolDownOffset: 800),
                    new TimedTransition(1600, "grown")),
                new State("grown"));
        }

        private static State Egg()
        {
            return new State(
                new TransformOnDeath("EH Blue Maggots", 1, 3),
                new TransformOnDeath("EH Red Maggots", 1, 3),
                new TransformOnDeath("EH Yellow Maggots", 1, 3),
                new State("whole", new HpLessTransition(0.99999, "broken")),
                new State("broken", new Suicide()));
        }

        private static State Beehemoth()
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Armored, true),
                new NestSelfHeal(7500, 0.75, 0.5, 0.25),
                new State("hatching",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(3400, "fighting")),
                new State("fighting",
                    new Prioritize(new Orbit(NestTps(3.4), 4, 20, "EH King Bee"), new Wander(NestTps(2))),
                    new Shoot(14, 2, 15, 0, coolDown: 2200),
                    new Shoot(14, 3, 10, 1, coolDown: 2000, coolDownOffset: 1000)));
        }

        private static ILootDef[] BeehemothLoot(string color)
        {
            return new ILootDef[] { new Threshold(0.01, new ItemLoot("Potion of Dexterity", 0.15)) };
        }

        private static State Experimental()
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                new ConditionalEffect(ConditionEffectIndex.Armored, true),
                new Orbit(NestTps(4), 3, 20, "EH Beekeeper"),
                new ShootTurning(16, 3, 120, 0, startAngle: 0, turn: -6, coolDown: 800),
                new ShootTurning(16, 3, 120, 0, startAngle: 60, turn: -6, coolDown: 800),
                new Shoot(16, 4, 90, 1, coolDown: 2000),
                new Shoot(16, 6, 60, 2, fixedAngle: 0, coolDown: 3000),
                new NestSlbbBombs());
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
