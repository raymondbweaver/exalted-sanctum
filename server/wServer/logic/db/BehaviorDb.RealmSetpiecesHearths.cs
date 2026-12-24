using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static readonly double[,] HearthsEggSpots =
        {
            { -4.82, 6.87 }, { -7.22, 5.51 }, { -0.15, 7.97 }, { -5.91, 2.06 }, { -4.39, 3.83 }, { -0.85, 3.99 }, { 0.01, 4.09 },
            { -2.28, 2.33 }, { 4.08, 8.56 }, { 3.61, 1.78 }, { 5.29, 8.38 }, { -1.83, -6.51 }, { -3.52, -7.16 }, { 2.29, -2.65 },
            { 10.38, 0.21 }
        };

        private static readonly double[,] HearthsSoulSpots =
        {
            { -8.74, 2.88 }, { -1.29, 3.72 }, { 0.60, 5.14 }, { -7.53, -2.50 }, { -0.93, 1.41 }, { 0.14, -0.11 }, { 4.67, 3.36 },
            { 5.41, 5.07 }
        };

        private static IEnumerable<IStateChildren> HearthsSpawnAll(string child, double[,] spots)
        {
            for (int i = 0; i < spots.GetLength(0); i++)
                yield return new SpawnAt(child, spots[i, 0], spots[i, 1]);
        }

        private static IEnumerable<IStateChildren> HearthsWorshippers()
        {
            for (int i = 0; i < 6; i++)
            {
                double a = i * Math.PI / 3;
                yield return new SpawnAt("Demonic Effigy Worshipper", 3.5 * Math.Cos(a), 3.5 * Math.Sin(a));
            }
        }

        private static State HearthsState(string name, IEnumerable<IStateChildren> made, params IStateChildren[] rest)
        {
            var children = new List<IStateChildren>(made);
            children.AddRange(rest);
            return new State(name, children.ToArray());
        }

        private static State HearthsForge(string name, string weapon, string line, string next)
        {
            return new State(name,
                new Taunt(line),
                new SpawnAt(weapon, 0, 0),
                new EntityNotExistsTransition(weapon, 30, next)
                );
        }

        private _ RealmSetpiecesHearths = () => Behav()
            .Init("Pirate's Tavern Washed Captain",
                new State(
                    new State("Settle",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(1000, "Ashore")
                        ),
                    new State("Ashore",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Prioritize(new StayCloseToSpawn(0.32, 1), new Wander(0.1)),
                        new EntityNotExistsTransition("Pirate's Tavern Drunk Sailor", 20, "Mutiny")
                        ),
                    new State("Mutiny",
                        new Taunt("Those men were worthless on me ship anyway!"),
                        new State("Rally",
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new Shoot(13, 1, 0, 0, coolDown: 1006),
                            new TimedTransition(2000, "Cannons")
                            ),
                        new State("Cannons",
                            new Prioritize(new StayCloseToSpawn(0.32, 8), new StayBack(0.32, 7)),
                            new Shoot(13, 1, 0, 0, coolDown: 1006),
                            new PlayerWithinTransition(5, "Swords")
                            ),
                        new State("Swords",
                            new Prioritize(new StayCloseToSpawn(0.32, 8), new Follow(0.32, 8, 1)),
                            new Shoot(6, 3, 15, 1, coolDown: 602),
                            new NoPlayerWithinTransition(6, "Cannons")
                            )
                        )
                    )
            )
            .Init("Pirate's Tavern Bartender",
                new State(
                    new State("Settle", new TimedTransition(1000, "Serving")),
                    new State("Serving",
                        new EntitiesNotExistsTransition(25, "Closing", "Pirate's Tavern Washed Captain", "Pirate's Tavern Piano")),
                    new State("Closing", new TimedTransition(2000, "Quit")),
                    new State("Quit",
                        new Taunt("Hey, I just work here..."),
                        new TimedTransition(2000, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Pirate's Tavern Drunk Sailor",
                new State(
                    new Prioritize(
                        new StayCloseToSpawn(0.12, 4),
                        new Follow(0.12, 6, 1, duration: 3000, coolDown: 6000),
                        new Wander(0.12)
                        ),
                    new Shoot(8, 2, 9, 0, coolDown: 1007)
                    )
            )
            .Init("Pirate's Tavern Piano",
                new State(
                    new ShootTurning(15, 12, 30, 0, turn: 17, coolDown: 1815),
                    new State("Settle",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(1000, "Locked")
                        ),
                    new State("Locked",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new EntityNotExistsTransition("Pirate's Tavern Drunk Sailor", 20, "Open")
                        ),
                    new State("Open",
                        new Shoot(15, 1, 0, 1, coolDown: 1002),
                        new Shoot(15, 2, 12, 1, coolDown: 904, coolDownOffset: 450)
                        )
                    )
            )

            .Init("Eternal Tormentor",
                new State(
                    HearthsState("Idle", HearthsSpawnAll("Tortured Soul", HearthsSoulSpots),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Prioritize(new StayCloseToSpawn(0.35, 3), new Wander(0.35)),
                        new PlayerWithinTransition(6, "Waking")
                        ),
                    new State("Waking",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("Have you come to be broken?"),
                        new StayCloseToSpawn(0.35, 1),
                        new TimedTransition(2000, "Lashes")
                        ),
                    new State("Lashes",
                        new StayCloseToSpawn(0.35, 1),
                        new Shoot(30, 3, 120, 0, fixedAngle: 330, coolDown: 6050),
                        new Shoot(30, 3, 120, 1, fixedAngle: 330, coolDown: 6050),
                        new Shoot(30, 3, 120, 2, fixedAngle: 330, coolDown: 6050),
                        new Shoot(30, 3, 120, 3, fixedAngle: 330, coolDown: 6050),
                        new Shoot(9, 2, 9, 4, coolDown: 1210, coolDownOffset: 600),
                        new Shoot(9, 2, 9, 5, coolDown: 1210, coolDownOffset: 600),
                        new State("Sentence",
                            new Taunt("You are sentenced to 1000 lashes."),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new TimedTransition(2000, "Flogging")
                            ),
                        new State("Flogging",
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new HpLessTransition(0.55, "Despair")
                            )
                        ),
                    new State("Despair",
                        new Taunt("Be dragged into the pits of despair."),
                        new Order(25, "Tortured Soul", "Free"),
                        new Reproduce("Tortured Soul", 15, 8, coolDown: 1000, spawnRadius: 6),
                        new Shoot(10, 2, 9, 4, coolDown: 607),
                        new Shoot(10, 2, 9, 5, coolDown: 607),
                        new State("Rising",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "Hunting")
                            ),
                        new State("Hunting",
                            new Prioritize(new StayCloseToSpawn(0.35, 10), new Follow(0.35, 12, 1))
                            )
                        )
                    )
            )
            .Init("Tortured Soul",
                new State(
                    new State("Bound",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Prioritize(new StayCloseToSpawn(0.12, 3), new Wander(0.12)),
                        new Taunt(0.05, new Cooldown(10000, 0), "I don't deserve this...", "End me...", "It burnss...", "Bleargh..."),
                        new EntityNotExistsTransition("Eternal Tormentor", 25, "Fade")
                        ),
                    new State("Free",
                        new State("Loose",
                            new Prioritize(new StayCloseToSpawn(0.12, 3), new Wander(0.12)),
                            new HpLessTransition(2.0 / 2500, "Breaking"),
                            new EntityNotExistsTransition("Eternal Tormentor", 25, "Fade")
                            ),
                        new State("Breaking",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new Flash(0xFF0800, 0.2, 20),
                            new State("Red", new TimedTransition(400, "Redder")),
                            new State("Redder", new Flash(0xFF0800, 0.2, 3)),
                            new TimedTransition(800, "Burst")
                            ),
                        new State("Burst",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new Shoot(6.5, 3, 120, 0, defaultAngle: 0, coolDown: 10000),
                            new TimedTransition(200, "Spent")
                            ),
                        new State("Spent", new Suicide())
                        ),
                    new State("Fade",
                        new Flash(0xF28500, 0.75, 1),
                        new Taunt(0.36, "The nightmare is over.", "Sshh...", "Thank you."),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new ChangeSize(-8, 60),
                        new TimedTransition(1000, "Faded")
                        ),
                    new State("Faded", new Suicide())
                    )
            )

            .Init("Giant Critter Brood",
                new State(
                    new SpawnOnDeath("The Crawling Depths", 0.2),
                    HearthsState("Brooding", HearthsSpawnAll("Giant Critter Egg", HearthsEggSpots),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ConditionalTransition(new EntityCountLessThan("Giant Critter Egg", 15, 8), "Awake")
                        ),
                    new State("Awake",
                        new Shoot(15, 5, 20, 0, fixedAngle: 50, coolDown: 2822),
                        new Shoot(15, 5, 20, 0, fixedAngle: 230, coolDown: 2822),
                        new Shoot(15, 5, 20, 0, fixedAngle: 140, coolDown: 2822, coolDownOffset: 1411),
                        new Shoot(15, 5, 20, 0, fixedAngle: 320, coolDown: 2822, coolDownOffset: 1411),
                        new State("Swarm",
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new TossObject("Giant Critter Small Insect", 4, coolDown: 3200, randomToss: true),
                            new TossObject("Giant Critter Small Insect", 7, coolDown: 3200, coolDownOffset: 1600, randomToss: true),
                            new State("Hatched", new HpLessTransition(0.85, "Medium1")),
                            new State("Medium1",
                                new SpawnAt("Giant Critter Medium Insect", 0, 0),
                                new HpLessTransition(0.67, "Medium2")
                                ),
                            new State("Medium2",
                                new SpawnAt("Giant Critter Medium Insect", 0, 0),
                                new HpLessTransition(0.5, "Medium3")
                                )
                            ),
                        new State("Brood",
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new State("Medium3",
                                new SpawnAt("Giant Critter Medium Insect", 0, 0),
                                new HpLessTransition(0.35, "Medium4")
                                ),
                            new State("Medium4",
                                new SpawnAt("Giant Critter Medium Insect", 0, 0),
                                new HpLessTransition(0.3, "Giant")
                                )
                            ),
                        new State("Giant",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new SpawnAt("Giant Critter Large Insect", 0, 0),
                            new EntityNotExistsTransition("Giant Critter Large Insect", 30, "Open")
                            ),
                        new State("Open")
                        )
                    )
            )
            .Init("Giant Critter Egg",
                new State(
                    new State("Laid",
                        new EntityNotExistsTransition("Giant Critter Brood", 30, "Gone"),
                        new State("Dormant",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new PlayerWithinTransition(5, "Hatching")
                            ),
                        new State("Hatching",
                            new Spawn("Giant Critter Small Insect", 2, 0.5, coolDown: 1000),
                            new Reproduce("Giant Critter Small Insect", 3, 3, coolDown: 5000, spawnRadius: 0.2),
                            new SpawnOnDeath("Giant Critter Egg Cracked", 1),
                            new SpawnOnDeath("Giant Critter Small Insect", 1, 2)
                            )
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Giant Critter Egg Cracked",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new Decay(800)
                    )
            )
            .Init("Giant Critter Small Insect",
                new State(
                    new State("Crawling",
                        new Prioritize(new StayCloseToSpawn(0.05, 3), new Follow(0.05, 8, 1), new Wander(0.05)),
                        new Shoot(8, coolDown: 605),
                        new EntityNotExistsTransition("Giant Critter Brood", 30, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Giant Critter Medium Insect",
                new State(
                    new State("Alive",
                        new EntityNotExistsTransition("Giant Critter Brood", 30, "Gone"),
                        new State("Waking",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ConditionalEffect(ConditionEffectIndex.Stunned),
                            new TimedTransition(1200, "Shielded")
                            ),
                        new State("Shielded",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(1000, "Circling")
                            ),
                        new State("Circling",
                            new Orbit(0.5, 8, 20, "Giant Critter Brood"),
                            new Shoot(9, 4, 17, 0, coolDown: 1212)
                            )
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Giant Critter Large Insect",
                new State(
                    new State("Alive",
                        new EntityNotExistsTransition("Giant Critter Brood", 30, "Gone"),
                        new State("Waking",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ConditionalEffect(ConditionEffectIndex.Stunned),
                            new TimedTransition(2000, "Armed")
                            ),
                        new State("Armed",
                            new ShootTurning(20, 3, 120, 0, startAngle: 92, turn: 17, coolDown: 200),
                            new State("Shielded",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(1000, "Hunting")
                                ),
                            new State("Hunting",
                                new Prioritize(
                                    new StayCloseToSpawn(0.5, 10),
                                    new Follow(0.5, 10, 1),
                                    new Orbit(0.5, 8, 20, "Giant Critter Brood")
                                    ),
                                new Shoot(10, 5, 13, 1, coolDown: 1214),
                                new Shoot(10, 5, 13, 1, angleOffset: 180, coolDown: 1214)
                                )
                            )
                        ),
                    new State("Gone", new Suicide())
                    )
            )

            .Init("Infernal Ironsmith",
                new State(
                    new SpawnOnDeath("Infernal Abyss of Demons Portal", 0.2),
                    new State("Idle",
                        new StayCloseToSpawn(0.32, 3),
                        new PlayerWithinTransition(12, "Smithing")
                        ),
                    new State("Smithing",
                        new Orbit(0.32, 4.5, 15, "Infernal Ironsmith Anvil"),
                        new ShootTurning(12, 2, 180, 0, turn: 54, coolDown: 1224),
                        new State("Circling",
                            new Taunt("I shall forge magnificent weapons from the flames of these eternally burning lands."),
                            new Order(20, "Infernal Ironsmith Anvil", "Stars"),
                            new HpLessTransition(0.5, "Pick")
                            ),
                        new State("Forging",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Order(20, "Infernal Ironsmith Anvil", "Cold"),
                            new State("Pick", new RandomTransition(0, "Sword1", "Axe1", "Spear1")),
                            HearthsForge("Sword1", "Infernal Ironsmith Sword", "Behold! A fine sword to slice through your flesh.", "AfterSword"),
                            HearthsForge("Axe1", "Infernal Ironsmith Axe", "Behold! A mighty axe to cleave you in half.", "AfterAxe"),
                            HearthsForge("Spear1", "Infernal Ironsmith Spear", "Behold! An exquisite spear to impale your guts.", "AfterSpear"),
                            new State("AfterSword", new RandomTransition(0, "Axe2", "Spear2")),
                            new State("AfterAxe", new RandomTransition(0, "Sword2", "Spear2")),
                            new State("AfterSpear", new RandomTransition(0, "Sword2", "Axe2")),
                            HearthsForge("Sword2", "Infernal Ironsmith Sword", "Behold! A fine sword to slice through your flesh.", "Sullied"),
                            HearthsForge("Axe2", "Infernal Ironsmith Axe", "Behold! A mighty axe to cleave you in half.", "Sullied"),
                            HearthsForge("Spear2", "Infernal Ironsmith Spear", "Behold! An exquisite spear to impale your guts.", "Sullied")
                            )
                        ),
                    new State("Wrath",
                        new Prioritize(new StayCloseToSpawn(0.65, 8), new Charge(0.65, 12, coolDown: 2000), new Wander(0.32)),
                        new Shoot(12, 3, 18, 0, coolDown: 1221),
                        new Shoot(12, 2, 18, 0, coolDown: 2442, coolDownOffset: 610),
                        new State("Sullied",
                            new Taunt("You've sullied my craft. You shall pay with your life!"),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(3250, "Final")
                            ),
                        new State("Final", new Order(20, "Infernal Ironsmith Anvil", "Gone"))
                        )
                    )
            )
            .Init("Infernal Ironsmith Anvil",
                new State(
                    new State("Cold"),
                    new State("Stars",
                        new ShootTurning(12, 8, 45, 0, turn: 11, coolDown: 1000),
                        new EntityNotExistsTransition("Infernal Ironsmith", 30, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Infernal Ironsmith Sword",
                new State(
                    new State("Alive",
                        new EntityNotExistsTransition("Infernal Ironsmith", 30, "Gone"),
                        new Shoot(8, 8, 45, 1, fixedAngle: 0, coolDown: 3000, coolDownOffset: 1500),
                        new State("Lunge",
                            new Prioritize(new StayCloseToSpawn(1.2, 8), new Charge(1.2, 9, coolDown: 1500)),
                            new Shoot(9, 1, 0, 0, coolDown: 300),
                            new TimedTransition(1500, "Rest")
                            ),
                        new State("Rest",
                            new Prioritize(new StayCloseToSpawn(0.23, 8), new Wander(0.23)),
                            new TimedTransition(1500, "Lunge")
                            )
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Infernal Ironsmith Axe",
                new State(
                    new State("Alive",
                        new EntityNotExistsTransition("Infernal Ironsmith", 30, "Gone"),
                        new State("Spin",
                            new Prioritize(new StayCloseToSpawn(0.23, 8), new Wander(0.23)),
                            new Shoot(8, 3, 25, 0, coolDown: 813),
                            new Shoot(8, 3, 25, 0, angleOffset: 180, coolDown: 813),
                            new TimedTransition(2400, "Cleave")
                            ),
                        new State("Cleave",
                            new Prioritize(new StayCloseToSpawn(0.23, 8), new Follow(0.23, 10, 1)),
                            new Shoot(8, 5, 22.5, 0, fixedAngle: 90, coolDown: 1626),
                            new Shoot(8, 5, 22.5, 0, fixedAngle: 270, coolDown: 1626),
                            new Shoot(8, 5, 22.5, 0, fixedAngle: 0, coolDown: 1626, coolDownOffset: 813),
                            new Shoot(8, 5, 22.5, 0, fixedAngle: 180, coolDown: 1626, coolDownOffset: 813),
                            new TimedTransition(3200, "Spin")
                            )
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Infernal Ironsmith Spear",
                new State(
                    new State("Alive",
                        new EntityNotExistsTransition("Infernal Ironsmith", 30, "Gone"),
                        new State("Lunge",
                            new Prioritize(new StayCloseToSpawn(1.2, 8), new Charge(1.2, 10, coolDown: 1600)),
                            new Shoot(14, 2, 16, 0, coolDown: 1600, coolDownOffset: 200),
                            new Shoot(14, 2, 16, 0, coolDown: 1600, coolDownOffset: 400),
                            new Shoot(14, 2, 16, 0, coolDown: 1600, coolDownOffset: 600),
                            new TimedTransition(3200, "Circle")
                            ),
                        new State("Circle",
                            new Orbit(0.4, 4, 15, "Infernal Ironsmith Anvil"),
                            new Shoot(14, 2, 16, 0, coolDown: 1600, coolDownOffset: 200),
                            new Shoot(14, 2, 16, 0, angleOffset: 180, coolDown: 1600, coolDownOffset: 200),
                            new Shoot(14, 2, 16, 0, coolDown: 1600, coolDownOffset: 400),
                            new Shoot(14, 2, 16, 0, angleOffset: 180, coolDown: 1600, coolDownOffset: 400),
                            new TimedTransition(3200, "Lunge")
                            )
                        ),
                    new State("Gone", new Suicide())
                    )
            )

            .Init("Demonic Effigy",
                new State(
                    HearthsState("Rite", HearthsWorshippers(),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new ConditionalTransition(new EntityCountLessThan("Demonic Effigy Worshipper", 15, 6), "Wrath")
                        ),
                    new State("Wrath",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new ShootTurning(13, 3, 12, 0, startAngle: 0, turn: 15, coolDown: 1500),
                        new ShootTurning(13, 3, 12, 0, startAngle: 90, turn: 15, coolDown: 1500),
                        new ShootTurning(13, 3, 12, 0, startAngle: 180, turn: 15, coolDown: 1500),
                        new ShootTurning(13, 3, 12, 0, startAngle: 270, turn: 15, coolDown: 1500),
                        new ConditionalTransition(new EntityCountLessThan("Demonic Effigy Worshipper", 25, 1), "Spent")
                        ),
                    new State("Spent")
                    )
            )
            .Init("Demonic Effigy Worshipper",
                new State(
                    new State("Alive",
                        new EntityNotExistsTransition("Demonic Effigy", 25, "Gone"),
                        new State("Praying",
                            new SetStyle("Prayer"),
                            new ConditionalTransition(new EntityCountLessThan("Demonic Effigy Worshipper", 15, 6), "Roused")
                            ),
                        new State("Roused",
                            new SetStyle(""),
                            new Taunt("The channeling of energy has been interrupted...", "No!", "Cease your Blasphemy!",
                                "Have you come to defame our idol!?", "Protect the Effigy!"),
                            new Prioritize(new StayCloseToSpawn(0.1, 3), new Wander(0.1)),
                            new Shoot(5, 2, 10, 0, coolDown: 1000),
                            new ConditionalTransition(new EntityCountLessThan("Demonic Effigy Worshipper", 25, 2), "Last")
                            ),
                        new State("Last",
                            new Taunt("You shall pay!"),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ConditionalEffect(ConditionEffectIndex.Berserk),
                            new ConditionalEffect(ConditionEffectIndex.Damaging),
                            new Heal(0, "Self", coolDown: 100000),
                            new TimedTransition(1500, "Avenging")
                            ),
                        new State("Avenging",
                            new ConditionalEffect(ConditionEffectIndex.Berserk),
                            new ConditionalEffect(ConditionEffectIndex.Damaging),
                            new Orbit(0.3, 3.5, 15, "Demonic Effigy"),
                            new Shoot(12, 2, 10, 1, coolDown: 600)
                            )
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            ;
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
