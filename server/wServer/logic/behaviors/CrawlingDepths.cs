using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{
    internal static class Arachna
    {
        [ThreadStatic] private static Random rand;
        internal static Random Rand { get { return rand ?? (rand = new Random()); } }

        internal static IEnumerable<Enemy> Sacs(World w)
        {
            if (w == null) yield break;
            foreach (var name in CrawlingDepths.Sacs)
                foreach (var e in w.Enemies.Values)
                    if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == name && e.HP > 0) yield return e;
        }

        internal static string Webbed(World w)
        {
            var cd = w as CrawlingDepths;
            return cd != null ? cd.Webbed : CrawlingDepths.Sacs[3];
        }

        internal static void Set(Entity e, ConditionEffectIndex c, bool on)
        {
            bool has = e.HasConditionEffect((ConditionEffects)(1 << ((int)c - 1)));
            if (has != on) e.ApplyConditionEffect(new ConditionEffect { Effect = c, DurationMS = on ? -1 : 0 });
        }

        internal static void Flash(Entity e, uint rgb, double period, int cycles)
        {
            e.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, PosA = new Position { X = (float)period, Y = cycles }, TargetId = e.Id,
                Color = new ARGB(0xff000000 | rgb)
            }, null);
        }
    }

    internal class ArachnaBuffs : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var alive = new HashSet<string>(Arachna.Sacs(host.Owner).Select(s => s.ObjectDesc.ObjectId));
            Arachna.Set(host, ConditionEffectIndex.Speedy, alive.Contains(CrawlingDepths.Sacs[0]));
            Arachna.Set(host, ConditionEffectIndex.Damaging, alive.Contains(CrawlingDepths.Sacs[1]));
            Arachna.Set(host, ConditionEffectIndex.Armored, alive.Contains(CrawlingDepths.Sacs[2]));
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            Arachna.Set(host, ConditionEffectIndex.Speedy, false);
            Arachna.Set(host, ConditionEffectIndex.Damaging, false);
            Arachna.Set(host, ConditionEffectIndex.Armored, false);
        }
    }

    internal class ArachnaSacs : Behavior
    {
        private readonly bool open;

        public ArachnaSacs(bool open)
        {
            this.open = open;
        }

        private sealed class Progress
        {
            public int Ms;
            public Enemy Target;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Progress();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var p = state as Progress ?? new Progress();
            state = p;
            p.Ms += time.thisTickTimes;
            var sacs = Arachna.Sacs(host.Owner).ToList();
            if (!open)
            {
                foreach (var s in sacs) Arachna.Set(s, ConditionEffectIndex.Invulnerable, true);
                return;
            }
            string webbed = Arachna.Webbed(host.Owner);
            bool webbedLast = sacs.Count == 1;
            if (p.Target == null)
            {
                p.Target = sacs.Where(s => (s.ObjectDesc.ObjectId != webbed || webbedLast) && s.HP < s.MaxHP / 2)
                    .OrderBy(s => (double)s.HP / s.MaxHP).FirstOrDefault();
                if (p.Target != null)
                    foreach (var s in sacs.Where(s => s != p.Target))
                    {
                        Arachna.Flash(s, 0xFFFFFF, 0.2, 5);
                        s.HP = s.MaxHP;
                        s.UpdateCount++;
                    }
            }
            foreach (var s in sacs)
            {
                bool vulnerable = s.ObjectDesc.ObjectId == webbed ? webbedLast && p.Ms >= 1000 : p.Target == null || s == p.Target;
                Arachna.Set(s, ConditionEffectIndex.Invulnerable, !vulnerable);
            }
        }
    }

    internal class ArachnaSacGone : Transition
    {
        public ArachnaSacGone(string targetState) : base(targetState) { }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            int now = Arachna.Sacs(host.Owner).Count();
            if (state == null) state = now;
            return now < (int)state;
        }
    }

    internal class ArachnaMode : Behavior
    {
        private readonly int mode;

        public ArachnaMode(int mode)
        {
            this.mode = mode;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as CrawlingDepths;
            if (w != null) w.SpokeMode = mode;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class ArachnaSpokes : Behavior
    {
        private readonly int ms;

        public ArachnaSpokes(int ms)
        {
            this.ms = ms;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = ms;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state == null) return;
            int left = (int)state - time.thisTickTimes;
            state = left;
            if (left > 0) return;
            state = null;
            var w = host.Owner as CrawlingDepths;
            if (w == null) return;
            w.SpawnSpokes();
            w.SpokeMode = 1;
        }
    }

    internal class ArachnaSpoke : Behavior, IShootsProjectiles
    {
        private static readonly int[][] Lines =
        {
            new[] { 0, 60, 120 }, new[] { 120, 180, 240 }, new[] { 0, 240, 300 }, new[] { 120 }, new[] { 240 }, new[] { 0 },
            new[] { 0, 120 }, new[] { 120, 240 }, new[] { 0, 240 }
        };

        public IEnumerable<int> ProjectileIds { get { return new[] { 0, 1, 2 }; } }

        private sealed class Progress
        {
            public int Mode = -1, Cool, Star, Burst, Shots;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as CrawlingDepths;
            if (w == null) return;
            var p = state as Progress ?? new Progress();
            state = p;
            if (p.Mode != w.SpokeMode)
            {
                p.Mode = w.SpokeMode;
                p.Cool = 0;
                p.Star = 1000;
                p.Burst = 400;
                p.Shots = 0;
            }
            int n;
            if (!int.TryParse(host.ObjectDesc.ObjectId.Substring(host.ObjectDesc.ObjectId.LastIndexOf(' ') + 1), out n) || n < 1 || n > 9) return;
            int[] lines = Lines[n - 1];
            int dt = time.thisTickTimes;
            switch (p.Mode)
            {
                case 1:
                case 3:
                    if ((p.Cool -= dt) <= 0)
                    {
                        foreach (int a in lines) LibraryShots.Fire(host, p.Mode == 1 ? 0 : 2, host.X, host.Y, a, time);
                        p.Cool += 400;
                    }
                    break;
                case 2:
                case 4:
                    if ((p.Star -= dt) <= 0)
                    {
                        NestFire.Aimed(host, time, 1, 1, 0);
                        p.Star += 2200;
                    }
                    if ((p.Burst -= dt) <= 0)
                    {
                        if (p.Shots == 0) host.SetPresentationStyle("SetAlt1", time);
                        if (p.Shots == 2) host.SetPresentationStyle("", time);
                        foreach (int a in lines) LibraryShots.Fire(host, p.Mode == 2 ? 0 : 2, host.X, host.Y, a, time);
                        p.Shots++;
                        if (p.Shots < 4) p.Burst += 200;
                        else
                        {
                            p.Shots = 0;
                            p.Burst += 1600;
                        }
                    }
                    break;
                case 5:
                    if ((p.Cool -= dt) <= 0)
                    {
                        for (int i = 0; i < lines.Length; i++)
                        {
                            int id = n >= 7 ? 0 : n >= 4 ? 2 : i == 1 ? 2 : 0;
                            LibraryShots.Fire(host, id, host.X, host.Y, lines[i], time);
                        }
                        p.Cool += 400;
                    }
                    break;
            }
        }
    }

    internal class ArachnaStarRun : Behavior, IShootsProjectiles
    {
        public IEnumerable<int> ProjectileIds { get { return new[] { 11 }; } }

        private sealed class Progress
        {
            public double Angle;
            public int Cool;
            public bool Stopped;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Progress { Angle = Arachna.Rand.NextDouble() * 2 * Math.PI };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var p = state as Progress;
            if (p == null || p.Stopped || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            float step = 4.5f * time.thisTickTimes / 1000f;
            float x = host.X + (float)Math.Cos(p.Angle) * step, y = host.Y + (float)Math.Sin(p.Angle) * step;
            if (!host.ValidateAndMove(x, y) || (Math.Abs(host.X - x) > 0.01f || Math.Abs(host.Y - y) > 0.01f))
            {
                p.Stopped = true;
                return;
            }
            host.UpdateCount++;
            if ((p.Cool -= time.thisTickTimes) <= 0)
            {
                LibraryShots.Fire(host, 11, host.X, host.Y, p.Angle * 180 / Math.PI, time);
                p.Cool += 400;
            }
        }
    }

    internal class ArachnaScatter : Behavior, IShootsProjectiles
    {
        private readonly int id, count, coolDown, firstMs;
        private readonly double gap;
        private readonly bool opposite;

        public ArachnaScatter(int id, int count, double gap, bool opposite, int coolDown, int firstMs)
        {
            this.id = id;
            this.count = count;
            this.gap = gap;
            this.opposite = opposite;
            this.coolDown = coolDown;
            this.firstMs = firstMs;
        }

        public IEnumerable<int> ProjectileIds { get { return new[] { id }; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = firstMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (state as int? ?? firstMs) - time.thisTickTimes;
            if (cool <= 0)
            {
                double a = Arachna.Rand.NextDouble() * 360;
                LibraryShots.Fire(host, id, host.X, host.Y, a, time, count, gap);
                if (opposite) LibraryShots.Fire(host, id, host.X, host.Y, a + 180, time, count, gap);
                cool += coolDown;
            }
            state = cool;
        }
    }

    internal class ArachnaJoin : Behavior
    {
        private readonly string[] names;
        private readonly int[] ms;
        private readonly float[] xs, ys;

        public ArachnaJoin(string name, int ms, double x, double y)
            : this(new[] { name }, new[] { ms }, new[] { x }, new[] { y })
        {
        }

        public ArachnaJoin(string[] names, int[] ms, double[] xs, double[] ys)
        {
            this.names = names;
            this.ms = ms;
            this.xs = xs.Select(v => (float)v).ToArray();
            this.ys = ys.Select(v => (float)v).ToArray();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            int k = Arachna.Rand.Next(names.Length);
            state = new[] { k, ms[k] };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as int[];
            if (s == null || host.Owner == null) return;
            s[1] -= time.thisTickTimes;
            if (s[1] > 0) return;
            state = null;
            var e = Entity.Resolve(host.Manager, names[s[0]]);
            var cd = host.Owner as CrawlingDepths;
            e.Move(xs[s[0]] + (cd?.ShiftX ?? 0), ys[s[0]] + (cd?.ShiftY ?? 0));
            host.Owner.EnterWorld(e);
        }
    }

    internal class ArachnaDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) => (e.Host.Owner as CrawlingDepths)?.BossDied();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class CrawlingEggBreak : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var host = e.Host;
                if (host.Owner == null) return;
                string sac, spider;
                int count;
                switch (host.PresentationStyle)
                {
                    case "SetAlt1": sac = "Grey"; spider = "Crawling Grey Spider"; count = 1 + Arachna.Rand.Next(2); break;
                    case "SetAlt2": sac = "Spotted"; spider = "Crawling Grey Spotted Spider"; count = 1 + Arachna.Rand.Next(2); break;
                    case "SetAlt3": sac = "Green"; spider = "Crawling Green Spider"; count = 1 + Arachna.Rand.Next(2); break;
                    case "SetAlt4": sac = "Red"; spider = "Crawling Red Spotted Spider"; count = 1 + Arachna.Rand.Next(2); break;
                    default: sac = "Blue"; spider = "Crawling Spider Hatchling"; count = 3 + Arachna.Rand.Next(3); break;
                }
                Spawn(host, "Crawling Spider Broken Sac " + sac);
                for (int i = 0; i < count; i++) Spawn(host, spider);
            };
        }

        private static void Spawn(Entity host, string name)
        {
            var e = Entity.Resolve(host.Manager, name);
            e.Move(host.X, host.Y);
            host.Owner.EnterWorld(e);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class GlowingEggBreak : Behavior
    {
        internal const double HatchlingChance = 3 / 62.0;

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var host = e.Host;
                if (host.Owner == null) return;
                string id = host.ObjectDesc.ObjectId;
                Spawn(host, "Crawling Spider Broken Sac Yellow" + (id.EndsWith(" 2") ? " 3" : id.EndsWith(" 3") ? " 2" : ""));
                if (Arachna.Rand.NextDouble() < HatchlingChance) Spawn(host, "Crawling Spider Hatchling");
            };
        }

        private static void Spawn(Entity host, string name)
        {
            var e = Entity.Resolve(host.Manager, name);
            e.Move(host.X, host.Y);
            host.Owner.EnterWorld(e);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class StalkerTrail : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (state as int? ?? 0) - time.thisTickTimes;
            if (cool <= 0 && host.Owner != null && host.GetNearestEntity(12, null) != null)
            {
                var at = new Position { X = host.X, Y = host.Y };
                host.Owner.BroadcastPacket(new AOEPacket
                {
                    Position = at, Radius = 2.5f, Damage = 45, Effects = ConditionEffectIndex.Slowed, EffectDuration = 2.5f,
                    OriginType = host.ObjectType, Color = 0xFFFFFF
                }, null);
                host.Owner.FoesAOE(at, 2.5f, pl =>
                {
                    pl.Damage(45, host as Character, false);
                    (pl as Entity)?.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Slowed, DurationMS = 2500 });
                });
                cool += 400;
            }
            state = Math.Max(cool, -400);
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
