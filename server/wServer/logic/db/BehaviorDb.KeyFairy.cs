using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static State KeyFairy()
        {
            return new State(
                new State("circle",
                    new PlaySound(0),
                    new KeyFairyFlight(true),
                    new TimedTransition(19750, "close")),
                new State("close",
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new KeyFairyFlight(false),
                    new TimedTransition(3000, "gone")),
                new State("gone",
                    new Suicide()));
        }

        private _ KeyFairies = () => Behav()
            .Init("Key Fairy Easy", KeyFairy(), new GuaranteedLoot(1, 0.0001, 0, new OneOfLoot(1,
                "The Hive Key", "Pirate Cave Key", "Spider Den Key", "Totem Key", "Forest Maze Key", "Toxic Sewers Key",
                "Cursed Library Key", "Undead Lair Key", "Abyss of Demons Key", "Snake Pit Key", "Sprite World Key", "Magic Woods Key",
                "Manor Key", "Candy Key", "Cemetery Key", "Theatre Key", "Ancient Ruins Key", "TM Key", "Infernal Abyss of Demons Key",
                "Heroic Undead Lair Key", "The Machine Key")))
            .Init("Key Fairy Mid", KeyFairy(), new GuaranteedLoot(1, 0.0001, 0, new OneOfLoot(1,
                "Mountain Temple Key", "Tomb of the Ancients Key", "Parasite Chambers Key", "Reef Key", "Ocean Trench Key", "Davy's Key",
                "Deadwater Docks Key", "Woodland Labyrinth Key", "Draconis Key", "The Crawling Depths Key", "Shaitan's Key",
                "Legacy Heroic Abyss of Demons Key", "Legacy Heroic Undead Lair Key", "Secluded Thicket Key", "High Tech Terror Key",
                "The Third Dimension Key", "Sulfurous Wetlands Key", "Puppet Master's Encore Key", "Legacy Ocean Trench Key")))
            .Init("Key Fairy Hard", KeyFairy(), new GuaranteedLoot(1, 0.0001, 0, new OneOfLoot(1,
                "Fungal Cavern Key", "Lost Halls Key", "Shatters Key", "The Nest Key", "Moonlight Village Key", "Ice Citadel Key",
                "Kogbold Steamworks Key", "Legacy Shatters Key")));
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
