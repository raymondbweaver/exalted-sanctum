using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm.worlds;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static double Tps(double tilesPerSecond)
        {
            return (tilesPerSecond - 0.74) / 5.55;
        }

        private static readonly string[] LimonElements = { "Limon Element 1", "Limon Element 2", "Limon Element 3", "Limon Element 4" };

        private static IStateChildren[] OrderAllElements(string state)
        {
            return LimonElements.Select(e => (IStateChildren) new Order(30, e, state)).ToArray();
        }

        private static IStateChildren[] SwWith(IStateChildren[] list, params IStateChildren[] more)
        {
            return list.Concat(more).ToArray();
        }

        private static State LimonChange(string name, string colour, string formStyle, string[] floor, int floorDelay, string next,
            string elements)
        {
            var steps = new List<IStateChildren>();
            steps.Add(new ConditionalEffect(ConditionEffectIndex.Invulnerable));
            steps.AddRange(OrderAllElements(elements));
            int last = 2000 + floorDelay;
            for (int t = 0; t <= last; t += 200)
            {
                var at = new List<IStateChildren>();
                int frame = t / 200;
                if (frame <= 8) at.Add(new SetStyle("SetAlt" + (5 + frame)));
                else if (t == 1800) at.Add(new SetStyle(formStyle));
                int f = t - floorDelay;
                if (f == 200) at.Add(new ArenaFloor("Sprite Square White"));
                if (f == 800) at.Add(new ArenaFloor(colour));
                if (f == 1400) at.Add(new ArenaFloor("Sprite Square White"));
                if (t == last)
                {
                    at.Add(new ArenaFloor(floor));
                    at.Add(new TimedTransition(0, next));
                }
                else at.Add(new TimedTransition(200, name + " " + (t + 200)));
                steps.Add(new State(name + " " + t, at.ToArray()));
            }
            return new State(name, steps.ToArray());
        }

        private static State LimonElement(double sideA, double sideB, double diagonal, int darkBeam, int[] stars, int iceBeam, bool iceWall)
        {
            var border = new List<IStateChildren>();
            foreach (int at in new[] { 0, 400, 600, 1000, 1200, 1600, 1800 })
            {
                border.Add(new Shoot(0, projectileIndex: 0, fixedAngle: sideA, coolDown: 3000, coolDownOffset: at));
                border.Add(new Shoot(0, projectileIndex: 0, fixedAngle: sideB, coolDown: 3000, coolDownOffset: at));
            }
            var last = new List<IStateChildren>();
            foreach (int at in new[] { 0, 200 })
            {
                last.Add(new Shoot(0, projectileIndex: 0, fixedAngle: sideA, coolDown: 600, coolDownOffset: at));
                last.Add(new Shoot(0, projectileIndex: 0, fixedAngle: sideB, coolDown: 600, coolDownOffset: at));
            }
            foreach (int at in new[] { 0, 200, 400, 600, 800 })
                last.Add(new Shoot(0, projectileIndex: 1, fixedAngle: diagonal, coolDown: 3000, coolDownOffset: at));
            var ice = new List<IStateChildren>
            {
                new Shoot(0, projectileIndex: iceBeam, fixedAngle: sideA, coolDown: 200),
                new Shoot(0, projectileIndex: iceBeam, fixedAngle: sideB, coolDown: 200)
            };
            if (iceWall) ice.Add(new IceWall(2));
            return new State(
                new EntityNotExistsTransition("Limon the Sprite God", 40, "Gone"),
                new State("Idle"),
                new State("Base", border.ToArray()),
                new State("Darkness",
                    new Shoot(0, projectileIndex: darkBeam, fixedAngle: sideA, coolDown: 200),
                    new Shoot(0, projectileIndex: darkBeam, fixedAngle: sideB, coolDown: 200),
                    new State("Darkness Beams"),
                    new State("Darkness Stars",
                        new Shoot(0, 5, 15, stars[0], fixedAngle: diagonal, coolDown: 10000),
                        new Shoot(0, 6, 15, stars[1], fixedAngle: diagonal, coolDown: 10000, coolDownOffset: 200),
                        new Shoot(0, 5, 15, stars[2], fixedAngle: diagonal, coolDown: 10000, coolDownOffset: 400),
                        new TimedTransition(600, "Darkness Beams")
                        )
                    ),
                new State("Ice", ice.ToArray()),
                new State("Last", last.ToArray()),
                new State("Gone", new Decay(0))
                );
        }

        private static ILootDef[] SmallSpriteLoot(bool wand, params ILootDef[] tiered)
        {
            var list = new List<ILootDef> { new ItemLoot("Health Potion", 0.03), new ItemLoot("Magic Potion", 0.03) };
            list.AddRange(tiered);
            if (wand) list.Add(new ItemLoot("Sprite Wand", 0.002));
            return list.ToArray();
        }

        private static ILootDef GreaterSpriteLoot(params ILootDef[] tiered)
        {
            return new Threshold(0.05, tiered.Concat(new ILootDef[] { new ItemLoot("Sprite Wand", 0.01) }).ToArray());
        }

        private _ SpriteWorld = () => Behav()
            .Init("Native Fire Sprite",
                new State(
                    new Wander(Tps(5)),
                    new Shoot(8, 2, 7, 0, coolDown: 200)
                    ),
                SmallSpriteLoot(false, new TierLoot(5, ItemType.Weapon, 0.05))
            )
            .Init("Native Ice Sprite",
                new State(
                    new Prioritize(new Follow(Tps(2.25), 12, 1), new Wander(Tps(2.25))),
                    new Shoot(12, 1, projectileIndex: 0, coolDown: 1000)
                    ),
                SmallSpriteLoot(false, new TierLoot(2, ItemType.Ring, 0.04))
            )
            .Init("Native Magic Sprite",
                new State(
                    new Wander(Tps(7.5)),
                    new Shoot(14, 3, 7, 0, coolDown: 1000)
                    ),
                SmallSpriteLoot(true, new TierLoot(2, ItemType.Ability, 0.04))
            )
            .Init("Native Nature Sprite",
                new State(
                    new Prioritize(new Orbit(Tps(4), 3, 10), new Wander(Tps(2.3))),
                    new Shoot(10, 4, 10, 0, coolDown: 800)
                    ),
                SmallSpriteLoot(true, new TierLoot(5, ItemType.Armor, 0.04))
            )
            .Init("Native Darkness Sprite",
                new State(
                    new Wander(Tps(7.9)),
                    new Shoot(8, 5, 8, 0, coolDown: new Cooldown(1600, 400))
                    ),
                SmallSpriteLoot(false)
            )
            .Init("Native Craig",
                new State(new Wander(Tps(7)))
            )
            .Init("Native Greater Fire Sprite",
                new State(
                    new Prioritize(new StayBack(Tps(3.25), 4), new Wander(Tps(3.25))),
                    new ShootArc(0, 0, 180, 400, count: 5, gap: 9, radius: 8)
                    ),
                GreaterSpriteLoot(new TierLoot(6, ItemType.Weapon, 0.05))
            )
            .Init("Native Greater Ice Sprite",
                new State(
                    new Charge(Tps(8.5), 8, coolDown: 3200),
                    new Shoot(8, 10, 36, 0, coolDown: 3200)
                    ),
                GreaterSpriteLoot(new TierLoot(3, ItemType.Ring, 0.04))
            )
            .Init("Native Greater Magic Sprite",
                new State(
                    new Prioritize(new StayBack(Tps(2), 6), new Wander(Tps(2))),
                    new ShootRandomVolley(14, 0, new[] { 1, 2, 3 }, new[] { 0, 12.0, 10 }, new Cooldown(800, 200))
                    ),
                GreaterSpriteLoot(new TierLoot(3, ItemType.Ability, 0.04))
            )
            .Init("Native Greater Nature Sprite",
                new State(
                    new Prioritize(new Orbit(Tps(7.5), 4, 10), new Wander(Tps(3))),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 1000)
                    ),
                GreaterSpriteLoot(new TierLoot(6, ItemType.Armor, 0.04))
            )
            .Init("Native Greater Darkness Sprite",
                new State(
                    new Charge(Tps(19), 9, coolDown: 2800),
                    new Shoot(9, 5, 14, 0, coolDown: new Cooldown(2000, 600))
                    ),
                GreaterSpriteLoot()
            )
            .Init("Sprite Portal Generator",
                new State(
                    new State("Wait", new PlayerWithinTransition(12, "Open")),
                    new State("Open", new Transform("Sprite Portal Summon"))
                    )
            )
            .Init("Sprite Portal Summon",
                new State(new State("Summon", new TimedTransition(1600, "Next")), new State("Next", new Transform("Sprite Portal Active")))
            )
            .Init("Sprite Portal Active",
                new State(
                    new State("Spawn", new SpritePortalSpawn(), new TimedTransition(1600, "Next")),
                    new State("Next", new Transform("Sprite Portal Close"))
                    )
            )
            .Init("Sprite Portal Close",
                new State(new Decay(1000))
            )
            .Init("Limon the Sprite God",
                new State(
                    new LimonDeath(),
                    new State("Asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(12, "Wake")
                        ),
                    new State("Wake",
                        new Flash(0xFF0000, 0.25, 8),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new State("Wake 0", new TimedTransition(1000, "Wake 1")),
                        new State("Wake 1", SwWith(OrderAllElements("Base"), new TimedTransition(1000, "Bursts")))
                        ),
                    new State("Phase 1",
                        SwWith(OrderAllElements("Base"),
                            new HpLessTransition(0.8, "Pick form"),
                            new State("Bursts",
                                new Prioritize(new StayCloseToSpawn(Tps(2.5), 2), new Wander(Tps(2.5))),
                                new ShootFan(20, 1, 3, 120, 15, 5, 600),
                                new TimedTransition(6600, "Rings")
                                ),
                            new State("Rings",
                                new ConditionalEffect(ConditionEffectIndex.Paralyzed),
                                new Shoot(20, 18, 20, 0, fixedAngle: 270, coolDown: 10000, coolDownOffset: 400),
                                new Shoot(20, 18, 20, 0, fixedAngle: 270, coolDown: 10000, coolDownOffset: 2000),
                                new Shoot(20, 18, 20, 0, fixedAngle: 270, coolDown: 10000, coolDownOffset: 3400),
                                new State("Rings 1", new TimedTransition(4000, "Rings pick")),
                                new State("Rings pick", new RandomTransition(0, "Rings again", "Dashes")),
                                new State("Rings again",
                                    new ArenaSpot(0, true, new[] { -2.0, 1.2 }, new[] { 2.0, 1.2 }, new[] { -2.0, -1.2 }, new[] { 2.0, -1.2 }),
                                    new State("Rings again 0", new TimedTransition(200, "Rings again 1")),
                                    new State("Rings again 1",
                                        new Shoot(20, 18, 20, 0, fixedAngle: 270, coolDown: 10000, coolDownOffset: 400),
                                        new Shoot(20, 18, 20, 0, fixedAngle: 270, coolDown: 10000, coolDownOffset: 2000),
                                        new Shoot(20, 18, 20, 0, fixedAngle: 270, coolDown: 10000, coolDownOffset: 3400),
                                        new TimedTransition(4200, "Dashes")
                                        )
                                    )
                                ),
                            new State("Dashes",
                                new Prioritize(new Orbit(Tps(7), 3.5, 20), new Wander(Tps(2.5))),
                                new Shoot(20, 2, 10, 1, coolDown: 800),
                                new Shoot(20, 2, 180, 1, coolDown: 800),
                                new TimedTransition(6000, "Bursts")
                                )
                            )
                        ),
                    new State("Pick form", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new RandomTransition(0, "To Darkness", "To Ice")),
                    LimonChange("To Darkness", "Sprite Square Purple", "SetAlt1", SpriteWorldPrefabs.ArenaDarkness, 0, "Darkness", "Darkness"),
                    LimonChange("To Ice", "Sprite Square Blue", "SetAlt4", SpriteWorldPrefabs.ArenaIce, 0, "Ice", "Ice"),
                    new State("Darkness",
                        SwWith(OrderAllElements("Darkness"),
                            new OrderOneOf(30, LimonElements, "Darkness Stars", new Cooldown(2600, 200)),
                            new Shoot(20, 3, 40, 5, angleOffset: 180, coolDown: 400),
                            new HpLessTransition(0.4, "To Last"),
                            new State("Chase", new Follow(Tps(5), 20, 1), new TimedTransition(3400, "Stand")),
                            new State("Stand", new ConditionalEffect(ConditionEffectIndex.Paralyzed), new TimedTransition(3600, "Chase"))
                            )
                        ),
                    new State("Ice",
                        SwWith(OrderAllElements("Ice"),
                            new ShootArc(2, 267.5, 54.5, 400),
                            new HpLessTransition(0.4, "To Last"),
                            new State("Ice go", new ArenaSpot(Tps(5), false, new[] { -5.0, 4.0 }), new TimedTransition(2400, "Ice patrol")),
                            new State("Ice patrol", new BackAndForth(Tps(5), 10))
                            )
                        ),
                    LimonChange("To Last", "Sprite Square Black", "SetAlt14", SpriteWorldPrefabs.ArenaLast, 200, "Last", "Base"),
                    new State("Last",
                        SwWith(OrderAllElements("Last"),
                            new SetStyle(""),
                            new State("Last move",
                                new Shoot(20, 1, projectileIndex: 8, coolDown: 10000),
                                new ArenaSpot(Tps(6), false, true,
                                    new[] { 0.0, 4.0 }, new[] { 0.0, 8.0 }, new[] { 0.0, -4.0 }, new[] { 0.0, -8.0 },
                                    new[] { 4.0, 0.0 }, new[] { 8.0, 0.0 }, new[] { -4.0, 0.0 }, new[] { -8.0, 0.0 }),
                                new TimedTransition(1600, "Last fire")
                                ),
                            new State("Last fire",
                                new Wander(Tps(1.5)),
                                new Shoot(20, 8, 45, 3, coolDown: 10000),
                                new Shoot(20, 2, 5, 4, coolDown: 600),
                                new TimedTransition(4400, "Last move")
                                )
                            )
                        )
                    ),
                new ItemLoot("Potion of Dexterity", 1.0),
                new Threshold(0.01,
                    new ItemLoot("Potion of Defense", 0.1),
                    new TierLoot(5, ItemType.Armor, 0.3),
                    new TierLoot(7, ItemType.Weapon, 0.2),
                    new TierLoot(8, ItemType.Weapon, 0.1),
                    new TierLoot(3, ItemType.Ability, 0.15),
                    new TierLoot(4, ItemType.Ability, 0.08),
                    new TierLoot(6, ItemType.Armor, 0.15),
                    new TierLoot(3, ItemType.Ring, 0.1),
                    new TierLoot(5, ItemType.Ability, 0.01),
                    new ItemLoot("Sprite Wand", 0.05),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Staff of Extreme Prejudice", 0.01),
                    new ItemLoot("Cloak of the Planewalker", 0.01),
                    new ItemLoot("Mace of the Celestial Forest", 0.01),
                    new ItemLoot("Blueprint_171", 0.02),
                    new ItemLoot("Blueprint_74", 0.02),
                    new ItemLoot("Tarot Card Pack", 0.02),
                    new ItemLoot("Mini Limon Pet Stone", 0.002),
                    new ItemLoot("Sprite Star Pet Stone", 0.002)
                    )
            )
            .Init("Limon Element 1", LimonElement(90, 0, 45, 8, new[] { 2, 3, 4 }, 10, false))
            .Init("Limon Element 2", LimonElement(180, 90, 135, 8, new[] { 2, 3, 4 }, 10, false))
            .Init("Limon Element 3", LimonElement(0, 270, 315, 10, new[] { 4, 5, 6 }, 3, true))
            .Init("Limon Element 4", LimonElement(270, 180, 225, 9, new[] { 3, 4, 5 }, 2, false));
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
