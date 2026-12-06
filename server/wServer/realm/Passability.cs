using System;

namespace wServer.realm
{
    public static class Passability
    {
        public static bool Passable(bool noWalk, bool hasObject, bool staticObject, bool occupies, bool blocksEnemies, bool enemy)
        {
            if (noWalk) return false;
            if (!hasObject) return true;
            if (!staticObject || occupies) return false;
            return !(enemy && blocksEnemies);
        }

        public static bool Occupies(bool occupySquare, bool enemyOccupySquare, bool fullOccupy, string objectClass, bool structure, bool enemy)
        {
            if (enemy) return enemyOccupySquare || fullOccupy || IsWall(objectClass) || structure && occupySquare;
            return occupySquare || enemyOccupySquare || fullOccupy;
        }

        public static bool IsWall(string objectClass)
        {
            return objectClass == "Wall" || objectClass == "ConnectedWall" || objectClass == "CaveWall";
        }

        public static bool Step(Func<float, float, bool> valid, float x, float y, float tx, float ty, out float nx, out float ny)
        {
            nx = x; ny = y;
            if (valid(tx, ty)) { nx = tx; ny = ty; }
            else if (valid(x, ty)) ny = ty;
            else if (valid(tx, y)) nx = tx;
            else return false;
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
