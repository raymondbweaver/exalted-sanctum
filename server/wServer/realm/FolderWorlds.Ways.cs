using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using db;

namespace wServer.realm
{
    public static partial class FolderWorlds
    {
        private const ushort GateOfDeparture = 0x5145;

        private static readonly string[] None = new string[0], Pads = { "Realm Portals" };
        private static readonly Dictionary<string, string[]> Replaceable = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "Nexus", Pads }, { "Winter Nexus", Pads },
            { "Vault", new[] { "Vault", "Potion Chest", "Gifting Chest", "Forge Chest" } },
            { "Arena", None }, { "Beachzone", None }, { "Cloth Bazaar", None }, { "Cnidarian Reef", None }, { "Daily Quest Room", None },
            { "Guild Hall", None }, { "Guild Hall 2", None }, { "Guild Hall 3", None }, { "Guild Hall 4", None }, { "Haunted Cemetery", None },
            { "Hidden Interregnum", None }, { "Kitchen", None }, { "Lair of Draconis", None }, { "Lair of Shaitan", None },
            { "Legacy Heroic Abyss of Demons", None }, { "Legacy Heroic Undead Lair", None }, { "Legacy Shatters", None },
            { "Moonlight Village", None }, { "Oryx Mania Sanctuary", None }, { "Oryx's Castle", None }, { "Oryx's Chamber", None },
            { "Oryx's Sanctuary", None }, { "Pet Yard", None }, { "Puppet Master's Encore", None }, { "Secluded Thicket", None }, { "Spectral Penitentiary", None },
            { "The Crawling Depths", None }, { "The Inner Workings", None }, { "The Machine", None }, { "The Shatters", None },
            { "Crystal Cavern", None }, { "High Tech Terror", None }, { "Ice Citadel", None }, { "Ice Tomb", None }, { "Santa Workshop", None },
            { "Tutorial", None }, { "The Tavern", None }, { "The Void", None }, { "Tomb of the Ancients", None }, { "Treasure Room", None }, { "Wine Cellar", None }
        };

        public static bool CanBeReplaced(string worldName) { return worldName != null && Replaceable.ContainsKey(worldName); }

        internal static readonly string[] RealmNames =
        {
            "Bat", "Beholder", "Blob", "Chimera", "Cube", "Cyclops", "Deathmage", "Demon", "Djinn",
            "Dragon", "Drake", "Flayer", "Gargoyle", "Ghost", "Giant", "Goblin", "Golem", "Gorgon",
            "Harpy", "Hobbit", "Hydra", "Imp", "Kraken", "Leviathan", "Lich", "Medusa", "Minotaur",
            "Mummy", "Ogre", "Orc", "Phoenix", "Pirate", "Reaper", "Satyr", "Scorpion", "Skeleton",
            "Slime", "Snake", "Spectre", "Spider", "Sprite", "Titan", "Unicorn", "Wyrm", "Hearth",
            "Squall", "Frontier", "Reverie", "Horizon", "Lumen", "Cronus", "Mesa", "Zephyr", "Meridian"
        };

        internal static bool IsExitType(ushort type)
        {
            return type == 0x0703 || type == 0x0704 || type == 0x070d || type == 0x070e || type == 0x0d40 || type == 0x071d;
        }

        internal static ISet<string> ExitIds(XmlData data)
        {
            return new HashSet<string>(data.IdToObjectType.Where(p => IsExitType(p.Value) || p.Value == GateOfDeparture).Select(p => p.Key), StringComparer.OrdinalIgnoreCase);
        }

        internal static JmCatalog CatalogOf(XmlData data)
        {
            var built = new JmCatalog();
            foreach (var i in data.IdToTileType)
                built.AddGround(i.Key, data.Tiles[i.Value].NoWalk);
            foreach (var i in data.IdToObjectType)
            {
                ObjectDesc desc;
                if (data.ObjectDescs.TryGetValue(i.Value, out desc)) built.AddObject(i.Key, desc.Class, data.Items.ContainsKey(i.Value), desc.OccupySquare || desc.FullOccupy);
                else built.AddObject(i.Key, "", data.Items.ContainsKey(i.Value), false);
            }
            return built;
        }

        internal static List<string> DungeonErrors(JmMap map, JmCatalog catalog, ISet<string> exitIds)
        {
            var issues = JmValidator.Check(map, catalog);
            var errors = issues.Where(i => i.IsError || i.Message == JmValidator.NoSpawn).Select(i => i.ToString()).ToList();
            string path = issues.Any(i => i.IsError) ? null : ExitPath(map, catalog, exitIds);
            if (path != null) errors.Add(path);
            return errors;
        }

        private static readonly int[] StepX = { 1, -1, 0, 0 }, StepY = { 0, 0, 1, -1 };

        private static string ExitPath(JmMap map, JmCatalog catalog, ISet<string> exitIds)
        {
            var exits = new List<int>();
            for (int i = 0; i < map.Width * map.Height; i++)
                if (map.Object[i] != null && exitIds.Contains(map.Object[i])) exits.Add(i);
            if (exits.Count == 0) return "A dungeon needs an exit: place a Portal of Cowardice or a Realm Portal";
            var seen = FromSpawn(map, catalog);
            if (exits.Any(e => Reached(map, seen, e))) return null;
            int first = exits[0];
            return "No walkable path from the Spawn to an exit (the first exit is at " + first % map.Width + "," + first / map.Width + ")";
        }

        private static bool[] FromSpawn(JmMap map, JmCatalog catalog)
        {
            var queue = new Queue<int>();
            var seen = new bool[map.Width * map.Height];
            for (int i = 0; i < seen.Length; i++)
                if (map.Region[i] == "Spawn" && Walkable(map, catalog, i)) { seen[i] = true; queue.Enqueue(i); }
            while (queue.Count > 0)
            {
                int i = queue.Dequeue(), x = i % map.Width, y = i / map.Width;
                for (int d = 0; d < 4; d++)
                {
                    int nx = x + StepX[d], ny = y + StepY[d];
                    if (!map.Contains(nx, ny)) continue;
                    int n = map.Index(nx, ny);
                    if (seen[n] || !Walkable(map, catalog, n)) continue;
                    seen[n] = true;
                    queue.Enqueue(n);
                }
            }
            return seen;
        }

        private static bool Reached(JmMap map, bool[] seen, int i)
        {
            int x = i % map.Width, y = i / map.Width;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (map.Contains(x + dx, y + dy) && seen[map.Index(x + dx, y + dy)]) return true;
            return false;
        }

        private static bool Walkable(JmMap map, JmCatalog catalog, int i)
        {
            JmCatalog.Entry g, o;
            if (map.Ground[i] == null || !catalog.Grounds.TryGetValue(map.Ground[i], out g) || g.Blocks) return false;
            return map.Object[i] == null || !catalog.Objects.TryGetValue(map.Object[i], out o) || !o.Blocks;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
