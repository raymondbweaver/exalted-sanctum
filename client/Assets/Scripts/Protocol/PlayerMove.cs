using System;

namespace ExaltedSanctum.Protocol
{
    public static class PlayerMove
    {
        private const double MaxStep = 0.4;

        public static void Move(Func<int, int, bool> walkable, Func<int, int, bool> fullOccupy, float x, float y, float tx, float ty, out float nx, out float ny)
        {
            double cx = x, cy = y, dx = tx - (double)x, dy = ty - (double)y;
            int homeX = (int)Math.Floor(x), homeY = (int)Math.Floor(y);
            if (dx < MaxStep && dx > -MaxStep && dy < MaxStep && dy > -MaxStep)
                Step(walkable, fullOccupy, homeX, homeY, cx, cy, tx, ty, out cx, out cy);
            else
            {
                double part = MaxStep / Math.Max(Math.Abs(dx), Math.Abs(dy)), done = 0;
                for (bool last = false; !last; done += part)
                {
                    if (done + part >= 1) { part = 1 - done; last = true; }
                    Step(walkable, fullOccupy, homeX, homeY, cx, cy, cx + dx * part, cy + dy * part, out cx, out cy);
                }
            }
            nx = (float)cx; ny = (float)cy;
        }

        public static bool Valid(Func<int, int, bool> walkable, Func<int, int, bool> fullOccupy, int homeX, int homeY, double x, double y)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            if (!(ix == homeX && iy == homeY) && !walkable(ix, iy)) return false;
            double fx = x - ix, fy = y - iy;
            int sx = fx < 0.5 ? -1 : fx > 0.5 ? 1 : 0, sy = fy < 0.5 ? -1 : fy > 0.5 ? 1 : 0;
            if (sx != 0 && fullOccupy(ix + sx, iy)) return false;
            if (sy != 0 && fullOccupy(ix, iy + sy)) return false;
            if (sx != 0 && sy != 0 && fullOccupy(ix + sx, iy + sy)) return false;
            return true;
        }

        private static void Step(Func<int, int, bool> walkable, Func<int, int, bool> fullOccupy, int homeX, int homeY,
            double x, double y, double tx, double ty, out double nx, out double ny)
        {
            bool crossX = ((x % 0.5).CompareTo(0.0) == 0 && tx.CompareTo(x) != 0) || (int)(x / 0.5) != (int)(tx / 0.5);
            bool crossY = ((y % 0.5).CompareTo(0.0) == 0 && ty.CompareTo(y) != 0) || (int)(y / 0.5) != (int)(ty / 0.5);
            if ((!crossX && !crossY) || Valid(walkable, fullOccupy, homeX, homeY, tx, ty)) { nx = tx; ny = ty; return; }
            double lineX = 0, lineY = 0;
            if (crossX)
            {
                lineX = tx > x ? (int)(tx * 2) / 2.0 : (int)(x * 2) / 2.0;
                if ((int)lineX > (int)x) lineX -= 0.01;
            }
            if (crossY)
            {
                lineY = ty > y ? (int)(ty * 2) / 2.0 : (int)(y * 2) / 2.0;
                if ((int)lineY > (int)y) lineY -= 0.01;
            }
            if (!crossX) { nx = tx; ny = lineY; return; }
            if (!crossY) { nx = lineX; ny = ty; return; }
            double overX = tx > x ? tx - lineX : lineX - tx, overY = ty > y ? ty - lineY : lineY - ty;
            if (overX > overY)
            {
                if (Valid(walkable, fullOccupy, homeX, homeY, tx, lineY)) { nx = tx; ny = lineY; return; }
                if (Valid(walkable, fullOccupy, homeX, homeY, lineX, ty)) { nx = lineX; ny = ty; return; }
            }
            else
            {
                if (Valid(walkable, fullOccupy, homeX, homeY, lineX, ty)) { nx = lineX; ny = ty; return; }
                if (Valid(walkable, fullOccupy, homeX, homeY, tx, lineY)) { nx = tx; ny = lineY; return; }
            }
            nx = lineX; ny = lineY;
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
