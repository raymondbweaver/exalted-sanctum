using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static EncoreVolleys ArachnaRing(int id, int everyMs, int firstMs)
        {
            return new EncoreVolleys(new[] { new EncoreVolley(0, id, 12, 30, 270) }, firstMs: firstMs, loopMs: everyMs);
        }

        private static EncoreVolleys ArachnaAimed(int id, int count, double gap, int everyMs, int firstMs)
        {
            return new EncoreVolleys(new[] { new EncoreVolley(0, id, count, gap, null) }, firstMs: firstMs, loopMs: everyMs);
        }

        private static IStateChildren ArachnaStill()
        {
            return new Prioritize(new StayCloseToSpawn(0.3, 3, fromSpawn: true), new Wander(0.15));
        }

        private static IStateChildren ArachnaRoams()
        {
            return new Prioritize(new StayCloseToSpawn(0.95, 11, fromSpawn: true), new Follow(0.95, 14, 3), new Wander(0.5));
        }

        private static IStateChildren[] ArachnaSetA()
        {
            return new IStateChildren[]
            {
                ArachnaRing(6, 2000, 0),
                ArachnaAimed(7, 1, 0, 1600, 1000),
                ArachnaAimed(8, 1, 0, 3000, 2600),
                new ArachnaScatter(3, 5, 9, true, 2800, 2600),
                ArachnaRing(9, 3000, 2600)
            };
        }

        private static State ArachnaStars(string prefix)
        {
            return new State(prefix + "Stars",
                new State(prefix + "Wait", new TimedTransition(600, prefix + "Run")),
                new State(prefix + "Run", new ArachnaStarRun(), new TimedTransition(3200, prefix + "Spit")),
                new State(prefix + "Spit",
                    ArachnaRoams(),
                    ArachnaAimed(1, 1, 0, 1600, 200),
                    ArachnaAimed(1, 2, 45, 1600, 1000),
                    new EncoreVolleys(new[] { new EncoreVolley(0, 2, 1, 0, null), new EncoreVolley(200, 2, 1, 0, null), new EncoreVolley(200, 2, 1, 0, null) },
                        firstMs: 400, loop: false),
                    ArachnaRing(4, 1000, 1000),
                    new TimedTransition(4400, prefix + "Run")
                    )
                );
        }

        private static EncoreVolleys ArachnaSpin()
        {
            var v = new System.Collections.Generic.List<EncoreVolley>
            {
                new EncoreVolley(0, 6, 12, 30, 270), new EncoreVolley(1000, 6, 12, 30, 270), new EncoreVolley(1000, 6, 12, 30, 270)
            };
            for (int i = 0; i < 8; i++)
            {
                v.Add(new EncoreVolley(i == 0 ? 1000 : 400, 7, 3, 120, 310 - 20 * i));
                v.Add(new EncoreVolley(0, 4, 12, 30, 270));
            }
            return new EncoreVolleys(v.ToArray(), firstMs: 600, loopMs: 2800);
        }

        private static ILootDef[] ArachnaSacLoot(string potion)
        {
            return new ILootDef[]
            {
                new Threshold(0.0001,
                    new ItemLoot(potion, 0.5),
                    new ItemLoot("Health Potion", 0.25),
                    new ItemLoot("Magic Potion", 0.25),
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(10, ItemType.Armor, 0.1),
                    new TierLoot(11, ItemType.Weapon, 0.04),
                    new TierLoot(11, ItemType.Armor, 0.04),
                    new ItemLoot("Spider Silk Bow", 0.004),
                    new ItemLoot("Doku No Ken", 0.004),
                    new ItemLoot("Mace of the Depths", 0.004),
                    new ItemLoot("Silken Sigil", 0.004),
                    new ItemLoot("Wine Cellar Incantation", 0.002))
            };
        }

        private static ILootDef[] GlowingEggLoot()
        {
            return new ILootDef[]
            {
                new Threshold(0.001,
                    new ItemLoot("Healing Ichor", 0.1),
                    new ItemLoot("Potion of Wisdom", 0.02),
                    new ItemLoot("Potion of Speed", 0.02),
                    new ItemLoot("Potion of Vitality", 0.02),
                    new ItemLoot("Potion of Defense", 0.02),
                    new ItemLoot("Blueprint_283", 0.001),
                    new ItemLoot("Spider Silk Bow", 0.001),
                    new ItemLoot("Doku No Ken", 0.001),
                    new ItemLoot("Mace of the Depths", 0.001),
                    new ItemLoot("Silken Sigil", 0.001))
            };
        }

        private static ILootDef[] CrawlingSpiderLoot(double ichor)
        {
            return new ILootDef[]
            {
                new Threshold(0.001,
                    new ItemLoot("Healing Ichor", ichor),
                    new ItemLoot("Health Potion", 0.05),
                    new ItemLoot("Magic Potion", 0.05),
                    new TierLoot(9, ItemType.Weapon, 0.01),
                    new TierLoot(9, ItemType.Armor, 0.01))
            };
        }

        private _ CrawlingDepths = () => Behav()
            .Init(CrawlingDepthsBoss,
                new State(
                    new ArachnaDeath(),
                    new State("Sleep",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(12.4, "Wake")
                        ),
                    new State("Wake",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ArachnaSpokes(1400),
                        new TimedTransition(2800, "Eggs1")
                        ),
                    new State("Fight",
                        new ArachnaBuffs(),
                        new State("Eggs1", Kids(new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ArachnaSacs(true), new ArachnaMode(1),
                            ArachnaStill(), new ArachnaSacGone("Boss1")).Concat(ArachnaSetA()).ToArray()),
                        new State("Boss1", Kids(new ArachnaSacs(false), ArachnaStill(), new PhaseFloor(0.75), new HpLessTransition(0.75, "Eggs2")).Concat(ArachnaSetA()).ToArray()),
                        new State("Eggs2",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ArachnaSacs(true), new ArachnaMode(2), ArachnaRoams(),
                            new ArachnaJoin(new[] { "Crawling Goliath Spider", "Crawling Hunter Spider" }, new[] { 4800, 6000 },
                                new[] { 26.6, 21.7 }, new[] { 45.6, 53.3 }),
                            ArachnaRing(6, 2000, 1600),
                            new ArachnaScatter(7, 2, 180, false, 1600, 600),
                            ArachnaAimed(8, 1, 0, 3000, 2400),
                            new ArachnaScatter(3, 5, 9, false, 1600, 2400),
                            new EncoreVolleys(new[]
                            {
                                new EncoreVolley(0, 9, 12, 30, 270), new EncoreVolley(600, 9, 12, 30, 270), new EncoreVolley(600, 9, 12, 30, 270),
                                new EncoreVolley(600, 9, 12, 30, 270)
                            }, firstMs: 6400, loopMs: 6400),
                            new ArachnaSacGone("Boss2")
                            ),
                        new State("Boss2",
                            new ArachnaSacs(false), ArachnaRoams(),
                            ArachnaRing(0, 2000, 800),
                            new ArachnaScatter(1, 2, 180, false, 1600, 800),
                            ArachnaAimed(2, 1, 0, 3000, 2400),
                            new EncoreVolleys(new[] { new EncoreVolley(0, 4, 12, 30, 270) }, firstMs: 200, loop: false),
                            new PhaseFloor(0.5), new HpLessTransition(0.5, "Eggs3")
                            ),
                        new State("Eggs3",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ArachnaSacs(true), new ArachnaMode(3),
                            new ArachnaSacGone("Boss3"),
                            ArachnaStars("E3")
                            ),
                        new State("Boss3",
                            new ArachnaSacs(false),
                            new ArachnaJoin("Crawling Stalker Spider", 3400, 17.3, 64.8),
                            new PhaseFloor(0.25), new HpLessTransition(0.25, "Eggs4"),
                            ArachnaStars("B3")
                            ),
                        new State("Eggs4",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ArachnaSacs(true), new ArachnaMode(4), ArachnaRoams(),
                            new ArachnaJoin("Crawling Creeper Spider", 4800, 20.9, 62.0),
                            ArachnaSpin(),
                            new ArachnaSacGone("Boss4")
                            ),
                        new State("Boss4",
                            new ArachnaSacs(false), new ArachnaMode(5), ArachnaRoams(),
                            ArachnaRing(0, 2800, 800),
                            ArachnaAimed(1, 1, 0, 2200, 2000)
                            )
                        )
                    ),
                new Threshold(0.0001,
                    new ItemLoot("Greater Potion of Defense", 1),
                    new ItemLoot("Greater Potion of Wisdom", 1),
                    new ItemLoot("Potion of Mana", 0.5),
                    new ItemLoot("Potion of Life", 0.5),
                    new ItemLoot("Mark of the Son of Arachna", 1),
                    new ItemLoot("Spider Silk Bow", 0.01),
                    new ItemLoot("Doku No Ken", 0.01),
                    new ItemLoot("Mace of the Depths", 0.01),
                    new ItemLoot("Silken Sigil", 0.01),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(10, ItemType.Armor, 0.1),
                    new TierLoot(11, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ring, 0.05)
                    )
            )
            .Init("Green Son of Arachna Giant Egg Sac", ArachnaSac("Green Egg Summoner", "Crawling Green Spider", 2, 2), ArachnaSacLoot("Potion of Speed"))
            .Init("Red Son of Arachna Giant Egg Sac", ArachnaSac("Red Egg Summoner", "Crawling Red Spotted Spider", 2, 2), ArachnaSacLoot("Potion of Vitality"))
            .Init("Silver Son of Arachna Giant Egg Sac", ArachnaSac("Silver Egg Summoner", "Crawling Grey Spider", 3, 0), ArachnaSacLoot("Potion of Defense"))
            .Init("Blue Son of Arachna Giant Egg Sac", ArachnaSac("Blue Egg Summoner", "Crawling Spider Hatchling", 5, 1), ArachnaSacLoot("Potion of Wisdom"))
            .Init("Epic Arachna Web Spoke 1", new State(new ArachnaSpoke()))
            .Init("Epic Arachna Web Spoke 2", new State(new ArachnaSpoke()))
            .Init("Epic Arachna Web Spoke 3", new State(new ArachnaSpoke()))
            .Init("Epic Arachna Web Spoke 4", new State(new ArachnaSpoke()))
            .Init("Epic Arachna Web Spoke 5", new State(new ArachnaSpoke()))
            .Init("Epic Arachna Web Spoke 6", new State(new ArachnaSpoke()))
            .Init("Epic Arachna Web Spoke 7", new State(new ArachnaSpoke()))
            .Init("Epic Arachna Web Spoke 8", new State(new ArachnaSpoke()))
            .Init("Epic Arachna Web Spoke 9", new State(new ArachnaSpoke()))
            .Init("Crawling Depths Egg Sac", new State(new CrawlingEggBreak()))
            .Init("Glowing Egg", new State(new GlowingEggBreak()), GlowingEggLoot())
            .Init("Glowing Egg 2", new State(new GlowingEggBreak()), GlowingEggLoot())
            .Init("Glowing Egg 3", new State(new GlowingEggBreak()), GlowingEggLoot())
            .Init("Crawling Spider Hatchling",
                new State(new Prioritize(new Follow(0.37, 10, 4), new Wander(0.2)), new Shoot(9, 1, 0, 0, coolDown: 600)),
                CrawlingSpiderLoot(0.01))
            .Init("Crawling Green Spider",
                new State(new Prioritize(new Follow(0.59, 10, 4), new Wander(0.3)), new Shoot(9, 3, 9, 0, coolDown: 600)),
                CrawlingSpiderLoot(0.01))
            .Init("Crawling Grey Spider",
                new State(new Prioritize(new Follow(0.62, 10, 2), new Wander(0.3)), new Shoot(6, 2, 10, 0, coolDown: 600)),
                CrawlingSpiderLoot(0.01))
            .Init("Crawling Grey Spotted Spider",
                new State(new Prioritize(new Follow(0.41, 10, 4), new Wander(0.3)), new Shoot(10, 5, 72, 0, coolDown: 2400)),
                CrawlingSpiderLoot(0.01))
            .Init("Crawling Red Spotted Spider",
                new State(new Prioritize(new Follow(0.37, 11, 5), new Wander(0.3)),
                    new ArachnaScatter(2, 6, 60, false, 1800, 0), new ArachnaScatter(0, 6, 60, false, 1800, 600),
                    new ArachnaScatter(1, 6, 60, false, 1800, 1200)),
                CrawlingSpiderLoot(0.01))
            .Init("Crawling Hunter Spider",
                new State(new Prioritize(new Follow(0.6, 10, 2), new Wander(0.3)), new Shoot(5, 5, 30, 0, coolDown: 600)),
                CrawlingSpiderLoot(0.05))
            .Init("Crawling Weaver Spider",
                new State(new Prioritize(new Follow(0.32, 11, 4), new Wander(0.2)),
                    new Shoot(11, 4, 9, 0, coolDown: 600), new Shoot(11, 1, 0, 1, coolDown: 800, coolDownOffset: 300)),
                CrawlingSpiderLoot(0.05))
            .Init("Crawling Creeper Spider",
                new State(new Prioritize(new Follow(0.32, 10, 3), new Wander(0.2)),
                    new Shoot(7, 1, 0, 0, coolDown: 800), new Shoot(7, 1, 0, 1, coolDown: 800), new Shoot(7, 1, 0, 2, coolDown: 800)),
                CrawlingSpiderLoot(0.05))
            .Init("Crawling Goliath Spider",
                new State(new Prioritize(new Follow(2.0, 14, 1), new Wander(0.3)),
                    new Shoot(3, 2, 60, 0, coolDown: 1200), new Shoot(3, 2, 30, 1, coolDown: 1200), new Shoot(3, 1, 0, 2, coolDown: 1200)),
                CrawlingSpiderLoot(0.05))
            .Init("Crawling Stalker Spider",
                new State(new Prioritize(new Follow(0.26, 12, 2), new Wander(0.2)), new StalkerTrail(),
                    new Shoot(7, 2, 9, 0, coolDown: 1000), new Shoot(7, 2, 60, 1, coolDown: 800, coolDownOffset: 400)),
                CrawlingSpiderLoot(0.05))
            .Init("Crawling Skitter Spider", new State(new Wander(0.3)));

        internal const string CrawlingDepthsBoss = "Son of Arachna";

        private static State ArachnaSac(string summoner, string spider, int count, int more)
        {
            return more == 0
                ? new State(new SpawnOnDeath(summoner, 1), new SpawnOnDeath(spider, 1, count))
                : new State(new SpawnOnDeath(summoner, 1), new SpawnOnDeath(spider, 1, count), new SpawnOnDeath(spider, 0.5, more));
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
