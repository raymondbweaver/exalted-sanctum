using System;
using System.Collections.Generic;

namespace wServer.realm.worlds
{
    public partial class LairOfDraconis
    {
        internal int LimozPhase;
        internal double LimozAt;
        internal bool LimozExcursion;

        internal void LimozEnter(int phase)
        {
            LimozPhase = phase;
            LimozAt = Clock;
            if (phase != 4) LimozExcursion = false;
        }

        internal RealmTime LimozNow { get { return now; } }

        private const int LimozLeft = 158, LimozTop = 111, LimozRight = 190, LimozBottom = 143;
        private static readonly int[] LimozRows = { 7, 5, 3, 2, 2, 1, 1 };

        private static readonly int[] LimozSingles = { 163, 138, 167, 126, 179, 121, 181, 129, 184, 116, 184, 139, 163, 120, 170, 115, 171, 142, 174, 122, 175, 134, 187, 126 };
        private static readonly int[] LimozBlue = { 162, 140, 163, 132, 166, 116, 166, 126, 174, 120, 174, 135, 180, 116, 180, 138, 185, 129 };
        private static readonly int[] LimozGreenWithNikao = { 178, 125, 185, 139, 186, 120 };
        private const string LimozStreams =
            "112:182-183 113:182-183 114:181-182 115:166,180-182 116:165,167,179,181 117:165-166,176-180 118:163-165,174-178 119:163-164,173-176 " +
            "120:163-164,173,175 121:163-164,174 122:163-165 123:164-165 124:164-166,190 125:165-166,188-190 126:165,167,187-190 127:166,186-189 " +
            "128:185-187 129:184,186 130:185 131:162-163 132:162,164 133:163-169 134:165-174 135:168-173,175 136:174 137:180 138:179,181 " +
            "139:162,180-182 140:161,163,181-182 141:181-183 142:182-183 143:182";
        private static readonly string[] LimozBlack =
        {
            "111 TTTTTTTB.................BTTTBTTB", "112 BTBTTBB...................BBTTBTT", "113 TBTBB.......................BBTBT",
            "114 TTB.........T.................BTT", "115 BTB.........B..............T..BTB", "116 TB........................B....BT",
            "117 TB.............................BT", "118 B...............................B", "119 .....T...........................",
            "120 .....B................T..........", "121 .................T...B...........", "122 ................B................",
            "125 ..........T...................T..", "126 .........B...................B...", "128 ........................T........",
            "129 .......................B.........", "133 ..................T..............", "134 .................B...............",
            "136 T...............................B", "137 BT....T........................BT", "138 BT...B.........................BT",
            "139 BTT.......................BT..BTB", "140 TBT...........................BTB", "141 BTBTT.......................BTBBT",
            "142 TBBBBTT......BT...........BTTBTBB", "143 BTBTBTBT.................BTBBTBBT"
        };

        private static IEnumerable<int[]> LimozCorners()
        {
            for (int i = 0; i < LimozRows.Length; i++)
                for (int j = 0; j < LimozRows[i]; j++)
                {
                    yield return new[] { LimozLeft + j, LimozTop + i };
                    yield return new[] { LimozRight - j, LimozTop + i };
                    yield return new[] { LimozLeft + j, LimozBottom - i };
                    yield return new[] { LimozRight - j, LimozBottom - i };
                }
        }

        private static bool LimozFloor(int x, int y) { return x >= LimozLeft && x <= LimozRight && y >= LimozTop && y <= LimozBottom; }

        private static IEnumerable<int[]> LimozRim()
        {
            var corners = new HashSet<long>();
            foreach (var c in LimozCorners()) corners.Add(c[0] * 1000L + c[1]);
            var seen = new HashSet<long>();
            int[][] ways = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
            foreach (var c in LimozCorners())
                foreach (var d in ways)
                {
                    int x = c[0] + d[0], y = c[1] + d[1];
                    long k = x * 1000L + y;
                    if (LimozFloor(x, y) && !corners.Contains(k) && seen.Add(k)) yield return new[] { x, y };
                }
        }

