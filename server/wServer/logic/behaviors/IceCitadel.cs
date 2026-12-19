using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.logic.transitions;
using db;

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
            for (int i = 0; i <= bodies; i++)
            {
                var e = Entity.Resolve(host.Manager, i < bodies ? body : tail);
                if (e == null) return;
                e.Move(host.X, host.Y);
                ChainLink.Join(host, e, AheadKey);
                e.StateStorage[AheadKey + "Gap"] = Spacing;
                host.Owner.EnterWorld(e);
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

        private sealed class Seg { public readonly ChainLink Link = new ChainLink(); public int Cool = -1; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Seg ?? new Seg();
            state = s;
            object g;
            var ahead = ChainLink.Ahead(host, IcPollyChain.AheadKey);
            double gap = host.StateStorage.TryGetValue(IcPollyChain.AheadKey + "Gap", out g) ? (double)g : 0.8;
            if (ahead != null) s.Link.Keep(host, ahead, gap, 0, time);
            if (backMs <= 0) return;
            if (s.Cool < 0) s.Cool = Random.Next(backMs);
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            s.Cool = backMs;
            if (host.GetNearestEntity(15, null) == null) return;
            LibraryShots.Fire(host, 0, host.X, host.Y, s.Link.Heading + 180, time, 1, 0);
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
        private sealed class S { public double Spin = 352.25; public double Gem = 48.3; public int Tick; public int GemCool = 2010; }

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
                double a = s.Gem + (id % 2 == 1 ? 0 : 45);
                LibraryShots.Fire(host, id, host.X, host.Y, a, time, 1, 0);
                LibraryShots.Fire(host, id, host.X, host.Y, a + 174, time, 1, 0);
            }
            s.Gem -= 22.2;
        }
    }

    internal class IcGuard : Behavior
    {
        private readonly int ms;

        public IcGuard(int ms)
        {
            this.ms = ms;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = ms });
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class IcBearCharge : Behavior
    {
        private sealed class S
        {
            public double Dx, Dy, Speed, Left, Heading;
            public int DashMs = -1, Tick;
            public bool Done;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S ?? new S();
            state = s;
            if (s.Done) return;
            double sec = time.thisTickTimes / 1000.0;
            if (s.DashMs < 0)
            {
                var p = host.GetNearestEntity(10, null);
                if (p != null)
                {
                    double dx = p.X - host.X, dy = p.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
                    if (d > 0.1)
                    {
                        s.Dx = dx / d; s.Dy = dy / d; s.Left = d; s.Speed = 2.9; s.DashMs = 0;
                        s.Heading = Math.Atan2(dy, dx) * 180 / Math.PI;
                    }
                }
            }
            double step;
            if (s.DashMs >= 0)
            {
                step = Math.Min(s.Speed * sec, Math.Max(0.05, s.Left + 0.5));
                s.Speed = Math.Min(9.75, s.Speed + 6.75 * sec);
                s.DashMs += time.thisTickTimes;
            }
            else
            {
                int way = Random.Next(8);
                s.Heading = way * 45;
                s.Dx = Math.Cos(way * Math.PI / 4); s.Dy = Math.Sin(way * Math.PI / 4);
                step = 5.25 * sec;
            }
            float ox = host.X, oy = host.Y;
            host.ValidateAndMove(host.X + (float)(s.Dx * step), host.Y + (float)(s.Dy * step));
            host.UpdateCount++;
            double moved = Math.Sqrt((host.X - ox) * (host.X - ox) + (host.Y - oy) * (host.Y - oy));
            s.Tick -= time.thisTickTimes;
            if (s.Tick <= 0 && host.GetNearestEntity(20, null) != null)
            {
                s.Tick += 200;
                LibraryShots.Fire(host, 1, host.X, host.Y, s.Heading, time, 2, 180);
            }
            if (s.DashMs < 0) return;
            s.Left -= moved;
            if (moved < step * 0.5 || s.Left <= -0.5 || s.DashMs >= 2000)
            {
                s.Done = true;
                host.StateStorage[DoneKey] = true;
            }
        }

        internal const string DoneKey = "IcBearDone";
    }

    internal class IcBearStopTransition : Transition
    {
        public IcBearStopTransition(string targetState) : base(targetState) { }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
            host.StateStorage.Remove(IcBearCharge.DoneKey);
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = state is int ? (int)state : 0;
            ms += time.thisTickTimes;
            state = ms;
            object done;
            if (host.StateStorage.TryGetValue(IcBearCharge.DoneKey, out done) && (bool)done)
            {
                host.StateStorage.Remove(IcBearCharge.DoneKey);
                state = 0;
                return true;
            }
            if (ms < 3400) return false;
            state = 0;
            return true;
        }
    }

    internal class IcChevron : Behavior
    {
        private readonly int coolDown;

        public IcChevron(int coolDown)
        {
            this.coolDown = coolDown;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = state is int ? (int)state : coolDown;
            cool -= time.thisTickTimes;
            if (cool <= 0)
            {
                cool += coolDown;
                var p = host.GetNearestEntity(20, null);
                if (p != null)
                {
                    double a = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
                    for (int k = -2; k <= 2; k++)
                    {
                        double arm = (a + 180 + (k < 0 ? -56 : 56)) * Math.PI / 180, r = Math.Abs(k) * 0.9;
                        LibraryShots.Fire(host, 1, host.X + r * Math.Cos(arm), host.Y + r * Math.Sin(arm), a, time);
                    }
                }
            }
            state = cool;
        }
    }

    internal class IcIceBolts : Behavior
    {
        private static readonly double[] Pairs = { 0, -50, -47, -70, -100, -97 }, Singles = { 110, 140, 150 };

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = state is int ? (int)state : 0;
            cool -= time.thisTickTimes;
            if (cool <= 0)
            {
                cool += 1000;
                var p = host.GetNearestEntity(20, null);
                if (p != null)
                {
                    double b = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
                    foreach (double d in Pairs) LibraryShots.Fire(host, 25, host.X, host.Y, b + d + 90, time, 2, 180);
                    foreach (double d in Singles) LibraryShots.Fire(host, 25, host.X, host.Y, b + d, time);
                }
            }
            state = cool;
        }
    }

    internal class IcCompassVolley : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int n = state is int ? (int)state : 0;
            int cool = n >> 1;
            cool -= time.thisTickTimes;
            bool seven = (n & 1) == 0;
            if (cool <= 0)
            {
                cool += 1000;
                if (host.GetNearestEntity(20, null) != null)
                {
                    double c = Random.NextDouble() * 360;
                    LibraryShots.Fire(host, 1, host.X, host.Y, c, time, seven ? 7 : 6, 45);
                    LibraryShots.Fire(host, 2, host.X, host.Y, c, time, seven ? 6 : 5, 22.5);
                    seven = !seven;
                }
            }
            state = (Math.Max(cool, 0) << 1) | (seven ? 0 : 1);
        }
    }

    internal class IcHordeWaves : Behavior
    {
        internal const string FinalKey = "IcFinal";
        private static readonly int[] At = { 500, 15600, 30700 };
        private static readonly string[] Minor =
        {
            "Minor Creepy Weird Dark Spirit Mental Manifestation Horde 1", "Minor Creepy Weird Dark Spirit Mental Manifestation Horde 2",
            "Minor Creepy Weird Dark Spirit Mental Manifestation Horde 3",
        };
        private static readonly string[] Big =
        {
            "Creepy Weird Dark Spirit Mental Manifestation Horde 2", "Creepy Weird Dark Spirit Mental Manifestation Horde 3",
            "Creepy Weird Dark Spirit Mental Manifestation Horde 4",
        };

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
            host.StateStorage[FinalKey] = true;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = state is int ? (int)state : 0;
            int next = ms + time.thisTickTimes;
            foreach (int at in At)
                if (ms < at && next >= at) Wave(host);
            state = next;
        }

        private void Wave(Entity host)
        {
            ushort marker;
            if (host.Owner == null || !host.Manager.GameData.IdToObjectType.TryGetValue("ic Boss Horde", out marker)) return;
            foreach (var m in host.Owner.Enemies.Values.Where(e => e.ObjectType == marker).ToArray())
            {
                bool side = m.Y < 10 || m.Y > 31;
                string kind = side && Random.Next(2) == 0 ? Big[Random.Next(Big.Length)] : Minor[Random.Next(Minor.Length)];
                LibraryShots.Spawn(host, kind, m.X, m.Y);
            }
        }
    }

    internal class IcSoul : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (state is int ? (int)state : 0) + time.thisTickTimes;
            state = ms;
            if (ms < 1000 || host.Owner == null) return;
            ushort esbenType;
            if (!host.Manager.GameData.IdToObjectType.TryGetValue("ic Esben the Neurotic", out esbenType)) return;
            var esben = host.GetNearestEntity(60, esbenType);
            if (esben == null) return;
            double dx = esben.X - host.X, dy = esben.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d > 1)
            {
                double step = Math.Min(d, Math.Max(5.5, d / 2.0) * time.thisTickTimes / 1000.0);
                host.Move(host.X + (float)(dx / d * step), host.Y + (float)(dy / d * step));
                host.UpdateCount++;
                return;
            }
            object final;
            if (esben.StateStorage.TryGetValue(IcHordeWaves.FinalKey, out final) && (bool)final)
                LibraryShots.Spawn(host, "ic Ase's Soul Collector", host.X, host.Y);
            host.Owner.LeaveWorld(host);
        }
    }

    internal class IcFlames : Behavior
    {
        private readonly int firstMs, everyMs;

        public IcFlames(int firstMs, int everyMs)
        {
            this.firstMs = firstMs;
            this.everyMs = everyMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = firstMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (state is int ? (int)state : firstMs) - time.thisTickTimes;
            ushort glow;
            if (cool <= 0 && host.Owner != null && host.Manager.GameData.IdToObjectType.TryGetValue("ic boss heat glow", out glow))
            {
                cool += everyMs;
                var glows = host.Owner.Enemies.Values.Where(e => e.ObjectType == glow).ToArray();
                if (glows.Length > 0)
                {
                    var g = glows[Random.Next(glows.Length)];
                    LibraryShots.Spawn(host, "ic Broken Flame", g.X, g.Y);
                }
            }
            state = cool;
        }
    }

    internal class IcClear : Behavior
    {
        private readonly string[] kinds;

        public IcClear(params string[] kinds)
        {
            this.kinds = kinds;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            var types = new HashSet<ushort>();
            foreach (var k in kinds)
            {
                ushort t;
                if (host.Manager.GameData.IdToObjectType.TryGetValue(k, out t)) types.Add(t);
            }
            foreach (var e in host.Owner.Enemies.Values.Where(e => types.Contains(e.ObjectType)).ToArray())
                host.Owner.LeaveWorld(e);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
