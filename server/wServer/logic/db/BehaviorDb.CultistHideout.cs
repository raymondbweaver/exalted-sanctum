using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static double CultSpeed(double tilesPerSecond) { return (tilesPerSecond - 0.74) / 5.55; }

        private _ CultistHideout = () => Behav()
            .Init("LH Cult Controller",
                new State(
                    new CultFight()
                    )
            )
            .Init("LH Malus",
                new State(
                    new HeroicHealthScale(BossShare),
                    new CultistBoss(Cult.Circle8, 50)
                    )
            )
            .Init("LH Argus",
                new State(
                    new HeroicHealthScale(BossShare),
                    new CultistBoss(Cult.Cross, 40, "You will be our next offering!", "Your fate was sealed the moment you entered these halls!",
                        "Deplorable marauders!")
                    )
            )
            .Init("LH Gaius",
                new State(
                    new HeroicHealthScale(BossShare),
                    new CultistBoss(Cult.Pentagon, 72, "Fools, you cannot comprehend what you now face!", "Leave this infernal place!",
                        "You barely possess a fragment of the power granted to us!")
                    )
            )
            .Init("LH Basaran",
                new State(
                    new HeroicHealthScale(BossShare),
                    new CultistBoss(Cult.Triangle, 30, "Hide if you wish, but it will do you no good.", "You will pay for disrupting our ceremony!",
                        "These wretched catacombs will be your last sight!")
                    )
            )
            .Init("LH Dirge",
                new State(
                    new HeroicHealthScale(BossShare),
                    new CultistBoss(Cult.Square, 60, "Your bones will be charred!", "You will not stand in the way of destiny!",
                        "An unfathomable evil is being kept at bay!")
                    )
            )
            .Init("LH Molek",
                new State(
                    new HeroicHealthScale(BossShare),
                    new MolekFight()
                    )
            )
            .Init("LH Molek Flame",
                new State(
                    new Shoot(0.5, 1, projectileIndex: 0, fixedAngle: 90, coolDown: 200),
                    new Shoot(8, 1, projectileIndex: 1, coolDown: 400)
                    )
            )
            .Init("LH Balaam",
                new State(
                    new HeroicHealthScale(BossShare),
                    new Prioritize(
                        new StayCloseToSpawn(CultSpeed(2.0), 2),
                        new Wander(CultSpeed(2.0))
                        ),
                    new BalaamOpening(),
                    new SpawnOnDeath("LH Balaam 1", 1.0),
                    new SpawnOnDeath("LH Balaam 2", 1.0),
                    new SpawnOnDeath("LH Balaam 3", 1.0)
                    )
            )
            .Init("LH Balaam 1",
                new State(
                    new HeroicHealthScale(BossShare),
                    new WingedRing()
                    )
            )
            .Init("LH Balaam 2",
                new State(
                    new HeroicHealthScale(BossShare),
                    new Follow(CultSpeed(3.0), 30, 0),
                    new Shoot(30, 5, 28, projectileIndex: 0, coolDown: 800, coolDownOffset: 800)
                    )
            )
            .Init("LH Balaam 3",
                new State(
                    new HeroicHealthScale(BossShare),
                    new SideStep(),
                    new Shoot(30, 3, 144, projectileIndex: 0, coolDown: 1400, coolDownOffset: 800)
                    )
            )
            .Init("LH Malus 2",
                new State(
                    new HeroicHealthScale(BossShare),
                    new MalusFinal(),
                    new SpawnOnDeath("Realm Portal", 1.0)
                    ),
                new GuaranteedLoot(1, 0.01, 0, new ItemLoot("Vial of Pure Darkness", 1.0)),
                new Threshold(0.01,
                    new ItemLoot("Potion of Life", 1.0),
                    new ItemLoot("Potion of Mana", 1.0),
                    new ItemLoot("Potion of Speed", 0.5),
                    new TierLoot(11, ItemType.Weapon, 0.1),
                    new TierLoot(12, ItemType.Weapon, 0.05),
                    new TierLoot(6, ItemType.Ability, 0.05),
                    new TierLoot(11, ItemType.Armor, 0.1),
                    new TierLoot(12, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ring, 0.1),
                    new TierLoot(6, ItemType.Ring, 0.05),
                    new ItemLoot("Helmet Rune", 0.05),
                    new ItemLoot("Blueprint_233", 0.01),
                    new ItemLoot("Blueprint_123", 0.01),
                    new ItemLoot("Blueprint_83", 0.01),
                    new ItemLoot("Blueprint_105", 0.01),
                    new ItemLoot("Blueprint_124", 0.01),
                    new ItemLoot("Burial Blades", 0.005),
                    new ItemLoot("Staff of Unholy Sacrifice", 0.005),
                    new ItemLoot("Skull of Corrupted Souls", 0.005),
                    new ItemLoot("Ritual Robe", 0.005),
                    new ItemLoot("Bloodshed Ring", 0.005),
                    new ItemLoot("Mini Malus Sorcerer Skin", 0.002)
                    )
            )

            .Init("LH Red Cultist",
                new State(
                    new HeroicHealthScale(MinionShare),
                    new State("asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new CultistWake("awake")
                        ),
                    new State("awake",
                        new Prioritize(
                            new Follow(CultSpeed(3.5), 11, 1),
                            new Wander(CultSpeed(2.5))
                            ),
                        new Shoot(11, 8, 20, projectileIndex: 0, coolDown: 5400),
                        new Shoot(11, 5, 12, projectileIndex: 2, coolDown: 5400, coolDownOffset: 1800),
                        new Shoot(11, 12, 12, projectileIndex: 1, coolDown: 5400, coolDownOffset: 3600)
                        )
                    )
            )
            .Init("LH Blue Cultist",
                new State(
                    new HeroicHealthScale(MinionShare),
                    new State("asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new CultistWake("awake")
                        ),
                    new State("awake",
                        new Prioritize(
                            new Follow(CultSpeed(3.5), 11, 1),
                            new Wander(CultSpeed(2.5))
                            ),
                        new Shoot(10, 1, projectileIndex: 0, coolDown: 250)
                        )
                    )
            )
            .Init("LH Yellow Cultist",
                new State(
                    new HeroicHealthScale(MinionShare),
                    new State("asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new CultistWake("awake")
                        ),
                    new State("awake",
                        new Wander(CultSpeed(2.5)),
                        new Shoot(10, 3, 25, projectileIndex: 0, coolDown: 1200)
                        )
                    )
            )
            .Init("LH White Cultist",
                new State(
                    new HeroicHealthScale(MinionShare),
                    new State("asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new CultistWake("awake")
                        ),
                    new State("awake",
                        new Prioritize(
                            new Follow(CultSpeed(2.5), 11, 4),
                            new Wander(CultSpeed(2.0))
                            ),
                        new SwingingCross()
                        )
                    )
            )
            .Init("LH Purple Cultist",
                new State(
                    new HeroicHealthScale(MinionShare),
                    new State("asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new CultistWake("awake")
                        ),
                    new State("awake",
                        new Follow(CultSpeed(3.0), 11, 3),
                        new Shoot(13, 8, 45, projectileIndex: 0, fixedAngle: 180 + 45 * 3.5, coolDown: 1400)
                        )
                    )
            )
            .Init("LH Black Cultist",
                new State(
                    new HeroicHealthScale(MinionShare),
                    new Prioritize(
                        new Follow(CultSpeed(3.0), 4, 1),
                        new Wander(CultSpeed(2.25))
                        ),
                    new Shoot(30, 12, 30, projectileIndex: 0, fixedAngle: 180 + 30 * 5.5, coolDown: 3000),
                    new DemonKeeper()
                    )
            )
            .Init("LH Green Cultist",
                new State(
                    new HeroicHealthScale(MinionShare),
                    new State("asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new CultistWake("awake")
                        ),
                    new State("awake",
                        new Follow(CultSpeed(6.0), 11, 0),
                        new Shoot(7.5, 4, 20, projectileIndex: 0, coolDown: 200)
                        )
                    )
            )
            .Init("LH Fire Demon",
                new State(
                    new HeroicHealthScale(MinionShare),
                    new Prioritize(
                        new StayBack(CultSpeed(4.0), 6),
                        new Follow(CultSpeed(4.0), 15, 7)
                        ),
                    new Shoot(20, 4, 90, projectileIndex: 0, fixedAngle: 225 + 135, coolDown: 2610),
                    new Shoot(20, 4, 90, projectileIndex: 0, fixedAngle: 225 + 135, coolDown: 2610, coolDownOffset: 200),
                    new Shoot(20, 4, 90, projectileIndex: 0, fixedAngle: 225 + 135, coolDown: 2610, coolDownOffset: 400),
                    new Shoot(20, 4, 90, projectileIndex: 0, fixedAngle: 270 + 135, coolDown: 2610, coolDownOffset: 400),
                    new Shoot(20, 4, 90, projectileIndex: 0, fixedAngle: 270 + 135, coolDown: 2610, coolDownOffset: 600),
                    new Shoot(20, 4, 90, projectileIndex: 0, fixedAngle: 270 + 135, coolDown: 2610, coolDownOffset: 800),
                    new Shoot(9, 1, projectileIndex: 1, coolDown: 600)
                    )
            )
            .Init("LH Ice Demon",
                new State(
                    new HeroicHealthScale(MinionShare),
                    new Prioritize(
                        new Orbit(CultSpeed(5.0), 1.5, 2),
                        new Follow(CultSpeed(5.0), 15, 1.5)
                        ),
                    new Shoot(6, 3, 15, projectileIndex: 0, coolDown: 1200)
                    )
            )
            .Init("LH Lightning Demon",
                new State(
                    new HeroicHealthScale(MinionShare),
                    new Prioritize(
                        new Charge(CultSpeed(6.5), 15),
                        new Wander(CultSpeed(5.0))
                        ),
                    new Shoot(8, 6, 15, projectileIndex: 0, coolDown: 1200)
                    )
            );
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
