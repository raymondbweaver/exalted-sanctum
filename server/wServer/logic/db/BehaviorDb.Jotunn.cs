using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ Jotunn = () => Behav()
            .Init("Jotunn",
                new State(
                    new State("Coming",
                        new PlayerWithinTransition(10.5, "Waking")
                        ),
                    new State("Waking",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(1600, "Speaking")
                        ),
                    new State("Speaking",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("The Jotnar have been here long before the likes of you set foot in this realm. You will be crushed like the ants you are!"),
                        new TimedTransition(2000, "Summoning")
                        ),
                    new State("Summoning",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Spawn("New Frosted Howler", 1, 1, coolDown: 999999),
                        new Spawn("New Frosted Ogre", 1, 1, coolDown: 999999),
                        new Spawn("New Frosted Troll", 1, 1, coolDown: 999999),
                        new Spawn("Jotunn Map Clean", 1, 1, coolDown: 999999),
                        new TimedTransition(400, "Minions")
                        ),
                    new State("Minions",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new JotunnShockwaves(3600, 2800, 1200, 400),
                        new EntitiesNotExistsTransition(40, "Freed", "New Frosted Howler", "New Frosted Ogre", "New Frosted Troll")
                        ),
                    new State("Freed",
                        new State("Armour",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2800, "Open")
                            ),
                        new State("Open",
                            new StayCloseToSpawn(0.2, 3),
                            new Wander(0.1)
                            ),
                        new Shoot(20, 3, 22.5, 1, coolDown: 810),
                        new Shoot(20, 2, 180, 4, coolDown: 600),
                        new Shoot(20, 2, 22.5, 2, coolDown: 810, coolDownOffset: 400),
                        new HpLessTransition(0.5, "Smash")
                        ),
                    new State("Smash",
                        new Shoot(20, 5, 72, 2, coolDown: 999999),
                        new Shoot(20, 6, 60, 3, coolDown: 999999),
                        new Shoot(20, 3, 120, 0, coolDown: 200),
                        new TimedTransition(300, "Roaring")
                        ),
                    new State("Roaring",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("I'll smash you into a red streak against the snow that will be gone by spring!"),
                        new TimedTransition(4000, "Balls")
                        ),
                    new State("Last",
                        new StayCloseToSpawn(0.2, 3),
                        new Wander(0.1),
                        new State("Balls",
                            new Shoot(20, 3, 120, 5, fixedAngle: 330, coolDown: 200),
                            new TimedTransition(1000, "Circles")
                            ),
                        new State("Circles",
                            new Shoot(20, 3, 120, 6, fixedAngle: 330, coolDown: 999999),
                            new Shoot(20, 3, 120, 7, fixedAngle: 330, coolDown: 999999),
                            new Shoot(20, 3, 120, 8, fixedAngle: 330, coolDown: 999999),
                            new Shoot(20, 3, 120, 9, fixedAngle: 330, coolDown: 999999),
                            new Shoot(20, 4, 20, 10, coolDown: 810),
                            new Shoot(20, 4, 20, 11, coolDown: 810, coolDownOffset: 400),
                            new TimedTransition(2000, "Stings")
                            ),
                        new State("Stings",
                            new GalleonRing(12, 12, 30, 285, 15, 400, 0, cone: false),
                            new Shoot(20, 4, 20, 10, coolDown: 810),
                            new Shoot(20, 4, 20, 11, coolDown: 810, coolDownOffset: 400),
                            new TimedTransition(3000, "Balls")
                            )
                        )
                    ),
                new Threshold(0.0001,
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(12, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new TierLoot(5, ItemType.Ring, 0.03),
                    new ItemLoot("Potion of Life", 0.1),
                    new ItemLoot("Potion of Mana", 0.1),
                    new ItemLoot("Frosted Great Ring", 0.002),
                    new ItemLoot("Frosted Great Staff", 0.0005),
                    new ItemLoot("Frosted Great Bow", 0.0005),
                    new ItemLoot("Frosted Great Club", 0.0005),
                    new ItemLoot("Frosted Great Katana", 0.0005),
                    new ItemLoot("Jotunn Wand", 0.0005),
                    new ItemLoot("Jotunn Dagger", 0.0005))
            )
            .Init("New Frosted Howler",
                new State(
                    new SpawnOnDeath("Frosted Soul", 1),
                    new Orbit(1.16, 6, 20, "Jotunn"),
                    new GalleonRing(0, 1, 0, 30, -19.5, 400, 400, cone: false),
                    new GalleonRing(1, 2, 30, 15, -19.5, 400, 400, cone: false),
                    new LeaveBehind("Howler Ice", 800),
                    new LeaveBehind("Howler Ice Map", 800),
                    new State("Hard",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(600, "Soft")
                        ),
                    new State("Soft",
                        new TimedTransition(400, "Hard")
                        )
                    )
            )
            .Init("New Frosted Ogre",
                new State(
                    new SpawnOnDeath("Frosted Soul", 1),
                    new Orbit(0.6, 4.5, 20, "Jotunn"),
                    new GalleonRing(0, 8, 45, 0, 22.5, 1000, 2000, cone: false),
                    new Shoot(15, 6, 60, 1, coolDown: new Cooldown(5000, 0), coolDownOffset: 2000)
                    )
            )
            .Init("New Frosted Troll",
                new State(
                    new SpawnOnDeath("Frosted Soul", 1),
                    new StayCloseToSpawn(0.4, 14),
                    new Wander(0.4),
                    new Shoot(15, 4, 20, 0, coolDown: 1200, coolDownOffset: 2000),
                    new Shoot(15, 4, 20, 0, angleOffset: 180, coolDown: 1200, coolDownOffset: 2000),
                    new Shoot(15, 3, 20, 0, coolDown: 1200, coolDownOffset: 2600),
                    new Shoot(15, 3, 20, 0, angleOffset: 180, coolDown: 1200, coolDownOffset: 2600)
                    )
            )
            .Init("Frosted Soul",
                new State(
                    new State("Absorbed",
                        new Orbit(1.0, 0.5, 40, "Jotunn"),
                        new ChangeSize(-11, 0, 200),
                        new EntityNotExistsTransition("Jotunn", 40, "Freed")
                        ),
                    new State("Freed",
                        new ChangeSize(60, 60, 0),
                        new Decay(2000)
                        )
                    )
            )
            .Init("Jotunn Shockwave",
                new State(
                    new JotunnShockwaveFire()
                    )
            )
            .Init("Howler Ice",
                new State(
                    new Decay(1200)
                    )
            )
            .Init("Howler Ice Map",
                new State(
                    new JotunnFrostPatch(2400)
                    )
            )
            .Init("Jotunn Map Clean",
                new State(
                    new JotunnMapClean()
                    )
            )
            .Init("Oryxmas Realm Present",
                new State(
                    new SeenRealmWide(),
                    new State("Wrapped",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(5300, "Open")
                        ),
                    new State("Open")
                    ),
                new Threshold(0.0001,
                    new ItemLoot("Mystery Cloth (Small)", 1),
                    new ItemLoot("Mystery Stat Pot", 0.67),
                    new ItemLoot("Mystery Cloth (Large)", 0.67),
                    new ItemLoot("Agents of Oryx Shard x1", 0.33),
                    new ItemLoot("Basic Ore", 0.33),
                    new ItemLoot("Shard of the Advisor x1", 0.05),
                    new ItemLoot("Shard of the Mad God x1", 0.05),
                    new ItemLoot("Shard of the Intern x1", 0.05),
                    new ItemLoot("Shard of the Doorwarden x1", 0.05),
                    new ItemLoot("Lucky Clover", 0.05),
                    new ItemLoot("Loot Drop Potion", 0.05),
                    new ItemLoot("Loot Tier Potion", 0.05),
                    new ItemLoot("Rare Mystery Key", 0.05),
                    new ItemLoot("Basic Sulphur", 0.05),
                    new ItemLoot("Greater Sulphur", 0.05),
                    new ItemLoot("Greater Ore", 0.05),
                    new ItemLoot("Oryxmas Collection Chest", 0.02),
                    new ItemLoot("Cozy Collection Chest", 0.02),
                    new ItemLoot("Rare Mystery Skin", 0.02),
                    new ItemLoot("Golden Lucky Clover", 0.02),
                    new ItemLoot("Legendary Mystery Key", 0.02),
                    new ItemLoot("Epic Mystery Key", 0.02),
                    new ItemLoot("Gingerbread House", 0.02),
                    new ItemLoot("Shard of the Advisor x3", 0.02),
                    new ItemLoot("Shard of the Mad God x3", 0.02),
                    new ItemLoot("Shard of the Intern x3", 0.02),
                    new ItemLoot("Shard of the Doorwarden x3", 0.02),
                    new ItemLoot("Santa's Bag", 0.02),
                    new ItemLoot("Santa Workshop Key", 0.02))
            );

        private _ EncounterPortals = () => Behav()
            .AddLoot("New Beer God", new PortalDrop("The Tavern Portal", 1))
            .AddLoot("Sigma Werewolf", new PortalDrop("The Tavern Portal", 1))
            .AddLoot("World's Oyster", new PortalDrop("Cnidarian Reef Portal", 1))
            .AddLoot("Big Barnacle", new PortalDrop("Cnidarian Reef Portal", 1));
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
