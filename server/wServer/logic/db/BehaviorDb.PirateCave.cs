using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.logic.loot;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ PirateCave = () => Behav()
            .Init("Dreadstump the Pirate King",
				new State(
					new SpawnOnDeath("Realm Portal", 1.0),
                    new State("idle",
						new ConditionalEffect(ConditionEffectIndex.Invulnerable),
						new Prioritize(
							new StayCloseToSpawn(0.2, 2),
							new Wander(0.01)
						),
						new PlayerWithinTransition(8, "waking")
                        ),
					new State("waking",
						new TimedTransition(2800, "keep away")
                        ),
					new State("keep away",
                        new Taunt("Hah! I'll drink my rum out of your skull!", "Hah! I'll cut ye into parrot crackers!"),
						new Prioritize(
							new StayBack(0.5, 7),
							new Wander(0.3)
						),
						new Shoot(14, coolDownOffset: 1, coolDown: 600),
						new HpLessTransition(0.85, "circling")
                        ),
					new State("circling",
						new Taunt("Arrrr..."),
						new Prioritize(
							new Orbit(0.5, 5, acquireRange: 14),
							new Wander(0.3)
						),
						new HpLessTransition(0.35, "to the mast"),
						new State("cutlass and shot",
							new Shoot(14, projectileIndex: 1, coolDownOffset: 1, coolDown: 2000),
							new Shoot(14, projectileIndex: 3, coolDownOffset: 600, coolDown: 1000),
							new TimedTransition(5000, "eat cannonballs")
							),
						new State("eat cannonballs",
							new ConditionalEffect(ConditionEffectIndex.Armored),
							new Flash(0xffff0000, 0.2, 9),
							new Taunt("Eat cannonballs!"),
							new Shoot(14, projectileIndex: 2, coolDownOffset: 1800, coolDown: 10000),
							new Shoot(14, projectileIndex: 2, coolDownOffset: 2400, coolDown: 10000),
							new Shoot(14, projectileIndex: 2, coolDownOffset: 3000, coolDown: 10000),
							new Shoot(14, projectileIndex: 1, coolDownOffset: 4000, coolDown: 10000),
							new TimedTransition(4200, "cutlass and shot")
							)
                        ),
					new State("to the mast",
						new ConditionalEffect(ConditionEffectIndex.Invulnerable),
						new Taunt("I'll turn you into a hearth-rug!", "Ye trifle with the strongest fleet on the high seas!"),
						new Prioritize(new DreadstumpToMidships(0.77), new Orbit(0.77, 3, acquireRange: 40, target: "PC Large Boss Sail")),
						new TimedTransition(3200, "fire the cannons")
                        ),
					new State("fire the cannons",
						new ConditionalEffect(ConditionEffectIndex.Invulnerable),
						new Taunt("Fire the cannons!"),
						new Order(40, "PC Dreadstump Cannon", "fire"),
						new Order(40, "PC Dreadstump Cannon Stern", "fire"),
						new Prioritize(new DreadstumpToMidships(0.3), new Orbit(0.3, 3.5, acquireRange: 40, target: "PC Large Boss Sail")),
						new TimedTransition(2000, "at the mast")
                        ),
					new State("at the mast",
						new Prioritize(new DreadstumpToMidships(0.3), new Orbit(0.3, 3.5, acquireRange: 40, target: "PC Large Boss Sail")),
						new Shoot(14, count: 2, shootAngle: 9, projectileIndex: 3, coolDownOffset: 1, coolDown: 1000),
						new Shoot(14, count: 3, shootAngle: 15, projectileIndex: 1, coolDownOffset: 1, coolDown: 2400),
						new HpLessTransition(0.25, "insult")
                        ),
					new State("last stand",
						new ConditionalEffect(ConditionEffectIndex.Armored),
						new Prioritize(new DreadstumpToMidships(0.3), new Orbit(0.3, 3.5, acquireRange: 40, target: "PC Large Boss Sail")),
						new State("insult",
							new Flash(0xffff0000, 0.2, 8),
							new Taunt("Macrocephalic baboon!", "Antediluvian jobbernowl!", "Ten thousand thundering typhoons!", "You odd-toed ungulate!", "Blue-blistering barnacles!"),
							new Shoot(14, projectileIndex: 2, coolDownOffset: 1600, coolDown: 10000),
							new Shoot(14, count: 3, shootAngle: 12, projectileIndex: 1, coolDownOffset: 1600, coolDown: 10000),
							new Shoot(14, projectileIndex: 2, coolDownOffset: 2400, coolDown: 10000),
							new Shoot(14, count: 3, shootAngle: 12, projectileIndex: 1, coolDownOffset: 2400, coolDown: 10000),
							new Shoot(14, projectileIndex: 2, coolDownOffset: 3200, coolDown: 10000),
							new Shoot(14, count: 3, shootAngle: 12, projectileIndex: 1, coolDownOffset: 3200, coolDown: 10000),
							new TimedTransition(4200, "broadsides")
							),
						new State("broadsides",
							new Shoot(14, count: 2, shootAngle: 9, projectileIndex: 3, coolDownOffset: 1, coolDown: 1000),
							new Shoot(14, count: 3, shootAngle: 15, projectileIndex: 1, coolDownOffset: 1, coolDown: 2400),
							new TimedTransition(5000, "insult")
							)
                        )
                    ),
				new TierLoot(2, ItemType.Weapon, 0.5),
				new TierLoot(3, ItemType.Weapon, 0.33),
				new TierLoot(4, ItemType.Weapon, 0.2),
				new TierLoot(1, ItemType.Armor, 0.5),
				new TierLoot(2, ItemType.Armor, 0.33),
				new TierLoot(3, ItemType.Armor, 0.2),
				new TierLoot(1, ItemType.Ring, 0.2),
				new ItemLoot("Pirate Rum", 0.15),
				new ItemLoot("Corsair Ring", 0.03),
				new ItemLoot("Scallywag Slurp Pet Stone", 0.005)
			)
			.Init("PC Dreadstump Cannon",
				new State(
					new ConditionalEffect(ConditionEffectIndex.Invincible, true),
					new State("silent"),
					new State("fire",
						new Shoot(40, fixedAngle: 0, coolDown: new Cooldown(2800, 800)),
						new EntityNotExistsTransition("Dreadstump the Pirate King", 60, "silent")
						)
					)
			)
			.Init("PC Dreadstump Cannon Stern",
				new State(
					new ConditionalEffect(ConditionEffectIndex.Invincible, true),
					new State("silent"),
					new State("fire",
						new Shoot(40, fixedAngle: 180, coolDown: new Cooldown(2800, 800)),
						new EntityNotExistsTransition("Dreadstump the Pirate King", 60, "silent")
						)
					)
			)
			.Init("Pirate Lieutenant",
				new State(
					new Prioritize(
						new Protect(0.23, "Dreadstump the Pirate King", protectionRange: 6),
						new Wander(0.23)
					),
					new Shoot(10, coolDown: 2000)
                    ),
				new TierLoot(2, ItemType.Weapon, 0.2),
                new TierLoot(3, ItemType.Weapon, 0.1),
				new TierLoot(0, ItemType.Armor, 0.2),
				new TierLoot(1, ItemType.Armor, 0.2),
				new TierLoot(1, ItemType.Ring, 0.1),
				new Threshold(0.01,
					new ItemLoot("Pirate Rum", 0.02)
                    )
            )
            .Init("Pirate Commander",
                new State(
                    new Prioritize(
                        new Protect(0.23, "Dreadstump the Pirate King", protectionRange: 6),
                        new Wander(0.23)
                    ),
                    new Shoot(10, coolDownOffset: 1, coolDown: 2400),
                    new Shoot(10, coolDownOffset: 601, coolDown: 2400)
                    ),
                new TierLoot(2, ItemType.Weapon, 0.2),
                new TierLoot(3, ItemType.Weapon, 0.1),
                new TierLoot(0, ItemType.Armor, 0.2),
                new TierLoot(1, ItemType.Armor, 0.2),
                new TierLoot(1, ItemType.Ring, 0.1),
                new Threshold(0.01,
                    new ItemLoot("Pirate Rum", 0.02)
                    )
            )
            .Init("Pirate Captain",
                new State(
                    new Prioritize(
                        new Protect(0.23, "Dreadstump the Pirate King", protectionRange: 6),
                        new Wander(0.23)
                    ),
                    new Shoot(10, count: 2, shootAngle: 6, coolDown: 2400),
                    new Shoot(10, projectileIndex: 1, coolDownOffset: 1200, coolDown: 5000),
                    new State("open",
                        new TimedTransition(7000, "guarded")
                        ),
                    new State("guarded",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new TimedTransition(2000, "open")
                        )
                    ),
                new TierLoot(2, ItemType.Weapon, 0.2),
                new TierLoot(3, ItemType.Weapon, 0.1),
                new TierLoot(0, ItemType.Armor, 0.2),
                new TierLoot(1, ItemType.Armor, 0.2),
                new TierLoot(1, ItemType.Ring, 0.1),
                new Threshold(0.01,
                    new ItemLoot("Pirate Rum", 0.02)
                    )
            )
            .Init("Pirate Admiral",
                new State(
                    new Prioritize(
                        new Protect(0.23, "Dreadstump the Pirate King", protectionRange: 6),
                        new Wander(0.23)
                    ),
                    new Shoot(10, coolDown: 2400),
                    new Shoot(10, count: 2, shootAngle: 6, coolDownOffset: 1200, coolDown: 2400),
                    new Shoot(10, projectileIndex: 1, coolDownOffset: 600, coolDown: 5000),
                    new State("open",
                        new TimedTransition(7000, "guarded")
                        ),
                    new State("guarded",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new TimedTransition(2000, "open")
                        )
                    ),
                new TierLoot(2, ItemType.Weapon, 0.2),
                new TierLoot(3, ItemType.Weapon, 0.1),
                new TierLoot(0, ItemType.Armor, 0.2),
                new TierLoot(1, ItemType.Armor, 0.2),
                new TierLoot(1, ItemType.Ring, 0.1),
                new Threshold(0.01,
                    new ItemLoot("Pirate Rum", 0.02)
                    )
            )
            .Init("Cave Pirate Brawler",
                new State(
                    new Prioritize(
						new Follow(0.95, acquireRange: 9, range: 1, skip: 0.15),
                        new Wander(0.23)
                    ),
                    new Shoot(4, coolDown: 1000)
                    ),
				new ItemLoot("Health Potion", 0.05),
				new TierLoot(1, ItemType.Weapon, 0.1)
            )
            .Init("Cave Pirate Sailor",
                new State(
                    new Prioritize(
                        new Follow(0.6, acquireRange: 9, range: 1, skip: 0.27),
                        new Wander(0.23)
                    ),
                    new Shoot(4, coolDown: 1000)
                    ),
                new ItemLoot("Health Potion", 0.05),
                new TierLoot(1, ItemType.Weapon, 0.1)
            )
            .Init("Cave Pirate Veteran",
                new State(
                    new Prioritize(
                        new Orbit(0.72, 2.5, acquireRange: 3.5),
                        new Follow(0.72, acquireRange: 9, range: 3),
                        new Wander(0.23)
                    ),
                    new Shoot(5.2, coolDown: 1000)
                    ),
                new ItemLoot("Health Potion", 0.05),
                new TierLoot(1, ItemType.Weapon, 0.1)
            )
			.Init("Cave Pirate Cabin Boy",
				new State(
					new Wander(0.23, true)
                    ),
				new TierLoot(1, ItemType.Ability, 0.1)
            )
            .Init("Cave Pirate Hunchback",
                new State(
                    new Wander(0.23, true)
                    ),
                new TierLoot(1, ItemType.Ability, 0.1)
            )
            .Init("Cave Pirate Macaw",
                new State(
                    new Wander(0.23, true)
                    ),
                new TierLoot(1, ItemType.Ability, 0.1)
            )
            .Init("Cave Pirate Moll",
                new State(
                    new Wander(0.23, true)
                    ),
                new TierLoot(1, ItemType.Ability, 0.1)
            )
            .Init("Cave Pirate Monkey",
                new State(
                    new Wander(0.23, true)
                    ),
                new TierLoot(1, ItemType.Ability, 0.1)
            )
            .Init("Cave Pirate Parrot",
                new State(
                    new Wander(0.23, true)
                    ),
                new TierLoot(1, ItemType.Ability, 0.1)
            )
            .Init("PC Floating Crate",
                new State(
                    new Wander(-0.088, stayWet: true)
                    )
            )
            .Init("PC Floating Booze",
                new State(
                    new Wander(-0.088, stayWet: true)
                    )
            )
            ;
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
