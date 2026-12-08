using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class InfernalAbyssMapGenerator
    {
        public const int Width = AbyssMapGenerator.Width, Height = AbyssMapGenerator.Height;
        public const int MinWay = AbyssMapGenerator.MinimumRoute, MaxWay = AbyssMapGenerator.MaximumRoute;
        public const string Wall = AbyssMapGenerator.Wall;
        public const string Boss = "Infernal Archdemon Malphas", Portal = "Portal of Cowardice";

        public sealed class Summary
        {
            public int Rooms, Corridors, WayRooms, Enemies, Forts;
            public int SpawnX, SpawnY, BossX, BossY;
            public int[] BossBox;
            public readonly List<int> BranchDepths = new List<int>();
            public readonly List<string> RoomNames = new List<string>();
            public readonly List<int[]> RoomSpots = new List<int[]>();
            public readonly List<int[]> Doors = new List<int[]>();
            public readonly Dictionary<string, int> EnemyCounts = new Dictionary<string, int>();
        }

        private static readonly string[] CrowdNames =
        {
            "Brute of the Abyss", "Brute Warrior of the Abyss", "Imp of the Abyss", "Demon Mage of the Abyss", "Demon of the Abyss",
            "Infernal Brute Berserker", "Blacksmith of the Abyss", "White Demon of the Abyss", "Demon Warrior of the Abyss",
            "Infernal Demon Warrior", "Infernal Sorceress"
        };
        private static readonly int[][] Crowd = { new[] { 11 }, new[] { 9 }, new[] { 5 }, new[] { 5 }, new[] { 4 }, new[] { 3 }, new[] { 2 }, new[] { 2 }, new[] { 1 }, new[] { 1 }, new[] { 1 } };

        private static readonly Dictionary<AbyssPrefabs.Prefab, InfernalAbyssPrefabs.Piece> cuts = new Dictionary<AbyssPrefabs.Prefab, InfernalAbyssPrefabs.Piece>();
        private static readonly AbyssMapGenerator.Variant Infernal = MakeVariant();

        private static AbyssMapGenerator.Variant MakeVariant()
        {
            AbyssPrefabs.Prefab spawn = null, boss = null;
            var forts = new List<AbyssPrefabs.Prefab>();
            foreach (var piece in InfernalAbyssPrefabs.All)
            {
                if (piece.Kind == InfernalAbyssPrefabs.Kind.Spawn) spawn = Convert(piece, Portal);
                else if (piece.Kind == InfernalAbyssPrefabs.Kind.Boss) boss = Convert(piece, Boss);
                else if (FortLike(piece)) forts.Add(Convert(piece, null));
            }
            var chances = new int[forts.Count][];
            for (int i = 0; i < chances.Length; i++) chances[i] = new[] { 1 };
            return new AbyssMapGenerator.Variant
            {
                Spawn = spawn, BossRoom = boss, BossName = Boss, Forts = forts.ToArray(), FortChances = chances, MinForts = 2, MaxForts = 4,
                Treasure = false, Turn = false, SpawnBelowPortal = true, Placed = Placed, CrowdNames = CrowdNames, Crowd = Crowd
            };
        }

        private static bool FortLike(InfernalAbyssPrefabs.Piece piece)
        {
            int own = 0;
            foreach (var row in piece.Rows)
                for (int x = 0; x < piece.Width; x++)
                {
                    string g = InfernalAbyssPrefabs.Grounds[InfernalAbyssPrefabs.Alphabet.IndexOf(row[2 * x])];
                    string o = InfernalAbyssPrefabs.Objects[InfernalAbyssPrefabs.Alphabet.IndexOf(row[2 * x + 1])];
                    if (Own(g) || Own(o)) own++;
                }
            return own * 5 >= piece.Width * piece.Height;
        }

        private static bool Own(string id) { return id != null && (id.Contains("Fort") || id.StartsWith("IAbyss", StringComparison.Ordinal)); }

        private static AbyssPrefabs.Prefab Convert(InfernalAbyssPrefabs.Piece piece, string spotOn)
        {
            var cells = new List<string>();
            var rows = new string[piece.Height];
            for (int y = 0; y < piece.Height; y++)
            {
                var row = new char[piece.Width];
                for (int x = 0; x < piece.Width; x++)
                {
                    string g = InfernalAbyssPrefabs.Grounds[InfernalAbyssPrefabs.Alphabet.IndexOf(piece.Rows[y][2 * x])];
                    string o = InfernalAbyssPrefabs.Objects[InfernalAbyssPrefabs.Alphabet.IndexOf(piece.Rows[y][2 * x + 1])];
                    string cell = (g ?? "") + "|" + (o ?? "");
                    int k = cells.IndexOf(cell);
                    if (k < 0) { k = cells.Count; cells.Add(cell); }
                    row[x] = AbyssPrefabs.Alphabet[k];
                }
                rows[y] = new string(row);
            }
            int m = InfernalAbyssPrefabs.Margin;
            var doors = new List<AbyssPrefabs.Door>();
            foreach (string d in piece.Doors)
            {
                int at = m + int.Parse(d.Substring(1));
                if (d[0] == 'N') doors.Add(new AbyssPrefabs.Door(at, 0, 0, -1));
                else if (d[0] == 'S') doors.Add(new AbyssPrefabs.Door(at, piece.Height - 1, 0, 1));
                else if (d[0] == 'W') doors.Add(new AbyssPrefabs.Door(0, at, -1, 0));
                else doors.Add(new AbyssPrefabs.Door(piece.Width - 1, at, 1, 0));
            }
            int sx = piece.Width / 2, sy = piece.Height / 2;
            foreach (var t in piece.Things)
                if (t.Name == spotOn) { sx = (int)Math.Floor(t.X); sy = (int)Math.Floor(t.Y); }
            var prefab = new AbyssPrefabs.Prefab { Name = piece.Name, SpotX = sx, SpotY = sy, Doors = doors.ToArray(), Cells = cells.ToArray(), Rows = rows };
            cuts[prefab] = piece;
            return prefab;
        }

        private static IEnumerable<KeyValuePair<string, int[]>> Placed(AbyssPrefabs.Prefab prefab)
        {
            InfernalAbyssPrefabs.Piece piece;
            if (!cuts.TryGetValue(prefab, out piece)) yield break;
            foreach (var t in piece.Things)
                if (t.Name != Boss && t.Name != Portal)
                    yield return new KeyValuePair<string, int[]>(t.Name, new[] { (int)Math.Floor(t.X), (int)Math.Floor(t.Y) });
        }

        public static JmMap Generate(int seed)
        {
            Summary summary;
            return Generate(seed, out summary);
        }

        public static JmMap Generate(int seed, out Summary summary)
        {
            AbyssMapGenerator.Summary a;
            JmMap map;
            try { map = AbyssMapGenerator.Generate(seed, out a, Infernal); }
            catch (InvalidOperationException) { throw new InvalidOperationException("The Infernal Abyss found no layout for seed " + seed + "."); }
            var s = summary = new Summary
            {
                Rooms = a.Rooms, Corridors = a.Corridors, WayRooms = a.Route, Forts = a.Forts, SpawnX = a.SpawnX, SpawnY = a.SpawnY, BossX = a.BossX, BossY = a.BossY,
                BossBox = a.BossBox
            };
            s.BranchDepths.AddRange(a.RoomCrowds);
            s.RoomNames.AddRange(a.RoomNames);
            foreach (var box in a.RoomBoxes) s.RoomSpots.Add(new[] { box[0] + box[2] / 2, box[1] + box[3] / 2 });
            s.Doors.AddRange(a.CorridorMiddles);
            var enemies = new HashSet<string>(CrowdNames);
            foreach (var piece in InfernalAbyssPrefabs.All)
                foreach (var t in piece.Things)
                    if (t.Name != Boss && t.Name != Portal) enemies.Add(t.Name);
            foreach (string o in map.Object)
                if (o != null && enemies.Contains(o))
                {
                    int n;
                    s.EnemyCounts.TryGetValue(o, out n);
                    s.EnemyCounts[o] = n + 1;
                    s.Enemies++;
                }
            return map;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
