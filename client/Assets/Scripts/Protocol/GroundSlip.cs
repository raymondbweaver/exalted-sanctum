using System;

namespace ExaltedSanctum.Protocol
{
    public sealed class GroundSlip
    {
        public const string Feature = "grounds.1";
        public const float MinMs = 50, MaxMs = 3000, MinSpeed = 0.1f, MaxSpeed = 2f, MaxPush = 3f;

        public float X { get; private set; }
        public float Y { get; private set; }

        public bool Moving { get { return X * X + Y * Y > 1e-6f; } }

        public void Stop() { X = Y = 0f; }

        public void Step(float wantX, float wantY, float top, float slipMs, float ms)
        {
            float dx = wantX - X, dy = wantY - Y, far = (float)Math.Sqrt(dx * dx + dy * dy), most = slipMs > 0f ? top * ms / slipMs : far;
            if (far <= most) { X = wantX; Y = wantY; }
            else { X += dx / far * most; Y += dy / far * most; }
            float speed = (float)Math.Sqrt(X * X + Y * Y);
            if (speed > top) { float less = top > 0f ? top / speed : 0f; X *= less; Y *= less; }
        }

        public void Moved(float stepX, float stepY, float gotX, float gotY)
        {
            if (Math.Abs(gotX) < Math.Abs(stepX) * 0.5f) X = 0f;
            if (Math.Abs(gotY) < Math.Abs(stepY) * 0.5f) Y = 0f;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
