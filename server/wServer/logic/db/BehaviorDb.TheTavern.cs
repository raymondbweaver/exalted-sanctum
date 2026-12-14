using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string TavernP1 = "Today's selection includes your death, and I'm afraid it's happy hour.",
            TavernP2 = "Didn't like those drinks huh? How about a new selection.",
            TavernP3 = "Still not satisfied? Try one from our top shelf!";

        private static TavernVolley TV(int afterMs, int id, int count, double gap, TavernAim aim, double angle = 0, double turn = 0, double jitter = 0)
        {
            return new TavernVolley(afterMs, id, count, gap, aim, angle, turn, jitter);
        }

        private static ILootDef TavernDrinks()
        {
            return new Threshold(0.01, new OneOfLoot(0.06, "Mad God Ale", "Oryx Stout", "Realm-wheat Hefeweizen"));
        }

        private _ TheTavern = () => Behav()
            .Init("Tavern Snake Idle", new State(new ConditionalEffect(ConditionEffectIndex.Invincible)))
            .Init("Tavern Pirate Idle", new State(new ConditionalEffect(ConditionEffectIndex.Invincible)))
            .Init("Tavern Skeleton Idle", new State(new ConditionalEffect(ConditionEffectIndex.Invincible)))
            .Init("Tavern Demon Brute Idle", new State(new ConditionalEffect(ConditionEffectIndex.Invincible)))
            .Init("Tavern Demon Mage Idle", new State(new ConditionalEffect(ConditionEffectIndex.Invincible)))
            .Init("Tavern Sprite Idle", new State(new ConditionalEffect(ConditionEffectIndex.Invincible)))
            .Init("Tavern Robot Idle", new State(new ConditionalEffect(ConditionEffectIndex.Invincible)))

            .Init("Tavern Snake Brawler",
                new State(
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new TavernDieAtOne(),
                    new State("enter",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TavernWalk(0, 0, 5),
                        new TavernAtTransition(0, 0, "arrive")
                        ),
                    new State("arrive",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(200, "telegraph")
                        ),
                    new State("telegraph",
                        new TavernInvulnerable(4200),
                        new TavernCrossThrow(8, 0xffffc600, 1.6f, true),
                        new TavernSpawn("Tavern Snake Orbiter", 1600, 0, 8, 0, 0, 8, -8, 0, 0, -8),
                        new TimedTransition(2400, "fight")
                        ),
                    new State("fight",
                        new TavernOrbitPlayer(3, 5.25, false),
                        new TavernVolleys(new[] { TV(0, 2, 1, 0, TavernAim.Player) }, loopMs: 400),
                        new TavernVolleys(new[]
                        {
                            TV(0, 0, 2, 15, TavernAim.Player), TV(600, 0, 4, 15, TavernAim.Player), TV(600, 0, 6, 15, TavernAim.Player),
                            TV(800, 1, 3, 45, TavernAim.Player), TV(0, 1, 2, 200, TavernAim.Player),
                            TV(1200, 1, 3, 45, TavernAim.Player), TV(0, 1, 2, 200, TavernAim.Player),
                            TV(1200, 1, 3, 45, TavernAim.Player), TV(0, 1, 2, 200, TavernAim.Player)
                        }, firstMs: 400, loopMs: 600)
                        )
                    ),
                TavernDrinks()
            )
            .Init("Tavern Snake Orbiter",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new State("land", new TimedTransition(800, "circle")),
                    new State("circle",
                        new TavernCircle(9.5, 5, false, 2.5),
                        new TavernVolleys(new[] { TV(0, 0, 1, 0, TavernAim.Centre) }, firstMs: 200, loopMs: 600)
                        )
                    )
            )

            .Init("Tavern Skeleton Brawler",
                new State(
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new TavernDieAtOne(),
                    new State("enter",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TavernWalk(0, 0, 5),
                        new TavernAtTransition(0, 0, "fight")
                        ),
                    new State("fight",
                        new TavernInvulnerable(4000),
                        new TavernChase(5, 2),
                        new TavernVolleys(new[] { TV(0, 0, 1, 0, TavernAim.Player), TV(0, 1, 1, 0, TavernAim.Player), TV(0, 2, 1, 0, TavernAim.Player) },
                            firstMs: 800, loopMs: 600),
                        new TavernVolleys(new[] { TV(0, 3, 7, 45, TavernAim.Player) }, firstMs: 1600, loopMs: 1000),
                        new TavernSpawn("Tavern Bone Spike 1s", 1400, 10000, -6, -6, -6, 6, -3, 0, 3, 0, 6, -6, 6, 6),
                        new TavernSpawn("Tavern Bone Spike 2s", 1400, 10000, -7, -4, -7, 4, 0, -3, 0, 3, 7, -4, 7, 4),
                        new TavernSpawn("Tavern Bone Spike 3s", 1400, 10000, -2, -2, -2, 2, 0, -8, 0, 8, 2, -2, 2, 2)
                        )
                    ),
                TavernDrinks()
            )
            .Init("Tavern Bone Spike 1s", new State(new ConditionalEffect(ConditionEffectIndex.Invincible), new TavernBoneSpike(0)))
            .Init("Tavern Bone Spike 2s", new State(new ConditionalEffect(ConditionEffectIndex.Invincible), new TavernBoneSpike(2000)))
            .Init("Tavern Bone Spike 3s", new State(new ConditionalEffect(ConditionEffectIndex.Invincible), new TavernBoneSpike(4000)))

            .Init("Tavern Sprite Brawler",
                new State(
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new TavernDieAtOne(),
                    new State("enter",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TavernWalk(0, 0, 5),
                        new TavernAtTransition(0, 0, "fight")
                        ),
                    new State("fight",
                        new TavernInvulnerable(4000),
                        new TavernVolleys(new[] { TV(0, 0, 10, 36, TavernAim.Fixed, 10, 10, 15) }, firstMs: 1000, loopMs: 400),
                        new TavernVolleys(new[]
                        {
                            TV(0, 1, 2, 180, TavernAim.Fixed, 210, 30), TV(0, 2, 2, 180, TavernAim.Fixed, 255, 30),
                            TV(0, 3, 2, 180, TavernAim.Fixed, 300, 30), TV(0, 4, 2, 180, TavernAim.Fixed, 345, 30)
                        }, firstMs: 2000, loopMs: 5000)
                        )
                    ),
                TavernDrinks()
            )

            .Init("Tavern Pirate Brawler",
                new State(
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new TavernDieAtOne(),
                    new State("enter",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TavernWalk(0, 0, 5),
                        new TavernAtTransition(0, 0, "fight")
                        ),
                    new State("fight",
                        new TavernInvulnerable(4000),
                        new TavernSpawn("Tavern Pirate Cook", 0, 0, -0.4, -0.2, 0.1, -0.1),
                        new TavernSpawn("Tavern Pirate Sharpshooter", 0, 0, 0, 0, 0.05, -0.05),
                        new TavernVolleys(new[]
                        {
                            TV(0, 1, 4, 90, TavernAim.Player), TV(400, 1, 6, 60, TavernAim.Player), TV(400, 1, 8, 45, TavernAim.Player),
                            TV(400, 1, 10, 36, TavernAim.Player), TV(400, 1, 12, 30, TavernAim.Player)
                        }, firstMs: 2200, loopMs: 400)
                        )
                    ),
                TavernDrinks(),
                new Threshold(0.01, new ItemLoot("Pirate Rum", 0.06))
            )
            .Init("Tavern Pirate Cook",
                new State(
                    new TavernChase(4, 1),
                    new TavernVolleys(new[] { TV(0, 0, 1, 0, TavernAim.Player) }, firstMs: 1000, loopMs: 1000)
                    )
            )
            .Init("Tavern Pirate Sharpshooter",
                new State(
                    new TavernCircle(5, 3, false, 2.5),
                    new TavernVolleys(new[] { TV(0, 0, 1, 0, TavernAim.Player) }, firstMs: 1000, loopMs: 1000)
                    )
            )

            .Init("Tavern Demon Brawler Brute",
                new State(
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new TavernDieAtOne(),
                    new State("enter",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TavernWalk(3, 0, 5),
                        new TimedTransition(3000, "orbit")
                        ),
                    new State("orbit",
                        new TavernInvulnerable(4000),
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new TavernCircle(3, 6, false, 6),
                        new TavernVolleys(new[] { TV(0, 0, 4, 60, TavernAim.Polar, -90) }, firstMs: 800, loopMs: 600),
                        new TimedTransition(3600, "chase")
                        ),
                    new State("chase",
                        new TavernChase(5, 2),
                        new TavernVolleys(new[] { TV(0, 1, 5, 40, TavernAim.Player), TV(400, 1, 4, 40, TavernAim.Player) }, firstMs: 800, loopMs: 400),
                        new TavernVolleys(new[] { TV(0, 2, 4, 90, TavernAim.PlayerFirst, 90, 45) }, firstMs: 1200, loopMs: 1000)
                        )
                    ),
                TavernDrinks()
            )
            .Init("Tavern Demon Brawler Mage",
                new State(
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new TavernDieAtOne(),
                    new State("enter",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TavernWalk(-3, 0, 5),
                        new TimedTransition(3200, "orbit")
                        ),
                    new State("orbit",
                        new TavernInvulnerable(4000),
                        new TavernCircle(9.5, 6, true, 3),
                        new TavernVolleys(new[] { TV(0, 0, 6, 45, TavernAim.Centre), TV(800, 0, 5, 45, TavernAim.Centre) }, firstMs: 800, loopMs: 800),
                        new TavernPartnerGoneTransition("Tavern Demon Brawler Brute", "grief")
                        ),
                    new State("grief",
                        new TimedTransition(200, "rage")
                        ),
                    new State("rage",
                        new TavernMageBomb(800, 2600),
                        new TavernVolleys(new[] { TV(0, 1, 6, 72, TavernAim.Fixed, 252, 18) }, firstMs: 1200, loopMs: 400),
                        new TavernVolleys(new[] { TV(0, 0, 6, 60, TavernAim.Player) }, firstMs: 1600, loopMs: 800),
                        new State("lunge",
                            new TavernInvulnerable(1000),
                            new TavernInward(4, 4),
                            new TimedTransition(1000, "follow")
                            ),
                        new State("follow",
                            new TavernChase(3, 0.5)
                            )
                        )
                    ),
                TavernDrinks()
            )

            .Init("Tavern Robot Brawler",
                new State(
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new TavernDieAtOne(),
                    new State("enter",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TavernWalk(0, 0, 5),
                        new TavernAtTransition(0, 0, "fight")
                        ),
                    new State("fight",
                        new TavernInvulnerable(4000),
                        new TavernSpawn("Tavern Lightning Spike", 0, 0, 0, 0),
                        new TavernChase(5, 2),
                        new TavernVolleys(new[] { TV(0, 1, 3, 15, TavernAim.Player) }, firstMs: 1000, loopMs: 600),
                        new TavernVolleys(new[] { TV(0, 0, 1, 0, TavernAim.Player) }, firstMs: 1000, loopMs: 200)
                        )
                    ),
                TavernDrinks()
            )
            .Init("Tavern Lightning Spike",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new TavernVolleys(new[] { TV(0, 0, 8, 45, TavernAim.Fixed, 0, 22.5) }, firstMs: 1000, loopMs: 1000),
                    new TavernVolleys(new[] { TV(0, 1, 4, 90, TavernAim.Fixed, 45) }, firstMs: 2000, loopMs: 2000)
                    )
            )

            .Init("Tavern Barkeep Boss",
                new State(
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new TavernDieAtOne(),
                    new TavernBossDeath(),
                    new State("land",
                        new TavernInvulnerable(6000),
                        new TimedTransition(3000, "welcome")
                        ),
                    new State("welcome",
                        new TavernSay(TavernP1),
                        new TavernCrossThrow(8, 0xffffc600, 0.8f, false),
                        new TavernSpawn("Tavern Beer Barrel E", 800, 0, 8, 0),
                        new TavernSpawn("Tavern Beer Barrel W", 800, 0, -8, 0),
                        new TavernSpawn("Tavern Beer Barrel S", 800, 0, 0, 8),
                        new TavernSpawn("Tavern Beer Barrel N", 800, 0, 0, -8),
                        new TimedTransition(1400, "lap")
                        ),
                    new State("lap",
                        new TavernCircle(6.5, 5, false, 5),
                        new TavernVolleys(new[] { TV(0, 0, 4, 25, TavernAim.Player), TV(400, 0, 3, 25, TavernAim.Player) }, loopMs: 400),
                        new TavernVolleys(new[] { TV(0, 2, 4, 90, TavernAim.Centre, 135, 45), TV(1200, 2, 4, 90, TavernAim.Centre, 135, 45) },
                            firstMs: 400, loopMs: 1200),
                        new HpLessTransition(0.70, "selection")
                        ),
                    new State("selection",
                        new TavernSay(TavernP2),
                        new TavernInvulnerable(5000),
                        new TavernVolleys(new[]
                        {
                            TV(0, 1, 4, 90, TavernAim.Fixed, 315, 45), TV(400, 1, 8, 45, TavernAim.Fixed, 292.5, 22.5),
                            TV(400, 1, 6, 60, TavernAim.Fixed, 285, 15), TV(400, 1, 10, 36, TavernAim.Fixed, 288, 18)
                        }, firstMs: 2400, loopMs: 400),
                        new TavernBossBombs(2400),
                        new HpLessTransition(0.35, "topshelf"),
                        new State("pause", new TimedTransition(200, "walk")),
                        new State("walk", new TavernWalk(0, 0, 4))
                        ),
                    new State("topshelf",
                        new TavernSay(TavernP3),
                        new TavernInvulnerable(5000),
                        new TavernThrowPicture(0x4526, 1.4f),
                        new TavernSpawn("Tavern Beer Barrel C", 1400, 0, 0, 0),
                        new TavernVolleys(new[] { TV(0, 4, 2, 30, TavernAim.Player), TV(400, 5, 4, 25, TavernAim.Player) }, firstMs: 2800, loopMs: 400),
                        new TavernVolleys(new[] { TV(0, 4, 6, 60, TavernAim.Player), TV(1000, 5, 6, 60, TavernAim.Player) }, firstMs: 3400, loopMs: 1000),
                        new TavernDash()
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Mark of the Barkeep", 1),
                    new ItemLoot("Potion of Vitality", 1),
                    new ItemLoot("Potion of Mana", 1),
                    new ItemLoot("Greater Potion of Vitality", 0.5),
                    new OneOfLoot(0.06, "Mad God Ale", "Oryx Stout", "Realm-wheat Hefeweizen"),
                    new TierLoot(11, ItemType.Weapon, 0.12),
                    new TierLoot(12, ItemType.Weapon, 0.06),
                    new TierLoot(5, ItemType.Ability, 0.12),
                    new TierLoot(6, ItemType.Ability, 0.06),
                    new TierLoot(11, ItemType.Armor, 0.12),
                    new TierLoot(12, ItemType.Armor, 0.06),
                    new TierLoot(5, ItemType.Ring, 0.12),
                    new TierLoot(6, ItemType.Ring, 0.06),
                    new ItemLoot("The Right Hook", 0.01),
                    new ItemLoot("Tipsy Topper", 0.01),
                    new ItemLoot("Double Vision Darts", 0.01),
                    new ItemLoot("Cask Corslet", 0.01),
                    new ItemLoot("Brewer's Bangle", 0.01),
                    new ItemLoot("Blueprint_268", 0.005),
                    new ItemLoot("Blueprint_265", 0.005),
                    new ItemLoot("Blueprint_266", 0.005),
                    new ItemLoot("Blueprint_267", 0.005),
                    new ItemLoot("Blueprint_269", 0.005)
                    )
            )
            .Init("Tavern Beer Barrel N", new State(new ConditionalEffect(ConditionEffectIndex.Invincible), new TavernBarrel(2000, 9000)))
            .Init("Tavern Beer Barrel S", new State(new ConditionalEffect(ConditionEffectIndex.Invincible), new TavernBarrel(4000, 9000)))
            .Init("Tavern Beer Barrel E", new State(new ConditionalEffect(ConditionEffectIndex.Invincible), new TavernBarrel(6000, 9000)))
            .Init("Tavern Beer Barrel W", new State(new ConditionalEffect(ConditionEffectIndex.Invincible), new TavernBarrel(8000, 9000)))
            .Init("Tavern Beer Barrel C", new State(new ConditionalEffect(ConditionEffectIndex.Invincible), new TavernBarrel(2000, 4200)));
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
