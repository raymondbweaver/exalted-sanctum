using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const double WhiteMinion = 0.0005, WhiteHeavy = 0.002, WhiteHero = 0.01;
        private const double PortalMinion = 0.02, PortalHeavy = 0.05, PortalHero = 0.2;
        private const double Rare = 0.001;

        private static ILootDef[] AdeptLoot(string white, params string[] potions)
        {
            return RingLoot(0.05, potions, "Health Potion", "Magic Potion", white, WhiteMinion,
                new TierLoot(6, ItemType.Weapon, 0.05), new TierLoot(7, ItemType.Weapon, 0.04), new TierLoot(8, ItemType.Weapon, 0.02),
                new TierLoot(6, ItemType.Armor, 0.05), new TierLoot(7, ItemType.Armor, 0.04), new TierLoot(8, ItemType.Armor, 0.03),
                new TierLoot(9, ItemType.Armor, 0.01), new TierLoot(3, ItemType.Ability, 0.04), new TierLoot(4, ItemType.Ability, 0.02),
                new TierLoot(3, ItemType.Ring, 0.03), new TierLoot(4, ItemType.Ring, 0.015));
        }

        private static ILootDef[] AdeptHeavyLoot(string white, params string[] potions)
        {
            return RingLoot(0.1, potions, "Health Potion", "Magic Potion", white, WhiteHeavy,
                new TierLoot(7, ItemType.Weapon, 0.06), new TierLoot(8, ItemType.Weapon, 0.04), new TierLoot(9, ItemType.Weapon, 0.02),
                new TierLoot(7, ItemType.Armor, 0.06), new TierLoot(8, ItemType.Armor, 0.04), new TierLoot(9, ItemType.Armor, 0.03),
                new TierLoot(10, ItemType.Armor, 0.01), new TierLoot(3, ItemType.Ability, 0.05), new TierLoot(4, ItemType.Ability, 0.03),
                new TierLoot(3, ItemType.Ring, 0.04), new TierLoot(4, ItemType.Ring, 0.02));
        }

        private static ILootDef[] ConstructLoot(string white, params string[] potions)
        {
            return RingLoot(0.05, potions, "Health Potion", "Magic Potion", white, WhiteMinion,
                new TierLoot(5, ItemType.Weapon, 0.05), new TierLoot(6, ItemType.Weapon, 0.04), new TierLoot(7, ItemType.Weapon, 0.02),
                new TierLoot(4, ItemType.Armor, 0.05), new TierLoot(5, ItemType.Armor, 0.04), new TierLoot(6, ItemType.Armor, 0.03),
                new TierLoot(3, ItemType.Ability, 0.04), new TierLoot(3, ItemType.Ring, 0.03));
        }

        private static ILootDef[] RockBotLoot(string white, params string[] potions)
        {
            var defs = new System.Collections.Generic.List<ILootDef>(ConstructLoot(white, potions));
            defs.Add(new TierLoot(8, ItemType.Weapon, 0.01));
            defs.Add(new TierLoot(7, ItemType.Armor, 0.02));
            return defs.ToArray();
        }

        private static ILootDef[] VeteranLoot(string white, params string[] potions)
        {
            return VeteranTiers(white, WhiteMinion, potions);
        }

        private static ILootDef[] VeteranHeavyLoot(string white, params string[] potions)
        {
            return VeteranTiers(white, WhiteHeavy, potions);
        }

        private static IStateChildren[] WizardShots(IStateChildren walk = null)
        {
            var shots = new IStateChildren[]
            {
                new Shoot(11, 1, projectileIndex: 0, coolDown: 1420),
                new Shoot(11, 3, 120, 0, angleOffset: 60, coolDownOffset: 200, coolDown: 2000)
            };
            if (walk == null) return shots;
            var all = new IStateChildren[shots.Length + 1];
            all[0] = walk;
            shots.CopyTo(all, 1);
            return all;
        }

        private static ILootDef[] VeteranHeroLoot(string white, params string[] potions)
        {
            return VeteranTiers(white, WhiteHero, potions);
        }

        private static ILootDef[] VeteranTiers(string white, double whiteChance, string[] potions)
        {
            return RingLoot(0.1, potions, "Greater Health Potion", "Greater Magic Potion", white, whiteChance,
                new TierLoot(8, ItemType.Weapon, 0.06), new TierLoot(9, ItemType.Weapon, 0.04), new TierLoot(10, ItemType.Weapon, 0.02),
                new TierLoot(8, ItemType.Armor, 0.06), new TierLoot(9, ItemType.Armor, 0.04), new TierLoot(10, ItemType.Armor, 0.02),
                new TierLoot(4, ItemType.Ability, 0.04), new TierLoot(5, ItemType.Ability, 0.02),
                new TierLoot(4, ItemType.Ring, 0.04), new TierLoot(5, ItemType.Ring, 0.02));
        }

        private static ILootDef[] RingLoot(double potionChance, string[] potions, string hp, string mp, string white, double whiteChance, params ILootDef[] tiers)
        {
            var defs = new System.Collections.Generic.List<ILootDef>(tiers);
            defs.Add(new ItemLoot(hp, 0.1));
            defs.Add(new ItemLoot(mp, 0.1));
            foreach (string potion in potions) defs.Add(new ItemLoot(potion, potionChance));
            if (white != null) defs.Add(new ItemLoot(white, whiteChance));
            return new ILootDef[] { new Threshold(0.01, defs.ToArray()) };
        }

        private static ILootDef[] With(ILootDef[] loot, params ILootDef[] more)
        {
            var defs = new System.Collections.Generic.List<ILootDef>(loot);
            defs.Add(new Threshold(0.01, more));
            return defs.ToArray();
        }

        private const int Leash = 10;

        private static StayCloseToSpawn Home(double speed)
        {
            return new StayCloseToSpawn(speed, Leash, true);
        }

        private static Prioritize Roam(double speed)
        {
            return new Prioritize(Home(speed), new Wander(speed));
        }

        private static Prioritize Chase(double speed, double range = 1, double acquire = 10, double wander = 0.2, double skip = 0)
        {
            return new Prioritize(new Follow(speed, acquireRange: acquire, range: range, skip: skip), Home(speed), new Wander(wander));
        }

        private static State HoundVolley(string name, params IStateChildren[] then)
        {
            var children = new System.Collections.Generic.List<IStateChildren>
            {
                new Shoot(9, 2, 9, 0, angleOffset: 7, coolDownOffset: 1, coolDown: 99999),
                new Shoot(9, 2, 9, 0, angleOffset: -7, coolDownOffset: 1, coolDown: 99999),
                new Shoot(9, 1, projectileIndex: 0, angleOffset: 65, coolDownOffset: 1, coolDown: 99999),
                new Shoot(9, 1, projectileIndex: 0, angleOffset: -65, coolDownOffset: 1, coolDown: 99999)
            };
            children.AddRange(then);
            return new State(name, children.ToArray());
        }

        private static ShootTurning TurtleVolley(int id)
        {
            double[][] lanes = { new[] { 0.0 }, new[] { -0.75, 0.75 }, new[] { -1.25, 1.25 }, new[] { -1.5, 1.5 } };
            return new ShootTurning(9, projectileIndex: id, coolDown: 1000, lanes: lanes[id], aimed: true);
        }

        private static ChooseRandom SeahorseVolley()
        {
            return new ChooseRandom(
                new Shoot(14, 1, projectileIndex: 0, coolDown: 9999),
                new Shoot(12, 2, 15, 1, coolDown: 9999),
                new Shoot(12, 2, 20, 1, coolDown: 9999),
                new Shoot(12, 3, 20, 1, coolDown: 9999));
        }

        private static Prioritize KeepAway(double speed, double distance, double wander = 0.2)
        {
            return new Prioritize(new StayBack(speed, distance), new Follow(speed, acquireRange: 12, range: distance), Home(speed), new Wander(wander));
        }

        private _ RealmAdeptVeteran = () => Behav()
            .Init("Reef Seahorse",
                new State(
                    new SpawnOnDeath("Snake Pit Portal", PortalMinion),
                    KeepAway(0.4, 7, 0.317),
                    new State("Volley 1", SeahorseVolley(), new TimedTransition(600, "Volley 2")),
                    new State("Volley 2", SeahorseVolley(), new TimedTransition(600, "Volley 3")),
                    new State("Volley 3", SeahorseVolley(), new TimedTransition(600, "Volley 4")),
                    new State("Volley 4", SeahorseVolley(), new TimedTransition(600, "Resting")),
                    new State("Resting", new TimedTransition(4800, "Volley 1"))
                    ),
                AdeptLoot("Torrential Staff", "Potion of Wisdom")
            )
            .Init("Reef Turtle",
                new State(
                    new SpawnOnDeath("Cnidarian Reef Portal", PortalMinion),
                    new State("Shell",
                        Roam(0.05),
                        TurtleVolley(0), TurtleVolley(1), TurtleVolley(2), TurtleVolley(3),
                        new HpLessTransition(0.5, "Armored")
                        ),
                    new State("Armored",
                        new Flash(0xff0000ff, 0.7, 2),
                        new HpRaise(0.5),
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        Roam(0.05),
                        TurtleVolley(0), TurtleVolley(1), TurtleVolley(2), TurtleVolley(3),
                        new TimedTransition(1400, "Shell2")
                        ),
                    new State("Shell2",
                        Roam(0.05),
                        TurtleVolley(0), TurtleVolley(1), TurtleVolley(2), TurtleVolley(3)
                        )
                    ),
                AdeptLoot("Torrential Staff", "Potion of Vitality")
            )
            .Init("Reef Octopus",
                new State(
                    new SpawnOnDeath("Toxic Sewers Portal", PortalMinion),
                    new State("Spiral",
                        Roam(0.05),
                        new Shoot(8, 4, 90, fixedAngle: 0, coolDown: 1200),
                        new Shoot(8, 4, 90, fixedAngle: 15, coolDown: 1200, coolDownOffset: 200),
                        new Shoot(8, 4, 90, fixedAngle: 30, coolDown: 1200, coolDownOffset: 400),
                        new Shoot(8, 4, 90, fixedAngle: 45, coolDown: 1200, coolDownOffset: 600),
                        new Shoot(8, 4, 90, fixedAngle: 60, coolDown: 1200, coolDownOffset: 800),
                        new Shoot(8, 4, 90, fixedAngle: 75, coolDown: 1200, coolDownOffset: 1000),
                        new HpLessTransition(0.1, "Burst")
                        ),
                    new State("Burst",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0xffff0000, 0.3, 3),
                        new TimedTransition(400, "Pop")
                        ),
                    new State("Pop",
                        new Shoot(0, 18, 20, fixedAngle: 0),
                        new Suicide()
                        )
                    ),
                AdeptLoot("Torrential Staff", "Potion of Speed")
            )
            .Init("Reef Narwhal",
                new State(
                    new State("Lunge",
                        new Charge(1.4, 9, coolDown: 3000),
                        new TimedTransition(1000, "Settle")
                        ),
                    new State("Settle",
                        Roam(0.23),
                        new Shoot(3, 3, 10, coolDown: 500),
                        new Shoot(7.5, 5, 20, coolDown: 1000),
                        new TimedTransition(3000, "Lunge")
                        )
                    ),
                AdeptLoot("Torrential Staff", "Potion of Wisdom")
            )
            .Init("Reef Walrus",
                new State(
                    Chase(0.45, 1, wander: 0.23),
                    new Shoot(12, 3, 30, coolDown: 600)
                    ),
                AdeptLoot("Torrential Staff", "Potion of Wisdom")
            )
            .Init("Reef Leviathan",
                new State(
                    new SpawnOnDeath("Puppet Theatre Portal", PortalHeavy),
                    new State("Erratic",
                        new Prioritize(new Swirl(0.6, 4), Home(0.5), new Wander(0.5)),
                        new Shoot(11, 4, 9, 0, coolDown: 600),
                        new Shoot(11, 4, 9, 0, fixedAngle: 120, coolDown: 600),
                        new Shoot(11, 4, 9, 0, fixedAngle: 240, coolDown: 600),
                        new Shoot(11, 4, 9, 0, coolDown: 600, coolDownOffset: 400),
                        new Shoot(11, 4, 9, 0, fixedAngle: 120, coolDown: 600, coolDownOffset: 400),
                        new Shoot(11, 4, 9, 0, fixedAngle: 240, coolDown: 600, coolDownOffset: 400),
                        new TimedTransition(4000, "Chase")
                        ),
                    new State("Chase",
                        Chase(0.5, 2),
                        new Shoot(15, 2, 15, 1, coolDown: 600),
                        new Shoot(15, 2, 15, 1, coolDown: 600, coolDownOffset: 400),
                        new TimedTransition(4000, "Erratic")
                        )
                    ),
                AdeptHeavyLoot("Torrential Staff", "Potion of Speed", "Potion of Vitality", "Potion of Wisdom")
            )
            .Init("Shipwreck Ghost",
                new State(
                    new Prioritize(new Follow(0.677, acquireRange: 12, range: 4, skip: 0.79), Home(0.23), new Wander(0.23)),
                    new State("Idle", new PlayerWithinTransition(9, "Attack")),
                    new State("Attack",
                        new Shoot(14, 3, 10, coolDown: 2200),
                        new Shoot(14, 2, 170, coolDown: 1800, coolDownOffset: 400),
                        new Shoot(14, 2, 190, coolDown: 1400, coolDownOffset: 200),
                        new NoPlayerWithinTransition(14, "Idle")
                        )
                    ),
                AdeptLoot("Pirate's Artillery", "Potion of Dexterity")
            )
            .Init("Shipwreck Pirate",
                new State(
                    new SpawnOnDeath("Undead Lair Portal", PortalMinion),
                    new Prioritize(new Orbit(0.45, 3, acquireRange: 5), new Follow(0.5, acquireRange: 10, range: 3), Home(0.2), new Wander(0.137)),
                    new Shoot(14, 3, 40, coolDown: 1000),
                    new Grenade(3.4, 125, 7, coolDown: 4000, flightMs: 1000, effect: ConditionEffectIndex.Dazed, effectMs: 2400, thrown: "Pirate Rum")
                    ),
                AdeptLoot("Pirate's Artillery", "Potion of Speed")
            )
            .Init("Shipwreck Hag",
                new State(
                    new State("Water",
                        new Prioritize(new Follow(0.407, acquireRange: 14, range: 5), Home(0.1), new Wander(0.047)),
                        new Shoot(14, 5, 5, 0, coolDown: 900),
                        new HpLessTransition(0.6, "Armored")
                        ),
                    new State("Armored",
                        new ConditionalEffect(ConditionEffectIndex.Armored, true),
                        new Flash(0xffff0000, 0.2, 5),
                        new Prioritize(new Follow(0.407, acquireRange: 14, range: 5), Home(0.1), new Wander(0.047)),
                        new ShootTurning(28, 9, 40, 1, turn: 20, coolDown: 1200),
                        new TossObject("Shipwreck Hag Whirlpool", 0.5, coolDown: 12000)
                        )
                    ),
                AdeptHeavyLoot("Pirate's Artillery", "Potion of Dexterity", "Potion of Speed", "Potion of Wisdom")
            )
            .Init("Shipwreck Hag Whirlpool",
                new State(
                    new Orbit(0.6, 3, 15, "Shipwreck Hag"),
                    new ShootTurning(28, 1, turn: 45, coolDown: 200),
                    new Decay(8000)
                    )
            )
            .Init("Shipwreck Sailor",
                new State(
                    new SpawnOnDeath("Ancient Ruins Portal", PortalMinion),
                    KeepAway(0.677, 4, 0.272),
                    new Shoot(13, coolDown: 400),
                    new Shoot(13, 2, 30, coolDown: 1400)
                    ),
                AdeptLoot("Pirate's Artillery", "Potion of Speed", "Potion of Wisdom")
            )
            .Init("Shipwreck Elemental",
                new State(
                    Roam(0.047),
                    new Shoot(15, 6, 25, 0, coolDown: 3600),
                    new Shoot(15, 6, 25, 0, coolDown: 3600, coolDownOffset: 1200),
                    new Shoot(10, 3, 15, 1, coolDown: 3600, coolDownOffset: 600)
                    ),
                AdeptHeavyLoot("Pirate's Artillery", "Potion of Dexterity")
            )
            .Init("Shipwreck Haunted Chest",
                new State(
                    new State("Disguised",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(1.5, "Wave 1")
                        ),
                    new State("Wave 1",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0xffffffff, 0.2, 3),
                        new TossObject("Shipwreck Sailor", 4, 0, coolDown: 999999),
                        new TossObject("Shipwreck Sailor", 4, 120, coolDown: 999999),
                        new TossObject("Shipwreck Pirate", 4, 240, coolDown: 999999),
                        new TimedTransition(2000, "Wait 1")
                        ),
                    new State("Wait 1",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new EntitiesNotExistsTransition(20, "Wave 2", "Shipwreck Sailor", "Shipwreck Pirate")
                        ),
                    new State("Wave 2",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TossObject("Shipwreck Ghost", 4, 0, coolDown: 999999),
                        new TossObject("Shipwreck Ghost", 4, 90, coolDown: 999999),
                        new TossObject("Shipwreck Ghost", 4, 180, coolDown: 999999),
                        new TossObject("Shipwreck Ghost", 4, 270, coolDown: 999999),
                        new TimedTransition(2000, "Wait 2")
                        ),
                    new State("Wait 2",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new EntitiesNotExistsTransition(20, "Wave 3", "Shipwreck Ghost")
                        ),
                    new State("Wave 3",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TossObject("Shipwreck Elemental", 5, 0, coolDown: 999999),
                        new TossObject("Shipwreck Elemental", 5, 120, coolDown: 999999),
                        new TossObject("Shipwreck Elemental", 5, 240, coolDown: 999999),
                        new TimedTransition(2000, "Wait 3")
                        ),
                    new State("Wait 3",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new EntitiesNotExistsTransition(20, "Awake", "Shipwreck Elemental")
                        ),
                    new State("Awake",
                        new Flash(0xffff0000, 0.2, 5),
                        Chase(0.45, 1),
                        new Shoot(10, 10, 36, fixedAngle: 0, coolDown: 1200)
                        )
                    ),
                AdeptHeavyLoot("Torrential Staff", "Potion of Speed", "Potion of Vitality", "Potion of Wisdom")
            )
            .Init("Dead Church Necromancer",
                new State(
                    new SpawnOnDeath("Undead Lair Portal", PortalMinion),
                    new Prioritize(new Follow(0.317, acquireRange: 12, range: 3.5), Home(0.05), new Wander(-0.025)),
                    new Shoot(15, 4, 25, 0, coolDown: 20000, coolDownOffset: 1),
                    new Shoot(15, 4, 25, 1, coolDown: 20000, coolDownOffset: 1),
                    new Shoot(15, 4, 90, 2, coolDown: 20000, coolDownOffset: 201),
                    new Spawn("Dead Church Skeleton", 3, 0.3, 6000)
                    ),
                AdeptLoot("Skull of Restless Souls", "Potion of Attack")
            )
            .Init("Dead Church Skeleton",
                new State(
                    Chase(0.209, 1, wander: -0.025),
                    new Shoot(8, coolDown: 1000)
                    ),
                new Threshold(0.01, new ItemLoot("Potion of Attack", 0.01))
            )
            .Init("Dead Church Vampire",
                new State(
                    new SpawnOnDeath("Manor of the Immortals Portal", PortalMinion),
                    new Prioritize(new Follow(0.3, acquireRange: 11, range: 5), Home(0.05), new Wander(-0.043)),
                    new Shoot(14, 3, 20, coolDown: 2000, coolDownOffset: 1),
                    new Shoot(14, 3, 20, angleOffset: 180, coolDown: 2000, coolDownOffset: 1),
                    new Shoot(14, 4, 20, coolDown: 2000, coolDownOffset: 1001),
                    new Shoot(14, 4, 20, angleOffset: 180, coolDown: 2000, coolDownOffset: 1001),
                    new State("Unseen", new PlayerWithinTransition(10, "Bats")),
                    new State("Bats",
                        new Spawn("Dead Church Bat", 5, 0.2, coolDown: 1000),
                        new Spawn("Dead Church Bat", 5, 0.2, coolDown: 1000),
                        new State("Bats armoured", new ConditionalEffect(ConditionEffectIndex.Armored), new TimedTransition(3000, "Bats bare")),
                        new State("Bats bare"),
                        new TimedTransition(5000, "Seen")
                        ),
                    new State("Seen", new NoPlayerWithinTransition(14, "Unseen"))
                    ),
                AdeptLoot("Skull of Restless Souls", "Potion of Wisdom")
            )
            .Init("Dead Church Bat",
                new State(
                    new Prioritize(new Orbit(1.092, 2.5, 10), Home(0.4), new Wander(1.029)),
                    new Shoot(14, coolDown: 1000),
                    new Decay(20000)
                    )
            )
            .Init("Dead Church Cleric",
                new State(
                    new SpawnOnDeath("Snake Pit Portal", PortalMinion),
                    Chase(0.551, 5),
                    new Shoot(14, 5, 72, coolDown: 600)
                    ),
                AdeptLoot("Skull of Restless Souls", "Potion of Attack")
            )
            .Init("Dead Church Nun",
                new State(
                    new SpawnOnDeath("Ancient Ruins Portal", PortalMinion),
                    new If(new HpBelow(0.5), new ConditionalEffect(ConditionEffectIndex.Armored, true)),
                    new State("Wait", new Prioritize(new Follow(0.05, acquireRange: 10, range: 6), Home(0.05), new Wander(0.05)),
                        new PlayerWithinTransition(9, "Burst")),
                    new State("Burst",
                        new Prioritize(new Follow(0.05, acquireRange: 10, range: 6), Home(0.05), new Wander(0.05)),
                        new Shoot(12, 3, 45, 0, coolDown: 20000, coolDownOffset: 1),
                        new Shoot(12, 3, 45, 0, coolDown: 20000, coolDownOffset: 401),
                        new Shoot(12, 3, 45, 0, coolDown: 20000, coolDownOffset: 801),
                        new TimedTransition(1000, "Pause")
                        ),
                    new State("Pause", new Prioritize(new Follow(0.05, acquireRange: 10, range: 6), Home(0.05), new Wander(0.05)),
                        new TimedTransition(3500, "Charge")),
                    new State("Charge",
                        new Follow(0.68, acquireRange: 12, range: 1),
                        new Shoot(12, 3, 45, 1, coolDown: 400),
                        new TimedTransition(3600, "Rest")
                        ),
                    new State("Rest", new Prioritize(new Follow(0.05, acquireRange: 10, range: 6), Home(0.05), new Wander(0.05)),
                        new TimedTransition(20000, "Wait"))
                    ),
                AdeptLoot("Skull of Restless Souls", "Potion of Defense")
            )
            .Init("Dead Church Revenant",
                new State(
                    Chase(0.19, 3, wander: 0.092),
                    new Shoot(15, 3, 120, 0, coolDown: 400),
                    new Shoot(14, 5, 20, 1, coolDown: 1200),
                    new Shoot(14, 5, 20, 1, angleOffset: 180, coolDown: 1200)
                    ),
                With(AdeptHeavyLoot("Skull of Restless Souls", "Potion of Attack", "Potion of Defense", "Potion of Wisdom"), new ItemLoot("MysticST3", Rare))
            )
            .Init("City Jester",
                new State(
                    new SpawnOnDeath("Puppet Theatre Portal", PortalMinion),
                    new State("Nova",
                        Roam(0.317),
                        new Shoot(5, 10, 36, 1, fixedAngle: 0, coolDown: 1200),
                        new TimedTransition(2200, "Chase")
                        ),
                    new State("Chase",
                        Chase(0.407, 1),
                        new Shoot(12, 1, projectileIndex: 2, coolDown: 400),
                        new TimedTransition(2200, "Nova")
                        )
                    ),
                AdeptLoot("Cavalry Lance", "Potion of Attack")
            )
            .Init("City Gladiator",
                new State(
                    new SpawnOnDeath("Ancient Ruins Portal", PortalMinion),
                    Chase(0.137, 3, wander: 0.137),
                    new Shoot(5.5, 10, 36, 1, fixedAngle: 0, coolDown: 5450),
                    new Shoot(5.5, 10, 36, 1, fixedAngle: 0, coolDown: 5450, coolDownOffset: 3230),
                    new Shoot(6.4, 1, projectileIndex: 0, coolDown: 800)
                    ),
                AdeptLoot("Cavalry Lance", "Potion of Defense")
            )
            .Init("City Satyr",
                new State(
                    new SpawnOnDeath("Abyss of Demons Portal", PortalMinion),
                    Chase(0.38, 2, wander: 0.23),
                    new State("Fifteen",
                        new ShootTurning(28, 2, 15, startAngle: 47.5, turn: 55, coolDown: 600),
                        new TimedTransition(2400, "TwentyFive")
                        ),
                    new State("TwentyFive",
                        new ShootTurning(28, 2, 25, startAngle: 272.5, turn: -75, coolDown: 600),
                        new TimedTransition(2600, "Fifteen")
                        )
                    ),
                AdeptLoot("Cavalry Lance", "Potion of Speed")
            )
            .Init("City Medusa",
                new State(
                    new SpawnOnDeath("Snake Pit Portal", PortalMinion),
                    Chase(0.777, 5.5, wander: 0.23),
                    new Shoot(14, 5, 10, coolDown: 1000),
                    new Grenade(4, 150, 8, coolDown: 3000)
                    ),
                With(AdeptLoot("Cavalry Lance", "Potion of Attack"), new ItemLoot("2SamuraiST3", Rare))
            )
            .Init("City Beholder",
                new State(
                    Chase(0.768, 5.5, wander: 0.23),
                    new Shoot(13.5, 5, 72, 0, coolDown: 800),
                    new Shoot(14, 1, projectileIndex: 1, predictive: 1, coolDown: 1000)
                    ),
                With(AdeptLoot("Cavalry Lance", "Potion of Defense"), new ItemLoot("Mini Beholder Pet Stone", Rare))
            )
            .Init("City Flying Brain",
                new State(
                    new SpawnOnDeath("Mad Lab Portal", PortalMinion),
                    Chase(0.3, 4, wander: 0.23),
                    new Shoot(12, 5, 72, coolDown: 600)
                    ),
                With(AdeptLoot("Cavalry Lance", "Potion of Speed"))
            )
            .Init("City Slime God",
                new State(
                    new SpawnOnDeath("Toxic Sewers Portal", PortalMinion),
                    Chase(0.777, 5.5, wander: 0.23),
                    new Shoot(11, 5, 10, 0, predictive: 1, coolDown: 1000),
                    new Shoot(12, 1, projectileIndex: 1, coolDown: 800)
                    ),
                With(AdeptLoot("Cavalry Lance", "Potion of Attack", "Potion of Defense"))
            )
            .Init("City Ent God",
                new State(
                    Chase(0.768, 5.5, wander: 0.23),
                    new Shoot(14, 5, 10, predictive: 1, coolDown: 1200)
                    ),
                AdeptLoot(null, "Potion of Defense")
            )
            .Init("City Djinn",
                new State(
                    new State("Chase",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0xff00ff00, 0.1, 20),
                        Chase(0.23, 1, wander: 0.23),
                        new TimedTransition(2000, "Barrage")
                        ),
                    new State("Barrage",
                        new Shoot(9, 4, 90, fixedAngle: 45, coolDown: 999999, coolDownOffset: 0),
                        new Shoot(9, 4, 90, fixedAngle: 35, coolDown: 999999, coolDownOffset: 200),
                        new Shoot(9, 4, 90, fixedAngle: 25, coolDown: 999999, coolDownOffset: 400),
                        new Shoot(9, 4, 90, fixedAngle: 15, coolDown: 999999, coolDownOffset: 600),
                        new Shoot(9, 4, 90, fixedAngle: 5, coolDown: 999999, coolDownOffset: 800),
                        new Shoot(9, 4, 90, fixedAngle: -5, coolDown: 999999, coolDownOffset: 1000),
                        new Shoot(9, 4, 90, fixedAngle: -15, coolDown: 999999, coolDownOffset: 1200),
                        new Shoot(9, 4, 90, fixedAngle: -25, coolDown: 999999, coolDownOffset: 1400),
                        new Shoot(9, 4, 90, fixedAngle: -35, coolDown: 999999, coolDownOffset: 1600),
                        new Shoot(9, 4, 90, fixedAngle: -45, coolDown: 999999, coolDownOffset: 1800),
                        new Shoot(9, 4, 90, fixedAngle: 325, coolDown: 999999, coolDownOffset: 200),
                        new Shoot(9, 4, 90, fixedAngle: 335, coolDown: 999999, coolDownOffset: 400),
                        new Shoot(9, 4, 90, fixedAngle: 345, coolDown: 999999, coolDownOffset: 600),
                        new Shoot(9, 4, 90, fixedAngle: 355, coolDown: 999999, coolDownOffset: 800),
                        new Shoot(9, 4, 90, fixedAngle: 365, coolDown: 999999, coolDownOffset: 1000),
                        new Shoot(9, 4, 90, fixedAngle: 375, coolDown: 999999, coolDownOffset: 1200),
                        new Shoot(9, 4, 90, fixedAngle: 385, coolDown: 999999, coolDownOffset: 1400),
                        new Shoot(9, 4, 90, fixedAngle: 395, coolDown: 999999, coolDownOffset: 1600),
                        new TimedTransition(2000, "Ring"),
                        new HpLessTransition(0.5, "Explode")
                        ),
                    new State("Ring",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Shoot(9, 16, 22.5, fixedAngle: 348.75, coolDown: 999999),
                        new Flash(0xff00ff00, 0.1, 20),
                        Chase(0.23, 1, wander: 0.23),
                        new TimedTransition(2000, "Barrage")
                        ),
                    new State("Explode",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0xffff0000, 0.3, 3),
                        new TimedTransition(800, "Explode Ring")
                        ),
                    new State("Explode Ring",
                        new Shoot(0, 12, 30, fixedAngle: 165),
                        new Suicide()
                        )
                    ),
                With(AdeptLoot("Cavalry Lance", "Potion of Attack"))
            )
            .Init("City Steel Bot",
                new State(
                    new SpawnOnDeath("The Machine Portal", PortalMinion),
                    new Spawn("City Rock Bot", 1, 1, 10000),
                    new Spawn("City Paper Bot", 1, 1, 10000),
                    Roam(0.407),
                    new Shoot(8, 5, 15, coolDown: 1200),
                    new Heal(8, "Rocks", 1000, chain: true)
                    ),
                ConstructLoot("Cavalry Lance", "Potion of Attack")
            )
            .Init("City Rock Bot",
                new State(
                    new SpawnOnDeath("The Machine Portal", PortalMinion),
                    new Prioritize(new Orbit(0.4, 3, 15, "City Steel Bot"), Home(0.3), new Wander(0.3)),
                    new Shoot(14, coolDown: 1400),
                    new Heal(8, "Steels", 1000, chain: true)
                    ),
                RockBotLoot("Cavalry Lance", "Potion of Attack")
            )
            .Init("City Paper Bot",
                new State(
                    new SpawnOnDeath("The Machine Portal", PortalMinion),
                    new Prioritize(new Orbit(0.5, 4, 15, "City Steel Bot"), Home(0.3), new Wander(0.3)),
                    new Shoot(12, 3, 20, coolDown: 1000),
                    new Heal(8, "Rocks", 1000, chain: true)
                    ),
                ConstructLoot("Cavalry Lance", "Potion of Attack")
            )
            .Init("New Mysterious Crystal",
                new State(
                    new State("Idle",
                        new Taunt(0.05, "Break the crystal for great rewards...", "Help me..."),
                        new HpLessTransition(0.9999, "Instructions"),
                        new TimedTransition(10000, "Idle")
                        ),
                    new State("Instructions",
                        new Flash(0xffffffff, 2, 100),
                        new Taunt(true, "Fire upon this crystal with all your might!"),
                        new Taunt(true, "Gather a large group to smash it open!"),
                        new TimedTransition(3300, "Treasure")
                        ),
                    new State("Treasure",
                        new Taunt(true, "Sweet treasure awaits for powerful adventurers!"),
                        new TimedTransition(100, "Evaluation")
                        ),
                    new State("Evaluation",
                        new State("Comment1",
                            new Taunt(0.4, "Yes! Smash my prison for great rewards!", "Call all your friends to help you break the crystal!"),
                            new TimedTransition(5000, "Comment2")
                            ),
                        new State("Comment2",
                            new Taunt(0.3, "If you are not very strong, this could kill you",
                                "If you are not yet powerful, stay away from the crystal!", "New adventurers should stay away",
                                "That's the spirit. Lay your fire upon me.", "So close..."),
                            new TimedTransition(5000, "Comment3")
                            ),
                        new State("Comment3",
                            new Taunt(0.4, "I think you need more people..."),
                            new Shoot(10, 16, 22.5, 0, fixedAngle: 168.75, coolDown: 15000, coolDownOffset: 3000),
                            new TimedTransition(10000, "Comment2")
                            ),
                        new HpLessTransition(0.0075, "StartBreak"),
                        new TimedTransition(60000, "Fail")
                        ),
                    new State("Fail",
                        new Taunt("Perhaps you need a bigger group. Ask others to join you!"),
                        new Shoot(10, 16, 22.5, 0, fixedAngle: 168.75, coolDown: 100000),
                        new Heal(0, "Self", 1000),
                        new TimedTransition(5000, "Idle")
                        ),
                    new State("StartBreak",
                        new Taunt(true, "Come closer my children, and we will show you the meaning of our existence!",
                            "Come closer, let us feast upon your life force!"),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ChangeSize(-3, 80),
                        new Flash(0xff000000, 2, 10),
                        new TimedTransition(4050, "BreakCrystal")
                        ),
                    new State("BreakCrystal",
                        new Taunt(true, "This is your reward! Imagine what evil even Oryx needs to keep locked up!",
                            "Yes, yes! I'm free! Absorb my energy to achieve ascension!", "Free at last!"),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Shoot(10, 16, 22.5, 0, fixedAngle: 168.75, coolDown: 100000),
                        new Spawn("New Crystal Prisoner", 1, 1, 100000),
                        new Decay(200)
                        )
                    )
            )
            .Init("New Crystal Prisoner",
                new State(
                    new KeepAlive("New Crystal Prisoner Steed", 4, 3040),
                    new State("Freed",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new State("FreedQuiet", new TimedTransition(2000, "FreedSpeak")),
                        new State("FreedSpeak", new Taunt("I'm finally free! Yesss!!!")),
                        new TimedTransition(3650, "Spiral")
                        ),
                    new State("Spiral",
                        new PrisonerCircle(0.236, 0.52),
                        new Shoot(12, 4, 90, 0, fixedAngle: 315, coolDown: 1600),
                        new Shoot(12, 4, 90, 0, fixedAngle: 330, coolDown: 1600, coolDownOffset: 200),
                        new Shoot(12, 4, 90, 0, fixedAngle: 345, coolDown: 1600, coolDownOffset: 400),
                        new Shoot(12, 4, 90, 0, fixedAngle: 360, coolDown: 1600, coolDownOffset: 600),
                        new Shoot(12, 4, 90, 0, fixedAngle: 375, coolDown: 1600, coolDownOffset: 800),
                        new Shoot(12, 4, 90, 0, fixedAngle: 390, coolDown: 1600, coolDownOffset: 1000),
                        new Shoot(12, 4, 90, 0, fixedAngle: 405, coolDown: 1600, coolDownOffset: 1200),
                        new Shoot(12, 4, 90, 0, fixedAngle: 420, coolDown: 1600, coolDownOffset: 1400),
                        new Shoot(8.4, 1, projectileIndex: 5, coolDown: 800, coolDownOffset: 600),
                        new State("SpiralShield", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1200, "SpiralOpen")),
                        new State("SpiralOpen", new HpLessTransition(0.7, "SpiralEnd")),
                        new State("SpiralEnd", new TimedTransition(600, "ToClones"))
                        ),
                    new State("ToClones",
                        new Flash(0xff00ff00, 0.2, 15),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Follow(0.236, 10, 1),
                        new TimedTransition(3020, "Clones")
                        ),
                    new State("Clones",
                        new PrisonerClones("New Crystal Prisoner Clone", 8),
                        new Wander(0.632),
                        new Follow(0.047, 10, 0),
                        new Shoot(8.4, 2, 15, 0, coolDown: 1010),
                        new State("CloneShieldFirst", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1210, "CloneOpen")),
                        new State("CloneOpen", new TimedTransition(3030, "CloneShield")),
                        new State("CloneShield", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1010, "CloneOpen")),
                        new TimedTransition(13160, "ToShotguns")
                        ),
                    new State("ToShotguns",
                        new Flash(0xff00ff00, 0.2, 25),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Wander(0.632),
                        new TimedTransition(5050, "Shotguns")
                        ),
                    new State("Shotguns",
                        new BackAndForth(0.551, 6, centred: true),
                        new Shoot(12, 3, 15, 3, fixedAngle: 40, coolDown: 1620),
                        new Shoot(12, 3, 15, 3, fixedAngle: 220, coolDown: 1620),
                        new Shoot(12, 3, 15, 3, fixedAngle: 130, coolDown: 1620, coolDownOffset: 810),
                        new Shoot(12, 3, 15, 3, fixedAngle: 310, coolDown: 1620, coolDownOffset: 810),
                        new Shoot(8, 3, 120, 5, coolDown: 900),
                        new State("ShotgunShield", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1210, "ShotgunOpen")),
                        new State("ShotgunOpen", new HpLessTransition(0.25, "ShotgunEnd")),
                        new State("ShotgunEnd", new TimedTransition(600, "Stars")),
                        new TimedTransition(10100, "Stars")
                        ),
                    new State("Stars",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new ChangeSize(13, 260),
                        new Wander(0.047),
                        new Shoot(12, 9, 40, 2, fixedAngle: 400, coolDown: 2020, coolDownOffset: 200),
                        new Shoot(12, 9, 40, 2, fixedAngle: 420, coolDown: 2020, coolDownOffset: 605),
                        new Shoot(12, 9, 40, 2, fixedAngle: 410, coolDown: 2020, coolDownOffset: 1010),
                        new Shoot(12, 9, 40, 2, fixedAngle: 430, coolDown: 2020, coolDownOffset: 1415),
                        new Shoot(8.4, 1, projectileIndex: 5, coolDown: 700),
                        new State("StarShield", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1000, "StarOpen")),
                        new State("StarOpen"),
                        new TimedTransition(14000, "Shrink")
                        ),
                    new State("Shrink",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ChangeSize(-20, 100),
                        new TimedTransition(3000, "Spiral")
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Attack", 0.3), new ItemLoot("Potion of Defense", 0.3), new ItemLoot("Potion of Speed", 0.3),
                    new ItemLoot("Potion of Dexterity", 0.3), new ItemLoot("Potion of Vitality", 0.3), new ItemLoot("Potion of Wisdom", 0.3),
                    new ItemLoot("Crystal Sword", WhiteHero), new ItemLoot("Crystal Wand", WhiteHero), new ItemLoot("Crystal Mace", WhiteHero),
                    new ItemLoot("Cavalry Lance", WhiteHero), new ItemLoot("Mini Crystal Steed Pet Stone", Rare))
            )
            .Init("New Crystal Prisoner Clone",
                new State(
                    new Taunt(0.25, "I am everywhere and nowhere!"),
                    new State("Here",
                        new Prioritize(new StayCloseToSpawn(0.632, 12, true), new Wander(0.632)),
                        new Shoot(8.4, coolDown: 1420),
                        new TimedTransition(17000, "Fade"),
                        new EntityNotExistsTransition("New Crystal Prisoner", 30, "Fade")
                        ),
                    new State("Fade", new Vanish())
                    )
            )
            .Init("New Crystal Prisoner Steed",
                new State(
                    new State("Alive",
                        new Shoot(8.4, coolDown: 605, coolDownOffset: 800),
                        new EntityNotExistsTransition("New Crystal Prisoner", 30, "Gone"),
                        new State("Released",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Wander(3.11),
                            new TimedTransition(800, "ReleasedStill")
                            ),
                        new State("ReleasedStill",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(200, "Still")
                            ),
                        new State("Still", new TimedTransition(2000, "Run")),
                        new State("Run",
                            new Prioritize(new StayCloseToSpawn(0.768, 8, true), new Wander(0.768)),
                            new TimedTransition(2050, "Still")
                            )
                        ),
                    new State("Gone", new Vanish())
                    )
            )
            .Init("Hell White Demon",
                new State(
                    new SpawnOnDeath("Abyss of Demons Portal", PortalMinion),
                    Chase(0.768, 5.5, wander: 0.23),
                    new Shoot(10, 3, 30, coolDown: 600)
                    ),
                With(AdeptLoot("Doom's Emblem", "Potion of Attack"))
            )
            .Init("Hell Skeleton",
                new State(
                    new SpawnOnDeath("Undead Lair Portal", PortalMinion),
                    KeepAway(0.551, 4, 0.092),
                    new Shoot(15, 2, 180, angleOffset: 90, coolDown: 1600, coolDownOffset: 1),
                    new Shoot(15, 2, 180, angleOffset: 75, coolDown: 1600, coolDownOffset: 801),
                    new Shoot(15, 2, 180, angleOffset: 105, coolDown: 1600, coolDownOffset: 801)
                    ),
                AdeptLoot("Doom's Emblem", "Potion of Defense")
            )
            .Init("Hell Ghost",
                new State(
                    KeepAway(0.4, 4, 0.407),
                    new Shoot(14, coolDown: 1000)
                    ),
                AdeptLoot("Doom's Emblem", "Potion of Vitality")
            )
            .Init("Hell Dog 1",
                new State(
                    new Prioritize(new Charge(1.2, 8, coolDown: 2500), Home(0.25), new Wander(0.25)),
                    new Shoot(15, 3, 25, predictive: 1, coolDown: 1400)
                    ),
                AdeptLoot("Doom's Emblem", "Potion of Attack")
            )
            .Init("Hell Dog 2",
                new State(
                    new SpawnOnDeath("Abyss of Demons Portal", PortalHeavy),
                    new Prioritize(new Charge(1.2, 8, coolDown: 3000), Home(0.1), new Wander(0.23)),
                    new Shoot(15, 4, 25, predictive: 1, coolDown: 1000)
                    ),
                AdeptHeavyLoot("Doom's Emblem", "Potion of Attack", "Potion of Defense", "Potion of Vitality")
            )
            .Init("Hell Dragon",
                new State(
                    new SpawnOnDeath("Toxic Sewers Portal", PortalMinion),
                    new Prioritize(new Follow(0.407, acquireRange: 14, range: 4), Home(0.1), new Wander(-0.097)),
                    new ShootTurning(25, 1, projectileIndex: 0, startAngle: 15, turn: 15, coolDown: 200),
                    new ShootTurning(25, 3, 15, 0, startAngle: 135, turn: 15, coolDown: 200),
                    new ShootTurning(25, 2, 15, 0, startAngle: 247.5, turn: 15, coolDown: 200)
                    ),
                AdeptHeavyLoot("Doom's Emblem", "Potion of Attack", "Potion of Defense", "Potion of Vitality")
            )
            .Init("Hell Dog 3",
                new State(
                    new SpawnOnDeath("Manor of the Immortals Portal", PortalHeavy),
                    new Prioritize(new Charge(1.2, 8, coolDown: 3000), Home(0.25), new Wander(0.047)),
                    new Shoot(15, 1, coolDown: 250),
                    new Shoot(15, 6, 40, coolDown: 4000)
                    ),
                AdeptHeavyLoot("Doom's Emblem", "Potion of Attack", "Potion of Defense", "Potion of Vitality")
            )
            .Init("Hell Skull",
                new State(
                    new SpawnOnDeath("Lair of Shaitan Portal", PortalHeavy),
                    new State("Idle", Roam(0.002), new PlayerWithinTransition(10, "Stream")),
                    new State("Stream",
                        Chase(0.317, 5, wander: 0.002),
                        new Shoot(15, 4, 90, 1, coolDown: 5000),
                        new Shoot(15, 1, coolDown: 1800, coolDownOffset: 1),
                        new Shoot(15, 2, 30, coolDown: 1800, coolDownOffset: 201),
                        new Shoot(15, 2, 60, coolDown: 1800, coolDownOffset: 401),
                        new Shoot(15, 2, 90, coolDown: 1800, coolDownOffset: 601),
                        new Shoot(15, 2, 60, coolDown: 1800, coolDownOffset: 801),
                        new Shoot(15, 2, 30, coolDown: 1800, coolDownOffset: 1001),
                        new Shoot(15, 1, coolDown: 1800, coolDownOffset: 1201)
                        )
                    ),
                AdeptHeavyLoot("Doom's Emblem", "Potion of Attack", "Potion of Defense", "Potion of Vitality")
            )
            .Init("Sprite Forest God",
                new State(
                    Roam(0.23),
                    new Shoot(14, 4, 10, 0, coolDown: 1000),
                    new Shoot(14, 1, projectileIndex: 1, predictive: 1, coolDown: 1000),
                    new Reproduce("Sprite Forest Child", 5, 5, coolDown: 5000)
                    ),
                With(AdeptLoot("Celestial Recurve", "Potion of Speed"))
            )
            .Init("Sprite Forest Child",
                new State(
                    new Prioritize(new Protect(0.4, "Sprite Forest God", protectionRange: 1), Home(0.2), new Wander(0.23))
                    )
            )
            .Init("Sprite Forest Fire God",
                new State(
                    new SpawnOnDeath("Abyss of Demons Portal", PortalMinion),
                    Roam(0.09),
                    new ShootTurning(28, 4, 30, 0, turn: 20, coolDown: 600),
                    new Shoot(10, 1, projectileIndex: 1, coolDown: 1200),
                    new Shoot(10, 1, projectileIndex: 2, coolDown: 1200),
                    new Shoot(10, 1, projectileIndex: 3, coolDown: 1200)
                    ),
                AdeptLoot("Celestial Recurve", "Potion of Dexterity")
            )
            .Init("Sprite Forest Poison God",
                new State(
                    new SpawnOnDeath("Toxic Sewers Portal", PortalMinion),
                    Roam(0.09),
                    new Shoot(12, 4, 10, 0, coolDown: 1000),
                    new Shoot(12, 1, projectileIndex: 1, coolDown: 1000)
                    ),
                AdeptLoot("Celestial Recurve", "Potion of Vitality")
            )
            .Init("Sprite Forest Electric God",
                new State(
                    new SpawnOnDeath("Mad Lab Portal", PortalMinion),
                    Roam(0.09),
                    new State("Fans",
                        new Shoot(11, 4, 8, 0, coolDown: 400),
                        new TimedTransition(1200, "Between")
                        ),
                    new State("Between", new TimedTransition(5800, "Fans")),
                    new Shoot(14, 2, 180, 1, coolDown: 1200, coolDownOffset: 200)
                    ),
                AdeptLoot("Celestial Recurve", "Potion of Speed")
            )
            .Init("Sprite Forest Dark God",
                new State(
                    new SpawnOnDeath("Puppet Theatre Portal", PortalMinion),
                    Roam(0.09),
                    new Shoot(9, 4, 15, 0, coolDown: 1000),
                    new Shoot(10, 1, projectileIndex: 1, coolDown: 1400, coolDownOffset: 200)
                    ),
                AdeptLoot("Celestial Recurve", "Potion of Dexterity")
            )
            .Init("Sprite Forest Nature God",
                new State(
                    Roam(0.09),
                    new Shoot(9, 4, 20, 0, coolDown: 800, coolDownOffset: 1),
                    new Shoot(9, 1, projectileIndex: 1, angleOffset: 180, coolDown: 800, coolDownOffset: 401)
                    ),
                AdeptLoot("Celestial Recurve", "Potion of Vitality")
            )
            .Init("Sprite Forest Dog",
                new State(
                    new SpawnOnDeath("Glowing Portal", PortalMinion),
                    new State("Chase",
                        Chase(0.4, 3, wander: 0.137),
                        new Shoot(15, 3, 10, coolDown: 800),
                        new TimedTransition(3000, "Distracted", true)
                        ),
                    new State("Distracted",
                        new Shoot(15, 3, 10, coolDown: 800),
                        new TimedTransition(1000, "Chase")
                        )
                    ),
                AdeptLoot("Celestial Recurve", "Potion of Speed")
            )
            .Init("Hallows Banshee",
                new State(
                    new SpawnOnDeath("Mad Lab Portal", PortalMinion),
                    Chase(0.506, 4, wander: 0.092),
                    new Shoot(15, 4, 12, 0, coolDown: 1200),
                    new Shoot(15, 1, projectileIndex: 1, predictive: 1, coolDown: 1600, coolDownOffset: 400)
                    ),
                AdeptLoot("Mace of the Pumpkin Effigy", "Potion of Dexterity")
            )
            .Init("Hallows Wraith",
                new State(
                    new SpawnOnDeath("Puppet Theatre Portal", PortalMinion),
                    Chase(0.23, 7, wander: 0.092),
                    new Shoot(15, 7, 25, 0, coolDown: 1200),
                    new Shoot(15, 1, projectileIndex: 1, coolDown: 1600, coolDownOffset: 200)
                    ),
                AdeptLoot("Mace of the Pumpkin Effigy", "Potion of Vitality")
            )
            .Init("Hallows Skeleton",
                new State(
                    new SpawnOnDeath("Undead Lair Portal", PortalMinion),
                    Chase(0.182, 3.5, wander: 0.092),
                    new State("Waiting", new PlayerWithinTransition(7, "Warning")),
                    new State("Warning",
                        new Flash(0xffffffff, 0.5, 1),
                        new TimedTransition(600, "Fan")
                        ),
                    new State("Fan",
                        new Shoot(7, 3, 10, coolDown: 600),
                        new TimedTransition(1000, "Single")
                        ),
                    new State("Single",
                        new Shoot(7, 1, coolDown: 400),
                        new NoPlayerWithinTransition(9, "Waiting")
                        )
                    ),
                AdeptLoot("Mace of the Pumpkin Effigy", "Potion of Wisdom")
            )
            .Init("Hallows Werewolf",
                new State(
                    new SpawnOnDeath("Snake Pit Portal", PortalHeavy),
                    new State("Normal",
                        Chase(0.407, 3.5, wander: 0.092),
                        new Shoot(15, 3, 16, 0, coolDown: 1000),
                        new HpLessTransition(0.95, "Berserk")
                        ),
                    new State("Berserk",
                        new ConditionalEffect(ConditionEffectIndex.Berserk),
                        new Flash(0xffff0000, 0.5, 10),
                        Chase(0.5, 2),
                        new Shoot(15, 5, 12, 1, coolDown: 900),
                        new TimedTransition(5000, "Calm")
                        ),
                    new State("Calm",
                        Chase(0.407, 3.5, wander: 0.092),
                        new Shoot(15, 3, 16, 0, coolDown: 1000),
                        new TimedTransition(4000, "Berserk")
                        )
                    ),
                AdeptHeavyLoot("Mace of the Pumpkin Effigy", "Potion of Dexterity", "Potion of Vitality", "Potion of Wisdom")
            )
            .Init("Hallows Beholder",
                new State(
                    Chase(0.542, 5.5, wander: 0.092),
                    new Shoot(15, 1, projectileIndex: 0, coolDown: 400),
                    new Shoot(15, 6, 72, 1, coolDown: 4000)
                    ),
                AdeptLoot("Mace of the Pumpkin Effigy", "Potion of Wisdom")
            )
            .Init("Hallows Brute",
                new State(
                    Chase(0.506, 3, wander: 0.092),
                    new Shoot(15, 4, 90, 0, angleOffset: 45, coolDown: 600),
                    new Shoot(15, 2, 90, 1, coolDown: 2000)
                    ),
                AdeptLoot("Mace of the Pumpkin Effigy", "Potion of Dexterity")
            )
            .Init("Hallows Ghost God",
                new State(
                    new SpawnOnDeath("Undead Lair Portal", PortalMinion),
                    Chase(0.768, 5.5, wander: 0.23),
                    new Shoot(13.5, 7, 25, coolDown: 1800, coolDownOffset: 1),
                    new Shoot(13.5, 7, 25, coolDown: 1800, coolDownOffset: 801)
                    ),
                With(AdeptLoot("Mace of the Pumpkin Effigy", "Potion of Speed"))
            )
            .Init("Hallows Horseman",
                new State(
                    new SpawnOnDeath("Haunted Cemetery Portal", PortalHero),
                    new State("Idle",
                        new Prioritize(new StayCloseToSpawn(0.2, 2), new Wander(0.317)),
                        new PlayerWithinTransition(5, "Fight"),
                        new HpLessTransition(1, "Fight")
                        ),
                    new State("Rest",
                        new Prioritize(new StayCloseToSpawn(0, 1), new Wander(0)),
                        new PlayerWithinTransition(23, "Fight")
                        ),
                    new State("Fight",
                        new HorsemanRide("Gallop", "Trot"),
                        new NoPlayerWithinTransition(24, "Rest"),
                        HorsemanRides("1", 0.58, "Stand 1"),
                        HorsemanStand("Stand 1", "Ride 2"),
                        HorsemanRides("2", 0.33, "Stand 2"),
                        HorsemanStand("Stand 2", "Ride 3"),
                        HorsemanRides("3", 0, null)
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Attack", 0.5), new ItemLoot("Potion of Defense", 0.5),
                    new ItemLoot("Potion of Dexterity", 0.5), new ItemLoot("Potion of Vitality", 0.5),
                    new ItemLoot("Mace of the Pumpkin Effigy", WhiteHero), new ItemLoot("Headless Rider Skin", 0.01))
            )
            .Init("Deep Sea Squid",
                new State(
                    new SpawnOnDeath("Ocean Trench Portal", PortalMinion),
                    new State("Spray",
                        Chase(0.137, 8, wander: 0.047),
                        new Shoot(9, 3, 9, 1, coolDown: 200),
                        new TimedTransition(3000, "Shotgun")
                        ),
                    new State("Shotgun",
                        Chase(0.137, 8, wander: 0.047),
                        new Shoot(15, 7, 18, 0, coolDown: 1500),
                        new TimedTransition(4500, "Spray")
                        )
                    ),
                VeteranLoot("Cloak of the Deep", "Potion of Attack", "Potion of Mana")
            )
            .Init("Deep Sea Hydra",
                new State(
                    new SpawnOnDeath("Davy Jones' Locker Portal", PortalMinion),
                    Chase(0.326, 6, wander: 0.137),
                    new Shoot(15, 1, projectileIndex: 0, predictive: 1, coolDown: 600),
                    new Shoot(15, 5, 20, 1, angleOffset: 60, coolDown: 2800),
                    new Shoot(15, 5, 20, 2, angleOffset: -60, coolDown: 2800)
                    ),
                VeteranLoot("Cloak of the Deep", "Potion of Mana", "Potion of Vitality")
            )
            .Init("Deep Sea Siren",
                new State(
                    new State("Song",
                        Roam(0.137),
                        new Shoot(28, 5, 72, 1, coolDown: 1400),
                        new PlayerWithinTransition(9.5, "Dash")
                        ),
                    new State("Dash",
                        new Charge(1.0, 10, coolDown: 4000),
                        new TimedTransition(800, "Fight")
                        ),
                    new State("Fight",
                        Chase(0.245, 5, wander: 0.137),
                        new Shoot(15, 5, 9, 0, coolDown: 1000),
                        new NoPlayerWithinTransition(14, "Song")
                        )
                    ),
                VeteranLoot("Cloak of the Deep", "Potion of Attack", "Potion of Mana")
            )
            .Init("Deep Sea Kraken",
                new State(
                    new SpawnOnDeath("Parasite Chambers Portal", PortalHeavy),
                    new Shoot(28, 6, 60, 6, coolDown: 1830),
                    new Shoot(28, 6, 60, 7, angleOffset: 30, coolDown: 1830),
                    new State("Idle", Roam(0.137), new PlayerWithinTransition(9.5, "Combat")),
                    new State("Combat",
                        Chase(0.25, 6),
                        new Shoot(15, 1, projectileIndex: 0, coolDown: 1600),
                        new Shoot(15, 1, projectileIndex: 1, coolDown: 1600),
                        new Shoot(15, 1, projectileIndex: 2, coolDown: 1600),
                        new Shoot(15, 1, projectileIndex: 3, coolDown: 1600),
                        new Shoot(15, 1, projectileIndex: 4, coolDown: 1600),
                        new Shoot(15, 1, projectileIndex: 5, coolDown: 1600),
                        new NoPlayerWithinTransition(14, "Idle")
                        )
                    ),
                VeteranHeavyLoot("Cloak of the Deep", "Potion of Mana", "Potion of Vitality")
            )
            .Init("Deep Sea Jellyfish",
                new State(
                    new SpawnOnDeath("Cnidarian Reef Portal", PortalMinion),
                    Chase(0.416, 2.5, wander: 0.047, skip: 0.093),
                    new Shoot(15, 1, projectileIndex: 0, predictive: 1, coolDown: 1000),
                    new State("Tentacles",
                        new Shoot(15, 5, 72, 1, coolDown: 600),
                        new Shoot(15, 5, 72, 2, coolDown: 600),
                        new TimedTransition(4000, "Still")
                        ),
                    new State("Still", new TimedTransition(2000, "Tentacles"))
                    ),
                VeteranLoot("Cloak of the Deep", "Potion of Attack", "Potion of Mana")
            )
            .Init("Deep Sea Submarine",
                new State(
                    new SpawnOnDeath("High Tech Terror Portal", PortalHero),
                    new State("Active",
                        new Prioritize(new StayBack(0.497, 7.5), new Orbit(0.497, 7.5, 14), Home(0.2), new Swirl(0.083, 0.38, targeted: false)),
                        new Shoot(15, 3, 12, 3, coolDown: 1000),
                        new Shoot(15, 3, 10, 2, coolDown: 1000, coolDownOffset: 500),
                        new TimedTransition(6000, "Idle")
                        ),
                    new State("Idle",
                        new Swirl(0.083, 0.38, targeted: false),
                        new Shoot(15, 4, 8, 0, fixedAngle: 45, coolDown: 9999),
                        new Shoot(15, 4, 8, 0, fixedAngle: 135, coolDown: 9999),
                        new Shoot(15, 4, 8, 0, fixedAngle: 225, coolDown: 9999),
                        new Shoot(15, 4, 8, 0, fixedAngle: 315, coolDown: 9999),
                        new TimedTransition(2500, "Active")
                        )
                    ),
                VeteranHeroLoot("Cloak of the Deep", "Potion of Attack", "Potion of Mana")
            )
            .Init("New Corsair Crab",
                new State(
                    Roam(0.146),
                    new Shoot(30, 5, 72, 0, coolDown: 2000),
                    new State("Rings",
                        new PlayerWithinTransition(10, "Beams"),
                        new HpLessTransition(0.5, "Enraged")
                        ),
                    new State("Beams",
                        new Shoot(10.8, 4, 90, 1, coolDown: 800),
                        new Shoot(10.8, 4, 90, 2, coolDown: 800),
                        new Shoot(10.8, 4, 90, 3, coolDown: 800),
                        new NoPlayerWithinTransition(11, "Rings"),
                        new HpLessTransition(0.5, "Enraged")
                        ),
                    new State("Enraged",
                        new Flash(0xffff0000, 0.2, 5),
                        new ConditionalEffect(ConditionEffectIndex.Armored, true),
                        new Shoot(16, 12, 30, 0, fixedAngle: 0, coolDown: 1400),
                        new Shoot(10.8, 4, 90, 1, fixedAngle: 45, coolDown: 600),
                        new Shoot(12, 3, 35, 4, coolDown: 1200)
                        )
                    ),
                VeteranHeroLoot("Cloak of the Deep", "Potion of Mana", "Potion of Vitality")
            )
            .Init("Carboniferous Mantis",
                new State(
                    new SpawnOnDeath("Moonlight Village Portal", PortalMinion),
                    new State("Waves",
                        new Prioritize(Home(0.08), new Wander(0.08)),
                        new Shoot(11.3, 5, 20, 1, coolDown: 1000),
                        new PlayerWithinTransition(8, "Converge")
                        ),
                    new State("Converge",
                        new Prioritize(new Follow(0.59, acquireRange: 8, range: 6), new Follow(0.59, acquireRange: 6, range: 3, skip: 0.8),
                            Home(0.08), new Wander(0.08)),
                        new PatternShoot(600, new[]
                        {
                            new[] { new PatternShot(0, 15, 0.2, -1.5), new PatternShot(0, 15, -0.3, -1.0),
                                new PatternShot(0, -15, 0.2, 1.5), new PatternShot(0, -15, -0.3, 1.0) }
                        }, new[] { 0 }, 200, range: 8),
                        new NoPlayerWithinTransition(8.5, "Waves")
                        )
                    ),
                VeteranLoot("Evolutionary Records", "Potion of Mana", "Potion of Speed")
            )
            .Init("Carboniferous Dinosaur",
                new State(
                    new SpawnOnDeath("Secluded Thicket Portal", PortalMinion),
                    new Prioritize(new Follow(0.89, acquireRange: 7, range: 4), Home(0.08), new Wander(0.08)),
                    new Shoot(8.2, 6, 15, 0, coolDown: 1210),
                    new Shoot(8.2, 6, 15, 1, angleOffset: 10, coolDown: 1210, coolDownOffset: 400)
                    ),
                VeteranLoot("Evolutionary Records", "Potion of Dexterity", "Potion of Mana")
            )
            .Init("Carboniferous Flytrap",
                new State(
                    Roam(0.1),
                    new State("Volley",
                        new Shoot(11, 3, 10, 3, coolDownOffset: 1, coolDown: 800),
                        new Shoot(11, 3, 10, 3, angleOffset: 120, coolDownOffset: 1, coolDown: 800),
                        new Shoot(11, 3, 10, 3, angleOffset: -120, coolDownOffset: 1, coolDown: 800),
                        new State("Burst", new RandomTransition(0, "One", "One", "One", "One", "One", "One", "One", "One", "One",
                            "Two", "Two", "Two", "Two", "Two", "Two", "Two", "Three", "Three", "Three", "Four")),
                        new State("One", new TimedTransition(200, "Rest")),
                        new State("Two", new TimedTransition(1000, "Rest")),
                        new State("Three", new TimedTransition(1800, "Rest")),
                        new State("Four", new TimedTransition(2600, "Rest"))
                        ),
                    new State("Rest",
                        new State("RestPick", new RandomTransition(0, "Rest1", "Rest2", "Rest3", "Rest4", "Rest5")),
                        new State("Rest1", new TimedTransition(3600, "Volley")),
                        new State("Rest2", new TimedTransition(8100, "Volley")),
                        new State("Rest3", new TimedTransition(10100, "Volley")),
                        new State("Rest4", new TimedTransition(19600, "Volley")),
                        new State("Rest5", new TimedTransition(30500, "Volley"))
                        )
                    ),
                VeteranLoot("Evolutionary Records", "Potion of Dexterity", "Potion of Speed")
            )
            .Init("Carboniferous Flytrap Minion",
                new State(
                    Chase(0.3, 3),
                    new Shoot(14, 1, projectileIndex: 1, coolDown: 1200),
                    new Shoot(7, 2, 20, 2, coolDown: 2000),
                    new Decay(30000)
                    )
            )
            .Init("Carboniferous Spider",
                new State(
                    new SpawnOnDeath("The Tavern Portal", PortalMinion),
                    new Prioritize(new Follow(0.41, acquireRange: 9, range: 2.4, skip: 0.51), Home(0.19), new Wander(0.19)),
                    new Shoot(17, 5, 72, 0, fixedAngle: -8, coolDown: 800),
                    new Shoot(17, 5, 72, 0, fixedAngle: 0, coolDown: 800),
                    new Shoot(17, 5, 72, 0, fixedAngle: 8, coolDown: 800),
                    new Shoot(6.5, 5, 12, 1, coolDown: 3420),
                    new Shoot(6.5, 5, 12, 1, angleOffset: 120, coolDown: 3420),
                    new Shoot(6.5, 5, 12, 1, angleOffset: -120, coolDown: 3420)
                    ),
                VeteranLoot("Evolutionary Records", "Potion of Dexterity", "Potion of Mana")
            )
            .Init("Carboniferous Spider Minion",
                new State(
                    new State("Alive",
                        OneHp(1200),
                        Chase(0.4, 2),
                        new Shoot(15, coolDown: 1500)
                        ),
                    Dying(),
                    new Decay(30000)
                    )
            )
            .Init("Carboniferous Bush Monster",
                new State(
                    new SpawnOnDeath("Tomb of the Ancients Portal", PortalMinion),
                    new Prioritize(new Follow(0.86, acquireRange: 10, range: 8), Home(0.19), new Wander(0.19)),
                    new Shoot(11, 8, 45, 0, coolDown: 1000),
                    new Shoot(11, 8, 45, 1, coolDown: 1000),
                    new Shoot(11, 3, 8, 1, coolDown: 1000)
                    ),
                VeteranLoot("Evolutionary Records", "Potion of Dexterity", "Potion of Mana")
            )
            .Init("Carboniferous Dragonfly",
                new State(
                    new SpawnOnDeath("Lair of Draconis Portal", PortalHeavy),
                    new State("Look",
                        Roam(0.14),
                        new Shoot(1, 1, projectileIndex: 2, fixedAngle: 0, coolDown: 200),
                        new PlayerWithinTransition(12, "Hunt")
                        ),
                    new State("Hunt",
                        new Prioritize(new Follow(0.95, acquireRange: 10, range: 2), Home(0.14), new Wander(0.14)),
                        new Shoot(1, 1, projectileIndex: 2, fixedAngle: 0, coolDown: 200),
                        new TimedTransition(1620, "Stalk")
                        ),
                    new State("Stalk",
                        new Prioritize(new Follow(0.95, acquireRange: 10, range: 2), Home(0.14), new Wander(0.14)),
                        new Shoot(1, 1, projectileIndex: 2, fixedAngle: 0, coolDown: 200),
                        new PlayerWithinTransition(10, "Lines")
                        ),
                    new State("Lines",
                        new Shoot(11.3, 3, 25, 3, coolDown: 10000, coolDownOffset: 1),
                        new Shoot(11.3, 3, 25, 3, coolDown: 10000, coolDownOffset: 201),
                        new Shoot(11.3, 3, 25, 3, coolDown: 10000, coolDownOffset: 401),
                        new Shoot(11.3, 3, 25, 3, coolDown: 10000, coolDownOffset: 601),
                        new Shoot(11.3, 3, 25, 3, coolDown: 10000, coolDownOffset: 801),
                        new TimedTransition(1000, "Hunt")
                        )
                    ),
                VeteranLoot("Evolutionary Records", "Potion of Mana", "Potion of Speed")
            )
            .Init("New Sting Spider",
                new State(
                    new SpawnOnDeath("The Crawling Depths", PortalHero),
                    new Prioritize(new Follow(0.79, acquireRange: 9, range: 2.2, skip: 0.13), Home(0.19), new Wander(0.19)),
                    new Shoot(11, 1, 0, 0, coolDown: 1600),
                    new Shoot(11, 2, 10, 1, coolDown: 1600),
                    new Shoot(11, 2, 20, 2, coolDown: 1600),
                    new State("Bite", new HpLessTransition(0.55, "Spiral")),
                    new State("Spiral",
                        new State("SpinBack",
                            new ShootTurning(16, 2, 180, 3, startAngle: 345, turn: -15, coolDown: 200),
                            new TimedTransition(2600, "PauseBack")
                            ),
                        new State("PauseBack", new Flash(0x000000, 0.8, 1), new TimedTransition(600, "SpinOn")),
                        new State("SpinOn",
                            new ShootTurning(16, 2, 180, 3, startAngle: 15, turn: 15, coolDown: 200),
                            new TimedTransition(2600, "PauseOn")
                            ),
                        new State("PauseOn", new Flash(0x000000, 0.8, 1), new TimedTransition(600, "SpinBack"))
                        )
                    ),
                VeteranHeroLoot("Evolutionary Records", "Potion of Mana", "Potion of Wisdom")
            )
            .Init("Sanguine Thorn",
                new State(
                    new CircleHome(2.86, 2.64, reverse: true),
                    new Shoot(9, 3, 120, 0, coolDownOffset: 1, coolDown: 3600),
                    new Shoot(9, 3, 120, 1, coolDownOffset: 1, coolDown: 3600),
                    new Shoot(9, 4, 90, 0, coolDownOffset: 810, coolDown: 3600),
                    new Shoot(9, 4, 90, 1, coolDownOffset: 810, coolDown: 3600),
                    new Shoot(9, 6, 60, 0, coolDownOffset: 1620, coolDown: 3600),
                    new Shoot(9, 6, 60, 1, coolDownOffset: 1620, coolDown: 3600),
                    new State("Wait", new TimedTransition(3230, "Mark")),
                    new State("Mark", new SpawnAt("Sanguine Thorn Emitter", 0, 0), new TimedTransition(200, "Wait"))
                    ),
                VeteranLoot("Bloodbath Blade", "Potion of Attack", "Potion of Life", "Potion of Wisdom")
            )
            .Init("Sanguine Thorn Emitter",
                new State(
                    new State("Up", new TimedTransition(200, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Sanguine Ooze",
                new State(
                    new SpawnOnDeath("Parasite Chambers Portal", PortalMinion),
                    Chase(0.77, 1, 10, 0.23),
                    new State("Idle", new PlayerWithinTransition(10, "Puddles")),
                    new State("Fans",
                        new WeightedFan(11, new[] { new[] { 0, 5, 9.0, 1 }, new[] { 1, 4, 9.0, 1 } }, 600, 1),
                        new NoPlayerWithinTransition(12, "Idle"),
                        new State("FansMin", new TimedTransition(4200, "FansMore")),
                        new State("FansMore", new TimedTransition(3600, "Choose", true))
                        ),
                    new State("Puddles",
                        new StepToss("Sanguine Ooze Puddle", 30, 3.3, 7.2, 400, 1),
                        new NoPlayerWithinTransition(12, "Idle"),
                        new State("PuddlesMin", new TimedTransition(800, "PuddlesMore")),
                        new State("PuddlesMore", new TimedTransition(5600, "Choose", true))
                        ),
                    new State("Choose", new RandomTransition(0, "Fans", "Puddles"))
                    ),
                VeteranLoot("Bloodbath Blade", "Potion of Attack", "Potion of Life", "Potion of Wisdom")
            )
            .Init("Sanguine Ooze Puddle",
                new State(new OozePuddle(1.25, 10, 0.75, 25, 200, 25, ConditionEffectIndex.Slowed, 3000, 7270))
            )
            .Init("New Scout Colony",
                new State(
                    new Grenade(2, 150, 10, coolDown: 2000),
                    new Spawn("pD Blob Scout", 4, 0.5, refill: 8000),
                    new Spawn("pD Blob Guardian", 2, 0.5, refill: 12000),
                    new SpawnOnDeath("Parasite Chambers Portal", 1.0)
                    )
            )
            .Init("Sanguine Hound",
                new State(
                    new SpawnOnDeath("The Crawling Depths", PortalMinion),
                    Chase(0.86, 2, 12, 0.23),
                    HoundVolley("Volley1", new TimedTransition(1010, "Volley2")),
                    HoundVolley("Volley2", new TimedTransition(1010, "Volley3")),
                    HoundVolley("Volley3", new TimedTransition(400, "Howl")),
                    new State("Howl",
                        new ShootTurning(12, 4, 90, 1, randomEach: true, coolDownOffset: 1, coolDown: 99999),
                        new ShootTurning(12, 9, 40, 1, randomEach: true, coolDownOffset: 200, coolDown: 99999),
                        new ShootTurning(12, 4, 90, 1, randomEach: true, coolDownOffset: 400, coolDown: 99999),
                        new TimedTransition(1790, "Volley1")
                        )
                    ),
                VeteranLoot("Bloodbath Blade", "Potion of Attack", "Potion of Life", "Potion of Wisdom")
            )
            .Init("Sanguine Treant",
                new State(
                    Chase(0.227, 1, 8, 0.133),
                    new State("Spin", new RandomTransition(0, "Clockwise", "Anticlockwise")),
                    new State("Clockwise",
                        new ShootTurning(30, 2, 9, 0, startAngle: 15.5, turn: 20, coolDown: 400),
                        new ShootTurning(30, 2, 9, 0, startAngle: 135.5, turn: 20, coolDown: 400),
                        new ShootTurning(30, 2, 9, 0, startAngle: 255.5, turn: 20, coolDown: 400),
                        new TimedTransition(1300, "Fans")
                        ),
                    new State("Anticlockwise",
                        new ShootTurning(30, 2, 9, 1, startAngle: 335.5, turn: -20, coolDown: 400),
                        new ShootTurning(30, 2, 9, 1, startAngle: 95.5, turn: -20, coolDown: 400),
                        new ShootTurning(30, 2, 9, 1, startAngle: 215.5, turn: -20, coolDown: 400),
                        new TimedTransition(1300, "Fans")
                        ),
                    new State("Fans",
                        new Shoot(11, 5, 9, 2, coolDownOffset: 1120, coolDown: 99999),
                        new Shoot(11, 5, 9, 2, coolDownOffset: 2130, coolDown: 99999),
                        new Shoot(11, 5, 9, 2, coolDownOffset: 3140, coolDown: 99999),
                        new TimedTransition(4350, "Spin")
                        )
                    ),
                VeteranLoot("Bloodbath Blade", "Potion of Attack", "Potion of Life", "Potion of Wisdom")
            )
            .Init("Sanguine Archer",
                new State(
                    new SpawnOnDeath("Puppet Encore Portal", PortalMinion),
                    new Prioritize(new StayBack(0.12, 6), new Follow(0.75, acquireRange: 10, range: 7), Home(0.11), new Wander(0.11)),
                    new PairAround(9, 0, 28, 49, 3200, 1),
                    new PairAround(9, 0, 28, 49, 3200, 200),
                    new PairAround(9, 0, 28, 49, 3200, 400),
                    new PairAround(9, 0, 28, 49, 3200, 600),
                    new PairAround(9, 0, 28, 49, 3200, 800),
                    new PairAround(9, 0, 28, 49, 3200, 1000),
                    new PairAround(9, 0, 28, 49, 3200, 1200),
                    new PairAround(9, 0, 28, 49, 3200, 1400),
                    new Shoot(9, 3, 9, 1, coolDownOffset: 1800, coolDown: 3200)
                    ),
                VeteranLoot("Bloodbath Blade", "Potion of Attack", "Potion of Life", "Potion of Wisdom")
            )
            .Init("Sanguine Harpy",
                new State(
                    new SpawnOnDeath("Lair of Shaitan Portal", PortalMinion),
                    new State("Flash",
                        new Flash(0xFF0000, 0.5, 2),
                        new Prioritize(new StayCloseToSpawn(0.11, 2, true), new Wander(0.11)),
                        new TimedTransition(1000, "Ring")
                        ),
                    new State("Ring",
                        new Prioritize(new StayCloseToSpawn(0.11, 2, true), new Wander(0.11)),
                        new Shoot(7, 12, 30, 1, coolDownOffset: 1, coolDown: 99999),
                        new TimedTransition(1420, "Sweep")
                        ),
                    new State("Sweep",
                        new Prioritize(new StayCloseToSpawn(0.11, 2, true), new Wander(0.11)),
                        new Shoot(9, 2, 10, 0, angleOffset: -34.5, coolDownOffset: 1, coolDown: 99999),
                        new Shoot(9, 2, 10, 0, angleOffset: -23, coolDownOffset: 200, coolDown: 99999),
                        new Shoot(9, 2, 10, 0, angleOffset: -11.5, coolDownOffset: 400, coolDown: 99999),
                        new Shoot(9, 2, 10, 0, angleOffset: 0, coolDownOffset: 600, coolDown: 99999),
                        new Shoot(9, 2, 10, 0, angleOffset: 11.5, coolDownOffset: 800, coolDown: 99999),
                        new Shoot(9, 2, 10, 0, angleOffset: 23, coolDownOffset: 1000, coolDown: 99999),
                        new TimedTransition(1630, "Dash")
                        ),
                    new State("Dash",
                        new Follow(1.67, acquireRange: 12, range: 1),
                        new TimedTransition(600, "Flash")
                        )
                    ),
                VeteranLoot("Bloodbath Blade", "Potion of Attack", "Potion of Life", "Potion of Wisdom")
            )
            .Init("Sanguine Ghoul",
                new State(
                    new SpawnOnDeath("Tomb of the Ancients Portal", PortalMinion),
                    Chase(0.587, 3, 10, 0.03),
                    new Shoot(9, 5, 39, 0, coolDownOffset: 1, coolDown: 4040),
                    new Shoot(9, 5, 26, 0, coolDownOffset: 810, coolDown: 4040),
                    new Shoot(9, 5, 13, 0, coolDownOffset: 1620, coolDown: 4040),
                    new Grenade(2.5, 150, 10, coolDown: 4040, flightMs: 1400, effect: ConditionEffectIndex.Slowed, effectMs: 2000, coolDownOffset: 2420),
                    new Grenade(2.5, 150, 10, coolDown: 4040, flightMs: 1400, effect: ConditionEffectIndex.Slowed, effectMs: 2000, coolDownOffset: 3640)
                    ),
                VeteranLoot("Bloodbath Blade", "Potion of Attack", "Potion of Life", "Potion of Wisdom")
            )
            .Init("Floral Sunflower",
                new State(
                    new SpawnOnDeath("Infernal Abyss of Demons Portal", PortalMinion),
                    new Prioritize(new Follow(0.768, 10, 3.5, skip: 0.45), Home(0.1), new Wander(0.1)),
                    new State("Pick", new RandomTransition(0, "Clockwise", "Back")),
                    new State("Clockwise",
                        new Shoot(9, 6, 60, 0, angleOffset: 12, coolDownOffset: 1, coolDown: 99999),
                        new Shoot(9, 6, 60, 0, angleOffset: 24, coolDownOffset: 401, coolDown: 99999),
                        new Shoot(9, 6, 60, 0, angleOffset: 36, coolDownOffset: 801, coolDown: 99999),
                        new TimedTransition(3040, "Pick")
                        ),
                    new State("Back",
                        new Shoot(9, 6, 60, 1, angleOffset: 18, coolDownOffset: 1, coolDown: 99999),
                        new Shoot(9, 6, 60, 1, angleOffset: 6, coolDownOffset: 401, coolDown: 99999),
                        new Shoot(9, 6, 60, 1, angleOffset: -6, coolDownOffset: 801, coolDown: 99999),
                        new TimedTransition(3040, "Pick")
                        )
                    ),
                VeteranLoot("Pollen Incendiary", "Potion of Life", "Potion of Speed")
            )
            .Init("Floral Dragon",
                new State(
                    new SpawnOnDeath("Lair of Draconis Portal", PortalHeavy),
                    new Prioritize(new Follow(0.587, 10, 2.5, skip: 0.55), Home(0.1), new Wander(0.1)),
                    new BombPattern(4, new[] { 5.0 }, 3, 160, 0xFF0000, 3200, startAngle: 45, delayMs: 1600,
                        effect: ConditionEffectIndex.Unstable, effectMs: 2000, maxRange: 9, aimed: true),
                    new State("Fans",
                        new Shoot(9, 5, 12, coolDown: 1010),
                        new TimedTransition(3500, "Pause")
                        ),
                    new State("Pause", new TimedTransition(5000, "Fans"))
                    ),
                VeteranLoot("Pollen Incendiary", "Potion of Life", "Potion of Speed", "Potion of Vitality")
            )
            .Init("Floral Tiger",
                new State(
                    new State("Volleys",
                        new Prioritize(new Follow(0.948, 10, 3, skip: 0.5), Home(0.3), new Wander(0.3)),
                        new State("Count", new PlayerWithinTransition(9, "Pick")),
                        new State("Pick", new RandomTransition(0, "Three", "Four")),
                        new State("Three",
                            new Shoot(9, 1, projectileIndex: 0, angleOffset: 3, coolDownOffset: 1, coolDown: 810),
                            new Shoot(9, 1, projectileIndex: 1, angleOffset: -3, coolDownOffset: 1, coolDown: 810),
                            new Shoot(9, 3, 9, 0, angleOffset: -50, coolDownOffset: 1, coolDown: 810),
                            new Shoot(9, 3, 9, 1, angleOffset: 50, coolDownOffset: 1, coolDown: 810),
                            new TimedTransition(2020, "Pounce")
                            ),
                        new State("Four",
                            new Shoot(9, 1, projectileIndex: 0, angleOffset: 3, coolDownOffset: 1, coolDown: 810),
                            new Shoot(9, 1, projectileIndex: 1, angleOffset: -3, coolDownOffset: 1, coolDown: 810),
                            new Shoot(9, 3, 9, 0, angleOffset: -50, coolDownOffset: 1, coolDown: 810),
                            new Shoot(9, 3, 9, 1, angleOffset: 50, coolDownOffset: 1, coolDown: 810),
                            new TimedTransition(2830, "Pounce")
                            )
                        ),
                    new State("Pounce",
                        new SlamAhead(3, 100, ConditionEffectIndex.Slowed, 800, 0xFF0000, 1.1),
                        new State("Leap", new Charge(1.61, 10, coolDown: 400), new TimedTransition(600, "Land")),
                        new State("Land", new SlamAhead(3, 100, ConditionEffectIndex.Slowed, 800, 0xFF0000), new TimedTransition(600, "Again")),
                        new State("Again", new SlamAhead(3, 100, ConditionEffectIndex.Slowed, 800, 0xFF0000), new TimedTransition(200, "Count"))
                        )
                    ),
                VeteranLoot("Pollen Incendiary", "Potion of Life", "Potion of Speed")
            )
            .Init("Floral Rhino",
                new State(
                    new SpawnOnDeath("Secluded Thicket Portal", PortalMinion),
                    new Prioritize(new Charge(0.587, 10, new Cooldown(1800, 800)), new Follow(0.227, 10, 3, 1000, 1, skip: 0.1), Home(0.2), new Wander(0.047)),
                    new ShootSpots(9, 0, new[] { new[] { 0.0, 0, 0 }, new[] { 1.0, 1, 0 }, new[] { 1.0, -1, 0 } }, 606)
                    ),
                VeteranLoot("Pollen Incendiary", "Potion of Life", "Potion of Speed", "Potion of Vitality")
            )
            .Init("Floral Hand",
                new State(
                    new Prioritize(new StayBack(0.497, 2.5), new Follow(0.497, 10, 2.5, skip: 0.35), Home(0.2), new Wander(0.2)),
                    new Shoot(9, 10, 36, 0, coolDown: 1210),
                    new ThrowBomb(9, 3, 110, 1400, 0xE2, 0xFF0000, 3000, pairChance: 0.25)
                    ),
                VeteranLoot("Pollen Incendiary", "Potion of Life", "Potion of Speed")
            )
            .Init("Floral Rafflesia",
                new State(
                    new SpawnOnDeath("The Crawling Depths", PortalMinion),
                    new Prioritize(new Follow(0.227, 10, 2, skip: 0.1), Home(0.1), new Wander(0.1)),
                    new State("Flash", new Flash(0xFF0800, 0.25, 1), new TimedTransition(400, "Fans")),
                    new State("Fans",
                        new Shoot(9, 3, 9, 0, angleOffset: 135, coolDownOffset: 1, coolDown: 99999),
                        new Shoot(9, 3, 9, 0, angleOffset: -45, coolDownOffset: 1, coolDown: 99999),
                        new Shoot(9, 3, 9, 0, angleOffset: -135, coolDownOffset: 401, coolDown: 99999),
                        new Shoot(9, 3, 9, 0, angleOffset: 45, coolDownOffset: 401, coolDown: 99999),
                        new Shoot(9, 3, 9, 0, angleOffset: 135, coolDownOffset: 801, coolDown: 99999),
                        new Shoot(9, 3, 9, 0, angleOffset: -45, coolDownOffset: 801, coolDown: 99999),
                        new TimedTransition(2230, "Flash")
                        )
                    ),
                VeteranLoot("Pollen Incendiary", "Potion of Life", "Potion of Vitality")
            )
            .Init("Floral Lily",
                new State(
                    new Prioritize(new Follow(0.227, 10, 2, skip: 0.15), Home(0.1), new Wander(0.1)),
                    new State("Stream",
                        new ShootSpots(9, 0, new[] { new[] { 0.8, 0, 10.0 } }, 200, coolDownOffset: 1),
                        new ShootSpots(9, 1, new[] { new[] { -0.8, 0, -10.0 } }, 200, coolDownOffset: 1),
                        new ShootSpots(9, 2, new[] { new[] { 0.0, 0, 0 } }, 200, coolDownOffset: 1),
                        new TimedTransition(1700, "Pause")
                        ),
                    new State("Pause", new TimedTransition(1520, "Stream"))
                    ),
                VeteranLoot("Pollen Incendiary", "Potion of Life", "Potion of Speed")
            )
            .Init("New Great Owl",
                new State(
                    new State("Talons",
                        KeepAway(0.407, 4.5, 0.047),
                        new Shoot(9, 1, projectileIndex: 0, coolDown: 200),
                        new HpLessTransition(0.5, "Cycle")
                        ),
                    new State("Cycle",
                        new State("Flee",
                            new StayBack(0.6, 10),
                            new ShootTurning(10, 1, 0, 1, randomEach: true, coolDown: 200),
                            new TimedTransition(4000, "Wings")
                            ),
                        new State("Wings",
                            new Shoot(10, 2, 0, 2, coolDownOffset: 0, coolDown: 10000),
                            new Shoot(10, 2, 0, 3, coolDownOffset: 200, coolDown: 10000),
                            new Shoot(10, 2, 0, 4, coolDownOffset: 400, coolDown: 10000),
                            new Shoot(10, 2, 0, 5, coolDownOffset: 600, coolDown: 10000),
                            new Shoot(10, 2, 0, 6, coolDownOffset: 800, coolDown: 10000),
                            new Shoot(10, 2, 0, 7, coolDownOffset: 1000, coolDown: 10000),
                            new TimedTransition(2000, "Stream")
                            ),
                        new State("Stream",
                            KeepAway(0.407, 4.5, 0.047),
                            new Shoot(9, 1, projectileIndex: 0, coolDown: 200),
                            new TimedTransition(4000, "Flee")
                            )
                        )
                    ),
                VeteranHeroLoot("Pollen Incendiary", "Potion of Life", "Potion of Vitality")
            )
            .Init("Tundra Yeti",
                new State(
                    new SpawnOnDeath("Ice Citadel Portal", PortalHero),
                    KeepAway(0.137, 6, 0.137),
                    new ShootTurning(50, 9, 40, 0, randomEach: true, coolDown: 1400),
                    new ThrowBomb(6, 4.5, 230, 1400, 0x768, 0xFF0000, 2000)
                    ),
                VeteranLoot("Runes of Knowledge", "Potion of Defense", "Potion of Mana")
            )
            .Init("Tundra Giant",
                new State(
                    new SpawnOnDeath("Ocean Trench Portal", PortalHero),
                    new State("Whips",
                        Chase(0.227, 4, 10, 0.047),
                        new Shoot(8, 1, projectileIndex: 0, coolDownOffset: 800, coolDown: 99999),
                        new Shoot(8, 1, projectileIndex: 1, coolDownOffset: 800, coolDown: 99999),
                        new Shoot(8, 1, projectileIndex: 2, coolDownOffset: 800, coolDown: 99999),
                        new Shoot(8, 1, projectileIndex: 3, coolDownOffset: 800, coolDown: 99999),
                        new Shoot(8, 1, projectileIndex: 0, coolDownOffset: 1820, coolDown: 99999),
                        new Shoot(8, 1, projectileIndex: 1, coolDownOffset: 1820, coolDown: 99999),
                        new Shoot(8, 1, projectileIndex: 2, coolDownOffset: 1820, coolDown: 99999),
                        new Shoot(8, 1, projectileIndex: 3, coolDownOffset: 1820, coolDown: 99999),
                        new TimedTransition(3830, "Glow")
                        ),
                    new State("Glow",
                        Chase(0.227, 4, 10, 0.047),
                        new Flash(0xFF0800, 1.0, 1),
                        new TimedTransition(1820, "Freeze")
                        ),
                    new State("Freeze",
                        new ShootTurning(30, 4, projectileIndex: 6, scatter: true, coolDown: 400),
                        new ShootTurning(30, 4, projectileIndex: 7, scatter: true, coolDown: 400),
                        new ShootTurning(30, 4, projectileIndex: 8, scatter: true, coolDown: 400),
                        new TimedTransition(1800, "Whips")
                        )
                    ),
                VeteranHeroLoot("Runes of Knowledge", "Potion of Mana", "Potion of Vitality", "Potion of Wisdom")
            )
            .Init("Tundra Dragon",
                new State(
                    new SpawnOnDeath("Lair of Draconis Portal", PortalHero),
                    Chase(0.227, 5, 12, 0.047),
                    new State("Pick", new RandomTransition(0, "Short", "Mid", "Long")),
                    new State("Short", Concat(TundraShapes.DragonBarrage(), new TimedTransition(1400, "Pause"))),
                    new State("Mid", Concat(TundraShapes.DragonBarrage(), new TimedTransition(1800, "Pause"))),
                    new State("Long", Concat(TundraShapes.DragonBarrage(), new TimedTransition(3850, "Pause"))),
                    new State("Pause", new TimedTransition(1210, "Pick"))
                    ),
                VeteranLoot("Runes of Knowledge", "Potion of Mana", "Potion of Wisdom")
            )
            .Init("Tundra Troll",
                new State(
                    new Prioritize(new Charge(0.77, 12, new Cooldown(1700, 700)), new Follow(0.137, 12, 3), Home(0.137), new Wander(0.137)),
                    new Shoot(9, 3, 120, 0, angleOffset: 14, coolDownOffset: 1, coolDown: 3430),
                    new Shoot(9, 3, 120, 0, angleOffset: 7, coolDownOffset: 200, coolDown: 3430),
                    new Shoot(9, 3, 120, 0, angleOffset: 0, coolDownOffset: 400, coolDown: 3430),
                    new Shoot(9, 3, 120, 0, angleOffset: -7, coolDownOffset: 600, coolDown: 3430),
                    new Shoot(9, 3, 120, 0, angleOffset: -14, coolDownOffset: 800, coolDown: 3430),
                    new Shoot(9, 5, 12, 1, coolDownOffset: 1610, coolDown: 3430)
                    ),
                VeteranLoot("Runes of Knowledge", "Potion of Defense", "Potion of Mana")
            )
            .Init("Tundra Golem",
                new State(
                    Chase(0.497, 6, 11, 0.047),
                    new State("Pick", new RandomTransition(0, "Pentagon", "Triangle", "Square")),
                    new State("Pentagon", TundraShapes.GolemBlocks(0, 9.5)),
                    new State("Triangle", TundraShapes.GolemBlocks(1, 9.5)),
                    new State("Square", TundraShapes.GolemBlocks(2, 9.5))
                    ),
                VeteranLoot("Runes of Knowledge", "Potion of Mana", "Potion of Wisdom")
            )
            .Init("Tundra Wolf",
                new State(
                    new State("Prowl",
                        Roam(0.14),
                        new TimedTransition(2400, "Ready")
                        ),
                    new State("Ready",
                        Roam(0.14),
                        new PlayerWithinTransition(10, "Dash")
                        ),
                    new State("Dash",
                        new Charge(0.95, 10, coolDown: 2000),
                        new Shoot(10, 4, 12, 1, coolDownOffset: 1, coolDown: 99999),
                        new PatternShoot(400, new[] { new[] { new PatternShot(0, 0, 0, 0), new PatternShot(0, 0, 0.5, 0.5), new PatternShot(0, 0, 0.5, -0.5) } },
                            new[] { 0 }, 200, range: 10),
                        new PlayerWithinTransition(1.5, "Bite"),
                        new TimedTransition(2000, "Prowl")
                        ),
                    new State("Bite",
                        new Shoot(10, 4, 12, 1, coolDownOffset: 1, coolDown: 99999),
                        new TimedTransition(200, "Prowl")
                        )
                    ),
                VeteranLoot("Runes of Knowledge", "Potion of Defense", "Potion of Mana")
            )
            .Init("Tundra Archer",
                new State(
                    Roam(0.14),
                    new Shoot(8, 5, 9, coolDown: 2020),
                    new State("Muster",
                        new SpawnAt("Tundra Knight", 0, 0), new SpawnAt("Tundra Knight", 0, 0),
                        new SpawnAt("Tundra Wizard", 0, 0), new SpawnAt("Tundra Wizard", 0, 0),
                        new SpawnAt("Tundra Knight", 0, 0), new SpawnAt("Tundra Knight", 0, 0),
                        new SpawnAt("Tundra Wizard", 0, 0), new SpawnAt("Tundra Wizard", 0, 0),
                        new TimedTransition(200, "Lead")
                        ),
                    new State("Lead")
                    ),
                VeteranLoot("Runes of Knowledge", "Potion of Defense", "Potion of Mana", "Potion of Wisdom")
            )
            .Init("Tundra Knight",
                new State(
                    TundraShapes.GuardRing(() => new IStateChildren[] { new Shoot(10, 3, 45, 0, coolDown: 2430) }),
                    new State("Charge",
                        new Prioritize(new Follow(0.68, 15, 1), new Wander(0.137)),
                        new Shoot(10, 3, 45, 0, coolDown: 2430)
                        )
                    ),
                VeteranLoot("Runes of Knowledge", "Potion of Defense", "Potion of Mana", "Potion of Wisdom")
            )
            .Init("Tundra Wizard",
                new State(
                    TundraShapes.GuardRing(() => WizardShots()),
                    new State("Charge", WizardShots(new Prioritize(new Follow(0.41, 15, 3), new Wander(0.137))))
                    ),
                VeteranLoot("Runes of Knowledge", "Potion of Defense", "Potion of Mana", "Potion of Wisdom")
            );
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
