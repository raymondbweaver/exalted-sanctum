using System.Collections.Generic;

namespace wServer.realm.worlds
{
    public partial class KogboldSteamworks
    {
        internal const int FloorHalf = 17;
        private const int FloorDoorX = 148;

        private static readonly int[][] FloorOps =
        {
            new[] { 1, 0, 0, 1 }, new[] { 0, -1, 1, 0 }, new[] { -1, 0, 0, -1 }, new[] { 0, 1, -1, 0 },
            new[] { -1, 0, 0, 1 }, new[] { 1, 0, 0, -1 }, new[] { 0, 1, 1, 0 }, new[] { 0, -1, -1, 0 }
        };
        private static readonly Dictionary<string, int[]> FloorGroups = new Dictionary<string, int[]>
        {
            { "d4", new[] { 0, 1, 2, 3, 4, 5, 6, 7 } }, { "c4", new[] { 0, 1, 2, 3 } }, { "mirrors", new[] { 0, 2, 4, 5 } },
            { "diagonals", new[] { 0, 2, 6, 7 } }, { "c2", new[] { 0, 2 } }, { "none", new[] { 0 } }
        };
        private static readonly string[] FloorWays = { "Right", "Down", "Left", "Up" };
        private static readonly int[][] FloorWayVec = { new[] { 1, 0 }, new[] { 0, 1 }, new[] { -1, 0 }, new[] { 0, -1 } };

        private ushort[,] floorBase;
        private readonly Dictionary<string, ushort> floorKinds = new Dictionary<string, ushort>();

        internal static int CentreX { get { return (int)CoreX; } }
        internal static int CentreY { get { return (int)CoreY; } }

        private void KeepFloorBase()
        {
            floorBase = new ushort[2 * FloorHalf + 1, 2 * FloorHalf + 1];
            for (int i = -FloorHalf; i <= FloorHalf; i++)
                for (int j = -FloorHalf; j <= FloorHalf; j++)
                {
                    int x = CentreX + i, y = CentreY + j;
                    TileToWorld(ref x, ref y);
                    floorBase[i + FloorHalf, j + FloorHalf] = Map[x, y].TileId;
                }
        }

        private static int[] GroupOf(string name)
        {
            int[] g;
            return name != null && FloorGroups.TryGetValue(name, out g) ? g : FloorGroups["none"];
        }

        internal static string Turned(string name, int[] m)
        {
            if (name.Contains("Groove") && m[0] == 0)
                return name.Contains("Vertical") ? name.Replace("Vertical", "Horizontal") : name.Replace("Horizontal", "Vertical");
            for (int w = 0; w < 4; w++)
            {
                string word = " " + FloorWays[w];
                if (!name.EndsWith(word) && !name.Contains(word + " ")) continue;
                int x = m[0] * FloorWayVec[w][0] + m[1] * FloorWayVec[w][1], y = m[2] * FloorWayVec[w][0] + m[3] * FloorWayVec[w][1];
                for (int v = 0; v < 4; v++)
                    if (FloorWayVec[v][0] == x && FloorWayVec[v][1] == y)
                    {
                        int at = name.IndexOf(word);
                        return name.Substring(0, at) + " " + FloorWays[v] + name.Substring(at + word.Length);
                    }
            }
            return name;
        }

        internal static IEnumerable<KeyValuePair<int[], string>> Images(int x, int y, string kind, string group)
        {
            var seen = new HashSet<int>();
            foreach (int k in GroupOf(group))
            {
                var m = FloorOps[k];
                int dx = x - CentreX, dy = y - CentreY;
                int ix = m[0] * dx + m[1] * dy, iy = m[2] * dx + m[3] * dy;
                if (System.Math.Abs(ix) > FloorHalf || System.Math.Abs(iy) > FloorHalf) continue;
                int tx = CentreX + ix, ty = CentreY + iy;
                if (tx == FloorDoorX && ty >= DoorTop && ty <= DoorBottom) continue;
                if (!seen.Add(tx * 1000 + ty)) continue;
                yield return new KeyValuePair<int[], string>(new[] { tx, ty }, kind == "*" ? "*" : Turned(kind, m));
            }
        }

        private void SetFloor(int x, int y, string kind, string group)
        {
            if (floorBase == null) KeepFloorBase();
            foreach (var im in Images(x, y, kind.Trim(), group))
            {
                int tx = im.Key[0], ty = im.Key[1];
                ushort g;
                if (im.Value == "*") g = floorBase[tx - CentreX + FloorHalf, ty - CentreY + FloorHalf];
                else if (!floorKinds.TryGetValue(im.Value, out g)) floorKinds[im.Value] = g = TurnedGround(im.Value);
                if (g != 0) BossGround(tx, ty, g);
            }
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
