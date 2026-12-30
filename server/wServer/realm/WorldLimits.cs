using System.Collections.Generic;
using wServer.realm.worlds;

namespace wServer.realm
{
    public static class WorldLimits
    {
        private const int DungeonMax = 50;

        private static readonly Dictionary<string, int> Difficulties = new Dictionary<string, int>
        {
            { "Pirate Cave", 1000 }, { "Forbidden Jungle", 1500 }, { "The Hive", 2000 }, { "Hive", 2000 }, { "Snake Pit", 2500 },
            { "Toxic Sewers", 4000 }, { "Abyss of Demons", 4000 }, { "Deadwater Docks", 5500 }, { "Hidden Interregnum", 7000 },
            { "Ancient Ruins", 3000 },
            { "Puppet Master's Encore", 5500 },
            { "Secluded Thicket", 6500 },
            { "Moonlight Village", 9000 },
            { "Oryx Mania Sanctuary", 8000 },
            { "The Tavern", 5500 },
            { "Cnidarian Reef", 5500 },
            { "High Tech Terror", 6500 },
            { "Parasite Chambers", 5500 },
            { "The Third Dimension", 6000 },
            { "The Inner Workings", 5000 },
            { "Lair of Draconis", 6000 },
            { "Kogbold Steamworks", 8000 },
            { "Oryx's Castle", 4500 }, { "Oryx's Chamber", 4500 },
            { "Ice Citadel", 7000 },
            { "Spectral Penitentiary", 8000 },
            { "Santa Workshop", 0 },
            { "Sulfurous Wetlands", 6000 },
            { "Mountain Temple", 6000 },
            { "Legacy Ocean Trench", 5000 },
            { "Advanced Kogbold Steamworks", 9000 },
            { "Court of Oryx", 3500 },
            { "Belladonna's Garden", 5500 },
            { "Forest Maze", 1000 }, { "Sprite World", 2500 }, { "Glowing Portal", 2500 }, { "Cave of A Thousand Treasures", 2500 },
            { "Undead Lair", 3500 }, { "Candyland Hunting Grounds", 3500 }, { "Candyland", 3500 }, { "Manor of the Immortals", 4000 },
            { "Mad Lab", 4000 }, { "Cursed Library", 4000 }, { "Haunted Cemetery", 4500 }, { "Ocean Trench", 5000 }, { "Ice Cave", 5000 },
            { "Woodland Labyrinth", 5500 }, { "The Crawling Depths", 5500 }, { "Tomb of the Ancients", 6000 }, { "Wine Cellar", 6000 },
            { "Lair of Shaitan", 6000 }, { "The Nest", 7000 }, { "Cultist Hideout", 7000 }, { "Lost Halls", 8000 }, { "The Void", 8500 },
            { "The Shatters", 10000 },
        };

        public static int DifficultyThousandths(World w)
        {
            int d;
            if (w is XolotlArena) return 5000;
            var arena = w as OryxmaniaArenaWorld;
            if (arena != null) return OryxmaniaRumble.Difficulty.TryGetValue(arena.Arena, out d) ? d : -1;
            if (w is OryxmaniaTreasureRoom) return 0;
            return w != null && w.Name != null && Difficulties.TryGetValue(w.Name, out d) ? d : -1;
        }

        public static int DifficultyOfName(string worldName)
        {
            int d;
            return worldName != null && Difficulties.TryGetValue(worldName, out d) ? d : -1;
        }

        public static bool DungeonFull(World w)
        {
            if (w == null || DifficultyThousandths(w) <= 0) return false;
            int max = MaxPlayers(w);
            return max != 1 && w.Players.Count >= max;
        }

        public static int MaxPlayers(World w)
        {
            if (w is GameWorld || w is GuildHall) return 85;
            if (w is Nexus) return 300;
            if (w is Vault || w is PetYard) return 1;
            if (w is SantaWorkshop) return 1;
            if (w is DailyQuestRoom) return 1;
            if (w is PuppetEncore) return 25;
            if (w is SecludedThicket) return 25;
            if (w is CnidarianReef) return 25;
            if (w is SpectralPenitentiary) return 25;
            if (w is HighTechTerror) return 25;
            if (w is MoonlightVillage) return 50;
            if (w is XolotlArena) return 60;
            if (w is OryxmaniaArenaWorld) return 60;
            if (w is OryxmaniaSanctuary) return 85;
            if (w is OryxmaniaTreasureRoom) return 60;
            if (w is HiddenInterregnum) return 15;
            if (w is Shaitan) return 25;
            return DifficultyThousandths(w) > 0 ? DungeonMax : 0;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
