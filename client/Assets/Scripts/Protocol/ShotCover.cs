namespace ExaltedSanctum.Protocol
{
    public static class ShotCover
    {
        public static bool GroundStops(bool hasGround) { return !hasGround; }

        public static bool ObjectStops(bool occupySquare, bool enemyOccupySquare, bool noCover, bool blockProjectiles, bool isStatic,
            bool objectIsEnemy, bool playersShot, bool passesCover)
        {
            if (!noCover && (!objectIsEnemy || !playersShot) && (enemyOccupySquare || (!passesCover && occupySquare))) return true;
            return blockProjectiles && isStatic;
        }

        public static bool AtObject(double shotX, double shotY, double objX, double objY, double radius)
        {
            double dx = shotX - objX, dy = shotY - objY;
            return (dx < 0 ? -dx : dx) < radius && (dy < 0 ? -dy : dy) < radius;
        }

        public static int StopMask(bool occupySquare, bool enemyOccupySquare, bool noCover, bool blockProjectiles, bool isStatic, bool objectIsEnemy)
        {
            int m = 0;
            for (int i = 0; i < 4; i++)
                if (ObjectStops(occupySquare, enemyOccupySquare, noCover, blockProjectiles, isStatic, objectIsEnemy, (i & 1) != 0, (i & 2) != 0)) m |= 1 << i;
            return m;
        }

        public static int Bit(bool playersShot, bool passesCover) { return 1 << ((playersShot ? 1 : 0) | (passesCover ? 2 : 0)); }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
