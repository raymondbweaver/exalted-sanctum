using System;

namespace wServer.realm.worlds
{
    public partial class LairOfDraconis
    {
        private static readonly int[] QuarterX = { 120, 136, 120, 136 }, QuarterY = { 119, 119, 135, 135 };

        internal const int WyvernSteps = 5;

        private static readonly int[] CrossArm = { 2, 5, 9, 14, 16 }, BandReach = { 0, 3, 9, 14, 17 };

        private static readonly string[][] WaterSteps =
        {
            new[] { "X" },
            new[] { "XX.", "XXX", ".XX" },
            new[] { "XX.XX", "XXXXX", ".XXX.", "XXXXX", "XX.XX" },
            new string[0],
            new[] { "XX...XX", "XXX.XXX", ".XXXXX.", "..XXX..", ".XXXXX.", "XXX.XXX", "XX...XX" }
        };

        private static readonly string[][] LavaSteps =
        {
            new[] { "X" },
            new[] { ".X.", "XXX", ".X." },
            new[] { "XXX", "XXX", "XXX" },
            new string[0],
            new[] { "XXXXX", "XXXXX", "XXXXX", "XXXXX", "XXXXX" }
        };

        partial void WyvernRing()
        {
            ushort white = Type("LOD White Wall"), under = Ground("LOD Black Tile");
            for (int x = RingLeft; x <= RingRight; x++)
                for (int y = RingTop; y <= RingBottom; y++)
                {
                    if (x != RingLeft && x != RingRight && y != RingTop && y != RingBottom) continue;
                    if (Map[x, y].TileId == 0xff) SetGround(x, y, under);
                    PutObject(x, y, white);
                }
        }

        private void WyvernFloor(int step)
        {
            ushort light = Ground("LOD White Tile"), dark = Ground("LOD White Tile Dark");
            int arm = CrossArm[step], reach = BandReach[step];
            for (int x = 112; x <= 144; x++)
                for (int y = 111; y <= 143; y++)
                {
                    int dx = Math.Abs(x - 128), dy = Math.Abs(y - 127);
                    bool lit = dx <= 2 && dy <= 2 || dx == 0 && dy <= arm || dy == 0 && dx <= arm
                               || Border(x, y, 0, reach) || reach > 0 && dx >= 14 && dy >= 14;
                    if (lit && Map[x, y].TileId == dark) SetGround(x, y, light);
                }
            if (!First.HasValue) return;
            switch (First.Value)
            {
                case LodDragon.Pyyr:
                    Quarters(LavaSteps, step, Ground("Lava"), dark);
                    break;
                case LodDragon.Limoz:
                    if (step == WyvernSteps - 1) RockBorder();
                    break;
                case LodDragon.Nikao:
                    Quarters(WaterSteps, step, Ground("LOD Water"), dark);
                    break;
                default:
                    MiasmaBand(reach);
                    break;
            }
        }

        private static bool Border(int x, int y, int depth, int reach)
        {
            int fromX = Math.Min(x - 112, 144 - x), fromY = Math.Min(y - 111, 143 - y);
            return fromX <= depth && fromY < reach || fromY <= depth && fromX < reach;
        }

        private void Quarters(string[][] steps, int step, ushort ground, ushort dark)
        {
            for (int q = 0; q < 4; q++)
            {
                bool mirror = q == 1 || q == 2;
                for (int dx = -3; dx <= 3; dx++)
                    for (int dy = -3; dy <= 3; dy++)
                    {
                        int x = QuarterX[q] + dx, y = QuarterY[q] + dy;
                        if (InShape(steps[step], mirror ? -dx : dx, dy)) SetGround(x, y, ground);
                        else if (Map[x, y].TileId == ground) SetGround(x, y, dark);
                    }
            }
        }

        private static bool InShape(string[] rows, int dx, int dy)
        {
            int half = rows.Length / 2;
            return rows.Length > 0 && Math.Abs(dx) <= half && Math.Abs(dy) <= half && rows[dy + half][dx + half] == 'X';
        }

        private void RockBorder()
        {
            const int left = RingLeft + 1, top = RingTop + 1, right = RingRight - 1, bottom = RingBottom - 1;
            const int wedge = 5;
            for (int x = left; x <= right; x++)
                for (int y = top; y <= bottom; y++)
                {
                    int dx = Math.Min(x - left, right - x), dy = Math.Min(y - top, bottom - y);
                    if (dx == 0 || dy == 0 || Math.Abs(dx - dy) <= wedge - Math.Max(dx, dy)) LimozRock(x, y, "LOD Green Rock");
                }
        }

        private void MiasmaBand(int reach)
        {
            const int left = RingLeft + 1, top = RingTop + 1, right = RingRight - 1, bottom = RingBottom - 1;
            ushort plain = Ground("LOD Miasma Ivory"), dark = Ground("LOD Miasma Ivory Dark");
            for (int x = left; x <= right; x++)
                for (int y = top; y <= bottom; y++)
                {
                    if (!Border(x, y, 2, reach)) continue;
                    bool cross = x == 128 || y == 127;
                    if (x == left || x == right || y == top || y == bottom) SetGround(x, y, plain);
                    else if (x == left + 1 || x == right - 1 || y == top + 1 || y == bottom - 1) SetGround(x, y, cross ? plain : dark);
                    else if (x == left + 2 || x == right - 2 || y == top + 2 || y == bottom - 2)
                    {
                        string edge;
                        if (x == left + 2 && y == top + 2) edge = "Inner BR";
                        else if (x == right - 2 && y == top + 2) edge = "Inner BL";
                        else if (x == left + 2 && y == bottom - 2) edge = "Inner TR";
                        else if (x == right - 2 && y == bottom - 2) edge = "Inner TL";
                        else edge = x == left + 2 ? "Right" : x == right - 2 ? "Left" : y == top + 2 ? "Down" : "Up";
                        if (cross && !edge.StartsWith("Inner")) edge += " Light";
                        SetGround(x, y, Ground("LOD Miasma Ivory " + edge));
                    }
                }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