        private void LimozRock(int x, int y, string id)
        {
            ushort type = Type(id);
            var next = Map[x, y].Clone();
            next.ObjType = type;
            next.ObjectDesc = Manager.GameData.ObjectDescs[type];
            if (next.ObjId == 0) next.ObjId = GetNextEntityId();
            Map[x, y] = next;
        }

        partial void LimozBirth()
        {
            LimozPhase = 0;
            LimozAt = Clock;
            LimozExcursion = false;
            switch (First)
            {
                case LodDragon.Pyyr:
                {
                    ushort lava = Ground("Pyyr Lava");
                    foreach (var c in LimozCorners())
                    {
                        LimozRock(c[0], c[1], "LOD Volcanic Rock");
                        SetGround(c[0], c[1], lava);
                    }
                    foreach (var c in LimozRim()) SetGround(c[0], c[1], lava);
                    for (int i = 0; i < LimozSingles.Length; i += 2)
                    {
                        int x = LimozSingles[i], y = LimozSingles[i + 1];
                        if (i >= 12)
                        {
                            LimozRock(x, y, "LOD Green Rock");
                            continue;
                        }
                        LimozRock(x, y, "LOD Volcanic Rock");
                        SetGround(x, y, lava);
                        SetGround(x + 1, y, lava);
                        SetGround(x - 1, y, lava);
                        SetGround(x, y + 1, lava);
                        SetGround(x, y - 1, lava);
                    }
                    break;
                }
                case LodDragon.Nikao:
                {
                    ushort water = Ground("LOD Water");
                    foreach (var c in LimozCorners())
                    {
                        LimozRock(c[0], c[1], "LOD Blue Rock");
                        SetGround(c[0], c[1], water);
                    }
                    foreach (var c in LimozRim())
                        if (c[0] != 186 || c[1] != 141) SetGround(c[0], c[1], water);
                    for (int i = 0; i < LimozBlue.Length; i += 2)
                    {
                        LimozRock(LimozBlue[i], LimozBlue[i + 1], "LOD Blue Rock");
                        SetGround(LimozBlue[i], LimozBlue[i + 1], water);
                    }
                    for (int i = 0; i < LimozGreenWithNikao.Length; i += 2) LimozRock(LimozGreenWithNikao[i], LimozGreenWithNikao[i + 1], "LOD Green Rock");
                    foreach (var row in LimozStreams.Split(' '))
                    {
                        var parts = row.Split(':');
                        int y = int.Parse(parts[0]);
                        foreach (var span in parts[1].Split(','))
                        {
                            var ends = span.Split('-');
                            int from = int.Parse(ends[0]), to = int.Parse(ends[ends.Length - 1]);
                            for (int x = from; x <= to; x++) SetGround(x, y, water);
                        }
                    }
                    break;
                }
                case LodDragon.Feargus:
                    foreach (var row in LimozBlack)
                    {
                        int y = int.Parse(row.Substring(0, 3));
                        for (int i = 4; i < row.Length; i++)
                        {
                            if (row[i] == 'T') LimozRock(LimozLeft + i - 4, y, "LOD Black Rock Top");
                            else if (row[i] == 'B') LimozRock(LimozLeft + i - 4, y, "LOD Black Rock Bot");
                        }
                    }
                    break;
                default:
                    foreach (var c in LimozCorners()) LimozRock(c[0], c[1], "LOD Green Rock");
                    for (int i = 0; i < LimozSingles.Length; i += 2) LimozRock(LimozSingles[i], LimozSingles[i + 1], "LOD Green Rock");
                    break;
            }
        }

        partial void LimozDeathLine()
        {
            LimozEnter(9);
        }

        partial void LimozDeath()
        {
            RemoveAll("LOD Viridian Soul Shard", "LOD Abundant Shield Projectile", "LOD Limoz Shot Spawner");
            Later(3000, () =>
            {
                ushort white = Ground("LOD White Tile");
                var d = DragonOf(LodDragon.Limoz);
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++) SetGround((int) d.RoomX + x, (int) d.RoomY + y, white);
            });
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
