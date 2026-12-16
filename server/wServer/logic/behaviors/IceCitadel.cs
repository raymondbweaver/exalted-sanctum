using System;
using wServer.realm;

namespace wServer.logic.behaviors
{
    internal class IcPollyChain : Behavior
    {
        internal const string AheadKey = "IcAhead";
        private readonly string body, tail;
        private readonly int bodies;
        internal readonly double Spacing;

        public IcPollyChain(string body, string tail, int bodies, double spacing)
        {
            this.body = body;
            this.tail = tail;
            this.bodies = bodies;
            Spacing = spacing;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state != null || host.Owner == null) return;
            state = true;
            Entity ahead = host;
            for (int i = 0; i <= bodies; i++)
            {
                var e = Entity.Resolve(host.Manager, i < bodies ? body : tail);
                if (e == null) return;
                e.Move(host.X, host.Y);
                e.StateStorage[AheadKey] = ahead;
                e.StateStorage[AheadKey + "Gap"] = Spacing;
                host.Owner.EnterWorld(e);
                ahead = e;
            }
        }
    }

    internal class IcPollySegment : Behavior
    {
        private readonly int backMs;

        public IcPollySegment(int backMs = 0)
        {
            this.backMs = backMs;
        }

        private sealed class Seg { public double Heading; public int Cool = -1; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Seg ?? new Seg();
            state = s;
            object o, g;
            var ahead = host.StateStorage.TryGetValue(IcPollyChain.AheadKey, out o) ? o as Entity : null;
            double gap = host.StateStorage.TryGetValue(IcPollyChain.AheadKey + "Gap", out g) ? (double)g : 0.8;
            if (ahead != null && ahead.Owner == host.Owner)
            {
                double dx = ahead.X - host.X, dy = ahead.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d > gap)
                {
                    double k = (d - gap) / d;
                    host.ValidateAndMove(host.X + (float)(dx * k), host.Y + (float)(dy * k));
                    host.UpdateCount++;
                    s.Heading = Math.Atan2(dy, dx) * 180 / Math.PI;
                }
            }
            if (backMs <= 0) return;
            if (s.Cool < 0) s.Cool = Random.Next(backMs);
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            s.Cool = backMs;
            if (host.GetNearestEntity(15, null) == null) return;
            LibraryShots.Fire(host, 0, host.X, host.Y, s.Heading + 180, time, 1, 0);
        }
    }

    internal class IcShutDoors : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var citadel = host.Owner as realm.worlds.IceCitadel;
            if (citadel != null) citadel.ShutDoors();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class IcPlace : Behavior
    {
        private readonly string kind;
        private readonly double dist;
        private readonly double[] angles;

        public IcPlace(string kind, double dist, params double[] angles)
        {
            this.kind = kind;
            this.dist = dist;
            this.angles = angles.Length == 0 ? new double[] { 0 } : angles;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            foreach (double a in angles)
            {
                var e = Entity.Resolve(host.Manager, kind);
                if (e == null) return;
                double r = a * Math.PI / 180;
                e.Move(host.X + (float)(dist * Math.Cos(r)), host.Y + (float)(dist * Math.Sin(r)));
                host.Owner.EnterWorld(e);
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class IcDrop : Behavior
    {
        private readonly string kind;
        private readonly int coolDown;

        public IcDrop(string kind, int coolDown)
        {
            this.kind = kind;
            this.coolDown = coolDown;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = 0; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = state is int ? (int)state : 0;
            cool -= time.thisTickTimes;
            if (cool <= 0 && host.Owner != null)
            {
                var e = Entity.Resolve(host.Manager, kind);
                e.Move(host.X, host.Y);
                host.Owner.EnterWorld(e);
                cool = coolDown;
            }
            state = cool;
        }
    }

    internal class IcEsbenP2Attacks : Behavior
    {
        private sealed class S { public double Spin; public double Gem; public int Tick; public int GemCool = 2010; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S ?? new S();
            state = s;
            s.Tick -= time.thisTickTimes;
            if (s.Tick <= 0)
            {
                s.Tick += 200;
                if (host.GetNearestEntity(20, null) != null)
                {
                    LibraryShots.Fire(host, 13, host.X, host.Y, s.Spin, time, 4, 11.3);
                    LibraryShots.Fire(host, 13, host.X, host.Y, s.Spin + 180, time, 4, 11.3);
                }
                s.Spin -= 2.2;
            }
            s.GemCool -= time.thisTickTimes;
            if (s.GemCool > 0) return;
            s.GemCool += 2010;
            if (host.GetNearestEntity(20, null) == null) return;
            for (int id = 39; id <= 53; id++)
            {
                double a = s.Gem + (id - 39) * 3 + (id % 2 == 1 ? 0 : 45);
                LibraryShots.Fire(host, id, host.X, host.Y, a, time, 1, 0);
                LibraryShots.Fire(host, id, host.X, host.Y, a + 174, time, 1, 0);
            }
            s.Gem -= 22;
        }
    }
}
// Last modified by raymond at 7:34 PM EST December 15th, 2026
