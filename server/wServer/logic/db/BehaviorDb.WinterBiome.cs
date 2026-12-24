using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string WinterWhite = "Esben's Shattered Heart";

        private static IStateChildren[] ReindeerBurst()
        {
            var offsets = new[] { -12, -9, 3, 5, 12 };
            var shots = new IStateChildren[offsets.Length];
            for (int i = 0; i < offsets.Length; i++)
                shots[i] = new Shoot(10, 1, projectileIndex: 0, angleOffset: offsets[i], coolDown: 810);
            return shots;
        }

        private static State ClownSquare(string name, int bullet, string next)
        {
            var offsets = new[] { 0, 0, -12, 12, -15, 15, -19, 19 };
            var children = new IStateChildren[offsets.Length + 1];
            for (int i = 0; i < offsets.Length; i++)
                children[i] = new Shoot(12, 1, projectileIndex: bullet, angleOffset: offsets[i], coolDownOffset: 1, coolDown: 99999);
            children[offsets.Length] = new TimedTransition(1420, next);
            return new State(name, children);
        }

        private static State GolemRing(string name, string next)
        {
            return new State(name, new Shoot(12, 12, 30, 0, coolDownOffset: 1, coolDown: 99999), new TimedTransition(2200, next));
        }

        private static State WinterGuard(double speed, params IStateChildren[] shots)
        {
            var children = new System.Collections.Generic.List<IStateChildren>
            {
                new EntityNotExistsTransition("Oryxmas Archer Enemy", 20, "Charge"),
                new Prioritize(new Protect(speed, "Oryxmas Archer Enemy", 20, 6, 3), new Wander(speed))
            };
            children.AddRange(shots);
            return new State("Guard", children.ToArray());
        }

        private static IStateChildren[] KnightBursts(string tag)
        {
            return new IStateChildren[]
            {
                new State(tag + " Burst", new Shoot(10, 3, 9, 0, coolDown: 400), new TimedTransition(2500, tag + " Pause")),
                new State(tag + " Pause", new TimedTransition(1300, tag + " Burst"))
            };
        }

        private static readonly string[] ChristmasBoosters =
        {
            "Mistletoe", "Blue Ice Candy", "Candy Cane", "Fruitcake", "Santa's Sleigh", "Figgy Pudding", "Egg Nog", "Frost Cake"
        };
        private static readonly string[] IceWeapons =
        {
            "Frost Lich's Finger", "Icicle Launcher", "Frosty's Walking Stick", "Winter's Breath Wand", "Saint Nicolas' Blade", "Yuki",
            "Frostbite Blades", "Longbow of the Great Glacier", "Snowblind Spellblade", "The North Star", "Lament of the Frozen Prisoner",
            "Aurora Tachi"
        };
        private static readonly string[] ChristmasAbilities =
        {
            "Cloak of Winter", "Coalbearing Quiver", "Vigil Spell", "Nativity Tome", "Pathfinder's Helm", "Resounding Shield", "Advent Seal",
            "Holly Poison", "Skull of Krampus", "Greedsnatcher Trap", "Snowbound Orb", "Ornamental Prism", "Scepter of Sainthood",
            "Ilex Star", "Peppermint Wakizashi", "Oryxmas Carol", "Mace of the North Pole", "Snowman's Sheath", "Sigil of the Reindeer"
        };
        private static readonly string[] FrostArmors = { "Frost Drake Hide Armor", "Frost Elementalist Robe", "Frost Citadel Armor" };
        private static readonly string[] StatPotions =
        {
            "Potion of Attack", "Potion of Defense", "Potion of Speed", "Potion of Dexterity", "Potion of Vitality", "Potion of Wisdom"
        };
        private static readonly string[] StatCandies =
        {
            "Candy of Extreme Attack", "Candy of Extreme Defense", "Candy of Extreme Speed", "Candy of Extreme Dexterity",
            "Candy of Extreme Vitality", "Candy of Extreme Wisdom"
        };

        private static ILootDef[] PresentLoot()
        {
            var loot = new System.Collections.Generic.List<ILootDef>
            {
                new ItemLoot("Mystery Cloth (Large)", 0.05), new ItemLoot("Mystery Cloth (Small)", 0.05), new ItemLoot("Mystery Stat Pot", 0.05),
                new ItemLoot("Cozy Collection Chest", Rare), new ItemLoot(WinterWhite, WhiteMinion)
            };
            System.Action<string[], double> among = (items, chance) =>
            {
                foreach (string item in items) loot.Add(new ItemLoot(item, chance / items.Length));
            };
            among(ChristmasBoosters, 0.2);
            among(IceWeapons, 0.03);
            among(ChristmasAbilities, 0.03);
            among(FrostArmors, 0.03);
            among(StatPotions, 0.05);
            among(StatCandies, Rare);
            return new ILootDef[] { new Threshold(0, loot.ToArray()) };
        }

        private _ WinterBiome = () => Behav()
            .Init("Eternal Frost Present Misc",
                new State(
                    new State("Whole", new AnyHitTransition("Hit")),
                    new State("Hit", new TimedTransition(3000, "Gone")),
                    new State("Gone", new Suicide())
                    ),
                PresentLoot()
            )
            .Init("Oryxmas Susuwatari",
                new State(
                    new IceTombPortalDrop(),
                    Chase(0.135, 3, 12, 0.135),
                    new ShootTurning(30, 4, 90, 0, randomEach: true, coolDown: 1400),
                    new ThrowScatter(3, 6, 9.2, 4.5, 100, 1400, 0x7997, 0xFF0000, 2000)
                    ),
                AdeptLoot(WinterWhite, "Potion of Defense")
            )
            .Init("Oryxmas Reindeer",
                new State(
                    new SpawnOnDeath("Ocean Trench Portal", PortalMinion),
                    new State("Stop",
                        new Shoot(10, 3, 81, 0, coolDownOffset: 800, coolDown: 99999),
                        new Shoot(10, 3, 90, 0, coolDownOffset: 800, coolDown: 99999),
                        new Shoot(10, 3, 99, 0, coolDownOffset: 800, coolDown: 99999),
                        new TimedTransition(1000, "Run")
                        ),
                    new State("Run", Concat(ReindeerBurst(), Chase(0.395, 1, 10, 0.2), new TimedTransition(2460, "Stop")))
                    ),
                AdeptLoot(WinterWhite, "Potion of Wisdom")
            )
            .Init("Oryxmas Clown",
                new State(
                    KeepAway(0.533, 7, 0.533),
                    new State("Pick", new RandomTransition(0, "Red", "Green")),
                    ClownSquare("Red", 1, "Green"),
                    ClownSquare("Green", 0, "Red"),
                    new SpawnOnDeath("Ice Citadel Portal", PortalMinion)
                    ),
                AdeptLoot(WinterWhite, "Potion of Defense")
            )
            .Init("Oryxmas Presents Golem",
                new State(
                    Chase(0.112, 3, 10, 0.112),
                    new State("Pick", new RandomTransition(0, "Ring", "Streams", "Stream", "Ring Again")),
                    GolemRing("Ring", "Streams"),
                    new State("Streams",
                        new Shoot(12, 3, 9, 0, angleOffset: 45, coolDown: 200),
                        new Shoot(12, 3, 9, 0, angleOffset: -45, coolDown: 200),
                        new TimedTransition(2200, "Stream")
                        ),
                    new State("Stream", new Shoot(12, 6, 9, 0, coolDown: 200), new TimedTransition(1630, "Ring Again")),
                    GolemRing("Ring Again", "Ring"),
                    new SpawnOnDeath("High Tech Terror Portal", PortalMinion)
                    ),
                AdeptLoot(WinterWhite)
            )
            .Init("Oryxmas Archer Enemy",
                new State(
                    new SpawnOnDeath("Cursed Library Portal", PortalMinion),
                    Roam(0.135),
                    new Shoot(15, 8, 45, 0, coolDown: new Cooldown(3000, 1000)),
                    new State("Muster", new RandomTransition(0, "Two", "Four")),
                    new State("Two",
                        new SpawnAt("Oryxmas Knight Enemy", 0, 0), new SpawnAt("Oryxmas Knight Enemy", 0, 0),
                        new SpawnAt("Oryxmas Wizard Enemy", 0, 0), new SpawnAt("Oryxmas Wizard Enemy", 0, 0),
                        new TimedTransition(200, "Lead")
                        ),
                    new State("Four",
                        new SpawnAt("Oryxmas Knight Enemy", 0, 0), new SpawnAt("Oryxmas Knight Enemy", 0, 0),
                        new SpawnAt("Oryxmas Wizard Enemy", 0, 0), new SpawnAt("Oryxmas Wizard Enemy", 0, 0),
                        new SpawnAt("Oryxmas Knight Enemy", 0, 0), new SpawnAt("Oryxmas Knight Enemy", 0, 0),
                        new SpawnAt("Oryxmas Wizard Enemy", 0, 0), new SpawnAt("Oryxmas Wizard Enemy", 0, 0),
                        new TimedTransition(200, "Lead")
                        ),
                    new State("Lead")
                    ),
                AdeptLoot(WinterWhite)
            )
            .Init("Oryxmas Knight Enemy",
                new State(
                    WinterGuard(0.05, KnightBursts("Guard")),
                    new State("Charge", Concat(KnightBursts("Charge"),new Prioritize(new Follow(0.68, 15, 1), new Wander(0.05))))
                    ),
                AdeptLoot(WinterWhite)
            )
            .Init("Oryxmas Wizard Enemy",
                new State(
                    new SpawnOnDeath("Cursed Library Portal", PortalMinion),
                    WinterGuard(0.229, new Shoot(10, 4, 12, 0, coolDown: 1000)),
                    new State("Charge", new Shoot(10, 4, 12, 0, coolDown: 1000), new Prioritize(new Follow(0.41, 15, 3), new Wander(0.229)))
                    ),
                AdeptLoot(WinterWhite)
            )
            .Init("RSM Frost Snowman God",
                new State(
                    Chase(0.245, 1, 10, 0.227),
                    new Shoot(8, 5, 20, 0, coolDown: 800)
                    ),
                AdeptLoot(WinterWhite)
            )
            .Init("RSM Chill Snowman God",
                new State(
                    Chase(0.227, 3, 10, 0.227),
                    new ShootTurning(30, 3, 120, 0, turn: 12, coolDown: 400)
                    ),
                AdeptLoot(WinterWhite)
            )
            .Init("RSM Cool Snowman God",
                new State(
                    Chase(0.227, 3, 10, 0.227),
                    new ShootTurning(30, 4, 90, 0, coolDownOffset: 0, coolDown: 1620),
                    new ShootTurning(30, 4, 90, 0, coolDownOffset: 400, coolDown: 1620),
                    new ShootTurning(30, 4, 90, 0, coolDownOffset: 800, coolDown: 1620)
                    ),
                AdeptLoot(WinterWhite)
            )
            .Init("RSM Icy Snowman God",
                new State(
                    Chase(0.245, 3, 10, 0.227),
                    new Shoot(9, 3, 40, 0, coolDown: 400)
                    ),
                AdeptLoot(WinterWhite)
            )
            .Init("RSM Cold Snowman God",
                new State(
                    Chase(0.227, 3, 10, 0.227),
                    new ThrowBomb(8, 2.5, 125, 1000, 0x18DE, 0xFFFFFF, 2000),
                    new ThrowBomb(8, 2.5, 125, 1600, 0x18DE, 0xFFFFFF, 2000)
                    ),
                AdeptLoot(WinterWhite)
            );
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
