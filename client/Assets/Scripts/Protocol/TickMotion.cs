namespace ExaltedSanctum.Protocol
{
    public sealed class TickMotion
    {
        public float X, Y;
        private float fromX, fromY, toX, toY;
        private float vx, vy;
        private int tickAt;
        private int tickId = -1;

        public bool Moving { get { return vx != 0f || vy != 0f; } }

        public void Snap(float x, float y)
        {
            X = fromX = toX = x; Y = fromY = toY = y;
            vx = vy = 0f;
        }

        public bool Settle()
        {
            if (!Moving) return false;
            Snap(toX, toY);
            return true;
        }

        public void OnTick(float x, float y, int tickMs, int id, int lastTickId, int now)
        {
            if (tickId < lastTickId) { X = toX; Y = toY; }
            toX = x; toY = y;
            tickAt = now; tickId = id;
            if (tickMs < 1) tickMs = 1;
            vx = (x - X) / tickMs; vy = (y - Y) / tickMs;
            fromX = X; fromY = Y;
        }

        public void Step(int now, int lastTickId)
        {
            if (!Moving) return;
            if (tickId < lastTickId) { vx = vy = 0f; X = toX; Y = toY; return; }
            int dt = now - tickAt;
            X = fromX + dt * vx; Y = fromY + dt * vy;
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
