using System;
using System.Collections.Generic;

namespace wServer.realm.worlds
{
    internal static class VaultFloor
    {
        private const ushort First = 0x74, Last = 0x78;

        private const string FixedRuns =
            "42:40-42 42:46-49 59:37-41 59:47-51 60:37 60:41 60:47 60:51 61:37 61:41 61:43-45 61:47 61:51 62:37 62:41 62:43-45 62:47 62:51 " +
            "63:37-41 63:43-45 63:47-51 64:43-45 65:39-49 66:39-49 67:39-49 68:43-45 69:37-41 69:43-45 69:47-51 70:25 70:37 70:41 70:43-45 " +
            "70:47 70:51 70:63 71:25 71:37 71:41 71:43-45 71:47 71:51 71:63 72:25 72:37 72:41 72:47 72:63 73:25 73:37-41 73:47-50 73:63 " +
            "74:25 74:63 75:25 75:63 76:25 76:63 77:25 77:63 78:25 78:63 79:25 79:40-42 79:46-48 79:63 80:25 80:38-40 80:48-50 80:63";

        private static readonly int[][] Shares =
        {
            new[] { 44, 20, 13, 4, 19 }, new[] { 62, 10, 6, 14, 9 }, new[] { 65, 12, 7, 9, 7 }, new[] { 41, 20, 23, 5, 12 },
            new[] { 65, 11, 5, 6, 13 }, new[] { 64, 10, 11, 8, 7 }, new[] { 53, 14, 24, 2, 6 }, new[] { 60, 8, 7, 12, 13 },
            new[] { 52, 17, 11, 15, 4 }, new[] { 57, 18, 13, 7, 6 }, new[] { 68, 11, 8, 7, 7 }, new[] { 37, 21, 20, 17, 6 },
            new[] { 40, 18, 14, 16, 12 }, new[] { 53, 12, 7, 8, 20 }, new[] { 61, 10, 18, 5, 6 }, new[] { 68, 5, 11, 9, 7 },
            new[] { 57, 15, 3, 17, 8 }, new[] { 46, 11, 14, 20, 8 }, new[] { 49, 8, 21, 7, 15 }, new[] { 32, 17, 29, 11, 12 },
            new[] { 38, 28, 8, 12, 15 }, new[] { 55, 8, 7, 8, 21 },
        };

        private static readonly HashSet<int> Fixed = ReadRuns(FixedRuns);

        private static HashSet<int> ReadRuns(string runs)
        {
            var set = new HashSet<int>();
            foreach (var run in runs.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var yx = run.Split(':');
                int y = int.Parse(yx[0]);
                var xs = yx[1].Split('-');
                int x0 = int.Parse(xs[0]), x1 = xs.Length > 1 ? int.Parse(xs[1]) : x0;
                for (int x = x0; x <= x1; x++) set.Add(x << 16 | y);
            }
            return set;
        }

        public static int Redraw(World world, Random rand)
        {
            var shares = Shares[rand.Next(Shares.Length)];
            int total = 0;
            foreach (int s in shares) total += s;
            int rolled = 0;
            var map = world.Map;
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    var tile = map[x, y];
                    if (tile.TileId < First || tile.TileId > Last || Fixed.Contains(x << 16 | y)) continue;
                    int r = rand.Next(total), k = 0;
                    while (r >= shares[k]) r -= shares[k++];
                    var t = tile.Clone();
                    t.TileId = (ushort)(First + k);
                    map[x, y] = t;
                    rolled++;
                }
            return rolled;
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
