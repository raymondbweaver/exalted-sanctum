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

    internal static class TdFire
    {
        internal static Random Rand => NestFire.Rand;

        internal static double Aim(Entity host, double range)
        {
            var p = host.GetNearestEntity(range, null);
            return p == null ? double.NaN : Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
        }

        internal static void At(Entity host, RealmTime time, int id, double angle, int count = 1, double gap = 0, double f = 0, double l = 0)
        {
            if (f == 0 && l == 0)
            {
                LibraryShots.Fire(host, id, host.X, host.Y, angle, time, count, gap);
                return;
            }
            double a = angle * Math.PI / 180;
            LibraryShots.Fire(host, id, host.X + f * Math.Cos(a) - l * Math.Sin(a), host.Y + f * Math.Sin(a) + l * Math.Cos(a), angle, time, count, gap);
        }

        internal static void First(Entity host, RealmTime time, int id, double first, int count, double gap, bool turning = false)
        {
            LibraryShots.Fire(host, id, host.X, host.Y, first + gap * (count - 1) / 2, time, count, gap, turning: turning);
        }

        internal static void From(Entity host, RealmTime time, int id, double dx, double dy, double angle, int count = 1, double gap = 0)
        {
            LibraryShots.Fire(host, id, host.X + dx, host.Y + dy, angle, time, count, gap);
        }

        internal static void Size(Entity e, int size)
        {
            if (e == null || e.Size == size) return;
            e.Size = size;
            e.UpdateCount++;
        }

        internal static bool Alive(Entity e)
        {
            return e != null && e.Owner != null;
        }

        internal static void Gone(Entity e)
        {
            if (Alive(e)) e.Owner.LeaveWorld(e);
        }

        internal static Entity Make(World w, string name, double x, double y, int size = -1)
        {
            Entity e = NestFire.Make(w, name, x, y);
            if (size >= 0) Size(e, size);
            return e;
        }

        internal static bool Arrived(World w, double x, double y, double r)
        {
            if (w == null) return false;
            foreach (var p in w.Players.Values)
                if (Math.Abs(p.X - x) <= r && Math.Abs(p.Y - y) <= r) return true;
            return false;
        }

        internal static Player AnyPlayer(World w, double x, double y, double r)
        {
            if (w == null) return null;
            var near = w.Players.Values.Where(p => Math.Abs(p.X - x) <= r && Math.Abs(p.Y - y) <= r).ToList();
            return near.Count == 0 ? null : near[Rand.Next(near.Count)];
        }

        internal static void Hp(Entity host, double share)
        {
            var e = host as Enemy;
            if (e == null) return;
            e.HP = Math.Max(1, (int)(e.MaxHP * share));
            e.UpdateCount++;
        }

        internal static void Log(string text)
        {
        }

        internal static void Clear(List<Entity> list)
        {
            foreach (var e in list) Gone(e);
            list.Clear();
        }
    }

    internal sealed class TdShot
    {
        public readonly int Id, Count;
        public readonly double Gap, Turn, F, L;

        public TdShot(int id, int count = 1, double gap = 0, double turn = 0, double f = 0, double l = 0)
        {
            Id = id;
            Count = count;
            Gap = gap;
            Turn = turn;
            F = f;
            L = l;
        }
    }

    internal sealed class TdVolley
    {
        public readonly int At;
        public readonly TdShot[] Shots;

        public TdVolley(int at, params TdShot[] shots)
        {
            At = at;
            Shots = shots;
        }
    }

    internal class TdSalvo : Behavior
    {
        private readonly double range, step, snap;
        private readonly int period;
        private readonly bool aimEach;
        private readonly TdVolley[] volleys;

        public TdSalvo(double range, int period, TdVolley[] volleys, bool aimEach = false, double step = 0, double snap = 0)
        {
            this.range = range;
            this.period = period;
            this.volleys = volleys;
            this.aimEach = aimEach;
            this.step = step;
            this.snap = snap;
        }

        private sealed class S
        {
            public int Ms = -1, Next, Wait;
            public double Angle;
        }

        private double Snap(double a)
        {
            return snap > 0 ? Math.Round(a / snap) * snap : a;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Wait = TdFire.Rand.Next(Math.Max(1, period)) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            int dt = time.thisTickTimes;
            if (s.Ms < 0)
            {
                s.Wait -= dt;
                if (s.Wait > 0) return;
                double a = TdFire.Aim(host, range);
                if (double.IsNaN(a)) return;
                s.Angle = Snap(a);
                s.Ms = 0;
                s.Next = 0;
            }
            else s.Ms += dt;
            while (s.Next < volleys.Length && s.Ms >= volleys[s.Next].At)
            {
                if (aimEach && s.Next > 0)
                {
                    double b = TdFire.Aim(host, range * 1.5);
                    if (!double.IsNaN(b)) s.Angle = Snap(b);
                }
                double a = s.Angle + step * s.Next;
                foreach (var shot in volleys[s.Next].Shots) TdFire.At(host, time, shot.Id, a + shot.Turn, shot.Count, shot.Gap, shot.F, shot.L);
                s.Next++;
            }
            if (s.Next >= volleys.Length && s.Ms >= period) s.Ms = -1;
        }
    }

    internal class TdVanish : Behavior
    {
        private readonly int ms;

        public TdVanish(int ms)
        {
            this.ms = ms;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int t = (state is int i ? i : 0) + time.thisTickTimes;
            state = t;
            if (t >= ms) TdFire.Gone(host);
        }
    }

    internal class TdStyles : Behavior
    {
        private readonly KeyValuePair<int, string>[] styles;

        public TdStyles(params KeyValuePair<int, string>[] styles)
        {
            this.styles = styles;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int before = state is int i ? i : 0, now = before + time.thisTickTimes;
            state = now;
            foreach (var s in styles)
                if (before < s.Key && now >= s.Key) host.SetPresentationStyle(s.Value, time);
        }
    }

    internal class TdBlockThrows : Behavior
    {
        internal const int Every = 11660;
        private static readonly int[] At = { 0, 1600, 3200, 5400 }, Air = { 1400, 1400, 2000, 2600 };
        private static readonly string[] Thrown = { "3D Purple Block", "3D Green Block", "3D Blue Block", "3D Orange Block" };

        private sealed class S { public int Ms = -1; public float X, Y; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            int before = s.Ms;
            if (s.Ms >= 0) s.Ms += time.thisTickTimes;
            if (s.Ms < 0 || s.Ms >= Every)
            {
                var p = host.GetNearestEntity(8, null);
                if (p == null) { s.Ms = -1; return; }
                s.X = p.X;
                s.Y = p.Y;
                s.Ms = 0;
                before = -1;
            }
            for (int k = 0; k < At.Length; k++)
                if (before < At[k] && s.Ms >= At[k]) Throw(host, s.X, s.Y, k);
        }

        private static void Throw(Entity host, float x, float y, int k)
        {
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall,
                Color = new ARGB(host.Manager.GameData.IdToObjectType[Thrown[k]]),
                TargetId = host.Id,
                PosA = new Position { X = x, Y = y },
                PosB = new Position { X = host.X, Y = host.Y },
                Duration = Air[k] / 1000f
            }, null);
            if (k == 0) host.Owner.Timers.Add(new WorldTimer(Air[0], (w, t) => TdFire.Make(w, "3D Block Tower", x, y)));
        }
    }

    internal class TdRoot : Behavior
    {
        internal const double Range = 8;

        private sealed class S { public int Wait; public double Off; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = null;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            var s = state as S;
            if (s == null)
            {
                state = s = new S { Wait = Gap() };
                var tree = host.GetNearestEntity(12, host.Manager.GameData.IdToObjectType["3D Tree"]);
                if (tree != null)
                {
                    double ring = Math.Max(Math.Abs(tree.X - host.X), Math.Abs(tree.Y - host.Y));
                    s.Off = Math.Max(0, Math.Min(10, 2.5 * (Math.Round(ring) - 2)));
                }
            }
            s.Wait -= time.thisTickTimes;
            if (s.Wait > 0) return;
            double a = TdFire.Aim(host, Range);
            if (double.IsNaN(a)) return;
            TdFire.At(host, time, 0, a + s.Off * (2 * TdFire.Rand.NextDouble() - 1));
            s.Wait = Gap();
        }

        private static int Gap() { return TdFire.Rand.Next(600, 3200); }
    }

    internal class TdMimicSpawner : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state != null || host.Owner == null) return;
            if (host.GetNearestEntity(10, null) == null) return;
            state = true;
            TdFire.Make(host.Owner, "3D Mimic", host.X, host.Y);
            host.Owner.Timers.Add(new WorldTimer(200, (w, t) => TdFire.Gone(host)));
        }
    }

    internal class TdMimicFight : Behavior
    {
        internal enum Form { Shaman, Swarm, King, Queen, Sprite, Golem, Drake }
        internal const int GolemPairGap = 180, GolemFirstPattern = 2600;

        private static readonly string[] Ghosts =
            { "3D Shaman Ghost", "3D Swarm Ghost", "3D King Ghost", "3D Queen Ghost", "3D Sprite Ghost", "3D Golem Ghost", "3D Drake Ghost" };

        private static readonly double[][] KingSpots = { new[] { 5.0, -5.0 }, new[] { -5.0, 0.0 }, new[] { 5.0, 5.0 }, new[] { -5.0, 5.0 }, new[] { 5.0, 0.0 }, new[] { -5.0, -5.0 } };

        internal sealed class Fight
        {
            public int Ms, FormMs, Stage;
            public RealmTime Now;
            public Form A, B;
            public Entity Helper;
            public readonly List<Entity> Pieces = new List<Entity>();
            public readonly List<NestRhythm> Rhythms = new List<NestRhythm>();
        }

        private static readonly object Key = new object();

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight();
            var forms = Enum.GetValues(typeof(Form)).Cast<Form>().OrderBy(x => TdFire.Rand.Next()).ToList();
            f.A = forms[0];
            f.B = forms[1];
            var w = host.Owner as ThirdDimension;
            Form forced;
            if (w?.MimicForms != null && w.MimicForms.Length > 0 && Enum.TryParse(w.MimicForms[0], true, out forced))
            {
                f.A = forced;
                f.B = w.MimicForms.Length > 1 && Enum.TryParse(w.MimicForms[1], true, out forced) ? forced : forms.First(x => x != f.A);
            }
            state = f;
            host.StateStorage[Key] = f;
            NestFire.On(host, ConditionEffectIndex.Invincible, true);
            f.Helper = TdFire.Make(host.Owner, "3D Mimic Helper", host.X, host.Y);
            f.Pieces.Add(f.Helper);
            TdFire.Log("Mimic forms " + f.A + " then " + f.B);
        }

        internal static void Died(Entity host)
        {
            object o;
            if (host.StateStorage.TryGetValue(Key, out o) && o is Fight f) TdFire.Clear(f.Pieces);
        }

        internal static string Status(Entity host)
        {
            object o;
            return host.StateStorage.TryGetValue(Key, out o) && o is Fight f ? f.Stage + "," + f.A + ">" + f.B : "?";
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            if (f == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            f.Ms += dt;
            f.FormMs += dt;
            f.Now = time;
            switch (f.Stage)
            {
                case 0:
                    if (f.Ms >= 2800) Start(host, f, f.A, 1, time);
                    return;
                case 1:
                    if (NestFire.Share(host) <= 0.5)
                    {
                        f.Stage = 2;
                        f.FormMs = 0;
                        f.Rhythms.Clear();
                        NestFire.On(host, ConditionEffectIndex.Invincible, true);
                    }
                    break;
                case 2:
                    if (f.FormMs >= 3100)
                    {
                        TdFire.Hp(host, 0.5);
                        double a = TdFire.Rand.NextDouble() * Math.PI * 2;
                        double off = f.A == Form.Golem ? 0 : 4;
                        Entity ghost = TdFire.Make(host.Owner, Ghosts[(int)f.A], host.X + off * Math.Cos(a), host.Y + off * Math.Sin(a));
                        TdGhost.Round(ghost, host.X, host.Y);
                        f.Pieces.Add(ghost);
                        Start(host, f, f.B, 3, time);
                    }
                    return;
            }
            Chase(host, time, f);
            for (int i = 0; i < f.Rhythms.Count; i++) f.Rhythms[i].Run(f.FormMs);
        }

        private static void Chase(Entity host, RealmTime time, Fight f)
        {
            var p = host.GetNearestEntity(14, null);
            if (p == null) return;
            double dx = p.X - host.X, dy = p.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d > 3.8) NestFire.Toward(host, time, p.X, p.Y, 2.6);
        }

        private static void Start(Entity host, Fight f, Form form, int stage, RealmTime time)
        {
            f.Stage = stage;
            f.FormMs = 0;
            f.Rhythms.Clear();
            NestFire.On(host, ConditionEffectIndex.Invincible, false);
            TdFire.Log("Mimic form " + form);
            switch (form)
            {
                case Form.Shaman:
                    f.Rhythms.Add(new NestRhythm(0, 800, n => NestFire.Aimed(host, f.Now, 14, 3, 120)));
                    f.Rhythms.Add(new NestRhythm(0, 1000, n => { if (TdFire.Alive(f.Helper)) TdFire.First(f.Helper, f.Now, 0, 240 + 15 * n, 4, 90); }));
                    break;
                case Form.Swarm:
                    f.Rhythms.Add(new NestRhythm(0, 400, n => NestFire.Aimed(host, f.Now, 9, n % 2 == 0 ? 1 : 2, 45)));
                    f.Rhythms.Add(new NestRhythm(4000, 4000, n =>
                    {
                        double a0 = TdFire.Rand.Next(8) * 45;
                        for (int k = 0; k < 3; k++)
                        {
                            double a = a0 + 45 * k;
                            host.Owner?.Timers.Add(new WorldTimer(400 * k, (w, t) => { if (TdFire.Alive(host)) { TdFire.At(host, t, 10, a, 4, 90); TdFire.At(host, t, 11, a, 4, 90); } }));
                        }
                    }));
                    break;
                case Form.King:
                    f.Rhythms.Add(new NestRhythm(0, 800, n =>
                    {
                        var at = KingSpots[n % KingSpots.Length];
                        f.Pieces.Add(TdFire.Make(host.Owner, at[0] > 0 ? "3D King Pattern Left" : "3D King Pattern Right", host.X + at[0], host.Y + at[1]));
                    }));
                    break;
                case Form.Queen:
                    f.Rhythms.Add(new NestRhythm(0, 600, n => TdFire.At(host, f.Now, 13, TdFire.Rand.Next(360), 4, 90)));
                    f.Rhythms.Add(new NestRhythm(0, 1400, n =>
                        f.Pieces.Add(TdFire.Make(host.Owner, "3D Queen Pattern", host.X + TdFire.Rand.Next(-5, 6), host.Y + TdFire.Rand.Next(-5, 6)))));
                    break;
                case Form.Sprite:
                    f.Rhythms.Add(new NestRhythm(0, 400, n => NestFire.Aimed(host, f.Now, 12, 1, 0)));
                    f.Rhythms.Add(new NestRhythm(1200, 3200, n =>
                    {
                        for (int k = 0; k < 3; k++)
                            host.Owner?.Timers.Add(new WorldTimer(600 * k, (w, t) =>
                            {
                                if (!TdFire.Alive(host)) return;
                                double a = NestFire.Aimed(host, t, 8, 1, 0);
                                if (double.IsNaN(a)) return;
                                TdFire.At(host, t, 7, a, 2, 45);
                                TdFire.At(host, t, 6, a, 2, 90);
                            }));
                    }));
                    break;
                case Form.Golem:
                    f.Rhythms.Add(new NestRhythm(0, 600, n =>
                    {
                        double a = TdFire.Aim(host, 20);
                        if (!double.IsNaN(a)) TdFire.First(host, f.Now, 0, a, 2, GolemPairGap);
                    }));
                    f.Rhythms.Add(new NestRhythm(GolemFirstPattern, 4430, n =>
                    {
                        bool upright = TdFire.Rand.Next(5) != 0;
                        double side = TdFire.Rand.Next(2) == 0 ? 0 : TdFire.Rand.Next(2) == 0 ? 2 : -2;
                        double gx = upright ? side : 4, gy = upright ? 4 : side;
                        f.Pieces.Add(TdFire.Make(host.Owner, "3D Golem Pattern", (float)(host.X + gx), (float)(host.Y + gy)));
                        f.Pieces.Add(TdFire.Make(host.Owner, "3D Golem Pattern", (float)(host.X - gx), (float)(host.Y - gy)));
                    }));
                    break;
                case Form.Drake:
                    f.Rhythms.Add(new NestRhythm(0, 800, n =>
                    {
                        double a = TdFire.Aim(host, 12);
                        if (double.IsNaN(a)) a = 90;
                        for (int id = 1; id <= 4; id++) TdFire.At(host, f.Now, id, a, 4, 90);
                        TdFire.At(host, f.Now, 5, a + 72 * n, 1, 0);
                    }));
                    break;
            }
        }
    }

    internal class TdGhost : Behavior
    {
        private readonly TdMimicFight.Form form;

        public TdGhost(TdMimicFight.Form form)
        {
            this.form = form;
        }

        private sealed class G { public int Ms = -1, Way = -1, Corner; public double X0, Y0, Radius, Start, Aim; public bool South; }

        private static readonly object Middle = new object();

        internal static void Round(Entity ghost, double x, double y)
        {
            if (ghost != null) ghost.StateStorage[Middle] = new[] { x, y };
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new G { X0 = host.X, Y0 = host.Y, South = TdFire.Rand.Next(2) == 0, Radius = 2.2 + 2.3 * TdFire.Rand.NextDouble() };
        }

        private static readonly int[][] KingEast = { new[] { 2, 2 }, new[] { 2, 0 }, new[] { 2, -2 }, new[] { 0, -2 }, new[] { 0, 2 }, new[] { -2, 2 }, new[] { -2, 0 }, new[] { -2, -2 } };
        private static readonly int[][] KingWest = { new[] { -2, 1 }, new[] { -1, 2 }, new[] { -1, -2 }, new[] { 1, 2 }, new[] { 1, -2 }, new[] { 2, -1 }, new[] { -2, -1 }, new[] { 2, 1 } };
        internal const int KingEvery = 2620, QueenEvery = 1410, DrakeEvery = 1210, SpriteEvery = 2200, GolemEvery = 2400, ShamanSide = 1800;
        internal const double QueenSpeed = 4.2;
        private static readonly int[][] Square = { new[] { -4, 4 }, new[] { -4, -4 }, new[] { 4, -4 }, new[] { 4, 4 } };
        private static readonly double[][] GolemSpots = { new[] { 4.24, 0, 0 }, new[] { 3.0, 45, 45 }, new[] { 3.0, -45, -45 }, new[] { 0.0, 0, 0 }, new[] { 3.0, 225, 225 }, new[] { 3.0, 135, 135 }, new[] { 4.24, 180, 180 } };

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var g = state as G;
            if (host.Owner == null || g == null) return;
            int before = g.Ms, now = Math.Max(0, g.Ms) + (g.Ms < 0 ? 0 : time.thisTickTimes);
            g.Ms = now;
            object mid;
            if (before < 0)
            {
                if (host.StateStorage.TryGetValue(Middle, out mid) && mid is double[] m) { g.X0 = m[0]; g.Y0 = m[1]; }
                g.Start = Math.Atan2(host.Y - g.Y0, host.X - g.X0);
                for (int c = 1; c < 4; c++) if (Far(host, g, Square[c]) < Far(host, g, Square[g.Corner])) g.Corner = c;
            }
            switch (form)
            {
                case TdMimicFight.Form.Shaman:
                {
                    if (before >= 0 && Crossed(before, now, ShamanSide)) g.Corner = (g.Corner + 1) % 4;
                    int[] c = Square[g.Corner];
                    double dx = g.X0 + c[0] - host.X, dy = g.Y0 + c[1] - host.Y, d = Math.Sqrt(dx * dx + dy * dy), step = 6 * time.thisTickTimes / 1000.0;
                    if (d > 0.001) Move(host, host.X + dx * Math.Min(1, step / d), host.Y + dy * Math.Min(1, step / d));
                    if (before < 0 || Crossed(before, now, 1000)) NestFire.Aimed(host, time, 0, 3, 120);
                    break;
                }
                case TdMimicFight.Form.Sprite:
                {
                    int into = now % SpriteEvery, from = before < 0 || into < before % SpriteEvery ? 0 : before % SpriteEvery;
                    if (into <= 1100 && into / 200 != from / 200)
                        host.ValidateAndMove((float) (host.X + 0.8 * TdFire.Rand.Next(-1, 2)), (float) (host.Y + 0.8 * TdFire.Rand.Next(-1, 2)));
                    if (from < 1600 && into >= 1600)
                    {
                        double a = NestFire.Aimed(host, time, 2, 1, 0);
                        if (!double.IsNaN(a)) { TdFire.At(host, time, 1, a, 2, 45); TdFire.At(host, time, 0, a, 2, 90); }
                    }
                    break;
                }
                case TdMimicFight.Form.Swarm:
                {
                    var p = host.GetNearestEntity(12, null);
                    if (p != null && (p.X - host.X) * (p.X - host.X) + (p.Y - host.Y) * (p.Y - host.Y) > 16) NestFire.Toward(host, time, p.X, p.Y, 1.2);
                    if (Crossed(before, now, 1200)) { double a = TdFire.Rand.Next(8) * 45; TdFire.At(host, time, 0, a, 4, 90); TdFire.At(host, time, 1, a + 45, 4, 90); }
                    break;
                }
                case TdMimicFight.Form.Golem:
                    Golem(host, time, g, before, now);
                    break;
                default:
                    Solo(host, time, g, before, now);
                    break;
            }
        }

        private static double Far(Entity host, G g, int[] c)
        {
            return Math.Abs(g.X0 + c[0] - host.X) + Math.Abs(g.Y0 + c[1] - host.Y);
        }

        private static void Golem(Entity host, RealmTime time, G g, int before, int now)
        {
            int into = now % GolemEvery, from = before < 0 || into < before % GolemEvery ? -1 : before % GolemEvery;
            if (into < 1400)
            {
                var p = host.GetNearestEntity(14, null);
                if (p != null && (p.X - host.X) * (p.X - host.X) + (p.Y - host.Y) * (p.Y - host.Y) > 1) NestFire.Toward(host, time, p.X, p.Y, 4);
            }
            for (int at = 0; at <= 1200; at += 400)
            {
                if (from >= at || into < at) continue;
                double a = TdFire.Aim(host, 20);
                if (!double.IsNaN(a) && (at > 0 || before < 0)) g.Aim = a;
                TdFire.First(host, time, 2, g.Aim - 90, 2, TdMimicFight.GolemPairGap);
            }
            for (int w = 0; w < 5; w++)
            {
                int at = 1200 + 200 * w;
                if (from >= at || into < at) continue;
                foreach (var spot in GolemSpots)
                {
                    double way = (g.Aim + spot[1]) * Math.PI / 180, dx = spot[0] * Math.Cos(way), dy = spot[0] * Math.Sin(way);
                    TdFire.From(host, time, 0, dx, dy, g.Aim + spot[2]);
                    if (w == 4) TdFire.From(host, time, 1, dx, dy, g.Aim + spot[2]);
                }
            }
        }

        private void Solo(Entity host, RealmTime time, G g, int before, int now)
        {
            switch (form)
            {
                case TdMimicFight.Form.King:
                {
                    int leg = now / KingEvery, into = now % KingEvery;
                    int sign = g.South ? -1 : 1;
                    double from = sign * KingRow(leg), to = sign * KingRow(leg + 1), k = Math.Min(1.0, into / 1000.0);
                    Move(host, g.X0, g.Y0 + from + (to - from) * k);
                    for (int w = 0; w < 5; w++)
                    {
                        int at = 800 + 200 * w;
                        if (into < at || (before >= 0 && before / KingEvery == leg && before % KingEvery >= at)) continue;
                        double cy = g.Y0 + to;
                        foreach (var e in KingEast) TdFire.From(host, time, 0, g.X0 + e[0] - host.X, cy + e[1] - host.Y, 0);
                        foreach (var e in KingWest) TdFire.From(host, time, 0, g.X0 + e[0] - host.X, cy + e[1] - host.Y, 180);
                        if (w == 4)
                        {
                            foreach (var e in KingEast) TdFire.From(host, time, 1, g.X0 + e[0] - host.X, cy + e[1] - host.Y, 0);
                            foreach (var e in KingWest) TdFire.From(host, time, 1, g.X0 + e[0] - host.X, cy + e[1] - host.Y, 180);
                        }
                    }
                    break;
                }
                case TdMimicFight.Form.Queen:
                {
                    double a = g.Start - QueenSpeed / g.Radius * now / 1000.0;
                    Move(host, g.X0 + g.Radius * Math.Cos(a), g.Y0 + g.Radius * Math.Sin(a));
                    if (before < 0 || Crossed(before, now, QueenEvery)) TdFire.Make(host.Owner, "3D Queen Pattern", host.X, host.Y);
                    break;
                }
                default:
                    if (before < 0) Move(host, g.X0, g.Y0);
                    else if (!Crossed(before, now, DrakeEvery)) break;
                    int step = g.Way < 0 ? TdFire.Rand.Next(6) : (g.Way + 1 + TdFire.Rand.Next(5)) % 6;
                    g.Way = step;
                    double first = 15 * step;
                    for (int k = 0; k < 4; k++)
                    {
                        double ang = first + 90 * k, rad = ang * Math.PI / 180, c = Math.Cos(rad), si = Math.Sin(rad);
                        double edge = 7 / Math.Max(Math.Abs(c), Math.Abs(si));
                        int id = step == 0 ? 0 : step == 3 ? 3 : (step == 1 || step == 5) ? 1 : 2;
                        TdFire.From(host, time, id, -c * edge, -si * edge, ang);
                    }
                    break;
            }
        }

        private static double KingRow(int n)
        {
            switch (n % 4) { case 1: return -5; case 3: return 5; default: return 0; }
        }

        private static void Move(Entity host, double x, double y)
        {
            if (Math.Abs(host.X - x) + Math.Abs(host.Y - y) < 0.001) return;
            host.Move((float)x, (float)y);
            host.UpdateCount++;
        }

        private static bool Crossed(int before, int now, int period)
        {
            return now / period != before / period;
        }
    }

    internal class TdPattern : Behavior
    {
        internal enum Kind { KingLeft, KingRight, Queen, Golem, InheritedDecoy, Decoy, Laser, Cubyte }

        private readonly Kind kind;

        public TdPattern(Kind kind)
        {
            this.kind = kind;
        }

        private static IEnumerable<double[]> Spots(Kind kind)
        {
            switch (kind)
            {
                case Kind.KingLeft:
                case Kind.KingRight:
                    for (int x = -2; x <= 2; x += 2)
                        for (int y = -2; y <= 2; y += 2) yield return new double[] { x, y };
                    break;
                case Kind.Queen:
                    for (int c = 0; c < 5; c++)
                        for (int y = c % 2 == 0 ? 0 : 3; y <= 12; y += 6) yield return new double[] { -3 * c, y };
                    break;
                case Kind.InheritedDecoy:
                    for (int x = 0; x >= -8; x -= 4)
                        for (int y = 0; y >= -8; y -= 4) yield return new double[] { x, y };
                    break;
                case Kind.Decoy:
                    for (int y = -12; y <= 12; y += 12)
                        for (int x = -12; x <= 12; x += 6) yield return new double[] { x, y };
                    for (int y = -6; y <= 6; y += 12)
                        for (int x = -9; x <= 9; x += 6) yield return new double[] { x, y };
                    break;
                default:
                    yield return new double[] { 0, 0 };
                    break;
            }
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = kind == Kind.Cubyte ? TdFire.Rand.Next(2) - 2 : -1;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            if (kind == Kind.Cubyte) { CubyteTick(host, time, ref state); return; }
            if (kind == Kind.Golem) { GolemTick(host, time, ref state); return; }
            bool first = state is int f && f < 0;
            int before = state is int i && i > 0 ? i : 0, now = before + time.thisTickTimes;
            state = now;
            int teleId, fireId, fireAt, life;
            double angle;
            switch (kind)
            {
                case Kind.KingLeft: teleId = 0; fireId = 1; fireAt = 800; life = 1400; angle = 180; break;
                case Kind.KingRight: teleId = 0; fireId = 1; fireAt = 800; life = 1400; angle = 0; break;
                case Kind.Queen: teleId = 0; fireId = 1; fireAt = 1000; life = 2000; angle = 31; break;
                case Kind.InheritedDecoy: teleId = 0; fireId = 1; fireAt = 1000; life = 1200; angle = 90; break;
                case Kind.Decoy: teleId = 2; fireId = 5; fireAt = 800; life = 1400; angle = 90; break;
                default: teleId = 0; fireId = 1; fireAt = 800; life = 1400; angle = 270; break;
            }
            if (before < fireAt && (now / 200 != before / 200 || first && (kind == Kind.Decoy || kind == Kind.Laser)))
            {
                if (kind == Kind.Laser) TdFire.First(host, time, teleId, angle, 4, 90);
                else foreach (var s in Spots(kind)) TdFire.From(host, time, teleId, s[0], s[1], angle);
            }
            if (before < fireAt && now >= fireAt)
            {
                if (kind == Kind.Laser) TdFire.First(host, time, fireId, angle, 4, 90);
                else foreach (var s in Spots(kind)) TdFire.From(host, time, fireId, s[0], s[1], angle);
                if (kind == Kind.KingLeft || kind == Kind.KingRight) NestFire.Aimed(host, time, 3, 1, 0);
            }
            if (now >= life) TdFire.Gone(host);
        }

        private static void GolemTick(Entity host, RealmTime time, ref object state)
        {
            bool first = state is int f && f < 0;
            int before = state is int i && i > 0 ? i : 0, now = before + time.thisTickTimes;
            state = now;
            if (first)
                for (int x = -3; x <= 3; x += 2)
                    for (int y = -3; y <= 3; y += 2) TdFire.From(host, time, 0, x, y, 90);
            if (first || now / 200 != before / 200) TdFire.At(host, time, 2, 90, 1, 0);
            if (first || now / 400 != before / 400) NestFire.Aimed(host, time, 1, 1, 0);
            if (now >= 1400) TdFire.Gone(host);
        }

        private static void CubyteTick(Entity host, RealmTime time, ref object state)
        {
            int s = (int)state, blue = s == -2 ? 1 : s == -1 ? 0 : s & 1, before = s < 0 ? 0 : s >> 1, now = before + time.thisTickTimes;
            state = now << 1 | blue;
            foreach (int at in new[] { 1400, 1600, 1800 })
                if (before < at && now >= at)
                {
                    TdFire.First(host, time, blue == 1 ? 7 : 3, 270, 4, 90);
                    TdFire.First(host, time, blue == 1 ? 10 : 6, 315, 4, 90);
                }
            if (now >= 2200) TdFire.Gone(host);
        }
    }

    internal class TdDefenderFight : Behavior
    {
        internal const int ArmAfter = 400, FirstVolley = 800, AVolleys = 14, SlotMs = 8850, ClockLead = 200;
        internal const double Floor1 = 8.5;

        internal enum Pattern { None, B7, A, A1, B, C, W, W10 }

        internal sealed class Fight
        {
            public int Stage, Ms, StageMs, Volleys, Lives, CTurn;
            public int Clock = -1, Slot = -1, PatMs;
            public readonly List<int> Kinds = new List<int>();
            public double HomeX, HomeY;
            public Pattern Now = Pattern.None;
            public bool Worm;
        }

        private static readonly object Key = new object();

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight { HomeX = host.X, HomeY = host.Y };
            state = f;
            host.StateStorage[Key] = f;
            NestFire.On(host, ConditionEffectIndex.Invincible, true);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            var w = host.Owner as ThirdDimension;
            if (f == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            f.Ms += dt;
            f.StageMs += dt;
            if (f.Clock >= 0) Clock(host, f, w, dt);
            switch (f.Stage)
            {
                case 0:
                    if (TdFire.Arrived(host.Owner, f.HomeX, f.HomeY, Floor1)) { f.Stage = 1; f.StageMs = 0; }
                    return;
                case 1:
                    if (f.StageMs < ArmAfter) return;
                    w?.WarnHall(1, time);
                    Worm(host, f);
                    NestFire.Flash(host, 0xFF0000, 0.2, 20);
                    TdFire.Log("Shadow Cube fight starts");
                    Enter(f, 5);
                    break;
                case 5:
                    if (f.Clock < 0 && f.StageMs >= ThirdDimension.TelegraphMs - ClockLead) { f.Clock = 0; Clock(host, f, w, 0); }
                    if (f.StageMs < ThirdDimension.TelegraphMs) return;
                    w?.CloseHall(1, time);
                    NestFire.On(host, ConditionEffectIndex.Invincible, false);
                    host.SetPresentationStyle("Vul", time);
                    f.Lives = 1;
                    Enter(f, 2);
                    TdFire.Log("Shadow Cube Defender pattern " + f.Now);
                    break;
                case 2:
                    Fire(host, f, time, dt);
                    if (NestFire.Share(host) <= 0.10)
                    {
                        Enter(f, 3);
                        f.Now = Pattern.None;
                        if (w != null) w.DefenderDown = true;
                        NestFire.On(host, ConditionEffectIndex.ArmorBroken, true);
                        NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
                        NestFire.On(host, ConditionEffectIndex.Stunned, true);
                        host.SetPresentationStyle("Invul", time);
                    }
                    break;
                case 3:
                    if (f.StageMs - dt < 7800 && f.StageMs >= 7800) NestFire.Flash(host, 0xFF0000, 0.2, 10);
                    if (f.StageMs >= 10000)
                    {
                        Enter(f, 4);
                        if (w != null) w.DefenderDown = false;
                        TdFire.Hp(host, 1);
                        NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
                        NestFire.On(host, ConditionEffectIndex.Stunned, false);
                        host.SetPresentationStyle("Vul", time);
                        Revive(f, w);
                    }
                    break;
                case 4:
                    Fire(host, f, time, dt);
                    if (f.StageMs >= 600)
                    {
                        NestFire.On(host, ConditionEffectIndex.ArmorBroken, false);
                        f.Stage = 2;
                    }
                    break;
            }
        }

        private static void Enter(Fight f, int stage)
        {
            f.Stage = stage;
            f.StageMs = 0;
        }

        private static void Clock(Entity host, Fight f, ThirdDimension w, int dt)
        {
            f.Clock += dt;
            f.PatMs += dt;
            int slot = f.Clock / SlotMs;
            if (slot == f.Slot) return;
            f.Slot = slot;
            bool free = w != null && w.HeadFree;
            if (free) return;
            NestFire.Flash(host, 0xAE3CDB, 0.2, KindOf(f, w, slot));
            if (f.Stage == 5 || f.Stage == 2 || f.Stage == 4) Start(f, SlotPattern(f, w, slot), -Offset(f, w, slot));
            else f.Now = Pattern.None;
        }

        private static int KindOf(Fight f, ThirdDimension w, int slot)
        {
            while (f.Kinds.Count <= slot)
            {
                int i = f.Kinds.Count, k;
                int[] forced = w?.DefenderSlots;
                if (forced != null && forced.Length > 0) k = forced[Math.Min(i, forced.Length - 1)];
                else if (i == 0) k = new[] { 5, 10, 4 }[TdFire.Rand.Next(3)];
                else
                {
                    int last = f.Kinds[i - 1];
                    k = last == 5 ? 10 : last == 10 ? (TdFire.Rand.Next(2) == 0 ? 4 : 5) : (TdFire.Rand.Next(2) == 0 ? 5 : 10);
                }
                f.Kinds.Add(k);
            }
            return f.Kinds[slot];
        }

        private static Pattern SlotPattern(Fight f, ThirdDimension w, int slot)
        {
            int k = KindOf(f, w, slot);
            return k == 5 ? (slot == 0 ? Pattern.B7 : Pattern.B) : k == 10 ? (slot == 0 ? Pattern.W10 : Pattern.W) : (slot == 0 ? Pattern.A1 : Pattern.A);
        }

        private static int Offset(Fight f, ThirdDimension w, int slot)
        {
            int k = KindOf(f, w, slot);
            return k == 5 ? 1000 : k == 10 ? 2000 : 800;
        }

        private static void Start(Fight f, Pattern p, int patMs)
        {
            f.Now = p;
            f.PatMs = patMs;
            f.Volleys = 0;
        }

        private static void Revive(Fight f, ThirdDimension w)
        {
            f.Lives++;
            if (w != null && w.HeadFree) Start(f, Pattern.C, -1);
            else
            {
                int into = f.Clock - f.Slot * SlotMs, at = Offset(f, w, f.Slot);
                int k = KindOf(f, w, f.Slot);
                Pattern p = k == 5 ? Pattern.B : k == 10 ? Pattern.W : Pattern.A;
                Start(f, p, into < at ? into - at : -1);
            }
            TdFire.Log("Shadow Cube Defender pattern " + f.Now);
        }

        private static void Fire(Entity host, Fight f, RealmTime time, int dt)
        {
            if (f.Now == Pattern.None || f.PatMs < 0) return;
            if (f.Now == Pattern.W10)
            {
                int prev = f.PatMs - dt, step = f.PatMs / 800, ring = f.PatMs / 600;
                if (prev < step * 800) Wall(host, time, step, 5, OpeningWall);
                if (prev < step * 800 + 400 && f.PatMs >= step * 800 + 400) Wall(host, time, step, 4, OpeningWall);
                if (prev < ring * 600)
                {
                    double aim = TdFire.Aim(host, 20);
                    if (!double.IsNaN(aim)) TdFire.First(host, time, 0, aim + 45, 4, 90);
                }
                return;
            }
            if (f.Now == Pattern.W)
            {
                int prev = f.PatMs - dt, step = f.PatMs / 600;
                if (prev < step * 600) Wall(host, time, step, 4, new[] { 4.0, -4.0 });
                if (prev < step * 600 + 200 && f.PatMs >= step * 600 + 200) Wall(host, time, step, 5, new[] { 4.0, -8.0 });
                return;
            }
            int every = f.Now == Pattern.B ? 800 : f.Now == Pattern.C ? 1000 : 600;
            int due = f.Now == Pattern.A1 ? (f.Volleys < 4 ? f.Volleys * 600 : 2200 + (f.Volleys - 4) * 600) : f.Volleys * every;
            if (f.PatMs < due) return;
            if ((f.Now == Pattern.A || f.Now == Pattern.A1) && f.Volleys >= AVolleys) return;
            int n = f.Volleys++;
            switch (f.Now)
            {
                case Pattern.A1:
                    int d = n < 4 ? 0 : 10 * (n - 3);
                    TdFire.First(host, time, 1, 165 + d, 4, 90, true);
                    TdFire.First(host, time, 1, 195 + d, 4, 90, true);
                    TdFire.First(host, time, 2, 210 + d, 4, 90, true);
                    TdFire.First(host, time, 2, 150 + d, 4, 90, true);
                    TdFire.First(host, time, 3, 225 + d, 4, 90, true);
                    break;
                case Pattern.B7:
                    int[] ids = { 0, 1, 2, 3, 2, 1, 0 };
                    for (int k = 0; k < ids.Length; k++) TdFire.First(host, time, ids[k], 275 + 95 * n + 15 * k, 2, 180, true);
                    break;
                case Pattern.A:
                    TdFire.First(host, time, 3, 230 + 5 * n, 4, 90, true);
                    TdFire.First(host, time, 2, 215 + 5 * n, 4, 90, true);
                    TdFire.First(host, time, 2, 155 + 5 * n, 4, 90, true);
                    break;
                case Pattern.B:
                    TdFire.First(host, time, 0, 5 + 95 * n, 2, 180, true);
                    TdFire.First(host, time, 1, 350 + 95 * n, 2, 180, true);
                    TdFire.First(host, time, 2, 335 + 95 * n, 2, 180, true);
                    TdFire.First(host, time, 3, 320 + 95 * n, 2, 180, true);
                    break;
                default:
                    int c = f.CTurn++;
                    TdFire.First(host, time, 6, 195 + 15 * c, 4, 90, true);
                    TdFire.First(host, time, 7, 240 + 15 * c, 4, 90, true);
                    break;
            }
        }

        private static readonly double[] OpeningWall = { 8.0, 4.0, 0.0, -4.0, -8.0 };

        private static void Wall(Entity host, RealmTime time, int step, int id, double[] along)
        {
            int r = step % 4;
            foreach (double a in along)
            {
                double x = a, y = -8;
                for (int k = 0; k < r; k++) { double t = x; x = -y; y = t; }
                TdFire.From(host, time, id, x, y, 90 + 90 * r);
            }
        }

        private static void Worm(Entity host, Fight f)
        {
            if (f.Worm || !TdFire.Alive(host)) return;
            f.Worm = true;
            TdFire.Make(host.Owner, "3D Boss Head", f.HomeX, f.HomeY - TdShadowHead.Half);
        }

        internal static string Status(Entity host)
        {
            object o;
            if (!host.StateStorage.TryGetValue(Key, out o) || !(o is Fight f)) return "?";
            return f.Stage + "," + f.Now;
        }

        internal static void HeadDown(World w)
        {
            var td = w as ThirdDimension;
            Entity d = td?.Defender;
            if (!TdFire.Alive(d)) return;
            NestFire.On(d, ConditionEffectIndex.Invincible, true);
            for (int k = 1; k <= 5; k++)
            {
                int size = 100 - 20 * k;
                w.Timers.Add(new WorldTimer(200 * k, (world, t) => { if (TdFire.Alive(d)) TdFire.Size(d, size); if (size <= 0) TdFire.Gone(d); }));
            }
        }
    }

    internal class TdShadowHead : Behavior
    {
        internal const double Half = 9, Speed = 7, Gap = 4, ShutAt = 0.66, FreeAt = 0.36;
        internal const double Catch = 4;
        internal const int FreeDelay = 400, InvulnerableMs = 6000, FirstAttack = 2200, AttackEvery = 4000, RageAfter = 1400, FireEvery = 1210;
        private const int Segments = 10;

        internal sealed class Fight
        {
            public double Cx, Cy, Run;
            public int Ms, StageMs, Stage, Volleys, Slot = -1, Attack, FireAt = -1, FreeIn = -1, LegMs = -1;
            public readonly Entity[] Body = new Entity[Segments + 1];
            public readonly bool[] Gone = new bool[Segments + 1];
            public readonly double[] Back = new double[Segments + 1];
            public bool Set, BodyOpen, TailDying, LastDiagonal, ForceDiagonal, Horizontal;
            public int Corner = 1;
            public double LegX, LegY, LegSpeed;
            public readonly List<double[]> Trail = new List<double[]>();
            public readonly List<Entity> Pieces = new List<Entity>();
        }

        private static readonly object Key = new object();

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight();
            state = f;
            host.StateStorage[Key] = f;
            TdFire.Size(host, 140);
        }

        internal static string Status(Entity host)
        {
            object o;
            if (!host.StateStorage.TryGetValue(Key, out o) || !(o is Fight f)) return "?";
            return f.Stage + "," + f.Gone.Count(g => !g);
        }

        internal static void ForceDiagonal(World w)
        {
            foreach (var e in w.Enemies.Values)
            {
                object o;
                if (e.ObjectDesc?.ObjectId == "3D Boss Head" && e.StateStorage.TryGetValue(Key, out o) && o is Fight f) f.ForceDiagonal = true;
            }
        }

        internal static void Died(Entity host)
        {
            object o;
            if (!host.StateStorage.TryGetValue(Key, out o) || !(o is Fight f)) return;
            foreach (var e in f.Body) TdFire.Gone(e);
            TdFire.Clear(f.Pieces);
        }

        private static void Setup(Entity host, Fight f, RealmTime time)
        {
            f.Set = true;
            var w = host.Owner as ThirdDimension;
            if (w?.Layout != null) { f.Cx = w.Layout.Boss1X + 0.5; f.Cy = w.Layout.Boss1Y + 0.5; }
            else { f.Cx = host.X; f.Cy = host.Y + Half; }
            f.Trail.Add(new[] { (double)host.X, host.Y, 0 });
            host.SetPresentationStyle("Vul", time);
            for (int k = 0; k <= Segments; k++)
            {
                var e = TdFire.Make(host.Owner, k < Segments ? "3D Boss Segment" : "3D Boss Tail", host.X, host.Y, 0);
                NestFire.On(e, ConditionEffectIndex.Invincible, true);
                e.SetPresentationStyle("Invul", time);
                f.Body[k] = e;
                f.Back[k] = Gap * (k + 1);
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            if (f == null || host.Owner == null) return;
            if (!f.Set) Setup(host, f, time);
            int dt = time.thisTickTimes;
            f.Ms += dt;
            f.StageMs += dt;
            var w = host.Owner as ThirdDimension;
            bool down = w != null && w.DefenderDown;
            if (f.Stage < 3) WormTick(host, f, time, dt, down);
            else FreeTick(host, f, time, dt, down);
        }

        private static void Corner(Fight f, int c, out double x, out double y)
        {
            x = f.Cx + (c == 1 || c == 2 ? Half : -Half);
            y = f.Cy + (c >= 2 ? Half : -Half);
        }

        private static void Run(Entity host, Fight f, double step)
        {
            double x = host.X, y = host.Y;
            for (int guard = 0; step > 1e-6 && guard < 4; guard++)
            {
                double cx, cy;
                Corner(f, f.Corner, out cx, out cy);
                double dx = cx - x, dy = cy - y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d > step) { x += dx / d * step; y += dy / d * step; f.Run += step; break; }
                x = cx; y = cy; f.Run += d; step -= d;
                f.Trail.Add(new[] { x, y, f.Run });
                bool across = f.ForceDiagonal || (f.Stage >= 1 && !f.LastDiagonal && TdFire.Rand.Next(2) == 0);
                f.ForceDiagonal = false;
                f.LastDiagonal = across;
                f.Corner = (f.Corner + (across ? 2 : 1)) % 4;
            }
            host.Move((float)x, (float)y);
            host.UpdateCount++;
            f.Trail.Add(new[] { x, y, f.Run });
            double keep = f.Run - Gap * (Segments + 2);
            while (f.Trail.Count > 2 && f.Trail[1][2] < keep) f.Trail.RemoveAt(0);
        }

        private static void OnTrail(Fight f, double d, out double x, out double y)
        {
            x = f.Trail[0][0]; y = f.Trail[0][1];
            if (d <= f.Trail[0][2]) return;
            for (int i = 1; i < f.Trail.Count; i++)
            {
                var a = f.Trail[i - 1]; var b = f.Trail[i];
                if (d > b[2]) continue;
                double s = b[2] - a[2] < 1e-9 ? 1 : (d - a[2]) / (b[2] - a[2]);
                x = a[0] + (b[0] - a[0]) * s; y = a[1] + (b[1] - a[1]) * s;
                return;
            }
            x = f.Trail[f.Trail.Count - 1][0]; y = f.Trail[f.Trail.Count - 1][1];
        }

        private static void WormTick(Entity host, Fight f, RealmTime time, int dt, bool defenderDown)
        {
            Run(host, f, Speed * dt / 1000.0);
            bool shut = f.Stage == 1;
            NestFire.On(host, ConditionEffectIndex.Invincible, shut);
            NestFire.On(host, ConditionEffectIndex.ArmorBroken, defenderDown && !shut);
            if (f.Stage == 0 && NestFire.Share(host) <= ShutAt) Shut(host, f, time);
            else if (f.Stage == 1 && !f.BodyOpen)
            {
                f.BodyOpen = true;
                foreach (var e in f.Body)
                    if (TdFire.Alive(e)) { NestFire.On(e, ConditionEffectIndex.Invincible, false); e.SetPresentationStyle("Vul", time); }
            }
            int rank = 0;
            for (int k = 0; k <= Segments; k++)
            {
                var e = f.Body[k];
                if (f.Gone[k]) continue;
                if (!TdFire.Alive(e)) { f.Gone[k] = true; continue; }
                double x, y;
                rank++;
                f.Back[k] = Math.Max(Gap * rank, f.Back[k] - Catch * dt / 1000.0);
                OnTrail(f, f.Run - f.Back[k], out x, out y);
                e.Move((float)x, (float)y);
                e.UpdateCount++;
                int grow = f.Ms - (2200 + (int)(k * Gap / Speed * 1000));
                if (grow >= 0 && e.Size < 150) TdFire.Size(e, Math.Min(150, 60 + grow / 200 * 15));
                var en = e as Enemy;
                if (en == null || !f.BodyOpen) continue;
                bool dying = k == Segments && f.TailDying;
                if (!dying) NestFire.On(e, ConditionEffectIndex.ArmorBroken, defenderDown);
                if (k < Segments)
                {
                    if (en.HP <= 1)
                    {
                        f.Gone[k] = true;
                        f.Pieces.Add(TdFire.Make(host.Owner, "3D Boss Segment Bomb", e.X, e.Y, 150));
                        e.SetPresentationStyle("", time);
                        en.Death(time);
                    }
                }
                else if (!f.TailDying && NestFire.Share(e) <= 0.02)
                {
                    f.TailDying = true;
                    NestFire.On(e, ConditionEffectIndex.ArmorBroken, false);
                    NestFire.On(e, ConditionEffectIndex.Invincible, true);
                    for (int s = 1; s <= 5; s++)
                    {
                        int size = s < 5 ? 150 - 21 * s : 0;
                        host.Owner.Timers.Add(new WorldTimer(200 * s, (w, t) => { TdFire.Size(e, size); if (size <= 0 && TdFire.Alive(e)) (e as Enemy)?.Death(t); }));
                    }
                }
            }
            if (f.Stage == 1 && f.Gone.All(g => g)) Open(host, f, time);
            if (f.FireAt >= 0 && f.StageMs >= f.FireAt)
            {
                f.FireAt += FireEvery;
                double a = NestFire.Aimed(host, time, 2, 1, 0, 14);
                if (!double.IsNaN(a)) TdFire.At(host, time, 0, a, 2, 90);
                if (!double.IsNaN(a) && f.Stage == 2) TdFire.At(host, time, 1, a, 2, 45);
                var tail = f.Body[Segments];
                if (f.Stage == 1 && !f.Gone[Segments] && !f.TailDying && TdFire.Alive(tail))
                {
                    double b = NestFire.Aimed(tail, time, 1, 1, 0, 14);
                    if (!double.IsNaN(b)) TdFire.At(tail, time, 0, b, 2, 90);
                }
            }
            if (f.Stage == 2)
            {
                if (f.FreeIn < 0 && NestFire.Share(host) <= FreeAt) f.FreeIn = f.StageMs + FreeDelay;
                if (f.FreeIn >= 0 && f.StageMs >= f.FreeIn) EnterFree(host, f, time);
            }
        }

        private static void Shut(Entity host, Fight f, RealmTime time)
        {
            TdFire.Log("Shadow Cube Head shut at " + (NestFire.Share(host) * 100).ToString("0.0") + "%");
            f.Stage = 1;
            f.StageMs = 0;
            f.FireAt = 0;
            TdFire.Hp(host, ShutAt);
            NestFire.On(host, ConditionEffectIndex.ArmorBroken, false);
            NestFire.On(host, ConditionEffectIndex.Invincible, true);
            host.SetPresentationStyle("Invul", time);
        }

        private static void Open(Entity host, Fight f, RealmTime time)
        {
            TdFire.Log("Shadow Cube Head alone");
            f.Stage = 2;
            f.StageMs = 0;
            f.FireAt = 1800;
            NestFire.Flash(host, 0xFF0000, 0.2, 10);
            TdFire.Hp(host, ShutAt);
            NestFire.On(host, ConditionEffectIndex.Invincible, false);
            host.SetPresentationStyle("Vul", time);
        }

        private static void EnterFree(Entity host, Fight f, RealmTime time)
        {
            TdFire.Log("Shadow Cube phase B at " + (NestFire.Share(host) * 100).ToString("0.0") + "%");
            f.Stage = 3;
            f.StageMs = 0;
            f.LegMs = -1;
            TdFire.Hp(host, 1);
            NestFire.On(host, ConditionEffectIndex.Invincible, false);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            host.SetPresentationStyle("Ragetransform", time);
            var w = host.Owner as ThirdDimension;
            if (w != null) w.HeadFree = true;
        }

        private static void FreeTick(Entity host, Fight f, RealmTime time, int dt, bool defenderDown)
        {
            if (f.StageMs >= InvulnerableMs) NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            if (f.StageMs - dt < RageAfter && f.StageMs >= RageAfter) host.SetPresentationStyle("Rage", time);
            NestFire.On(host, ConditionEffectIndex.ArmorBroken, defenderDown);
            Leg(host, f, time, dt);
            int warn = f.StageMs - (FirstAttack - 1000);
            if (warn >= 0 && (warn - dt < 0 || (warn - dt) / AttackEvery != warn / AttackEvery)) NestFire.Flash(host, 0xFF0000, 0.2, 5);
            int into = f.StageMs - FirstAttack;
            if (into < 0) return;
            int slot = into / AttackEvery, at = into % AttackEvery;
            if (slot != f.Slot)
            {
                f.Slot = slot;
                var td = host.Owner as ThirdDimension;
                f.Attack = td != null && td.NextHeadAttack >= 0 ? td.NextHeadAttack : slot == 0 ? 0 : slot == 1 ? 1 : TdFire.Rand.Next(4);
                if (td != null) td.NextHeadAttack = -1;
                f.Volleys = 0;
            }
            switch (f.Attack)
            {
                case 0:
                    if (f.Volleys < 16 && at >= f.Volleys * 200) { f.Volleys++; TdFire.First(host, time, 3, 174 + TdFire.Rand.NextDouble() * 13, 4, 90); }
                    break;
                case 1:
                    if (f.Volleys < 4 && at >= f.Volleys * 800)
                    {
                        f.Volleys++;
                        double a = TdFire.Rand.NextDouble() * 360;
                        TdFire.First(host, time, 4, a, 4, 90);
                        TdFire.First(host, time, 5, a - 22.5, 4, 90);
                        TdFire.First(host, time, 6, a - 45, 4, 90);
                        TdFire.First(host, time, 5, a - 67.5, 4, 90);
                    }
                    break;
                case 2:
                    if (f.Volleys < 4 && at >= f.Volleys * 800) { f.Volleys++; Target(host, f); }
                    break;
                default:
                    if (f.Volleys < 6 && at >= f.Volleys * 600)
                    {
                        f.Volleys++;
                        var p = TdFire.AnyPlayer(host.Owner, f.Cx, f.Cy, Half);
                        if (p != null) NestFire.Toss(host, "3D Boss Grenade", p.X, p.Y, 800);
                    }
                    break;
            }
        }

        private static void Leg(Entity host, Fight f, RealmTime time, int dt)
        {
            if (f.LegMs < 0 || f.StageMs >= f.LegMs)
            {
                f.LegMs = (f.LegMs < 0 ? f.StageMs : f.LegMs) + 1000;
                f.Horizontal = !f.Horizontal;
                f.LegSpeed = TdFire.Rand.Next(3) == 0 ? 7 : 5;
                var p = NestFire.Nearest(host, 20);
                double off = p == null ? 0 : f.Horizontal ? p.X - host.X : p.Y - host.Y;
                double sign = Math.Abs(off) < 0.5 ? (TdFire.Rand.Next(2) == 0 ? -1 : 1) : Math.Sign(off);
                double from = f.Horizontal ? host.X - f.Cx : host.Y - f.Cy;
                if (Math.Abs(from + sign * f.LegSpeed) > Half && Math.Abs(from - sign * f.LegSpeed) <= Half) sign = -sign;
                f.LegX = f.Horizontal ? sign : 0;
                f.LegY = f.Horizontal ? 0 : sign;
            }
            double step = f.LegSpeed * dt / 1000.0;
            double x = Math.Max(f.Cx - Half, Math.Min(f.Cx + Half, host.X + f.LegX * step));
            double y = Math.Max(f.Cy - Half, Math.Min(f.Cy + Half, host.Y + f.LegY * step));
            host.Move((float)x, (float)y);
            host.UpdateCount++;
        }

        private static void Target(Entity host, Fight f)
        {
            var p = TdFire.AnyPlayer(host.Owner, f.Cx, f.Cy, Half);
            if (p == null) return;
            double tx = p.X, ty = p.Y;
            var target = TdFire.Make(host.Owner, "3D Boss Target", tx, ty, 140);
            f.Pieces.Add(target);
            World w = host.Owner;
            for (int s = 1; s <= 6; s++)
            {
                int size = 140 - 15 * s;
                w.Timers.Add(new WorldTimer(200 * s, (world, t) => TdFire.Size(target, size)));
            }
            w.Timers.Add(new WorldTimer(1200, (world, t) => TdFire.Gone(target)));
            double cx = Math.Floor(tx) + 0.5, cy = Math.Floor(ty) + 0.5;
            w.Timers.Add(new WorldTimer(1000, (world, t) =>
            {
                if (!TdFire.Alive(host)) return;
                Shock(host, world, cx, cy);
                int[] dx = { 0, 1, 0, -1 }, dy = { -1, 0, 1, 0 };
                for (int a = 0; a < 4; a++)
                    for (int k = 1; k <= 8; k++)
                    {
                        double x = cx + dx[a] * k, y = cy + dy[a] * k;
                        if (Math.Abs(x - f.Cx) > 8.01 || Math.Abs(y - f.Cy) > 8.01) break;
                        world.Timers.Add(new WorldTimer(200 * k, (w2, t2) => Shock(host, w2, x, y)));
                    }
            }));
        }

        private static void Shock(Entity host, World w, double x, double y)
        {
            if (w == null) return;
            var wave = TdFire.Make(w, "3D Boss Shockwave", x, y);
            w.Timers.Add(new WorldTimer(1200, (w2, t) => TdFire.Gone(wave)));
            var pos = new Position { X = (float)x, Y = (float)y };
            w.BroadcastPacket(new AOEPacket
            {
                Position = pos, Radius = 1.5f, Damage = 120, Effects = ConditionEffectIndex.Silenced, EffectDuration = 2,
                OriginType = wave.ObjectType, Color = 0xF45EFF
            }, null);
            w.FoesAOE(pos, 1.5f, p =>
            {
                p.Damage(120, host as Character, false);
                (p as Entity)?.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Silenced, DurationMS = 2000 });
            });
        }
    }

    internal class TdBomb : Behavior
    {
        private readonly int from, to, ms;
        private readonly bool grenade;

        public TdBomb(int from, int to, int ms, bool grenade = false)
        {
            this.from = from;
            this.to = to;
            this.ms = ms;
            this.grenade = grenade;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
            TdFire.Size(host, from);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int now = (state is int i ? i : 0) + time.thisTickTimes;
            state = now;
            TdFire.Size(host, from + (to - from) * Math.Min(now, ms) / ms);
            if (now < ms) return;
            if (grenade)
            {
                int pair = TdFire.Rand.Next(2) * 2;
                double a = TdFire.Rand.NextDouble() * 360;
                TdFire.First(host, time, pair, a, 4, 90);
                TdFire.First(host, time, pair + 1, a + 45, 4, 90);
            }
            else
            {
                TdFire.First(host, time, 0, 180, 4, 90);
                TdFire.First(host, time, 1, 225, 4, 90);
            }
            TdFire.Gone(host);
        }
    }

    internal class TdGoddessFight : Behavior
    {
        internal enum Phase { Asleep, Armed, One, Gap1, Two, Gap2, Three, Gap3, Rage, Dying }

        internal enum Kind { Decoy, Cubytes, Laser }

        internal const double Floor2 = 12.5;
        internal const double WakeRange = 6;
        internal const int ArmAfter = 400, OneAfterClose = 600, GapMs = 4800, RageGapMs = 3800;
        internal const int RageCubytesMs = 8000, RageKeep = 9, RageRefillMs = 400, DyingMs = 1400;
        internal const double RageRing = 12;
        internal const int RagePulseMs = 400, RagePulseSteps = 5;
        internal static readonly double[] Floors = { 0.75, 0.5, 0.25 };
        internal const double RageShare = 0.66;
        internal const int IntroLead = 3000, IntroEvery = 600, IntroLife = 1200;
        internal const int DecoyFirstMs = 2000, DecoyWayMs = 12100;

        internal sealed class Walker
        {
            public Entity E;
            public double X0, Y0, X1, Y1;
            public int Age, Life;
        }

        internal sealed class Fight
        {
            public Phase Phase = Phase.Asleep;
            public RealmTime Now;
            public int Ms, PhaseMs;
            public double Cx, Cy, GoX, GoY;
            public Kind[] Order;
            public Entity Helper, PhaseHelper, Inherited;
            public readonly List<Entity> Minions = new List<Entity>(), Pieces = new List<Entity>();
            public readonly List<NestRhythm> Rhythms = new List<NestRhythm>();
            public readonly List<Walker> Decoys = new List<Walker>();
            public Kind[] Ways;
            public Walker Walk;
            public int Frags = -1;
            public int Corner, Turn, CornerMs;
            public bool CarriedRuns;
            public int NextLaser;
            public int RagePulses;
            public readonly List<Entity> Kept = new List<Entity>();
            public readonly List<KeyValuePair<int, string>> Refills = new List<KeyValuePair<int, string>>();
            public int Lasers;
            public readonly List<int> Carried = new List<int>();
        }

        private static readonly object Key = new object();

        private static readonly double[][] Overseers =
        {
            new[] { 2.0, 0 }, new[] { -2.0, 0 }, new[] { 0.0, 0 }, new[] { 4.24, 4.24 }, new[] { -4.24, 4.24 }, new[] { -4.24, -4.24 },
            new[] { 4.24, -4.24 }, new[] { 0.0, 4 }, new[] { -3.46, -2 }, new[] { 3.46, -2 }
        };

        private static readonly double[][] Corners = { new[] { -6.0, -6 }, new[] { 6.0, -6 }, new[] { 6.0, 6 }, new[] { -6.0, 6 } };

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight { Cx = host.X, Cy = host.Y };
            f.Order = new[] { Kind.Decoy, Kind.Cubytes, Kind.Laser }.OrderBy(x => TdFire.Rand.Next()).ToArray();
            state = f;
            host.StateStorage[Key] = f;
            NestFire.On(host, ConditionEffectIndex.StasisImmune, true);
            NestFire.On(host, ConditionEffectIndex.Invincible, true);
            host.SetPresentationStyle("Invis", time);
            TdFire.Log("Goddess phases " + string.Join(", ", f.Order));
        }

        internal static string Status(Entity host)
        {
            object o;
            if (!host.StateStorage.TryGetValue(Key, out o) || !(o is Fight f)) return "?";
            return f.Phase + "," + string.Join(">", f.Order);
        }

        internal static string Carried(Entity host)
        {
            object o;
            if (!host.StateStorage.TryGetValue(Key, out o) || !(o is Fight f) || f.Carried.Count == 0) return "";
            return f.Carried.Count + ":" + string.Join("/", f.Carried.Zip(f.Carried.Skip(1), (x, y) => y - x));
        }

        internal static void Died(Entity host)
        {
            object o;
            if (!host.StateStorage.TryGetValue(Key, out o) || !(o is Fight f)) return;
            TdFire.Clear(f.Minions);
            TdFire.Clear(f.Pieces);
            foreach (var d in f.Decoys) TdFire.Gone(d.E);
            f.Decoys.Clear();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            var w = host.Owner as ThirdDimension;
            if (f == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            f.Ms += dt;
            f.PhaseMs += dt;
            f.Now = time;
            if (f.Helper == null)
            {
                f.Helper = TdFire.Make(host.Owner, "3D Tesseract Helper", host.X, host.Y);
                f.Pieces.Add(f.Helper);
            }
            f.Minions.RemoveAll(e => !TdFire.Alive(e));
            var me = host as Enemy;
            if (f.Phase != Phase.Dying && me != null && me.MaxHP > 1 && me.HP <= 1)
            {
                Enter(host, f, Phase.Dying);
                host.SetPresentationStyle("SetDeath", time);
                foreach (var c in new[] { ConditionEffectIndex.Invulnerable, ConditionEffectIndex.Invincible, ConditionEffectIndex.Armored,
                    ConditionEffectIndex.ArmorBroken, ConditionEffectIndex.StasisImmune })
                    NestFire.On(host, c, false);
                TdFire.Log("Goddess SetDeath");
            }
            switch (f.Phase)
            {
                case Phase.Dying:
                    if (f.PhaseMs >= DyingMs) me?.Death(time);
                    return;
                case Phase.Asleep:
                    if (host.Owner.Players.Values.Any(p => (p.X - host.X) * (p.X - host.X) + (p.Y - host.Y) * (p.Y - host.Y) < WakeRange * WakeRange))
                    {
                        Enter(host, f, Phase.Armed);
                        host.SetPresentationStyle("SetAppear", time);
                        f.Rhythms.Add(new NestRhythm(600, 0, n => host.SetPresentationStyle("", f.Now)));
                        Intros(host, f, ArmAfter + ThirdDimension.TelegraphMs + OneAfterClose);
                    }
                    return;
                case Phase.Armed:
                    if (f.PhaseMs >= ArmAfter) w?.WarnHall(2, time);
                    if (f.PhaseMs < ArmAfter + ThirdDimension.TelegraphMs + OneAfterClose)
                    {
                        for (int i = 0; i < f.Rhythms.Count; i++) f.Rhythms[i].Run(f.PhaseMs);
                        return;
                    }
                    w?.CloseHall(2, time);
                    if (w?.GoddessFirst != null)
                    {
                        var picked = w.GoddessFirst.Split(' ').ToList();
                        f.Order = f.Order.OrderBy(k => { int i = picked.IndexOf(k.ToString().ToLowerInvariant()); return i < 0 ? 9 : i; }).ToArray();
                    }
                    StartPhase(host, f, Phase.One, f.Order[0], time);
                    break;
                case Phase.One:
                case Phase.Two:
                case Phase.Three:
                    int index = f.Phase == Phase.One ? 0 : f.Phase == Phase.Two ? 1 : 2;
                    if (f.Order[index] == Kind.Laser) Fragments(host, f, time);
                    if (PhaseOver(host, f, f.Order[index], index))
                    {
                        Kind ended = f.Order[index];
                        EndPhase(host, f);
                        TdFire.Hp(host, index == 2 ? RageShare : Floors[index]);
                        Enter(host, f, index == 0 ? Phase.Gap1 : index == 1 ? Phase.Gap2 : Phase.Gap3);
                        NestFire.On(host, ConditionEffectIndex.Invincible, true);
                        NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
                        NestFire.On(host, ConditionEffectIndex.Armored, false);
                        NestFire.On(host, ConditionEffectIndex.ArmorBroken, false);
                        host.SetPresentationStyle("", time);
                        if (ended == Kind.Cubytes)
                        {
                            f.Rhythms.Add(new NestRhythm(200, 0, n => host.SetPresentationStyle("SetCubyte2", f.Now)));
                            f.Rhythms.Add(new NestRhythm(800, 0, n => host.SetPresentationStyle("", f.Now)));
                        }
                        if (index < 2) Intros(host, f, GapMs);
                        else
                        {
                            Shrink(f, "SetShrink3", 0);
                            f.Rhythms.Add(new NestRhythm(2000, 0, n => host.SetPresentationStyle("SetRage", f.Now)));
                        }
                    }
                    break;
                case Phase.Gap1:
                    if (f.PhaseMs >= GapMs) { StartPhase(host, f, Phase.Two, f.Order[1], time); EtherOn(host, f, 11); }
                    break;
                case Phase.Gap2:
                    if (f.PhaseMs >= GapMs) { StartPhase(host, f, Phase.Three, f.Order[2], time); EtherOn(host, f, 9); }
                    break;
                case Phase.Gap3:
                    if (f.PhaseMs >= EtherAfterThree && f.PhaseMs - dt < EtherAfterThree) EtherRing(host, f, 7);
                    if (f.PhaseMs >= RageGapMs) StartRage(host, f, time);
                    break;
            }
            if (f.Phase == Phase.Rage && f.Order[0] == Kind.Laser) RagePulse(host, f);
            Move(host, f, time);
            WalkDecoys(f, time, dt);
            for (int i = 0; i < f.Rhythms.Count; i++) f.Rhythms[i].Run(f.PhaseMs);
        }

        private static void RagePulse(Entity host, Fight f)
        {
            if (f.RagePulses >= RagePulseSteps - 1 || NestFire.Share(host) > RageShare * (RagePulseSteps - 1 - f.RagePulses) / RagePulseSteps) return;
            f.RagePulses++;
            NestFire.Flash(host, 0xFFFFFF, 0.1, 4);
            NestFire.On(host, ConditionEffectIndex.Invincible, true);
            f.Rhythms.Add(new NestRhythm(f.PhaseMs + RagePulseMs, 0, n => NestFire.On(host, ConditionEffectIndex.Invincible, false)));
            TdFire.Log("Goddess Rage pulse " + f.RagePulses + " at " + (NestFire.Share(host) * 100).ToString("0.0") + "%");
        }

        private static bool PhaseOver(Entity host, Fight f, Kind kind, int index)
        {
            if (kind == Kind.Cubytes)
                return f.PhaseMs >= 2000 && !f.Minions.Any(m => m.ObjectDesc?.ObjectId == "3D Cubyte Overseer");
            return NestFire.Share(host) <= Floors[index] + 1e-6;
        }

        private static void Enter(Entity host, Fight f, Phase phase)
        {
            f.Phase = phase;
            f.PhaseMs = 0;
            f.Rhythms.Clear();
            f.CarriedRuns = false;
            f.Carried.Clear();
            TdFire.Log("Goddess " + phase + " at " + (NestFire.Share(host) * 100).ToString("0.0") + "%");
        }

        private static void Intros(Entity host, Fight f, int start)
        {
            f.Rhythms.Add(new NestRhythm(start - IntroLead, IntroEvery, n => { if (n < 5) Intro(host, f); }));
        }

        private static void Intro(Entity host, Fight f)
        {
            World w = host.Owner;
            var e = TdFire.Make(w, TdFire.Rand.Next(2) == 0 ? "3D Intro Blue" : "3D Intro Pink", f.Cx, f.Cy);
            w.Timers.Add(new WorldTimer(IntroLife, (world, t) => TdFire.Gone(e)));
        }

        private static void Shrink(Fight f, string style, int at)
        {
            f.Rhythms.Add(new NestRhythm(at, 0, n => f.Helper?.SetPresentationStyle(style, f.Now)));
            f.Rhythms.Add(new NestRhythm(at + 2000, 0, n => f.Helper?.SetPresentationStyle("Default", f.Now)));
        }

        private static void Move(Entity host, Fight f, RealmTime time)
        {
            if (f.Phase == Phase.Asleep || f.Phase == Phase.Armed) return;
            if (f.Phase == Phase.Gap3 || f.Phase == Phase.Rage)
            {
                if (Math.Abs(host.X - f.Cx) + Math.Abs(host.Y - f.Cy) > 0.05) NestFire.Toward(host, time, f.Cx, f.Cy, 5);
                return;
            }
            Kind? kind = f.Phase == Phase.One ? f.Order[0] : f.Phase == Phase.Two ? f.Order[1] : f.Phase == Phase.Three ? f.Order[2] : (Kind?)null;
            if (kind == Kind.Decoy)
            {
                if (f.Walk != null) NestFire.Toward(host, time, f.Walk.X1, f.Walk.Y1, 5);
                return;
            }
            if (kind == Kind.Cubytes)
            {
                double cx = f.Cx + Corners[f.Corner][0], cy = f.Cy + Corners[f.Corner][1];
                if (Math.Abs(host.X - cx) + Math.Abs(host.Y - cy) > 0.05) { NestFire.Toward(host, time, cx, cy, 5); return; }
                f.CornerMs += time.thisTickTimes;
                if (f.CornerMs >= 1800) { f.Corner = (f.Corner + f.Turn + 4) % 4; f.CornerMs = 0; }
                return;
            }
            double dx = f.GoX - host.X, dy = f.GoY - host.Y;
            if (dx * dx + dy * dy < 0.25 || (f.GoX == 0 && f.GoY == 0))
            {
                f.GoX = f.Cx + TdFire.Rand.NextDouble() * 16 - 8;
                f.GoY = f.Cy + TdFire.Rand.NextDouble() * 16 - 8;
            }
            NestFire.Toward(host, time, f.GoX, f.GoY, 5);
        }

        private static void EndPhase(Entity host, Fight f)
        {
            TdFire.Gone(f.PhaseHelper);
            f.PhaseHelper = null;
            TdFire.Clear(f.Minions);
            TdFire.Gone(f.Inherited);
            f.Inherited = null;
            foreach (var d in f.Decoys) TdFire.Gone(d.E);
            f.Decoys.Clear();
            f.Walk = null;
            f.Frags = -1;
        }

        private static void StartPhase(Entity host, Fight f, Phase phase, Kind kind, RealmTime time)
        {
            Enter(host, f, phase);
            World w = host.Owner;
            NestFire.On(host, ConditionEffectIndex.Invincible, false);
            Intro(host, f);
            switch (kind)
            {
                case Kind.Decoy:
                    f.PhaseHelper = TdFire.Make(w, "3D Decoy Helper", f.Cx, f.Cy);
                    NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
                    f.Rhythms.Add(new NestRhythm(6000, 0, n => NestFire.On(host, ConditionEffectIndex.Invulnerable, false)));
                    f.Rhythms.Add(new NestRhythm(0, 2000, n => f.Minions.Add(TdFire.Make(w, "3D Decoy Pattern", host.X, host.Y))));
                    foreach (int at in new[] { 3000, 8300, 14700 })
                        f.Rhythms.Add(new NestRhythm(at, 800, n => { if (n < 3) NestFire.Aimed(host, f.Now, 22, 1, 0); }));
                    for (int i = 0; i < 12; i++)
                    {
                        if (i % 3 == 0) f.Ways = new[] { Kind.Decoy, Kind.Cubytes, Kind.Laser }.OrderBy(x => TdFire.Rand.Next()).ToArray();
                        DecoyWay(host, f, f.Ways[i % 3], DecoyFirstMs + DecoyWayMs * i);
                    }
                    break;
                case Kind.Cubytes:
                    f.PhaseHelper = TdFire.Make(w, "3D Cubytes Helper", f.Cx, f.Cy);
                    NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
                    f.Corner = TdFire.Rand.Next(4);
                    f.Turn = TdFire.Rand.Next(2) == 0 ? 1 : -1;
                    f.CornerMs = 0;
                    f.Rhythms.Add(new NestRhythm(200, 0, n => host.SetPresentationStyle("SetCubyte1", f.Now)));
                    f.Rhythms.Add(new NestRhythm(800, 0, n => host.SetPresentationStyle("Cubyte", f.Now)));
                    f.Rhythms.Add(new NestRhythm(600, 1210, n =>
                    {
                        if (n >= 4) return;
                        double a = NestFire.Aimed(host, f.Now, 15, 1, 0);
                        if (double.IsNaN(a)) return;
                        TdFire.At(host, f.Now, 14, a, 2, 30);
                        TdFire.At(host, f.Now, 13, a, 2, 60);
                        TdFire.At(host, f.Now, 12, a, 2, 90);
                    }));
                    f.Rhythms.Add(new NestRhythm(1000, 0, n =>
                    {
                        foreach (var o in Overseers) f.Minions.Add(TdFire.Make(w, "3D Cubyte Overseer", f.Cx + o[0], f.Cy + o[1], 60));
                    }));
                    foreach (int at in new[] { 5200, 15800 })
                        f.Rhythms.Add(new NestRhythm(at, 100, n => { if (n < 36) TdFire.At(host, f.Now, 11, TdFire.Rand.Next(360), 1, 0); }));
                    f.Rhythms.Add(new NestRhythm(9900, 2420, n => { if (n < 3) { TdFire.First(host, f.Now, 3, 180, 4, 90); TdFire.First(host, f.Now, 6, 225, 4, 90); } }));
                    f.Rhythms.Add(new NestRhythm(11100, 2420, n => { if (n < 2) { TdFire.First(host, f.Now, 7, 270, 4, 90); TdFire.First(host, f.Now, 10, 315, 4, 90); } }));
                    break;
                case Kind.Laser:
                    f.PhaseHelper = TdFire.Make(w, "3D Laser Helper", f.Cx, f.Cy);
                    NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
                    NestFire.On(host, ConditionEffectIndex.Invincible, true);
                    f.Rhythms.Add(new NestRhythm(6000, 0, n => NestFire.On(host, ConditionEffectIndex.Invulnerable, false)));
                    f.Rhythms.Add(new NestRhythm(400, 0, n => host.SetPresentationStyle("SetLaser", f.Now)));
                    f.Rhythms.Add(new NestRhythm(1000, 0, n =>
                    {
                        foreach (var c in new[] { new[] { -6.0, -6 }, new[] { 6.0, -6 }, new[] { -6.0, 6 }, new[] { 6.0, 6 } })
                            f.Minions.Add(TdFire.Make(w, "3D Fragment", f.Cx + c[0], f.Cy + c[1]));
                    }));
                    f.Rhythms.Add(new NestRhythm(1400, 600, n => NestFire.Aimed(host, f.Now, 21, 2, 12)));
                    LaserAttack(host, f, LaserFirstMs);
                    break;
            }
            if (phase == Phase.Two) Shrink(f, "SetShrink1", 200);
            if (phase == Phase.Three) Shrink(f, "SetShrink2", 200);
            if (phase == Phase.Two || phase == Phase.Three)
            {
                switch (f.Order[0])
                {
                    case Kind.Decoy: f.Rhythms.Add(new NestRhythm(0, 2400, n => f.Minions.Add(TdFire.Make(w, "3D Decoy Pattern", host.X, host.Y)))); break;
                    case Kind.Laser: f.Rhythms.Add(new NestRhythm(0, 1400, n => f.Minions.Add(TdFire.Make(w, "3D Laser Pattern", host.X, host.Y)))); break;
                    default:
                        if (kind == Kind.Laser)
                        {
                            f.CarriedRuns = true;
                            CarriedRun(host, f, LaserFirstMs);
                            CarriedRun(host, f, f.NextLaser);
                        }
                        else f.Rhythms.Add(new NestRhythm(0, 1400, n => CarriedCubyte(host, f)));
                        break;
                }
            }
            if (phase == Phase.Three)
            {
                switch (f.Order[1])
                {
                    case Kind.Decoy: f.Inherited = TdFire.Make(w, "3D Inherited Decoy", f.Cx, f.Cy); break;
                    case Kind.Cubytes: f.Inherited = TdFire.Make(w, "3D Inherited Cubyte", f.Cx, f.Cy); break;
                    default: f.Inherited = TdFire.Make(w, "3D Inherited Laser", f.Cx, InheritedRow(w, f)); break;
                }
            }
        }

        private static double InheritedRow(World w, Fight f)
        {
            double wanted = f.Cy - 12;
            var td = w as ThirdDimension;
            double row = td == null ? wanted : td.LaserRow(f.Cx, wanted);
            if (Math.Abs(row - wanted) > 0.01) TdFire.Log("Inherited Laser moved to row " + row + " (no floor 12 north)");
            return row;
        }

        private const int LaserFirstMs = 4200;

        private static void CarriedRun(Entity host, Fight f, int at)
        {
            for (int i = 0; i < 3; i++)
                f.Rhythms.Add(new NestRhythm(at - 2800 + 1400 * i, 0, n => CarriedCubyte(host, f)));
        }

        private static void CarriedCubyte(Entity host, Fight f)
        {
            f.Minions.Add(TdFire.Make(host.Owner, "3D Cubyte Pattern", host.X, host.Y));
            f.Carried.Add(f.PhaseMs);
        }

        private static void LaserAttack(Entity host, Fight f, int at)
        {
            double a0 = TdFire.Rand.NextDouble() * 360;
            var w = host.Owner as ThirdDimension;
            int kind = w?.GoddessLasers != null ? w.GoddessLasers[Math.Min(f.Lasers, w.GoddessLasers.Length - 1)] : TdFire.Rand.Next(3);
            f.Lasers++;
            if (kind == 2)
            {
                double gx = 0, gy = 0;
                f.Rhythms.Add(new NestRhythm(at, 200, n =>
                {
                    if (n == 0) { gx = host.X; gy = host.Y; }
                    for (int step = 0; step < 4; step++)
                        if (n >= 4 * step && n <= 4 * step + 4)
                        {
                            Grid(host, f.Now, 0, step, a0, gx - host.X, gy - host.Y);
                            if (n == 4 * step + 4) Grid(host, f.Now, 1, step, a0, gx - host.X, gy - host.Y);
                        }
                }));
            }
            else if (kind == 0)
                f.Rhythms.Add(new NestRhythm(at, 400, n =>
                {
                    if (n >= 9) return;
                    TdFire.First(host, f.Now, 0, a0 + 10 * n, 4, 90, true);
                    if (n > 0) TdFire.First(host, f.Now, 1, a0 + 10 * (n - 1), 4, 90, true);
                }));
            else
                for (int fan = 0; fan < 2; fan++)
                {
                    double first = a0 + 90 * fan;
                    f.Rhythms.Add(new NestRhythm(at + 2000 * fan, 200, n =>
                    {
                        if (n >= 6) return;
                        for (int k = 0; k < 5; k++)
                        {
                            TdFire.First(host, f.Now, 0, first + 22.5 * k, 2, 180);
                            if (n == 5) TdFire.First(host, f.Now, 1, first + 22.5 * k, 2, 180);
                        }
                    }));
                }
            int next = at + (kind == 0 ? 6040 : 6840);
            f.NextLaser = next;
            f.Rhythms.Add(new NestRhythm(next, 0, n => LaserAttack(host, f, next)));
            if (f.CarriedRuns) CarriedRun(host, f, next);
        }

        private static void Grid(Entity host, RealmTime time, int id, int step, double a, double ox, double oy)
        {
            double d = 3 * Math.Sqrt(2), R = step * d, r = (step - 1) * d, rad = a * Math.PI / 180;
            Action<double, double, double, int> lane = (u, v, rel, count) => TdFire.From(host, time, id,
                ox + u * Math.Cos(rad) - v * Math.Sin(rad), oy + u * Math.Sin(rad) + v * Math.Cos(rad), a + rel + (count == 2 ? 90 : 0), count, 180);
            if (step == 0) { TdFire.From(host, time, id, ox, oy, a + 135, 4, 90); return; }
            if (step == 1)
            {
                lane(d, 0, 90, 2); lane(-d, 0, 90, 2); lane(0, d, 0, 2); lane(0, -d, 0, 2);
                return;
            }
            foreach (int s in new[] { 1, -1 })
                foreach (int t in new[] { 1, -1 })
                {
                    lane(s * r, t * R, s > 0 ? 0 : 180, 1);
                    lane(s * R, t * r, t > 0 ? 90 : 270, 1);
                }
        }

        private static void Fragments(Entity host, Fight f, RealmTime time)
        {
            if (f.PhaseMs < 1400) return;
            int alive = f.Minions.Count(m => m.ObjectDesc?.ObjectId == "3D Fragment");
            if (alive == f.Frags) return;
            f.Frags = alive;
            host.SetPresentationStyle(alive >= 4 ? "SeT5Frag" : alive == 3 ? "SeT4Frag" : alive == 2 ? "SeT3Frag" : alive == 1 ? "Set1Frag" : "Set0Frag", time);
            if (alive < 4) NestFire.On(host, ConditionEffectIndex.Invincible, false);
            NestFire.On(host, ConditionEffectIndex.Armored, alive == 3);
            NestFire.On(host, ConditionEffectIndex.ArmorBroken, alive == 0);
        }

        private static void DecoyWay(Entity host, Fight f, Kind way, int at)
        {
            Action<int, string> style = (ms, s) => f.Rhythms.Add(new NestRhythm(at + ms, 0, n => host.SetPresentationStyle(s, f.Now)));
            switch (way)
            {
                case Kind.Decoy:
                    f.Rhythms.Add(new NestRhythm(at, 400, n =>
                    {
                        if (n >= 26) return;
                        double a = TdFire.Rand.NextDouble() * 2 * Math.PI;
                        Decoy(host, f, "3D Tesseract Decoy 2", f.Cx, f.Cy, f.Cx + 12.5 * Math.Cos(a), f.Cy + 12.5 * Math.Sin(a), 3200);
                    }));
                    foreach (int show in new[] { 400, 5400 })
                    {
                        style(show, "Invis");
                        f.Rhythms.Add(new NestRhythm(at + show, 0, n => WalkFrom(host, f, f.Cx, f.Cy, double.NaN, double.NaN)));
                        style(show + 400, "SetAppear");
                        style(show + 1000, "Default");
                        f.Rhythms.Add(new NestRhythm(at + show + 1000, 0, n =>
                        {
                            double a = TdFire.Rand.NextDouble() * 2 * Math.PI;
                            WalkFrom(host, f, host.X, host.Y, f.Cx + 11.5 * Math.Cos(a), f.Cy + 11.5 * Math.Sin(a));
                        }));
                        style(show + 3200, "SetDisappear");
                        style(show + 3800, "Invis");
                    }
                    style(10500, "");
                    break;
                case Kind.Cubytes:
                    f.Rhythms.Add(new NestRhythm(at, 400, n =>
                    {
                        if (n >= 26) return;
                        double a = TdFire.Rand.NextDouble() * 2 * Math.PI;
                        Decoy(host, f, "3D Tesseract Decoy 1", f.Cx + 12 * Math.Cos(a), f.Cy + 12 * Math.Sin(a), f.Cx, f.Cy, 2600);
                    }));
                    for (int k = 0; k < 4; k++)
                    {
                        int show = 400 + 3000 * k;
                        f.Rhythms.Add(new NestRhythm(at + show, 0, n =>
                        {
                            double a = TdFire.Rand.NextDouble() * 2 * Math.PI;
                            WalkFrom(host, f, f.Cx + 12 * Math.Cos(a), f.Cy + 12 * Math.Sin(a), f.Cx, f.Cy);
                        }));
                        style(show, "SetAppear");
                        style(show + 600, "Default");
                        if (k < 3) { style(show + 2200, "SetDisappear"); style(show + 2800, "Invis"); }
                    }
                    style(10400, "");
                    break;
                default:
                    f.Rhythms.Add(new NestRhythm(at, 200, n =>
                    {
                        if (n >= 47 || TdFire.Rand.NextDouble() >= 0.6) return;
                        for (int i = 1 + TdFire.Rand.Next(3); i > 0; i--)
                        {
                            var e = Edge(f);
                            Decoy(host, f, "3D Tesseract Decoy 3", e[0], e[1], e[2], e[3], 5000);
                        }
                    }));
                    foreach (int show in new[] { 300, 5300 })
                    {
                        f.Rhythms.Add(new NestRhythm(at + show, 0, n => { var e = Edge(f); WalkFrom(host, f, e[0], e[1], e[2], e[3]); }));
                        style(show, "SetAppear");
                        style(show + 600, "noMap");
                        style(show + 4200, "SetDisappear");
                        style(show + 4800, "Invis");
                    }
                    style(10300, "");
                    break;
            }
        }

        private static double[] Edge(Fight f)
        {
            double along = 3 * TdFire.Rand.Next(-4, 5), side = TdFire.Rand.Next(2) == 0 ? -12 : 12;
            return TdFire.Rand.Next(2) == 0
                ? new[] { f.Cx + side, f.Cy + along, f.Cx - side, f.Cy + along }
                : new[] { f.Cx + along, f.Cy + side, f.Cx + along, f.Cy - side };
        }

        private static void WalkFrom(Entity host, Fight f, double x0, double y0, double x1, double y1)
        {
            if (Math.Abs(host.X - x0) + Math.Abs(host.Y - y0) > 0.01)
            {
                host.Move((float)x0, (float)y0);
                host.UpdateCount++;
            }
            f.Walk = double.IsNaN(x1) ? null : new Walker { X0 = x0, Y0 = y0, X1 = x1, Y1 = y1 };
        }

        private static void Decoy(Entity host, Fight f, string name, double x0, double y0, double x1, double y1, int life)
        {
            var d = TdFire.Make(host.Owner, name, x0, y0);
            d.SetPresentationStyle("SetAppear", f.Now);
            f.Decoys.Add(new Walker { E = d, X0 = x0, Y0 = y0, X1 = x1, Y1 = y1, Life = life });
        }

        private static void WalkDecoys(Fight f, RealmTime time, int dt)
        {
            for (int i = f.Decoys.Count - 1; i >= 0; i--)
            {
                var d = f.Decoys[i];
                if (!TdFire.Alive(d.E)) { f.Decoys.RemoveAt(i); continue; }
                int before = d.Age;
                d.Age += dt;
                if (d.Age >= d.Life) { TdFire.Gone(d.E); f.Decoys.RemoveAt(i); continue; }
                double s = (double)d.Age / d.Life;
                d.E.Move((float)(d.X0 + (d.X1 - d.X0) * s), (float)(d.Y0 + (d.Y1 - d.Y0) * s));
                d.E.UpdateCount++;
                if (before < 800 && d.Age >= 800) d.E.SetPresentationStyle("Default", time);
                if (before < d.Life - 600 && d.Age >= d.Life - 600) d.E.SetPresentationStyle("SetDisappear", time);
            }
        }

        internal const int EtherAfterStart = 2300, EtherAfterThree = 2200;

        private static void EtherOn(Entity host, Fight f, int ring)
        {
            f.Rhythms.Add(new NestRhythm(EtherAfterStart, 0, n => EtherRing(host, f, ring)));
        }

        private static void EtherRing(Entity host, Fight f, int ring)
        {
            var w = host.Owner as ThirdDimension;
            if (w == null) return;
            int cx = (int)f.Cx, cy = (int)f.Cy;
            w.Ether((x, y) => { int r = Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)); return r == ring || r == ring + 1; });
        }

        private static void RageMinion(Entity host, Fight f, string name)
        {
            double a = TdFire.Rand.NextDouble() * 2 * Math.PI;
            var e = TdFire.Make(host.Owner, name, host.X + RageRing * Math.Cos(a), host.Y + RageRing * Math.Sin(a), 0);
            f.Minions.Add(e);
            if (e != null) f.Kept.Add(e);
        }

        private static void RageRefill(Entity host, Fight f)
        {
            for (int i = f.Kept.Count - 1; i >= 0; i--)
            {
                if (TdFire.Alive(f.Kept[i])) continue;
                f.Refills.Add(new KeyValuePair<int, string>(f.PhaseMs + RageRefillMs, f.Kept[i].ObjectDesc?.ObjectId));
                f.Kept.RemoveAt(i);
            }
            for (int i = f.Refills.Count - 1; i >= 0; i--)
            {
                if (f.Refills[i].Key > f.PhaseMs) continue;
                string name = f.Refills[i].Value;
                f.Refills.RemoveAt(i);
                if (name != null && f.Kept.Count < RageKeep) RageMinion(host, f, name);
            }
        }

        private static void StartRage(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.Rage);
            World w = host.Owner;
            bool cubytes = f.Order[0] == Kind.Cubytes;
            host.SetPresentationStyle(f.Order[0] == Kind.Decoy ? "noMapSetRageLoop" : "SetRageLoop", time);
            NestFire.On(host, ConditionEffectIndex.Invincible, !cubytes);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            f.Rhythms.Add(new NestRhythm(1200, 0, n => NestFire.On(host, ConditionEffectIndex.Invincible, false)));
            f.Rhythms.Add(new NestRhythm(cubytes ? RageCubytesMs : 6200, 0, n => NestFire.On(host, ConditionEffectIndex.Invulnerable, false)));
            switch (f.Order[0])
            {
                case Kind.Decoy:
                    for (int i = 0; i < 7; i++) f.Minions.Add(TdFire.Make(w, "3D Rage Decoy", f.Cx, f.Cy));
                    f.Rhythms.Add(new NestRhythm(0, 200, n => TdFire.At(host, f.Now, 25, 90, 1, 0)));
                    f.Rhythms.Add(new NestRhythm(1600, 1600, n => NestFire.Aimed(host, f.Now, 23, 1, 0)));
                    f.Rhythms.Add(new NestRhythm(2400, 1600, n => NestFire.Aimed(host, f.Now, 24, 1, 0)));
                    break;
                case Kind.Laser:
                    NestFire.Flash(host, 0xFFFFFF, 0.1, 4);
                    f.Minions.Add(TdFire.Make(w, "3D Rage Laser", f.Cx - 4, f.Cy));
                    f.Minions.Add(TdFire.Make(w, "3D Rage Laser", f.Cx + 4, f.Cy));
                    f.Rhythms.Add(new NestRhythm(1400, 600, n => NestFire.Aimed(host, f.Now, 21, 2, 12)));
                    break;
                default:
                    var kinds = new[] { "3D Rage Blaster", "3D Rage Defender", "3D Rage Overseer" };
                    foreach (var name in kinds) RageMinion(host, f, name);
                    foreach (var o in new[] { new { At = 600, K = 0 }, new { At = 1000, K = 1 }, new { At = 1200, K = 0 }, new { At = 1800, K = 0 },
                        new { At = 2000, K = 2 }, new { At = 2000, K = 1 } })
                    {
                        string name = kinds[o.K];
                        f.Rhythms.Add(new NestRhythm(o.At, 0, n => RageMinion(host, f, name)));
                    }
                    f.Rhythms.Add(new NestRhythm(2000, 200, n => RageRefill(host, f)));
                    f.Rhythms.Add(new NestRhythm(1810, 1810, n =>
                    {
                        NestFire.Aimed(host, f.Now, 15, 1, 0);
                        NestFire.Aimed(host, f.Now, 14, 2, 30);
                        NestFire.Aimed(host, f.Now, 13, 2, 60);
                        NestFire.Aimed(host, f.Now, 12, 2, 90);
                    }));
                    f.Rhythms.Add(new NestRhythm(1810, 2420, n =>
                    {
                        TdFire.First(host, f.Now, 7, 112 - 15 * n, 4, 90, true);
                        TdFire.First(host, f.Now, 10, 157 - 15 * n, 4, 90, true);
                    }));
                    f.Rhythms.Add(new NestRhythm(3020, 2420, n =>
                    {
                        TdFire.First(host, f.Now, 3, 142 + 15 * n, 4, 90, true);
                        TdFire.First(host, f.Now, 6, 187 + 15 * n, 4, 90, true);
                    }));
                    break;
            }
        }
    }

    internal class TdOverseer : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int before = state is int i ? i : 0, now = before + time.thisTickTimes;
            state = now;
            if (now < 4000)
            {
                TdFire.Size(host, 60 + 70 * now / 4000);
                return;
            }
            if (before < 4000)
            {
                TdFire.Size(host, 130);
                NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            }
            var p = host.GetNearestEntity(20, null);
            if (p != null) NestFire.Toward(host, time, p.X, p.Y, 4.69);
            if ((now - 4000) / 2000 != (before - 4000) / 2000 || before < 4000) NestFire.Aimed(host, time, 0, 1, 0);
        }
    }

    internal class TdFragment : Behavior
    {
        private sealed class S { public double Cx, Cy, D; public int Ms; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var g = host.GetNearestEntity(12, host.Manager.GameData.IdToObjectType["3D Tesseract Goddess"]);
            var w = host.Owner as ThirdDimension;
            double cx = w?.Layout != null ? w.Layout.Boss2X + 0.5 : g?.X ?? host.X, cy = w?.Layout != null ? w.Layout.Boss2Y + 0.5 : g?.Y ?? host.Y;
            double dx = host.X - cx, dy = host.Y - cy, d;
            if (dy <= -5.9) d = dx + 6;
            else if (dx >= 5.9) d = 12 + dy + 6;
            else if (dy >= 5.9) d = 24 + 6 - dx;
            else d = 36 + 6 - dy;
            state = new S { Cx = cx, Cy = cy, D = d };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            int before = s.Ms;
            s.Ms += time.thisTickTimes;
            s.D = (s.D + 5 * time.thisTickTimes / 1000.0) % 48;
            double x, y, d = s.D;
            if (d < 12) { x = s.Cx - 6 + d; y = s.Cy - 6; }
            else if (d < 24) { x = s.Cx + 6; y = s.Cy - 6 + (d - 12); }
            else if (d < 36) { x = s.Cx + 6 - (d - 24); y = s.Cy + 6; }
            else { x = s.Cx - 6; y = s.Cy + 6 - (d - 36); }
            host.Move((float)x, (float)y);
            host.UpdateCount++;
            if (s.Ms / 400 != before / 400) NestFire.Aimed(host, time, 0, 1, 0, 14);
        }
    }

    internal class TdCubicCore : Behavior
    {
        private sealed class S { public int Grow = -1; }

        internal const double Sees = 15, Trigger = 7, Speed = 5;

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            var p = host.GetNearestEntity(Sees, null);
            if (p != null) NestFire.Toward(host, time, p.X, p.Y, Speed);
            if (s.Grow < 0)
            {
                if (p == null || (p.X - host.X) * (p.X - host.X) + (p.Y - host.Y) * (p.Y - host.Y) > Trigger * Trigger) return;
                s.Grow = 0;
            }
            else s.Grow += time.thisTickTimes;
            int size = 105 + 5 * (s.Grow / 200);
            if (size >= 200)
            {
                TdFire.Gone(host);
                return;
            }
            TdFire.Size(host, size);
            if (size >= 195 && host.Size == 195 && s.Grow % 200 < time.thisTickTimes)
            {
                TdFire.First(host, time, 2, 180, 4, 90);
                TdFire.First(host, time, 1, 202.5, 4, 90);
                TdFire.First(host, time, 0, 225, 4, 90);
                TdFire.First(host, time, 1, 247.5, 4, 90);
            }
        }
    }

    internal class TdGoddessPiece : Behavior
    {
        internal enum Kind { InheritedCubyte, InheritedDecoy, InheritedLaser, RageDecoy, RageLaser }

        private readonly Kind kind;

        public TdGoddessPiece(Kind kind)
        {
            this.kind = kind;
        }

        private sealed class S { public int Ms; public double Cx, Cy, A; public readonly List<Entity> Made = new List<Entity>(); }

        internal const int LaserFirst = 3030, LaserEvery = 4830;

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Cx = host.X, Cy = host.Y, A = TdFire.Rand.NextDouble() * Math.PI * 2 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            int before = s.Ms;
            s.Ms += time.thisTickTimes;
            var p = host.GetNearestEntity(16, null);
            switch (kind)
            {
                case Kind.InheritedCubyte:
                    if (s.Ms / 1000 != before / 1000) s.Made.Add(TdFire.Make(host.Owner, "3D Inherited Blaster", host.X, host.Y));
                    break;
                case Kind.InheritedDecoy:
                    if (p != null) NestFire.Toward(host, time, p.X, p.Y, 4.45);
                    if (s.Ms / 1200 != before / 1200) TdFire.Make(host.Owner, "3D Inherited Decoy Pattern", Math.Floor(host.X) + 0.5, Math.Floor(host.Y) + 0.5);
                    break;
                case Kind.InheritedLaser:
                {
                    int into = s.Ms - LaserFirst, was = before - LaserFirst;
                    int at = into < 0 ? -1 : into % LaserEvery;
                    bool still = at >= 200 && at < 2200;
                    var q = host.GetNearestEntity(30, null);
                    if (q != null && !still) NestFire.Toward(host, time, Math.Max(s.Cx - 12, Math.Min(s.Cx + 12, q.X)), s.Cy, 10);
                    for (int w = 0; w < 5 && into >= 0; w++)
                    {
                        int due = 200 * w;
                        long cycle = into / LaserEvery;
                        if (at < due || (was >= 0 && was / LaserEvery == cycle && was % LaserEvery >= due)) continue;
                        TdFire.At(host, time, 0, 90);
                        if (w == 4) TdFire.At(host, time, 1, 90);
                    }
                    break;
                }
                case Kind.RageDecoy:
                    s.A += 5.0 / 4 * time.thisTickTimes / 1000.0;
                    NestFire.Toward(host, time, s.Cx + 4 * Math.Cos(s.A), s.Cy + 4 * Math.Sin(s.A), 5);
                    if (s.Ms / 200 != before / 200) TdFire.At(host, time, 2, 90, 1, 0);
                    if (s.Ms / 2400 != before / 2400) { NestFire.Aimed(host, time, 0, 1, 0); NestFire.Aimed(host, time, 1, 1, 0); }
                    break;
                case Kind.RageLaser:
                    if (p != null) NestFire.Toward(host, time, p.X, p.Y, 1.1);
                    if (s.Ms / 200 != before / 200) NestFire.Aimed(host, time, 0, 1, 0);
                    if (s.Ms / 2400 != before / 2400)
                    {
                        double a = NestFire.Aimed(host, time, 1, 1, 0);
                        if (!double.IsNaN(a))
                            foreach (double l in new[] { 3.0, 7, 11 }) TdFire.At(host, time, 2, a + 90, 2, 180, 0, l);
                    }
                    break;
            }
        }

        internal static void ClearMade(Entity host, object state)
        {
            if (state is S s) TdFire.Clear(s.Made);
        }
    }

    internal class TdChaser : Behavior
    {
        private readonly double speed;
        private readonly int every, grow;

        public TdChaser(double speed, int every, int grow = 0)
        {
            this.speed = speed;
            this.every = every;
            this.grow = grow;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = grow > 0 ? 0 : TdFire.Rand.Next(every);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int before = state is int i ? i : 0, now = before + time.thisTickTimes;
            state = now;
            if (grow > 0 && before < 1200)
            {
                if (now >= 200) TdFire.Size(host, Math.Min(grow, 60 + grow / 5 * (now / 200 - 1)));
                NestFire.On(host, ConditionEffectIndex.Invincible, now >= 200 && now < 1200);
            }
            var p = host.GetNearestEntity(16, null);
            if (p == null) return;
            NestFire.Toward(host, time, p.X, p.Y, speed);
            if (now / every != before / every) NestFire.Aimed(host, time, 0, 1, 0);
        }
    }

    internal static class TdStatus
    {
        internal static string Of(World w)
        {
            var parts = new List<string>();
            foreach (var e in w.Enemies.Values)
            {
                switch (e.ObjectDesc?.ObjectId)
                {
                    case "3D Boss Defender": parts.Add("defender=" + TdDefenderFight.Status(e)); break;
                    case "3D Boss Head": parts.Add("head=" + TdShadowHead.Status(e)); break;
                    case "3D Tesseract Goddess":
                        parts.Add("goddess=" + TdGoddessFight.Status(e));
                        string carried = TdGoddessFight.Carried(e);
                        if (carried.Length > 0) parts.Add("carried=" + carried);
                        break;
                    case "3D Mimic": parts.Add("mimic=" + TdMimicFight.Status(e)); break;
                }
            }
            return string.Join(" ", parts);
        }
    }

    internal class TdDeath : Behavior
    {
        internal enum Who { Head, Goddess, Mimic }

        private readonly Who who;

        public TdDeath(Who who)
        {
            this.who = who;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var w = e.Host.Owner as ThirdDimension;
                switch (who)
                {
                    case Who.Head:
                        TdShadowHead.Died(e.Host);
                        if (e.Host.Owner != null) TdDefenderFight.HeadDown(e.Host.Owner);
                        w?.Boss1Dead();
                        TdFire.Log("Shadow Cube down");
                        break;
                    case Who.Goddess:
                        TdGoddessFight.Died(e.Host);
                        w?.Boss2Dead();
                        TdFire.Log("Tesseract Goddess down");
                        break;
                    default:
                        TdMimicFight.Died(e.Host);
                        break;
                }
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
