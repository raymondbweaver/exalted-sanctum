using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ Manor = () => Behav()
            .Init("Lord Ruthven",
                new State(
                    new RuthvenFight(),
                    new SpawnOnDeath("Realm Portal", 1.0)
                    ),
                new Threshold(0.025,
                    new TierLoot(5, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(8, ItemType.Weapon, 0.1),
                    new TierLoot(9, ItemType.Weapon, 0.1),
                    new TierLoot(4, ItemType.Ability, 0.1),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(10, ItemType.Weapon, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new TierLoot(4, ItemType.Ring, 0.025),
                    new ItemLoot("Holy Water", 1.0),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Potion of Attack", 1.0),
                    new ItemLoot("Tarot Card Pack", 0.02),
                    new ItemLoot("Vampire Lord Skin", 0.005),
                    new ItemLoot("Blueprint_280", 0.005),
                    new ItemLoot("2RogueST0", 0.01),
                    new ItemLoot("2RogueST1", 0.01),
                    new ItemLoot("Bone Dagger", 0.01),
                    new ItemLoot("Kyuuketsuki Hitogoroshi", 0.01),
                    new ItemLoot("St. Abraham's Wand", 0.01),
                    new ItemLoot("Tome of Purification", 0.01),
                    new ItemLoot("Chasuble of Holy Light", 0.01),
                    new ItemLoot("Ring of Divine Faith", 0.01)
                    )
            )
            .Init("Coffin Creature",
                new State(
                    new CoffinCreature(),
                    new SpawnOnDeath("Vampire Bat Swarmer", 1, 6)
                    )
            )
            .Init("Vampire Bat Swarmer Boss",
                new State(
                    new Prioritize(
                        new RuthvenBatLeash(),
                        new Wander(0.23)
                        ),
                    new Shoot(3, fixedAngle: 0, coolDown: 200),
                    new Decay(2040)
                    )
            )
            .Init("Vampire Bat Swarmer Ruthven",
                new State(
                    new Prioritize(
                        new RuthvenBatLeash(),
                        new Wander(0.948)
                        ),
                    new Shoot(3, fixedAngle: 0, coolDown: 200)
                    )
            )
            .Init("Vampire Bat Swarmer",
                new State(
                    new Prioritize(
                        new Follow(1.083, 10, 0),
                        new Wander(0.5)
                        ),
                    new Shoot(10, fixedAngle: 0, coolDown: 200)
                    )
            )
            .Init("Coffin",
                new State(
                    new CoffinOpen(2)
                    ),
                CoffinLoot()
            )
            .Init("Coffin Deux",
                new State(
                    new CoffinOpen(1)
                    ),
                CoffinLoot()
            )
            .Init("Nosferatu",
                new State(
                    new Prioritize(
                        new Follow(0.497, 15, 9),
                        new Wander(0.092)
                        ),
                    new Shoot(10, 3, 25, projectileIndex: 0, coolDown: 2000),
                    new Shoot(10, 5, 4, projectileIndex: 1, coolDown: 3000, coolDownOffset: 1000)
                    ),
                ManorLoot("W8 A5 A6 B3 R4")
            )
            .Init("Armor Guard",
                new State(
                    new TransformOnDeath("Helmet Head"),
                    new Prioritize(
                        new Follow(0.186, 10, 4),
                        new Wander(0.092)
                        ),
                    new TossObject("RockBomb", 8, coolDown: 8000, coolDownOffset: 4000),
                    GuardSpin(),
                    new State("near",
                        new NoPlayerWithinTransition(10, "spin 0"),
                        new State("burst",
                            new ShootVolleys(10, new[] { new ShootVolleys.Volley(1, 2, 10) }, coolDown: 200),
                            new TimedTransition(1000, "rest")
                            ),
                        new State("rest",
                            new TimedTransition(1800, "burst")
                            )
                        )
                    ),
                ManorLoot("W6 W7 A5 A6 B4 R4")
            )
            .Init("RockBomb",
                new State(
                    new State("lit",
                        new TimedTransition(1800, "burst")
                        ),
                    new State("burst",
                        new Shoot(10, 8, 45, fixedAngle: 0, coolDown: 999999),
                        new TimedTransition(200, "gone")
                        ),
                    new State("gone",
                        new Decay(0)
                        )
                    )
            )
            .Init("Hellhound",
                new State(
                    new Prioritize(
                        new Charge(1.67, 14.5f, coolDown: new Cooldown(2500, 300)),
                        new Follow(0.75, 10, 2),
                        new Wander(0.3)
                        ),
                    new Shoot(8, 5, 8, coolDown: 1000)
                    ),
                ManorLoot("W6 A4 A5 A6 B3 R3")
            )
            .Init("Lesser Bald Vampire",
                new State(
                    new Prioritize(
                        new Follow(0.587, 9, 1),
                        new Follow(0.497, 13, 1),
                        new Wander(0.317)
                        ),
                    new Shoot(10, 3, 4, coolDown: 1000)
                    ),
                ManorLoot("W6 W7 A5 A6 B3 R3")
            )
            .Init("Helmet Head",
                new State(
                    new Prioritize(
                        new Follow(0.587, 10, 0),
                        new Wander(0.3)
                        ),
                    new DeadwaterBlast(1.4, 30, 400, sight: 15, armorPierce: true)
                    ),
                ManorLoot("W6 W7 A5 A6 B3 R3")
            )
            .Init("Lil Feratu",
                new State(
                    new Prioritize(
                        new Follow(0.497, 9, 1),
                        new Follow(0.371, 13, 1),
                        new Wander(0.3)
                        ),
                    new Shoot(10, 4, 12, coolDown: 1200)
                    ),
                ManorLoot("W6 W7 A5 A6 B3 R3")
            );

        private static State GuardSpin()
        {
            var states = new List<IStateChildren> { new PlayerWithinTransition(10, "near") };
            for (int i = 0; i < 11; i++)
                states.Add(new State("spin " + i,
                    new Shoot(15, projectileIndex: 1, fixedAngle: (i % 4) * 90, coolDown: 999999),
                    new TimedTransition(600, i < 10 ? "spin " + (i + 1) : "cross 0")));
            for (int i = 0; i < 4; i++)
                states.Add(new State("cross " + i,
                    new Shoot(15, 2, 180, projectileIndex: 0, fixedAngle: 180 + 45 * i, coolDown: 999999),
                    new TimedTransition(600, i < 3 ? "cross " + (i + 1) : "spin rest")));
            states.Add(new State("spin rest", new TimedTransition(2000, "spin 0")));
            return new State("far", states.ToArray());
        }

        private static ILootDef[] CoffinLoot()
        {
            return new ILootDef[]
            {
                new Threshold(0.025,
                    new TierLoot(5, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(8, ItemType.Weapon, 0.1),
                    new TierLoot(9, ItemType.Weapon, 0.1),
                    new TierLoot(4, ItemType.Ability, 0.1),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(4, ItemType.Ring, 0.025),
                    new TierLoot(10, ItemType.Weapon, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new ItemLoot("Holy Water", 1.0),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Potion of Attack", 0.5),
                    new ItemLoot("Blueprint_280", 0.005),
                    new ItemLoot("2RogueST0", 0.01),
                    new ItemLoot("2RogueST1", 0.01),
                    new ItemLoot("Bone Dagger", 0.01),
                    new ItemLoot("Kyuuketsuki Hitogoroshi", 0.01),
                    new ItemLoot("St. Abraham's Wand", 0.01),
                    new ItemLoot("Tome of Purification", 0.01),
                    new ItemLoot("Chasuble of Holy Light", 0.01),
                    new ItemLoot("Ring of Divine Faith", 0.01)
                    )
            };
        }

        private static ILootDef[] ManorLoot(string tiers)
        {
            var rows = new List<ILootDef>();
            foreach (var row in tiers.Split(' '))
            {
                var type = row[0] == 'W' ? ItemType.Weapon : row[0] == 'A' ? ItemType.Armor : row[0] == 'B' ? ItemType.Ability : ItemType.Ring;
                rows.Add(new TierLoot(byte.Parse(row.Substring(1)), type, type == ItemType.Weapon || type == ItemType.Armor ? 0.05 : 0.03));
            }
            rows.Add(new ItemLoot("2RogueST2", 0.005));
            rows.Add(new ItemLoot("2RogueST3", 0.005));
            rows.Add(new ItemLoot("Bone Dagger", 0.002));
            return new ILootDef[]
            {
                new ItemLoot("Health Potion", 0.15),
                new ItemLoot("Magic Potion", 0.15),
                new Threshold(0.01, rows.ToArray())
            };
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
