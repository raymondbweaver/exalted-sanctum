using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ RealmDroppers = () => Behav()
            .AddLoot("City Beholder", new PortalDrop("Cursed Library Portal", PortalMinion))
            .AddLoot("Dead Church Revenant", new PortalDrop("Cursed Library Portal", PortalHeavy))
            .AddLoot("Hallows Beholder", new PortalDrop("Cursed Library Portal", PortalMinion))
            .AddLoot("Hell Dog 1", new PortalDrop("Cursed Library Portal", PortalMinion))
            .AddLoot("Shady Sect Leader", new PortalDrop("Cursed Library Portal", 1))
            .AddLoot("Legion Excavator", new PortalDrop("Cursed Library Portal", 1))
            .AddLoot("Shipwreck Elemental", new PortalDrop("Magic Woods Portal", PortalMinion))
            .AddLoot("City Ent God", new PortalDrop("Magic Woods Portal", PortalMinion))
            .AddLoot("Sprite Forest Nature God", new PortalDrop("Magic Woods Portal", PortalMinion))
            .AddLoot("Hallows Brute", new PortalDrop("Magic Woods Portal", PortalMinion))
            .AddLoot("New Corsair Crab", new PortalDrop("Deadwater Docks", PortalHeavy))
            .AddLoot("Tundra Wolf", new PortalDrop("Deadwater Docks", PortalHeavy))
            .AddLoot("Tundra Troll", new PortalDrop("Adv Undead Lair Portal", PortalHeavy))
            .AddLoot("Orc King", new PortalDrop("Spider Den Portal", 0.05))
            .AddLoot("Undead Dwarf God", new PortalDrop("Snake Pit Portal", 0.05))
            .AddLoot("Warrior Bee", new PortalDrop("The Hive Portal", 1))
            .AddLoot("Wasp Queen", new PortalDrop("The Hive Portal", 1))
            .AddLoot("Pirate", new PortalDrop("Pirate Cave Portal", 0.02))
            .AddLoot("Piratess", new PortalDrop("Pirate Cave Portal", 0.02))
            .AddLoot("Sandsman King", new PortalDrop("Forest Maze Portal", 0.05))
            .AddLoot("Hobbit Mage", new PortalDrop("Forest Maze Portal", 0.05))
            .AddLoot("Undead Hobbit Mage", new PortalDrop("Forest Maze Portal", 0.05))
            .AddLoot("Elf Wizard", new PortalDrop("Forest Maze Portal", 0.05))
            .AddLoot("Enraged Bunny", new PortalDrop("Forest Maze Portal", 0.02))
            .AddLoot("Goblin Mage", new PortalDrop("Forest Maze Portal", 0.05))
            .AddLoot("New Low Skeleton", new PortalDrop("Forest Maze Portal", 0.02))
            .AddLoot("Drake Baby", new PortalDrop("Forest Maze Portal", 0.05))
            .AddLoot("Dwarf King", new PortalDrop("Forest Maze Portal", 0.05))
            .AddLoot("Ogre King", new PortalDrop("Snake Pit Portal", 0.05))
            .AddLoot("Lizard God", new PortalDrop("Snake Pit Portal", 0.05))
            .AddLoot("Undead Dwarf Warrior", new PortalDrop("Spider Den Portal", 0.02))
            .AddLoot("Shambling Sludge", new PortalDrop("Spider Den Portal", 0.05))
            .AddLoot("Swarm", new PortalDrop("Spider Den Portal", 0.05))
            .AddLoot("Red Spider", new PortalDrop("Spider Den Portal", 0.02))
            .AddLoot("Werelion", new PortalDrop("Spider Den Portal", 0.05))
            .AddLoot("Desert Werewolf", new PortalDrop("Spider Den Portal", 0.05))
            .AddLoot("Sprite Forest Child", new PortalDrop("Glowing Portal", PortalMinion))
            .AddLoot("Eternal Tormentor", new PortalDrop("Toxic Sewers Portal", PortalHero))
            .AddLoot("Carboniferous Flytrap", new PortalDrop("Woodland Labyrinth", PortalHeavy))
            .AddLoot("Sanguine Treant", new PortalDrop("Woodland Labyrinth", PortalHeavy))
            .AddLoot("New Great Owl", new PortalDrop("Woodland Labyrinth", PortalHero))
            .AddLoot("Hornet's Nest", new PortalDrop("Woodland Labyrinth", PortalHero))
            .AddLoot("Possessed Pumpkin", new PortalDrop("Woodland Labyrinth", 1))
            .AddLoot("Legion Head Researcher", new PortalDrop("Woodland Labyrinth", 1))

            .Init("Ship Graveyard Spawner",
                new State(
                    new State("Make",
                        new SpawnAt("Jewel Angler", -1.2, 1.6),
                        new SpawnAt("Jewel Angler", -1.2, 4.3),
                        new SpawnAt("Shipwreck Sunken Treasure", 0, 0),
                        new TimedTransition(0, "Done")
                        ),
                    new State("Done")
                    )
            )
            .Init("Shipwreck Sunken Treasure",
                new State(
                    new SpawnOnDeath("Davy Jones' Locker Portal", PortalHero),
                    new ConditionalEffect(ConditionEffectIndex.StasisImmune),
                    new State("Wait",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new TimedTransition(1000, "Guarded")
                        ),
                    new State("Guarded",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new Shoot(15, 12, 30, 0, fixedAngle: 0, coolDown: 1200),
                        new EntitiesNotExistsTransition(30, "Exposed", "Jewel Angler"),
                        new HpLessTransition(0.5, "Shut")
                        ),
                    new State("Shut",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new EntitiesNotExistsTransition(30, "Exposed", "Jewel Angler")
                        ),
                    new State("Exposed",
                        new Shoot(15, 12, 30, 0, fixedAngle: 0, coolDown: 600),
                        new Grenade(1, 80, 4, fixedAngle: 0, coolDown: 2400, count: 4, spread: 3, effect: ConditionEffectIndex.Weak, effectMs: 2000),
                        new Grenade(1, 80, 4, fixedAngle: 180, coolDown: 2400, count: 4, spread: 3, effect: ConditionEffectIndex.Weak, effectMs: 2000,
                            coolDownOffset: 1200)
                        )
                    ),
                new Threshold(0.0001,
                    new TierLoot(9, ItemType.Weapon, 0.04),
                    new TierLoot(4, ItemType.Ability, 0.04),
                    new TierLoot(4, ItemType.Ring, 0.02),
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.02),
                    new TierLoot(9, ItemType.Armor, 0.03),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new TierLoot(11, ItemType.Armor, 0.045),
                    new TierLoot(5, ItemType.Ring, 0.02),
                    new ItemLoot("Wine Cellar Incantation", 0.002),
                    new ItemLoot("Potion of Mana", 0.1),
                    new ItemLoot("Potion of Attack", 0.1),
                    new ItemLoot("Potion of Vitality", 0.1),
                    new ItemLoot("Cloak of the Deep", WhiteHero))
            )
            .Init("Jewel Angler",
                new State(
                    new Shoot(10, 3, 12, 0, coolDown: 600),
                    new Shoot(6, 12, 30, 1, fixedAngle: 0, coolDown: 2800, coolDownOffset: 600),
                    new State("Circle",
                        new Orbit(0.36, 4, 15, "Shipwreck Sunken Treasure"),
                        new TimedTransition(5000, "Roam")
                        ),
                    new State("Roam",
                        new Prioritize(new StayCloseToSpawn(0.36, 4), new Wander(0.36)),
                        new TimedTransition(5000, "Circle")
                        )
                    ),
                new Threshold(0.0001,
                    new ItemLoot("Greater Magic Potion", 0.1),
                    new ItemLoot("Greater Health Potion", 0.1))
            );
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
