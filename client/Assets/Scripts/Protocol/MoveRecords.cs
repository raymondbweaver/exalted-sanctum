using System.Collections.Generic;

namespace ExaltedSanctum.Protocol
{
    public sealed class MoveRecords
    {
        public int LastClear = -1;
        public readonly List<MoveCheck.Record> Records = new List<MoveCheck.Record>();

        private int Slot(int time) { return (time - LastClear + 50) / 100; }
        private int Score(int slot, int time) { int d = time - LastClear - slot * 100; return d < 0 ? -d : d; }

        public void Add(int time, float x, float y)
        {
            if (LastClear < 0) return;
            int slot = Slot(time);
            if (slot < 1 || slot > 10) return;
            var r = new MoveCheck.Record(time, x, y);
            if (Records.Count == 0) { Records.Add(r); return; }
            var last = Records[Records.Count - 1];
            if ((int)last.X != (int)x || (int)last.Y != (int)y || slot != Slot(last.Time)) { Records.Add(r); return; }
            if (Score(slot, time) < Score(slot, last.Time)) Records[Records.Count - 1] = r;
        }

        public MoveCheck.Record[] Take(int time)
        {
            var all = Records.ToArray();
            Clear(time);
            return all;
        }

        public void Clear(int time)
        {
            Records.Clear();
            LastClear = time;
        }
    }

    public sealed class WalkGround
    {
        private float held = -1f;

        public float For(float ground)
        {
            if (held < 0f) held = ground;
            return ground < held ? ground : held;
        }

        public void Moved(float ground) { held = ground; }

        public void Reset() { held = -1f; }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
