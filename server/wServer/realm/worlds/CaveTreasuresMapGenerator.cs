using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class CaveTreasuresMapGenerator
    {
        public const int Width = 512, Height = 512;
        public const string Wall = "Spider Dirt Wall", Boss = "Golden Oryx Effigy";
        public const int SpawnX = 256, SpawnY = 256;
        public const int CowardiceX = 257, CowardiceY = 255;
        private const int BoulderCaptureX = 187, BoulderTop = 228, BoulderBottom = 259;

        public sealed class Summary
        {
            public int BossVariant, BossX, BossY;
            public int BoulderX, BoulderTop, BoulderBottom;
            public readonly int[] HallLengths = new int[7];
            public readonly Dictionary<string, int[]> Rooms = new Dictionary<string, int[]>();
            public readonly Dictionary<string, int> EnemySet = new Dictionary<string, int>();
            public int Enemies, Pots, FlameTraps, LogTraps;
        }

        public static JmMap Generate(int seed)
        {
            Summary summary;
            return Generate(seed, out summary);
        }

        public static JmMap Generate(int seed, out Summary summary)
        {
            var random = new Random(seed);
            summary = new Summary();
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];

            var rooms = CaveTreasuresPrefabs.Rooms;
            int boss = random.Next(CaveTreasuresPrefabs.Bosses.Length);
            summary.BossVariant = boss + 1;
            var order = new List<CaveTreasuresPrefabs.Piece>(rooms);
            order.Insert(0, CaveTreasuresPrefabs.Bosses[boss]);
            int x = order[order.Count - 1].CaptureX + order[order.Count - 1].Width;
            var placed = new int[order.Count];
            for (int k = order.Count - 1; k >= 0; k--)
            {
                var piece = order[k];
                if (k < order.Count - 1)
                {
                    var hall = CaveTreasuresPrefabs.Halls[k];
                    int len = hall.Lengths[random.Next(hall.Lengths.Length)];
                    summary.HallLengths[k] = len;
                    for (int c = x - len; c < x; c++)
                    {
                        objects[c, hall.Top] = Wall;
                        objects[c, hall.Top + 5] = Wall;
                        for (int r = 0; r < 4; r++) ground[c, hall.Top + 1 + r] = hall.Ground[r];
                    }
                    x -= len;
                }
                x -= piece.Width;
                placed[k] = x;
                Stamp(piece, x, ground, objects);
                summary.Rooms[piece.Room] = new[] { x, x + piece.Width - 1 };
            }

            for (int k = 0; k < order.Count; k++)
            {
                string[][] sets;
                if (!CaveTreasuresPrefabs.Enemies.TryGetValue(order[k].Room, out sets)) continue;
                int pick = order[k].Room == "Boss" ? Math.Min(boss, sets.Length - 1) : random.Next(sets.Length);
                summary.EnemySet[order[k].Room] = pick + 1;
                foreach (string e in sets[pick])
                {
                    string[] p = e.Split('|');
                    int ex = placed[k] + int.Parse(p[1]), ey = int.Parse(p[2]);
                    if (ground[ex, ey] == null || objects[ex, ey] != null) continue;
                    objects[ex, ey] = p[0];
                }
            }

            var map = new JmMap(Width, Height);
            for (int yy = 0; yy < Height; yy++)
                for (int xx = 0; xx < Width; xx++)
                {
                    int i = map.Index(xx, yy);
                    map.Ground[i] = ground[xx, yy];
                    map.Object[i] = objects[xx, yy];
                    string o = objects[xx, yy];
                    if (o == null) continue;
                    if (o == Boss) { summary.BossX = xx; summary.BossY = yy; }
                    else if (o == "Treasure Pot") summary.Pots++;
                    else if (o.StartsWith("Treasure Flame Trap")) summary.FlameTraps++;
                    else if (o == "Log Trap Clockwise") summary.LogTraps++;
                    else if (o.StartsWith("Treasure ") && o != "Treasure Rocks" && o != "Treasure Pile" && o != "Treasure Chests") summary.Enemies++;
                }
            int spawn = map.Index(SpawnX, SpawnY);
            map.Region[spawn] = "Spawn";
            map.Object[map.Index(CowardiceX, CowardiceY)] = "Portal of Cowardice";
            int[] corridor = summary.Rooms["Boulder"];
            summary.BoulderX = corridor[0] + BoulderCaptureX - CaveTreasuresPrefabs.Boulder.CaptureX;
            summary.BoulderTop = BoulderTop;
            summary.BoulderBottom = BoulderBottom;
            return map;
        }

        private static void Stamp(CaveTreasuresPrefabs.Piece piece, int x0, string[,] ground, string[,] objects)
        {
            for (int r = 0; r < piece.Rows.Length; r++)
                for (int c = 0; c < piece.Width; c++)
                {
                    string[] cell = piece.Cell(c, r).Split('|');
                    if (cell[0].Length == 0 && cell[1].Length == 0) continue;
                    int y = CaveTreasuresPrefabs.Top + r;
                    ground[x0 + c, y] = cell[0].Length > 0 ? cell[0] : null;
                    objects[x0 + c, y] = cell[1].Length > 0 ? cell[1] : null;
                }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
