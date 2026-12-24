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

    internal delegate Position MvPath(double s);

    internal static class MvPaths
    {
        public static Position Off(double r, double degrees)
        {
            double a = degrees * Math.PI / 180;
            return new Position { X = (float)(r * Math.Cos(a)), Y = (float)(r * Math.Sin(a)) };
        }

        public static MvPath Still(float x = 0, float y = 0)
        {
            return s => new Position { X = x, Y = y };
        }

        public static MvPath Circle(double r, double start, double spin)
        {
            return s => Off(r, start + spin * s);
        }

        public static MvPath Loop(double speed, params float[] pts)
        {
            int n = pts.Length / 2;
            var len = new double[n];
            double total = 0;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                double dx = pts[2 * j] - pts[2 * i], dy = pts[2 * j + 1] - pts[2 * i + 1];
                len[i] = Math.Sqrt(dx * dx + dy * dy);
                total += len[i];
            }
            return s =>
            {
                double at = total <= 0 ? 0 : speed * s % total;
                for (int i = 0; i < n; i++)
                {
                    if (at > len[i] && i < n - 1) { at -= len[i]; continue; }
                    int j = (i + 1) % n;
                    double f = len[i] <= 0 ? 0 : Math.Min(1, at / len[i]);
                    return new Position { X = (float)(pts[2 * i] + (pts[2 * j] - pts[2 * i]) * f), Y = (float)(pts[2 * i + 1] + (pts[2 * j + 1] - pts[2 * i + 1]) * f) };
                }
                return new Position { X = pts[0], Y = pts[1] };
            };
        }

        public static MvPath Wander(double r)
        {
            return s => new Position { X = (float)(r * Math.Sin(0.83 * s)), Y = (float)(r * Math.Sin(1.21 * s + 1)) };
        }
    }

    internal sealed class MvFire
    {
        public char From = ' ';
        public float[] Spots;
        public bool Cycle;
        public int Ring;
        public double R, Start, Spin;
        public bool Mirror;
        public float[] Columns;
        public float Y0, Y1;
        public double Speed;
        public int Spawn;
        public float[] Origin;
        public int Id, Shots = 1;
        public double Gap;
        public int First, Until = int.MaxValue, On, Repeat;
        public int Arrive;
        public int[] Periods;
        public double Angle;
        public double[] Turns;
        public double Rel = double.NaN;
        public bool Aim, Rand;
        public double RandLo, RandHi;
        public double JitterDeg;
        public double[] Twins;
        public int ArcCount = 1;
        public bool PickOne;
        public int Burst = 1, BurstGap;
        public double Wall;
        public int WallRows = 1, WallHole;
        public double GateDeg;
        public double ScatterLo, ScatterHi, ScatterLat;
        public int JumpStep, Seed;
        public float[] Blocks;
        public double PinR;
        public bool PinBack;

        public static MvFire Of(char from, int id, int shots, double gap, int period, int first = 0)
        {
            return new MvFire { From = from, Id = id, Shots = shots, Gap = gap, Periods = new[] { period }, First = first };
        }

        public MvFire At(params float[] spots) { Spots = spots; return this; }
        public MvFire Cyc(params float[] spots) { Spots = spots; Cycle = true; return this; }
        public MvFire Round(int n, double r, double start, double spin, bool mirror = false) { Ring = n; R = r; Start = start; Spin = spin; Mirror = mirror; return this; }
        public MvFire Cols(double speed, int spawn, float y0, float y1, params float[] xs) { Speed = speed; Spawn = spawn; Y0 = y0; Y1 = y1; Columns = xs; return this; }
        public MvFire Ang(double a, params double[] turns) { Angle = a; Turns = turns.Length > 0 ? turns : null; return this; }
        public MvFire Bearing(double rel) { Rel = rel; return this; }
        public MvFire Aimed() { Aim = true; return this; }
        public MvFire Random() { Rand = true; return this; }
        public MvFire RandomIn(double lo, double hi) { RandLo = lo; RandHi = hi; return this; }
        public MvFire Jitter(double degrees) { JitterDeg = degrees; return this; }
        public MvFire Twin(params double[] offsets) { Twins = offsets; return this; }
        public MvFire Arcs(int n) { ArcCount = n; return this; }
        public MvFire Pick(params float[] spots) { Spots = spots; PickOne = true; return this; }
        public MvFire Every(params int[] periods) { Periods = periods; return this; }
        public MvFire Till(int ms) { Until = ms; return this; }
        public MvFire Comes(int ms) { Arrive = ms; return this; }
        public MvFire Window(int on, int repeat) { On = on; Repeat = repeat; return this; }
        public MvFire Bursts(int n, int gapMs) { Burst = n; BurstGap = gapMs; return this; }
        public MvFire WallOf(double spacing, int rows = 1, int hole = 0) { Wall = spacing; WallRows = rows; WallHole = hole; return this; }
        public MvFire Gate(double degrees) { GateDeg = degrees; return this; }
        public MvFire Scatter(double lo, double hi, double lateral) { ScatterLo = lo; ScatterHi = hi; ScatterLat = lateral; return this; }
        public MvFire FromSpot(float x, float y) { Origin = new[] { x, y }; return this; }
        public MvFire Jump(int step, int seed) { JumpStep = step; Seed = seed; return this; }
        public MvFire Block(params float[] offsets) { Blocks = offsets; return this; }
        public MvFire Pinwheel(double r, bool back = false) { PinR = r; PinBack = back; return this; }
    }

    internal class MvPlan : MvPhase
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        public MvPath Lead, Lamp;
        public double LampSpeed = 3;
        public readonly List<MvFire> Fires = new List<MvFire>();

        private sealed class Run
        {
            public MvFire F;
            public List<Entity> E = new List<Entity>();
            public int Left, Count, SpawnLeft;
            public double Turned, Shift;
            public Random Rng;
        }

        private List<Run> runs;
        private List<Run> arrivals;
        private readonly HashSet<List<Entity>> fresh = new HashSet<List<Entity>>();

        public MvPlan(string title, bool lantern, MvPath lead, MvPath lamp, params MvFire[] fires)
        {
            Title = title;
            Lantern = lantern;
            Lead = lead;
            Lamp = lamp;
            Fires.AddRange(fires);
        }

        public MvPlan With(IEnumerable<MvFire> more)
        {
            Fires.AddRange(more);
            return this;
        }

        public override void Start(RealmTime time)
        {
            runs = new List<Run>();
            arrivals = new List<Run>();
            var shared = new Dictionary<string, List<Entity>>();
            foreach (var f in Fires)
            {
#pragma warning disable S2245
                var r = new Run { F = f, Rng = new Random(f.Seed) };
#pragma warning restore S2245
                if (f.From != ' ' && f.Columns == null)
                {
                    string key = f.From + ":" + (f.Spots != null ? string.Join(",", f.Spots) : f.Ring + "," + f.R + "," + f.Start + "," + f.Spin + "," + f.Mirror);
                    List<Entity> list;
                    if (!shared.TryGetValue(key, out list))
                    {
                        shared[key] = list = f.Arrive > 0 ? new List<Entity>() : Make(f);
                        if (f.Arrive > 0) arrivals.Add(new Run { F = f, E = list });
                    }
                    r.E = list;
                }
                runs.Add(r);
            }
        }

        private List<Entity> Make(MvFire f)
        {
            var list = new List<Entity>();
            string id = "MV Pattern Helper " + f.From;
            if (f.Spots != null)
                for (int i = 0; i + 1 < f.Spots.Length; i += 2) list.Add(Helper(id, CX + f.Spots[i], CY + f.Spots[i + 1]));
            else
                for (int i = 0; i < f.Ring * Per(f); i++) { var p = RingSpot(f, i, 0, 0); list.Add(Helper(id, CX + p.X, CY + p.Y)); }
            list.RemoveAll(e => e == null);
            return list;
        }

        private static Position RingAt(MvFire f, int i, double s, double shift)
        {
            if (!f.Mirror) return MvPaths.Off(f.R, f.Start + shift + 360.0 * i / f.Ring + f.Spin * s);
            int pairs = Math.Max(1, (f.Ring + 1) / 2);
            double sign = i % 2 == 1 ? -1 : 1;
            return MvPaths.Off(f.R, f.Start + shift + 360.0 * (i / 2) / pairs + sign * f.Spin * s);
        }

        private static int Per(MvFire f)
        {
            return f.Blocks == null ? 1 : f.Blocks.Length / 2;
        }

        private static Position RingSpot(MvFire f, int i, double s, double shift)
        {
            int per = Per(f);
            var p = RingAt(f, i / per, s, shift);
            if (per > 1) { p.X += f.Blocks[2 * (i % per)]; p.Y += f.Blocks[2 * (i % per) + 1]; }
            return p;
        }

        public override void Tick(RealmTime time)
        {
            double s = T / 1000.0;
            if (Lead != null && C.Dancer != null) { var p = Lead(s); Follow(C.Dancer, new Position { X = CX + p.X, Y = CY + p.Y }, Ms); }
            if (Lamp != null && C.Lantern != null) { var p = Lamp(s); Mv.Walk(C.Lantern, CX + p.X, CY + p.Y, LampSpeed, Ms); }
            fresh.Clear();
            for (int i = arrivals.Count - 1; i >= 0; i--)
                if (T >= arrivals[i].F.Arrive) { arrivals[i].E.AddRange(Make(arrivals[i].F)); fresh.Add(arrivals[i].E); arrivals.RemoveAt(i); }
            foreach (var r in runs)
            {
                var f = r.F;
                if (f.Ring > 0)
                    for (int i = 0; i < r.E.Count; i++) { var p = RingSpot(f, i, s, r.Shift); Mv.Place(r.E[i], new Position { X = CX + p.X, Y = CY + p.Y }); }
                if (f.Columns != null) Columns(r);
                if (T < f.First || T > f.Until) continue;
                r.Left -= Ms;
                if (fresh.Contains(r.E)) continue;
                for (int n = 0; r.Left <= 0 && n < 5; n++)
                {
                    r.Left += f.Periods[r.Count % f.Periods.Length];
                    if (f.Repeat <= 0 || (T - f.First) % f.Repeat < f.On) Volley(r, time);
                    else r.Count++;
                }
            }
        }

        private void Columns(Run r)
        {
            var f = r.F;
            if (T >= f.First && T <= f.Until && (r.SpawnLeft -= Ms) <= 0)
            {
                r.SpawnLeft += f.Spawn;
                foreach (var x in f.Columns)
                {
                    var h = Helper("MV Pattern Helper " + f.From, CX + x, CY + f.Y0);
                    if (h != null) r.E.Add(h);
                }
            }
            for (int i = r.E.Count - 1; i >= 0; i--)
            {
                var h = r.E[i];
                if (h.Owner == null || Mv.Walk(h, h.X, CY + f.Y1, f.Speed, Ms)) { Mv.Remove(h); r.E.RemoveAt(i); }
            }
        }

        private void Volley(Run r, RealmTime time)
        {
            var f = r.F;
            if (f.JumpStep > 0 && f.Ring > 0)
            {
                r.Shift = f.JumpStep * r.Rng.Next(360 / f.JumpStep);
                for (int i = 0; i < r.E.Count; i++) { var p = RingSpot(f, i, T / 1000.0, r.Shift); Mv.Place(r.E[i], new Position { X = CX + p.X, Y = CY + p.Y }); }
            }
            List<Entity> from;
            if (f.From == ' ') from = new List<Entity> { C.Dancer };
            else if (f.Cycle) from = r.E.Count == 0 ? new List<Entity>() : new List<Entity> { r.E[r.Count % r.E.Count] };
            else if (f.PickOne) from = r.E.Count == 0 ? new List<Entity>() : new List<Entity> { r.E[Interregnum.Rand.Next(r.E.Count)] };
            else from = r.E.ToList();
            double turned = r.Turned;
            foreach (var e in from)
            {
                if (e == null || e.Owner == null) continue;
                Position? at = f.Origin == null ? (Position?)null : new Position { X = CX + f.Origin[0], Y = CY + f.Origin[1] };
                for (int b = 0; b < f.Burst; b++)
                {
                    var shooter = e;
                    Action fire = () =>
                    {
                        if (shooter.Owner == null) return;
                        if (f.Aim) { Mv.Aimed(shooter, C.Now, f.Id, f.Shots, f.Gap, 30); return; }
                        double a = f.Rand ? Mv.Random(0, 360)
                            : f.RandHi.CompareTo(f.RandLo) != 0 ? Mv.Random(f.RandLo, f.RandHi)
                            : !double.IsNaN(f.Rel) ? Math.Atan2(shooter.Y - CY, shooter.X - CX) * 180 / Math.PI + f.Rel
                            : f.Angle + turned;
                        if (f.JitterDeg > 0) a += Mv.Random(-f.JitterDeg, f.JitterDeg);
                        if (f.GateDeg > 0 && !Mv.PlayerWithin(C.W, shooter.X, shooter.Y, a, f.GateDeg)) return;
                        if (f.PinR > 0) Pinwheel(shooter, C.Now, f.Id, f.PinR, f.PinBack, a);
                        else if (f.ScatterHi > 0) Scatter(shooter, f, a);
                        else if (f.Wall > 0) WallOf(shooter, f, a, at);
                        else
                            for (int arc = 0; arc < f.ArcCount; arc++)
                            {
                                double aa = a + 360.0 * arc / f.ArcCount;
                                Mv.Volley(shooter, C.Now, f.Id, f.Shots, f.Gap, aa, at);
                                if (f.Twins != null) foreach (var o in f.Twins) Mv.Volley(shooter, C.Now, f.Id, f.Shots, f.Gap, aa + o, at);
                            }
                    };
                    if (b == 0) fire();
                    else C.After(b * f.BurstGap, fire);
                }
            }
            if (f.Turns != null) r.Turned += f.Turns[r.Count % f.Turns.Length];
            r.Count++;
        }

        private void WallOf(Entity e, MvFire f, double degrees, Position? origin)
        {
            double a = degrees * Math.PI / 180, ux = -Math.Sin(a), uy = Math.Cos(a), dx = Math.Cos(a), dy = Math.Sin(a);
            float ex = origin?.X ?? e.X, ey = origin?.Y ?? e.Y;
            double along = (CX - ex) * ux + (CY - ey) * uy;
            int hole = f.WallHole > 0 && f.WallHole < f.Shots ? Interregnum.Rand.Next(f.Shots - f.WallHole + 1) : -1;
            for (int row = 0; row < f.WallRows; row++)
                for (int i = 0; i < f.Shots; i++)
                {
                    if (hole >= 0 && i >= hole && i < hole + f.WallHole) continue;
                    double k = along + (i - (f.Shots - 1) / 2.0) * f.Wall;
                    Mv.Volley(e, C.Now, f.Id, 1, 0, degrees, new Position { X = (float)(ex + ux * k - dx * row), Y = (float)(ey + uy * k - dy * row) });
                }
        }

        public static void Pinwheel(Entity e, RealmTime time, int id, double r, bool back, double turn = 0)
        {
            for (int k = 0; k < 4; k++)
            {
                double a = turn + 90 * k;
                Mv.Volley(e, time, id, 1, 0, a, Mv.Around(CX, CY, r, a + (back ? -90 : 90)));
            }
        }

        private void Scatter(Entity e, MvFire f, double degrees)
        {
            double b = Math.Atan2(e.Y - CY, e.X - CX), bx = Math.Cos(b), by = Math.Sin(b);
            for (int i = 0; i < f.Shots; i++)
            {
                double d = f.ScatterLo + Interregnum.Rand.Next((int)(f.ScatterHi - f.ScatterLo) + 1);
                int side = Interregnum.Rand.Next(-(int)f.ScatterLat, (int)f.ScatterLat + 1);
                Mv.Volley(e, C.Now, f.Id, 1, 0, degrees, new Position { X = (float)(CX - bx * d - by * side), Y = (float)(CY - by * d + bx * side) });
            }
        }
    }

    internal sealed class KaguyaLightWithinTheStorm : MvPlan
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        private Mv.Every bolts;
        private Entity ringA;
        private int nextA;
        private readonly List<bool> bag = new List<bool>();

        private static readonly int[] TimesA = { 13000, 14000, 23300, 24300, 35300, 36100, 36900 };

        public KaguyaLightWithinTheStorm() : base("Light within the Storm", true, MvPaths.Loop(2.2, -2.2f, -1.2f, 2.2f, -1.2f, 0, 2.5f), MvPaths.Circle(5.3, 90, -5.4),
            MvFire.Of('4', 8, 2, 50, 3200).Round(4, 12, 90, 28.8).Bearing(155).Jitter(20).Till(9700),
            MvFire.Of('4', 8, 3, 50, 2800, 12600).Every(2800, 2800, 2800, 2600, 2400, 2400, 2400, 2400, 2200, 2000, 2000).Round(4, 12, 90, 28.8).Bearing(130).Jitter(20),
            MvFire.Of('D', 9, 1, 0, 200).At(0, 0).Pinwheel(9),
            MvFire.Of('D', 10, 1, 0, 200).At(0, 0).Pinwheel(10, true),
            MvFire.Of('D', 11, 1, 0, 200).At(0, 0).Pinwheel(11),
            MvFire.Of('D', 2, 60, 6, 13700, 200).At(0, 0).Random(),
            MvFire.Of(' ', 29, 1, 0, 4000, 2200).Ang(270),
            MvFire.Of('B', 11, 12, 30, 12000, 15300).At(-2.2f, -1.2f).Bursts(2, 800).Random().Till(15400),
            MvFire.Of('B', 11, 12, 30, 12000, 27300).At(-2.2f, -1.2f).Bursts(3, 800).Random(),
            MvFire.Of('C', 2, 12, 30, 12000, 19300).At(2.2f, -1.2f).Bursts(2, 800).Random().Till(19400),
            MvFire.Of('C', 2, 12, 30, 12000, 31300).At(2.2f, -1.2f).Bursts(3, 800).Random())
        {
            AllAuras = true;
        }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            bolts = new Mv.Every(4000, 2200);
            bag.Clear();
            ringA = Helper("MV Pattern Helper A", CX, CY + 2.5f);
            nextA = 0;
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            for (int n = bolts.Due(Ms); n > 0; n--) Bolt();
            for (; nextA < TimesA.Length && T >= TimesA[nextA]; nextA++)
                Mv.Volley(ringA, time, 39, nextA % 2 == 0 ? 14 : 12, 30, Mv.Random(0, 360));
        }

        private void Bolt()
        {
            if (bag.Count == 0) bag.AddRange(Enumerable.Range(0, 10).Select(i => i < 3));
            int pick = Interregnum.Rand.Next(bag.Count);
            bool cross = bag[pick];
            bag.RemoveAt(pick);
            Position at = Interregnum.Rand.Next(5) == 0 ? Mv.Around(CX, CY, 4.7, Mv.Random(0, 360))
                : new Position { X = CX + (float)Mv.Random(-0.4, 0.4), Y = CY + (float)Mv.Random(-0.4, 0.4) };
            var mark = Helper("MV Pattern Helper 1", at.X, at.Y);
            if (mark != null) C.After(2200, () => Mv.Remove(mark));
            int steps = cross ? 4 : 3, lead = cross ? 400 : 800;
            for (int k = 0; k <= steps; k++)
            {
                double r = 4.3 * (steps - k);
                int wait = lead + 400 * k;
                if (r <= 0) { C.After(wait, () => Strike(cross, at.X, at.Y)); break; }
                for (int arm = 0; arm < 4; arm++)
                {
                    var p = Mv.Around(at.X, at.Y, r, (cross ? 45 : 0) + 90 * arm);
                    C.After(wait, () => Strike(cross, p.X, p.Y));
                }
            }
        }

        private void Strike(bool cross, float x, float y)
        {
            var h = Helper(cross ? "MV Pattern Helper 3" : "MV Pattern Helper 2", x, y);
            if (h == null) return;
            int tele = cross ? 20 : 32, strike = cross ? 41 : 31;
            double angle = cross ? 180 : -135;
            Mv.Volley(h, C.Now, tele, 4, 90, angle);
            for (int j = 0; j < 4; j++) C.After(600 + 200 * j, () => { if (h.Owner != null) Mv.Volley(h, C.Now, strike, 4, 90, angle); });
            C.After(1400, () => Mv.Remove(h));
        }
    }

    internal sealed class KaguyaChorus : MvPlan
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;

        private sealed class Drum
        {
            public Entity H;
            public double Bearing;
            public Mv.Every Near, Mid, Odd, Even, Bolt;
        }

        private readonly List<Drum> drums = new List<Drum>();
        private readonly List<Entity> rings = new List<Entity>();
        private Mv.Every sets, beats;
        private int beatNo;
        private double setAngle, ringStart;
        private bool ringsBorn;

        public KaguyaChorus() : base("Chorus of Thundering Drums", true, MvPaths.Circle(0.49, 0, -45.9), MvPaths.Circle(3.6, -74, 29.1),
            MvFire.Of(' ', 30, 4, 90, 2000, 1600).Random().Twin(-10),
            MvFire.Of('D', 2, 60, 6, 13700, 200).At(0, 0).Random())
        {
        }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            drums.Clear();
            rings.Clear();
            beatNo = 0;
            ringsBorn = false;
            sets = new Mv.Every(15100, 60);
            beats = new Mv.Every(1600, 9300);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            foreach (var d in drums) Fire(d);
            for (int n = sets.Due(Ms); n > 0; n--) NewSet(sets.Count - n);
            if (!ringsBorn && T >= 7450)
            {
                ringsBorn = true;
                for (int i = 0; i < 3; i++)
                {
                    var p = Mv.Around(CX, CY, 8, ringStart + 120 * i);
                    var h = Helper("MV Pattern Helper B", p.X, p.Y);
                    if (h != null) rings.Add(h);
                }
            }
            for (int i = 0; i < rings.Count; i++) Mv.Place(rings[i], Mv.Around(CX, CY, 8, ringStart + 120 * i + 19.3 * (T - 7450) / 1000.0));
            for (int n = beats.Due(Ms); n > 0; n--) Beat();
        }

        private void NewSet(int v)
        {
            foreach (var d in drums) Mv.Remove(d.H);
            drums.Clear();
            setAngle = v == 1 ? setAngle + 60 : 20 * Interregnum.Rand.Next(6);
            if (v == 0) ringStart = setAngle;
            for (int i = 0; i < 3; i++)
            {
                double b = setAngle + 120 * i;
                var p = Mv.Around(CX, CY, 10, b);
                var h = Helper("MV Pattern Helper A", p.X, p.Y);
                if (h == null) continue;
                var d = new Drum
                {
                    H = h, Bearing = b, Near = new Mv.Every(600, 3000), Mid = new Mv.Every(600, 3200), Odd = new Mv.Every(800, 3000),
                    Even = new Mv.Every(800, 3400), Bolt = new Mv.Every(2000, 200)
                };
                drums.Add(d);
                int[] waits = { 60, 830, 1640, 2440 };
                for (int j = 0; j < waits.Length; j++)
                {
                    int k1 = j % 2 == 0 ? 1 : 4;
                    C.After(waits[j], () => { Shot(d, 31, k1); Shot(d, 31, k1 + 6); });
                }
            }
        }

        private void Fire(Drum d)
        {
            for (int n = d.Near.Due(Ms); n > 0; n--) Shot(d, 28, 1);
            for (int n = d.Mid.Due(Ms); n > 0; n--) Shot(d, 29, 2);
            for (int n = d.Odd.Due(Ms); n > 0; n--) for (int k = 3; k <= 9; k += 2) Shot(d, 30, k);
            for (int n = d.Even.Due(Ms); n > 0; n--) for (int k = 4; k <= 10; k += 2) Shot(d, 30, k);
            for (int n = d.Bolt.Due(Ms); n > 0; n--)
            {
                bool pair = (d.Bolt.Count - n) % 2 == 1;
                double a = d.Bearing + 180;
                if (pair) Mv.Volley(d.H, C.Now, 37, 2, 30, a - 15 + Mv.Random(-8, 8));
                else Mv.Volley(d.H, C.Now, 37, 1, 0, a + Mv.Random(-30, 30));
            }
        }

        private void Shot(Drum d, int id, int k)
        {
            if (d.H.Owner == null) return;
            Mv.Volley(d.H, C.Now, id, 1, 0, d.Bearing - 150, Mv.Around(CX, CY, 10 + 1.5 * k, d.Bearing));
        }

        private void Beat()
        {
            var live = rings.Where(h => h.Owner != null).ToList();
            if (live.Count == 0) return;
            var fire = new List<Entity> { live[beatNo++ % live.Count] };
            if (Interregnum.Rand.Next(2) == 0) fire.Add(live[Interregnum.Rand.Next(live.Count)]);
            foreach (var h in fire.Distinct())
                Mv.Volley(h, C.Now, 10, 18, 20, Math.Atan2(h.Y - CY, h.X - CX) * 180 / Math.PI + Mv.Random(6, 11));
        }
    }

    internal sealed class KaguyaUnfalteringDrums : MvPlan
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        private static readonly float[] Block = { -0.3f, -0.3f, -0.3f, 0.3f, 0.3f, -0.3f, 0.3f, 0.3f };
        private Mv.Every drums;

        public KaguyaUnfalteringDrums() : base("Unfaltering Drums", false, MvPaths.Circle(0.78, 0, -71.5), null,
            MvFire.Of('1', 38, 2, 30, 1000).Every(1000, 600, 400).Round(3, 7.5, 30, 45.8).Bearing(-15).Till(2100),
            MvFire.Of('1', 7, 2, 16, 600, 1000).Round(3, 7.5, 30, 45.8).Bearing(-8).Till(1300),
            MvFire.Of('1', 7, 4, 16, 600, 1600).Round(3, 7.5, 30, 45.8).Bearing(-24).Till(1900),
            MvFire.Of('1', 7, 6, 16, 600, 2200).Round(3, 7.5, 30, 45.8).Bearing(-40).Till(2500),
            MvFire.Of('1', 7, 8, 16, 600, 2800).Round(3, 7.5, 30, 45.8).Bearing(-56),
            MvFire.Of('1', 6, 1, 0, 1600, 1600).Round(3, 7.5, 30, 45.8).Bearing(180).Till(1900),
            MvFire.Of('1', 6, 2, 20, 1600, 3200).Round(3, 7.5, 30, 45.8).Bearing(170).Till(3500),
            MvFire.Of('1', 6, 9, 15, 3200, 3800).Round(3, 7.5, 30, 45.8).Bearing(-123),
            MvFire.Of('1', 6, 9, 15, 3200, 3800).Round(3, 7.5, 30, 45.8).Bearing(-3),
            MvFire.Of('1', 6, 2, 20, 3200, 3800).Round(3, 7.5, 30, 45.8).Bearing(167),
            MvFire.Of('1', 6, 9, 15, 3200, 5400).Round(3, 7.5, 30, 45.8).Bearing(-116),
            MvFire.Of('1', 6, 9, 15, 3200, 5400).Round(3, 7.5, 30, 45.8).Bearing(4),
            MvFire.Of('1', 6, 2, 20, 3200, 5400).Round(3, 7.5, 30, 45.8).Bearing(174),
            MvFire.Of(' ', 0, 4, 90, 1620, 370).Random().Twin(-20))
        {
        }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            drums = new Mv.Every(2650, 8000);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            for (int n = drums.Due(Ms); n > 0; n--)
            {
                double b = 15 + 30 * Interregnum.Rand.Next(12);
                foreach (var a in new[] { b, b + 180 }) Drum(Mv.Around(CX, CY, 6.5, a));
            }
        }

        private void Drum(Position at)
        {
            var mark = Helper("MV Telegraph 2", at.X, at.Y);
            if (mark != null) C.After(1850, () => Mv.Remove(mark));
            C.After(200, () =>
            {
                var a = Helper("MV Pattern Helper A", at.X, at.Y);
                if (a == null) return;
                C.After(1, () => { for (int k = 0; k < 4; k++) Mv.Volley(a, C.Now, 40, 1, 0, 90 * k, Mv.Around(at.X, at.Y, 1.2, 90 * k)); });
                C.After(200, () => Mv.Remove(a));
            });
            C.After(1920, () =>
            {
                for (int i = 0; i + 1 < Block.Length; i += 2)
                {
                    var h = Helper("MV Pattern Helper B", at.X + Block[i], at.Y + Block[i + 1]);
                    if (h == null) continue;
                    C.After(1, () => Mv.Volley(h, C.Now, 2, 4, 90, 180));
                    C.After(200, () => Mv.Volley(h, C.Now, 2, 4, 90, 180));
                    C.After(300, () => Mv.Remove(h));
                }
            });
        }
    }

    internal sealed class KaguyaLightningRod : MvPlan
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        private readonly List<Entity> ring1 = new List<Entity>(), ring2 = new List<Entity>();
        private Mv.Every shots1, shots2;
        private int nextRod;
        private KaguyaHelperSet set;

        public KaguyaLightningRod() : base("Lightning Rod", false, MvPaths.Still(), null,
            MvFire.Of('4', 0, 1, 0, 200, 30).At(0, 0).Pinwheel(11),
            MvFire.Of('3', 4, 1, 0, 200, 1030).At(0, 0).Pinwheel(10, true),
            MvFire.Of('2', 13, 1, 0, 200, 2040).At(0, 0).Pinwheel(9),
            MvFire.Of(' ', 8, 1, 0, 200, 3250).Pinwheel(8, true),
            MvFire.Of(' ', 4, 3, 120, 1810, 3250).Every(1810, 1410).Ang(270, 60, -30))
        {
        }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            ring1.Clear();
            ring2.Clear();
            for (int i = 0; i < 3; i++)
            {
                var p = Mv.Around(CX, CY, 7.4, 120 * i);
                var h = Helper("MV Pattern Helper 1", p.X, p.Y);
                if (h != null) ring1.Add(h);
            }
            shots1 = new Mv.Every(1810, 4860);
            shots2 = new Mv.Every(3600, 6670);
            nextRod = 6870;
            set = new KaguyaHelperSet(C, Helper);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (ring2.Count == 0 && T >= 1640)
                foreach (var b in new[] { -80, 160, 40 })
                {
                    var p = Mv.Around(CX, CY, 7.7, b);
                    var h = Helper("MV Pattern Helper 1", p.X, p.Y);
                    if (h != null) ring2.Add(h);
                }
            for (int i = 0; i < ring1.Count; i++) Mv.Place(ring1[i], Mv.Around(CX, CY, 7.4, 120 * i - 27.6 * Math.Max(0, T - 4000) / 1000.0));
            for (int i = 0; i < ring2.Count; i++) Mv.Place(ring2[i], Mv.Around(CX, CY, 7.7, -80 + 120 * i + 27.6 * Math.Max(0, T - 6000) / 1000.0));
            for (int n = shots1.Due(Ms); n > 0; n--)
                foreach (var h in ring1) if (h.Owner != null) Mv.Volley(h, time, 13, 1, 0, Bearing(h) + 180);
            for (int n = shots2.Due(Ms); n > 0; n--)
                foreach (var h in ring2)
                {
                    if (h.Owner == null) continue;
                    double b = Bearing(h);
                    foreach (var r in new[] { 7.5, 8.5, 9.5 }) Mv.Volley(h, time, 6, 2, 70, b + 145, Mv.Around(CX, CY, r, b));
                }
            if (set.Own && T >= nextRod && nextRod == 6870)
                foreach (var b in new[] { 0, 120, 240 }) { var p = Mv.Around(CX, CY, 12, b); Helper("MV Pattern Helper A", p.X, p.Y); }
            if (set.Own && T >= nextRod)
            {
                if (nextRod == 6870) foreach (var b in new[] { 0, 120, 240 }) Rod(b);
                else for (int k = Interregnum.Rand.Next(4) == 0 ? 2 : 1; k > 0; k--) Rod(Mv.Random(0, 360));
                nextRod = T + (int)Mv.Random(200, 3000);
            }
            set.Tick(time);
        }

        public override void End(RealmTime time)
        {
            C.W.HelperSet = "";
        }

        private static double Bearing(Entity h)
        {
            return Math.Atan2(h.Y - CY, h.X - CX) * 180 / Math.PI;
        }

        private void Rod(double b)
        {
            var at = Mv.Around(CX, CY, 12, b);
            var h = Helper("MV Pattern Helper B", at.X, at.Y);
            if (h == null) return;
            double bolt = b + 180 + 10 * Interregnum.Rand.Next(-3, 4);
            C.After(200, () => { if (h.Owner != null) Mv.Volley(h, C.Now, 3, 1, 0, bolt); });
            for (int k = 1; k <= 16; k++)
            {
                var p = Mv.Around(at.X, at.Y, 1.49 * k, bolt);
                C.After(200 + 400 * (k - 1), () => { if (h.Owner != null) Mv.Volley(h, C.Now, 4, 1, 0, b + 180, p); });
            }
            C.After(6300, () => Mv.Remove(h));
        }
    }

    internal sealed class KaguyaSonicProjection : MvPlan
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        private Mv.Every rings, hexes;
        private KaguyaHelperSet set;

        public KaguyaSonicProjection() : base("Sonic Projection", false, MvPaths.Circle(2.4, 0, -31), null,
            MvFire.Of('2', 12, 1, 0, 400, 400).At(-8, -10, -8, -8, -8, 7, -8, 9),
            MvFire.Of('3', 3, 1, 0, 400, 400).At(8, -9, 8, -7, 8, 8, 8, 10).Ang(180))
        {
        }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            rings = new Mv.Every(1410, 1220);
            hexes = new Mv.Every(3420, 2170);
            set = new KaguyaHelperSet(C, Helper);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            for (int n = rings.Due(Ms); n > 0; n--)
            {
                int kind = Interregnum.Rand.Next(3);
                if (kind == 0) Mv.Volley(C.Dancer, time, 6, 10, 36, Mv.Random(0, 360));
                else if (kind == 1) Mv.Volley(C.Dancer, time, 7, 9, 40, Mv.Random(0, 360));
                else Mv.Volley(C.Dancer, time, 5, 12, 30, Mv.Random(0, 360));
            }
            for (int n = hexes.Due(Ms); n > 0; n--)
            {
                double turn = 20 * Interregnum.Rand.Next(3);
                for (int i = 0; i < 6; i++) Hex(time, turn + 60 * i);
            }
            set.Tick(time);
            int vDue = vLines.Due(Ms), hDue = hLines.Due(Ms);
            if (set.Own && T >= WispsFrom) Wisps(vDue, hDue);
        }

        private const int WispsFrom = 8000;
        private readonly Mv.Every vLines = new Mv.Every(1800, WispsFrom), hLines = new Mv.Every(2000, WispsFrom);
        private readonly List<Entity> sweepX = new List<Entity>(), sweepY = new List<Entity>();

        internal static double Bounce(double u, double speed, double lo, double hi, int dir)
        {
            double span = hi - lo, s = (dir > 0 ? -lo : hi) + speed * u, p = s % (2 * span);
            double off = p <= span ? p : 2 * span - p;
            return dir > 0 ? lo + off : hi - off;
        }

        private void Wisps(int vDue, int hDue)
        {
            double u = (T - WispsFrom) / 1000.0;
            float wx = (float)Bounce(u, 3, -7.8, 7.8, -1), wy = (float)Bounce(u, 4, -10, 3.3, 1);
            if (sweepX.Count == 0)
            {
                foreach (var y in new[] { -10f, 10f }) { var h = Helper("MV Pattern Helper A", CX, CY + y); if (h != null) sweepX.Add(h); }
                foreach (var x in new[] { -8f, 8f }) { var h = Helper("MV Pattern Helper A", CX + x, CY); if (h != null) sweepY.Add(h); }
                foreach (var x in new[] { -8f, 8f })
                {
                    foreach (var y in new[] { -10f, 10f }) Helper("MV Pattern Helper B", CX + x, CY + y);
                    foreach (var y in new[] { -10f, -3.3f, 3.3f, 10f }) Helper("MV Pattern Helper C", CX + x, CY + y);
                }
            }
            foreach (var h in sweepX) Mv.Place(h, new Position { X = CX + wx, Y = h.Y });
            foreach (var h in sweepY) Mv.Place(h, new Position { X = h.X, Y = CY + wy });
            for (int n = vDue; n > 0; n--) WispLine(wx, true);
            for (int n = hDue; n > 0; n--) WispLine(wy, false);
        }

        private void WispLine(double at, bool northSouth)
        {
            double inner = northSouth ? 9 : 7, lo = northSouth ? -15 : -14.5, hi = northSouth ? 14 : 13;
            foreach (int side in new[] { -1, 1 })
            {
                var steps = new List<double>();
                for (double v = inner; v >= -inner - 0.01; v -= 2) steps.Add(side * v);
                Runner(steps, at, northSouth);
                steps = new List<double>();
                double edge = side < 0 ? -lo : hi, w = inner + 2;
                for (; w <= edge + 0.01; w += 2) steps.Add(side * w);
                if (edge - (w - 2) >= 1) steps.Add(side * edge);
                Runner(steps, at, northSouth);
            }
        }

        private void Runner(List<double> steps, double at, bool northSouth)
        {
            for (int k = 0; k < steps.Count; k++)
            {
                float x = CX + (float)(northSouth ? at : steps[k]), y = CY + (float)(northSouth ? steps[k] : at);
                if (k == 0) Strike(x, y);
                else C.After(200 * k, () => Strike(x, y));
            }
        }

        private void Strike(float x, float y)
        {
            var tele = Helper("MV Telegraph 2", x, y);
            if (tele == null) return;
            var host = C.Host;
            tele.Size = -1;
            C.After(200, () =>
            {
                if (tele.Owner != null)
                    C.W.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.CircleTelegraph, TargetId = tele.Id, PosA = new Position { X = 0.8f, Y = 0.55f } }, null);
            });
            C.After(1000, () =>
            {
                if (tele.Owner == null) return;
                tele.Size = 60;
                tele.UpdateCount++;
                tele.SetPresentationStyle("Lightning", C.Now);
                Interregnum.Aoe(host, new Position { X = x, Y = y }, 0.9f, 80, ConditionEffectIndex.Stunned, 1000, 0xFFFFFF, true);
            });
            C.After(1200, () => { if (tele.Owner != null) { tele.Size = 120; tele.UpdateCount++; } });
            C.After(3200, () => Mv.Remove(tele));
        }

        private void Hex(RealmTime time, double b)
        {
            var at = Mv.Around(CX, CY, 12, b);
            var h = Helper("MV Pattern Helper 1", at.X, at.Y);
            if (h == null) return;
            double a = b + 180;
            C.After(200, () =>
            {
                if (h.Owner == null) return;
                Mv.Volley(h, C.Now, 10, 1, 0, a, at);
                foreach (var side in new[] { -1, 1 })
                {
                    Mv.Volley(h, C.Now, 11, 1, 0, a, Mv.Around(at.X, at.Y, 0.6, b + 90 * side));
                    Mv.Volley(h, C.Now, 12, 1, 0, a, Mv.Around(at.X, at.Y, 1.2, b + 90 * side));
                }
            });
            C.After(600, () => Mv.Remove(h));
        }

        public override void End(RealmTime time)
        {
            C.W.HelperSet = "";
        }
    }

    internal sealed class KaguyaHelperSet
    {
        private static readonly string[] Kinds = { "own", "orbit", "marks" };
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        private readonly MvDanceContext c;
        private readonly Func<string, float, float, Entity> helper;
        private readonly List<Entity> orbit = new List<Entity>();
        private readonly Mv.Every volleys = new Mv.Every(2017, 6650), marks = new Mv.Every(2825, 9480);
        private readonly int kind;

        public KaguyaHelperSet(MvDanceContext c, Func<string, float, float, Entity> helper)
        {
            this.c = c;
            this.helper = helper;
            kind = Interregnum.Rand.Next(Kinds.Length);
            if (c.W.ForceHelperSets.Count > 0) kind = Math.Max(0, Array.IndexOf(Kinds, c.W.ForceHelperSets.Dequeue()));
            c.W.HelperSet = Kinds[kind];
        }

        public bool Own { get { return kind == 0; } }

        public void Tick(RealmTime time)
        {
            if (kind == 1) Orbit(time);
            else if (kind == 2) Marks(time);
        }

        private void Orbit(RealmTime time)
        {
            bool came = false;
            int due = volleys.Due(c.Ms);
            if (orbit.Count == 0 && c.PhaseT >= 6650)
            {
                for (int i = 0; i < 3; i++)
                {
                    var p = Mv.Around(CX, CY, 12, 120 * i);
                    var h = helper("MV Pattern Helper A", p.X, p.Y);
                    if (h != null) orbit.Add(h);
                }
                came = true;
            }
            if (orbit.Count == 0) return;
            for (int i = 0; i < orbit.Count; i++) Mv.Place(orbit[i], Mv.Around(CX, CY, 12, 120 * i + 28.65 * (c.PhaseT - 6650) / 1000.0));
            for (int n = due; n > 0; n--)
            {
                if (came) c.After(1, () => Lightnings(c.Now));
                else Lightnings(time);
            }
        }

        private void Lightnings(RealmTime time)
        {
            foreach (var h in orbit)
            {
                if (h.Owner == null) continue;
                double b = Math.Atan2(h.Y - CY, h.X - CX) * 180 / Math.PI;
                foreach (var id in new[] { 4, 5, 6, 7, 20 }) Mv.Volley(h, time, id, 1, 0, b + 155);
                foreach (var id in new[] { 8, 9, 10, 11, 17 }) Mv.Volley(h, time, id, 1, 0, b + 205);
            }
        }

        private void Marks(RealmTime time)
        {
            for (int n = marks.Due(c.Ms); n > 0; n--)
            {
                var at = Mv.Around(CX, CY, 6, 270 + 100 * (marks.Count - n));
                var h = helper("MV Pattern Helper A", at.X, at.Y);
                if (h == null) continue;
                h.SetPresentationStyle("KaguyaHelper", time);
                c.After(1420, () => { if (h.Owner != null) for (int k = 0; k < 5; k++) Mv.Volley(h, c.Now, 12, 2, 15, -15 + 72 * k); });
                c.After(1620, () => { if (h.Owner != null) Mv.Volley(h, c.Now, 13, 12, 30, 180); });
                c.After(2020, () => Mv.Remove(h));
            }
        }
    }

    internal class MikoPlan : MvPlan
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        private static readonly float[] CornerSpots = { -8, 10, 8, 10, -8, -10, 8, -10 };
        private static readonly int[] Telegraph = { 41, 14, 4, 4 }, Triple = { 21, 5, 1, 1 };
        private readonly int cornersFirst, bursts, burstGap;
        private readonly Entity[] corners = new Entity[4];
        private Mv.Every beat;
        private int last = -1;

        public MikoPlan(string title, bool lantern, MvPath lead, MvPath lamp, int cornersFirst, int bursts, int burstGap, params MvFire[] fires)
            : base(title, lantern, lead, lamp, fires)
        {
            this.cornersFirst = cornersFirst;
            this.bursts = bursts;
            this.burstGap = burstGap;
        }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            for (int i = 0; i < 4; i++) corners[i] = Helper("MV Pattern Helper " + "ABCD"[i], CX + CornerSpots[2 * i], CY + CornerSpots[2 * i + 1]);
            beat = new Mv.Every(2400, cornersFirst);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            for (int n = beat.Due(Ms); n > 0; n--) Corner(time);
        }

        private static double ToMiddle(Entity e)
        {
            return Math.Atan2(CY - e.Y, CX - e.X) * 180 / Math.PI;
        }

        private void Corner(RealmTime time)
        {
            int k = last < 0 ? Interregnum.Rand.Next(4) : Interregnum.Rand.Next(3);
            if (last >= 0 && k >= last) k++;
            last = k;
            var h = corners[k];
            if (h == null || h.Owner == null) return;
            Mv.Volley(h, time, Telegraph[k], 1, 0, ToMiddle(h));
            for (int b = 0; b < bursts; b++)
                C.After(1200 + b * burstGap, () =>
                {
                    if (h.Owner != null) Mv.Volley(h, C.Now, Triple[k], 3, 30, ToMiddle(h) + Mv.Random(-45, 45) - 30);
                });
        }
    }

    internal sealed class MikoFallingPetals : MvPlan
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        private static readonly int[] ScythePeriods = { 800, 800, 800, 1400 };
        private Position leg;
        private double heading;
        private int scytheLeft, scythes;
        private Mv.Every stars;

        public MikoFallingPetals(params MvFire[] fires) : base("Falling Petals", false, null, null, fires) { }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            leg = NextLeg();
            scytheLeft = 2200;
            stars = new Mv.Every(3800, 5000);
        }

        private static Position NextLeg()
        {
            return MvPaths.Off(Mv.Random(1.8, 3.6), Mv.Random(0, 360));
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            var d = C.Dancer;
            if (d == null || d.Owner == null) return;
            float lx = CX + leg.X, ly = CY + leg.Y;
            if (Math.Abs(lx - d.X) + Math.Abs(ly - d.Y) > 0.05) heading = Math.Atan2(ly - d.Y, lx - d.X) * 180 / Math.PI;
            if (Mv.Walk(d, lx, ly, 2.5, Ms)) leg = NextLeg();
            scytheLeft -= Ms;
            for (int n = 0; scytheLeft <= 0 && n < 5; n++)
            {
                Mv.Volley(d, time, 21, 5, 72, heading + 18 * (1 + scythes % 4));
                scytheLeft += ScythePeriods[scythes % 4];
                scythes++;
            }
            for (int n = stars.Due(Ms); n > 0; n--)
            {
                var spots = new Position[8];
                for (int k = 0; k < 8; k++)
                {
                    spots[k] = Mv.Around(d.X, d.Y, 2, 45 * k);
                    Mv.Volley(d, time, 19, 1, 0, 45 * k, spots[k]);
                }
                C.After(600, () =>
                {
                    for (int k = 0; k < 8; k++) Mv.Volley(d, C.Now, 20, 1, 0, 45 * k + 180, spots[k]);
                });
            }
        }
    }

    internal sealed class MikoFloralBurst : MvPlan
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        private const int StopAt = 23000;
        private static readonly double[] Across = { 0.22, 0.36, 0.58, 0.81, 1.03, 1.17 };
        private Mv.Every cycle;

        public MikoFloralBurst(params MvFire[] fires) : base("Floral Burst", false, MvPaths.Still(), null, fires) { }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            cycle = new Mv.Every(6400);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            for (int n = cycle.Due(Ms); n > 0 && T < StopAt; n--)
            {
                double fan = 30 * Interregnum.Rand.Next(3), wall = 30 * Interregnum.Rand.Next(3);
                Warn(time, fan);
                C.After(800, () => Warn(C.Now, fan));
                C.After(2000, () => Fan(fan));
                C.After(3600, () => Warn(C.Now, wall));
                C.After(5200, () => { if (T < StopAt) Wall(wall); });
            }
        }

        private void Warn(RealmTime time, double theta)
        {
            if (C.Dancer != null) Mv.Volley(C.Dancer, time, 18, 4, 90, theta);
        }

        private void Fan(double theta)
        {
            var d = C.Dancer;
            if (d == null || d.Owner == null) return;
            Mv.Volley(d, C.Now, 10, 4, 90, theta);
            for (int j = 1; j <= 3; j++)
            {
                Mv.Volley(d, C.Now, 10 - j, 4, 90, theta - 3 * j);
                Mv.Volley(d, C.Now, 10 - j, 4, 90, theta + 3 * j);
            }
        }

        private void Wall(double theta)
        {
            var d = C.Dancer;
            if (d == null || d.Owner == null) return;
            Mv.Volley(d, C.Now, 17, 4, 90, theta, new Position { X = CX, Y = CY });
            for (int arm = 0; arm < 4; arm++)
            {
                double a = theta + 90 * arm, r = a * Math.PI / 180, ux = -Math.Sin(r), uy = Math.Cos(r);
                for (int i = 0; i < Across.Length; i++)
                    for (int side = -1; side <= 1; side += 2)
                        Mv.Volley(d, C.Now, 16 - i, 1, 0, a, new Position { X = (float)(CX + ux * Across[i] * side), Y = (float)(CY + uy * Across[i] * side) });
            }
        }
    }

    internal sealed class MikoYouthfulSpring : MikoPlan
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        private static readonly int[] Sizes36 = { 4, 6, 8, 6 }, Sizes14 = { 5, 7, 7, 5 };
        private Entity marker, middle;
        private Mv.Every rings;

        public MikoYouthfulSpring(params MvFire[] fires) : base("Youthful Spring", false, MvPaths.Circle(4.9, -83, 31.6), null, 6800, 4, 200, fires) { }

        private double MarkerBearing()
        {
            return 135.6 - 8.6 * T / 1000.0;
        }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            var p = MvPaths.Off(5.0, MarkerBearing());
            marker = Helper("MV Pattern Helper 4", CX + p.X, CY + p.Y);
            middle = Helper("MV Pattern Helper 1", CX, CY);
            rings = new Mv.Every(600);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            double b = MarkerBearing();
            var p = MvPaths.Off(5.0, b);
            Mv.Place(marker, new Position { X = CX + p.X, Y = CY + p.Y });
            for (int k = rings.Due(Ms); k > 0; k--)
            {
                int v = rings.Count - k, n = v % 2 == 0 ? Sizes36[v / 2 % 4] : Sizes14[v / 2 % 4];
                if (middle != null) Mv.Volley(middle, time, v % 2 == 0 ? 36 : 14, n, 360.0 / n, b - 180.0 * (n - 1) / n);
            }
        }
    }

    internal sealed class GenjiCrashingWaves : MvPlan
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;

        private static readonly float[][] XSets =
        {
            new[] { -11.5f, 4, -10.5f, 5, -9.5f, -7, -7.5f, 3 },
            new[] { -11.5f, -2, -10.5f, 3, -9.5f, -6, -8.5f, 1 },
            new[] { -12.5f, 0, -11.5f, -4, -10.5f, 1, -9.5f, -2 },
            new[] { -11.5f, 5, -10.5f, 0, -8.5f, -2, -7.5f, -5 },
            new[] { -12.5f, -6, -11.5f, -3, -7.5f, 2, -7.5f, 5 },
            new[] { -11.5f, -1, -8.5f, -3, -8.5f, 4, -7.5f, 6 }
        };

        private static readonly float[][] YSets =
        {
            new[] { -3, -16.5f, -1, -11.5f, 2, -15.5f },
            new[] { -5, -15.5f, -2, -14.5f, 4, -11.5f },
            new[] { -4, -10.5f, -1, -16.5f, 0, -13.5f },
            new[] { -4, -15.5f, 0, -10.5f, 5, -12.5f },
            new[] { -1, -15.5f, 1, -13.5f, 3, -10.5f },
            new[] { -6, -11.5f, -4, -13.5f, 6, -12.5f }
        };

        private static readonly int[][] XHoles = { new[] { -2, 2 }, new[] { -2, 2 }, new[] { -7, -3 }, new[] { 3, 7 }, new[] { -7, -4, 4, 7 } };
        private static readonly int[][] YHoles =
        {
            new[] { -4, -2 }, new[] { -4, -2 }, new[] { -4, -2 }, new[] { -4, -2 },
            new[] { 2, 4 }, new[] { 2, 4 }, new[] { 2, 4 }, new[] { 2, 4 }, new[] { -4, -2, 2, 4 }
        };

        private sealed class Side
        {
            public string Id;
            public float X, Y;
            public bool OnX;
            public int Wall, Mate, Sign;
            public Entity E;
        }

        private readonly Side[] sides =
        {
            new Side { Id = "MV Pattern Helper 3", X = -7.5f, Y = 0, OnX = true, Wall = 1, Mate = 17, Sign = 1 },
            new Side { Id = "MV Pattern Helper 1", X = 7.5f, Y = 0, OnX = true, Wall = 2, Mate = 31, Sign = -1 },
            new Side { Id = "MV Pattern Helper 4", X = 0, Y = -10.5f, OnX = false, Wall = 1, Mate = 6, Sign = 1 },
            new Side { Id = "MV Pattern Helper 2", X = 0, Y = 10.5f, OnX = false, Wall = 2, Mate = 30, Sign = -1 }
        };

        private const int FirstSide = 2900, SideMs = 6800, StayMs = 1800, RingMs = 6800;
        private Side[] order;
        private int waves;
        private readonly Entity[] ring = new Entity[4];
        private readonly int[] burstAt = new int[4], slot = new int[4], slotAt = new int[4];
        private bool ringUp;

        public GenjiCrashingWaves() : base("Crashing Waves", false, null, null) { }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            foreach (var sd in sides) sd.E = Helper(sd.Id, CX + sd.X, CY + sd.Y);
            order = new Side[6];
            for (int k = 0; k < order.Length; k++) order[k] = sides[(k % 2) * 2 + Interregnum.Rand.Next(2)];
            for (int i = 0; i < 4; i++) slot[i] = 3;
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            Walk();
            for (int k = waves / 4; k < order.Length; k = waves / 4)
            {
                var sd = order[k];
                if (T < FirstSide + SideMs * k + (waves % 4) * (sd.OnX ? 1400 : 1200)) break;
                Wave(sd);
                waves++;
            }
            Ring();
        }

        private void Walk()
        {
            if (C.Dancer == null) return;
            int j = T < FirstSide + StayMs ? 0 : (T - FirstSide - StayMs) / SideMs + 1;
            if (j >= order.Length) return;
            var sd = order[j];
            float x = CX + sd.X, y = CY + sd.Y;
            double d = Math.Sqrt((x - C.Dancer.X) * (x - C.Dancer.X) + (y - C.Dancer.Y) * (y - C.Dancer.Y));
            int left = FirstSide + SideMs * j - T;
            double speed = left > 0 ? Math.Min(8, Math.Max(2.6, d * 1000 / left)) : 2.6;
            Mv.Walk(C.Dancer, x, y, speed, Ms);
        }

        private static bool InHole(int[] hole, int k)
        {
            for (int i = 0; i + 1 < hole.Length; i += 2) if (k >= hole[i] && k <= hole[i + 1]) return true;
            return false;
        }

        private void Wave(Side sd)
        {
            var h = sd.E;
            if (h == null || h.Owner == null) return;
            var hole = sd.OnX ? XHoles[Interregnum.Rand.Next(XHoles.Length)] : YHoles[Interregnum.Rand.Next(YHoles.Length)];
            int reach = sd.OnX ? 9 : 8;
            float near = sd.OnX ? 7.5f : 10.5f;
            double a = sd.OnX ? (sd.Sign > 0 ? 180 : 0) : (sd.Sign > 0 ? 270 : 90);
            for (int row = 0; row < 2; row++)
                for (int k = -reach; k <= reach; k++)
                {
                    if (InHole(hole, k)) continue;
                    float d = sd.Sign * (near + row);
                    var at = sd.OnX ? new Position { X = CX + d, Y = CY + k } : new Position { X = CX + k, Y = CY + d };
                    Mv.Volley(h, C.Now, sd.Wall, 1, 0, a, at);
                }
            var sets = sd.OnX ? XSets : YSets;
            var set = sets[Interregnum.Rand.Next(sets.Length)];
            for (int i = 0; i + 1 < set.Length; i += 2)
                Mv.Volley(h, C.Now, sd.Mate, 1, 0, a + 180, new Position { X = CX + sd.Sign * set[i], Y = CY + sd.Sign * set[i + 1] });
        }

        private void Ring()
        {
            if (T < RingMs) return;
            double s = (T - RingMs) / 1000.0;
            for (int i = 0; i < 4; i++)
            {
                if (!ringUp)
                {
                    var p = MvPaths.Off(12, 90 * i);
                    ring[i] = Helper("MV Pattern Helper A", CX + p.X, CY + p.Y);
                    burstAt[i] = RingMs + 400;
                    continue;
                }
                var e = ring[i];
                if (e == null || e.Owner == null) continue;
                var at = MvPaths.Off(11.5, 90 * i - 21.3 * s);
                Mv.Place(e, new Position { X = CX + at.X, Y = CY + at.Y });
                if (T >= burstAt[i])
                {
                    slot[i] = 0;
                    slotAt[i] = burstAt[i];
                    burstAt[i] += 2400 + 200 * Interregnum.Rand.Next(3);
                }
                while (slot[i] < 3 && T >= slotAt[i])
                {
                    double a = Math.Atan2(CY - e.Y, CX - e.X) * 180 / Math.PI;
                    if (!Mv.PlayerWithin(C.W, e.X, e.Y, a, 25)) { slot[i] = 3; break; }
                    Mv.Volley(e, C.Now, 1, 1, 0, a);
                    slot[i]++;
                    slotAt[i] += 400;
                }
            }
            ringUp = true;
        }
    }

    internal sealed class GenjiUnyieldingWater : MvPlan
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;

        private static readonly double[] Turns =
        {
            59.2, 14.5, 38.2, 67.2, 23.2, 50.6, 2.1, 27.9, 55.6, 14.6, 21.9, 50.8, 11.8, 50.5, 38.9, 1.6, 42.2, 14.5, 60.8, 33.8, 9.0, 50.6,
            36.9, 16.6, 55.1, 14.6, 40.5, 68.1, 23.2, 50.6, 71.7, 25.9, 54.3, 14.6, 18.4, 48.2, 10.4, 50.6, 35.6, 71.9, 41.9, 14.6, 59.9,
            35.2, 10.6, 50.6, 45.2, 21.2, 56.6, 14.6, 41.1, 68.0, 22.8, 50.6, 68.9, 23.5, 52.8, 14.6, 14.7, 45.5, 9.1, 50.6, 32.4, 70.4,
            42.0, 14.6, 59.7, 37.9
        };

        private static readonly float[] Six = { -6, -9, -6, 9, 0, -9.75f, 0, 9.75f, 6, -9, 6, 9 };

        private static readonly int[][] Triples =
        {
            new[] { -5, 0, 7 }, new[] { -5, -1, 3 }, new[] { -4, 2, 6 }, new[] { -6, -2, 4 },
            new[] { -1, 3, 6 }, new[] { -6, 0, 4 }, new[] { -4, 0, 6 }, new[] { -3, 1, 5 }
        };

        private Mv.Every spots, lines;
        private Entity lineA, lineB;

        public GenjiUnyieldingWater() : base("Unyielding Water on Stone", true,
            s => s < 3.2 ? MvPaths.Off(4.5 * s / 3.2, -90) : MvPaths.Off(4.5, -90 + 19.1 * (s - 3.2)),
            MvPaths.Circle(4.3, 90 - 19.1 * 3.2, 19.1),
            MvFire.Of(' ', 6, 4, 14.3, 600, 1800).Ang(Turns[0], Steps(Turns)).Arcs(5))
        {
        }

        private static double[] Steps(double[] a)
        {
            var t = new double[a.Length];
            for (int i = 0; i < a.Length; i++) t[i] = a[(i + 1) % a.Length] - a[i];
            return t;
        }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            spots = new Mv.Every(6600, 6600);
            lines = new Mv.Every(3800, 400);
            lineA = Helper("MV Pattern Helper A", CX - 8, CY);
            lineB = Helper("MV Pattern Helper B", CX, CY - 10);
            Spots(true);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            for (int n = spots.Due(Ms); n > 0; n--) Spots(true);
            for (int n = lines.Due(Ms); n > 0; n--) Lines(lines.Count - n);
        }

        private void Spots(bool warn)
        {
            var hs = new List<Entity>();
            for (int i = 0; i + 1 < Six.Length; i += 2)
            {
                var h = Helper("MV Pattern Helper 2", CX + Six[i], CY + Six[i + 1]);
                if (h != null) hs.Add(h);
            }
            if (warn) C.After(1, () => { foreach (var h in hs) Mv.Volley(h, C.Now, 35, 1, 0, 270); });
            C.After(1000, () => Splash(hs, 18, 90));
            for (int b = 0; b < 2; b++) C.After(1000 + 400 * b, () => Splash(hs, 19, -140));
            for (int b = 0; b < 3; b++) C.After(1000 + 400 * b, () => Splash(hs, 20, -100));
            C.After(2000, () => { foreach (var h in hs) Mv.Remove(h); });
        }

        private void Splash(List<Entity> hs, int id, double rel)
        {
            foreach (var h in hs)
            {
                if (h.Owner == null) continue;
                Mv.Volley(h, C.Now, id, 2, 180, Math.Atan2(h.Y - CY, h.X - CX) * 180 / Math.PI + rel);
            }
        }

        private void Lines(int k)
        {
            int side = Interregnum.Rand.Next(2) * 2 - 1;
            if (k == 0) Line(true, -1);
            else if (k == 1) Line(false, side);
            else if (k == 2) Line(true, side);
            else if (k == 3) { Line(true, -1); Line(true, 1); Line(false, side); }
            else for (int s = -1; s <= 1; s += 2) Line(k % 2 == 1, s);
        }

        private void Line(bool a, int side)
        {
            var h = a ? lineA : lineB;
            if (h == null) return;
            var tri = Triples[Interregnum.Rand.Next(Triples.Length)];
            double angle = a ? (side < 0 ? 0 : 180) : (side < 0 ? 90 : 270);
            int id = a ? 27 : 8, bursts = a ? 3 : 4;
            for (int b = 0; b < bursts; b++)
            {
                Action fire = () =>
                {
                    if (h.Owner == null) return;
                    foreach (var v in tri)
                        Mv.Volley(h, C.Now, id, 1, 0, angle, a ? new Position { X = CX + side * 8, Y = CY + v } : new Position { X = CX + v, Y = CY + side * 10 });
                };
                if (b == 0) fire();
                else C.After(400 * b, fire);
            }
        }
    }

    internal sealed class GenjiBurstingFountain : MvPlan
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        private static readonly float[] Corners = { -8, -10, -8, 10, 8, -10, 8, 10 };

        private sealed class Mover
        {
            public Entity E;
            public double Dx, Dy;
        }

        private readonly List<Mover> movers = new List<Mover>();
        private Mv.Every corners, trios, bolts;
        private Entity bolter;

        public GenjiBurstingFountain() : base("Bursting Fountain", false, MvPaths.Wander(2.8), null,
            MvFire.Of('2', 6, 6, 60, 4000).At(0, 0).RandomIn(-165, -105),
            MvFire.Of('2', 7, 5, 72, 3400, 800).At(0, 0).RandomIn(-165, -105),
            MvFire.Of('2', 9, 3, 120, 2200, 1600).At(0, 0).RandomIn(-165, -105),
            MvFire.Of('2', 8, 4, 90, 2800, 2400).At(0, 0).RandomIn(-165, -105))
        {
        }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            corners = new Mv.Every(1810);
            trios = new Mv.Every(3020);
            bolts = new Mv.Every(600, 6860);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            for (int n = corners.Due(Ms); n > 0; n--)
                for (int i = 0; i + 1 < Corners.Length; i += 2) Twirl(CX + Corners[i], CY + Corners[i + 1]);
            for (int n = trios.Due(Ms); n > 0; n--) Trio(trios.Count - n);
            double step = 3.5 * Ms / 1000.0;
            for (int i = movers.Count - 1; i >= 0; i--)
            {
                var m = movers[i];
                if (m.E.Owner == null) { movers.RemoveAt(i); continue; }
                Mv.Place(m.E, new Position { X = (float)(m.E.X + m.Dx * step), Y = (float)(m.E.Y + m.Dy * step) });
            }
            if (bolter == null && T >= 6400) bolter = Helper("MV Pattern Helper A", CX, CY - 10);
            for (int n = bolts.Due(Ms); n > 0; n--) Bolts();
        }

        private Entity Twirl(float x, float y)
        {
            var h = Helper("MV Pattern Helper 1", x, y);
            if (h == null) return null;
            h.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, PosA = new Position { X = 0.6f, Y = 6 }, TargetId = h.Id, Color = new ARGB(0xff00baff)
            }, null);
            C.After(200, () => { if (h.Owner != null) h.SetPresentationStyle("GenjiHelper", C.Now); });
            double turn = Interregnum.Rand.Next(2) == 0 ? 0 : Mv.Random(-40, 30);
            foreach (var at in new[] { 600, 2000 }) C.After(at, () => { if (h.Owner != null) Mv.Volley(h, C.Now, 37, 4, 90, turn); });
            C.After(3000, () => Mv.Remove(h));
            return h;
        }

        private void Trio(int k)
        {
            if (C.Dancer == null) return;
            for (int j = 0; j < 3; j++)
            {
                var h = Twirl(C.Dancer.X, C.Dancer.Y);
                if (h == null) continue;
                double a = (60 * (k % 2) + 120 * j) * Math.PI / 180;
                movers.Add(new Mover { E = h, Dx = Math.Cos(a), Dy = Math.Sin(a) });
            }
        }

        private void Bolts()
        {
            if (bolter == null || bolter.Owner == null) return;
            int x = Interregnum.Rand.Next(8);
            var h = bolter;
            Action pair = () =>
            {
                if (h.Owner == null) return;
                Mv.Volley(h, C.Now, 0, 1, 0, 90, new Position { X = CX + x, Y = CY - 10 });
                Mv.Volley(h, C.Now, 0, 1, 0, 90, new Position { X = CX + x - 7, Y = CY - 10 });
            };
            pair();
            C.After(200, pair);
        }
    }

    internal sealed class GenjiDownpour : MvPlan
    {
        private const float CY = MoonlightVillage.CentreY;
        private const double Out = 2.9, Edge = 9.8995 / 2.47;

        private static readonly string[] Holes = { "#######.#.#.#.#.#.#######.", ".######..###...###..######", "#########..###..#########." };

        private static readonly MvPath Diamond = MvPaths.Loop(2.47, 7, 0, 0, 7, -7, 0, 0, -7);
        private Mv.Every walls;

        public GenjiDownpour() : base("Downpour on the Barren Fields", true,
            s => s < Out ? new Position { X = (float)(7 * s / Out), Y = 0 } : Diamond(s - Out), MvPaths.Still(),
            MvFire.Of('B', 13, 1, 0, 6000, 2000).At(0, 5.5f).Ang(270),
            MvFire.Of('D', 3, 1, 0, 6000, 2000).At(0, -5.5f).Ang(90),
            MvFire.Of('B', 1, 16, 22.5, 6000, 3000).At(0, 7).Random(),
            MvFire.Of('D', 0, 16, 22.5, 6000, 3000).At(0, -7).Random(),
            MvFire.Of('A', 40, 1, 0, 6000, 5000).At(5.5f, 0).Ang(180),
            MvFire.Of('C', 3, 1, 0, 6000, 5000).At(-5.5f, 0).Ang(0),
            MvFire.Of('A', 3, 16, 22.5, 6000, 6000).At(7, 0).Random(),
            MvFire.Of('C', 0, 16, 22.5, 6000, 6000).At(-7, 0).Random(),
            MvFire.Of(' ', 8, 1, 0, 400, 3000).Ang(0))
        {
        }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            walls = new Mv.Every(4000, 16600);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            for (int n = walls.Due(Ms); n > 0; n--) Wall();
        }

        private void Wall()
        {
            var g = C.Dancer;
            if (g == null || g.Owner == null) return;
            int edge = (int)(Math.Max(0, T / 1000.0 - Out) / Edge) % 4;
            double a = edge % 2 == 0 ? 40 : 130, r = a * Math.PI / 180, nx = Math.Cos(r), ny = Math.Sin(r), ux = -ny, uy = nx;
            var holes = Holes[Interregnum.Rand.Next(Holes.Length)];
            for (int i = 0; i < holes.Length; i++)
            {
                if (holes[i] != '#') continue;
                double k = i - 12.5;
                for (int line = -1; line <= 1; line++)
                    for (int way = 0; way < 2; way++)
                    {
                        if (line == 1 && way == 1 || line == -1 && way == 0) continue;
                        var at = new Position { X = (float)(g.X + ux * k + nx * line), Y = (float)(g.Y + uy * k + ny * line) };
                        Mv.Volley(g, C.Now, 7, 1, 0, a + 180 * way, at);
                    }
            }
        }
    }

    internal sealed class GenjiTearsInTheRain : MvPlan
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        private static readonly float[] Rows = { -8.5f, 0, -8.5f, 1, -8.5f, 2, -8.5f, 3, -8.5f, 4, -8.5f, 5, -8.5f, 6 };

        private static readonly int[][] Drops =
        {
            new[] { -6, 29, 0, 28, 1, 27, 4, 28 },
            new[] { -4, 27, -3, 28, 1, 27, 6, 28 },
            new[] { -7, 27, -5, 28, 3, 29, 5, 28 },
            new[] { -2, 27, -1, 28, 3, 29, 6, 27 },
            new[] { -5, 27, -2, 28, 2, 29, 7, 29 }
        };

        private static readonly int[] Waves = { 14300, 17300, 20300, 25700, 28500, 31400, 34100, 37000, 39800 };

        private readonly List<Entity> rain = new List<Entity>();
        private readonly List<float> rainY = new List<float>();
        private Mv.Every beat;
        private Entity dropper;
        private int dropAt, wave;

        public GenjiTearsInTheRain() : base("Tears in the Rain", true, MvPaths.Loop(1, 0, -3.5f, 1.6f, -3.5f, -1.6f, -3.5f), MvPaths.Loop(2, 0, 3, -3.6f, 3, 3.6f, 3),
            MvFire.Of('3', 14, 1, 0, 800, 600).Every(800, 600).Pick(Rows).Ang(0),
            MvFire.Of('4', 5, 1, 0, 800, 600).Every(800, 1000).Pick(Rows).Ang(0),
            MvFire.Of(' ', 10, 8, 45, 2800, 24300).Random().Till(35500),
            MvFire.Of(' ', 10, 9, 40, 1400, 35700).Random(),
            MvFire.Of('D', 2, 60, 6, 13670, 200).At(0, 0).Random())
        {
        }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            for (float y = -12.5f; y <= -1.5f; y++) rainY.Add(y);
            for (float y = 7.5f; y <= 12.5f; y++) rainY.Add(y);
            foreach (var y in rainY) rain.Add(Helper("MV Pattern Helper 1", CX - 8.5f, CY + y));
            beat = new Mv.Every(400, 400);
            dropper = Helper("MV Pattern Helper 2", CX, CY - 10);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            for (int n = beat.Due(Ms); n > 0; n--) Rain();
            if (T >= dropAt)
            {
                Drop();
                dropAt += T < 22500 ? 1410 : T < 35600 ? 1200 : 1000;
            }
            if (wave < Waves.Length && T >= Waves[wave])
            {
                wave++;
                double gap = T < 25000 ? 17 : T < 36500 ? 16 : 15;
                if (C.Dancer != null) for (int arc = 0; arc < 5; arc++) Mv.Volley(C.Dancer, C.Now, 9, 4, gap, 12 + 72 * arc);
            }
        }

        private void Rain()
        {
            double u = ((T / 1000.0 - 1.6) % 6 + 6) % 6;
            float b = (float)Math.Max(-1.76, Math.Min(1.76, 1.875 - 1.25 * Math.Min(u, 6 - u)));
            for (int i = 0; i < rain.Count; i++)
            {
                var h = rain[i];
                if (h == null || h.Owner == null) continue;
                Mv.Place(h, new Position { X = CX - 8.5f, Y = CY + b + rainY[i] });
                Mv.Volley(h, C.Now, 28, 1, 0, 0);
            }
        }

        private void Drop()
        {
            if (dropper == null || dropper.Owner == null) return;
            var d = Drops[Interregnum.Rand.Next(Drops.Length)];
            for (int i = 0; i + 1 < d.Length; i += 2) Mv.Volley(dropper, C.Now, d[i + 1], 1, 0, 90, new Position { X = CX + d[i], Y = CY - 10 });
        }
    }

    internal sealed class MikoPetalsCarriedByTheWind : MvPlan
    {
        public const int Moderate = 12700, Intense = 25200, Climax = 37600;
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        private static readonly float[] Corners = { -8, -10, 8, -10, 8, 10, -8, 10 };

        private readonly Entity[] flowers = new Entity[4];
        private int next, spreadAt;

        public MikoPetalsCarriedByTheWind() : base("Petals carried by the Wind", true, MvPaths.Still(), MvPaths.Circle(5, 90, 15),
            MvFire.Of('3', 13, 12, 30, 1600, 800).At(0, 0).Random().Till(Climax),
            MvFire.Of('3', 13, 12, 30, 1000, Climax).At(0, 0).Random(),
            MvFire.Of('1', 27, 18, 20, 2000, 1200).At(Corners).Random().Till(Climax),
            MvFire.Of('1', 27, 18, 20, 1300, Climax).At(Corners).Random(),
            MvFire.Of('4', 4, 1, 0, 400).At(-8.5f, -11).Ang(90),
            MvFire.Of('4', 4, 1, 0, 400).At(8.5f, 11).Ang(270),
            MvFire.Of('4', 4, 1, 0, 400).At(8.5f, -11).Ang(180),
            MvFire.Of('4', 4, 1, 0, 400).At(-8.5f, 11).Ang(0),
            MvFire.Of(' ', 30, 3, 15, 1800, Moderate).Aimed().Till(Climax),
            MvFire.Of(' ', 30, 3, 15, 1200, Climax).Aimed(),
            MvFire.Of('D', 2, 60, 6, 13700, 200).At(0, 0).Random())
        {
            AllAuras = true;
        }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            for (int i = 0; i < 4; i++) flowers[i] = Helper("MV Pattern Helper 2", CX + Corners[2 * i], CY + Corners[2 * i + 1]);
            next = Interregnum.Rand.Next(4);
            spreadAt = Intense;
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            for (; T >= spreadAt; spreadAt += T < Climax ? 2400 : 1600)
            {
                var f = flowers[next];
                double inward = Math.Atan2(-Corners[2 * next + 1], -Corners[2 * next]) * 180 / Math.PI;
                if (f != null && f.Owner != null) Mv.Volley(f, time, 26, 16, 6, inward);
                next = (next + 1) % 4;
            }
        }
    }

    internal sealed class GenjiSurgingRapids : MvPlan
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        private static readonly int[] P2 = { 1200, 1000, 1200, 800, 1400, 800, 1200, 1200, 1600, 1000, 1000, 1400, 1200, 1200, 1000, 1400, 1800, 1200, 1800, 1400, 1200, 1000, 1600, 1000, 1200, 800, 800 };
        private static readonly int[] P15 = { 1600, 1400, 1600, 800, 1400, 1600, 1400, 1000, 800, 1600, 1600, 1200, 1200, 1400, 1000, 1800, 600, 1600, 600, 800, 1400, 1400, 1000, 1600, 1600 };
        private static readonly int[] P16 = { 1600, 1600, 800, 1000, 600, 1400, 1400, 1000, 1400, 800, 1000, 1600, 1000, 1600, 800, 1400, 1600, 1600, 1800, 1200, 1200, 1600, 1600, 800, 1000 };
        private static readonly int[] Pairs = { 200, 200, 200, 200, 200, 200, 200, 200, 1400 };
        private Entity streams;
        private Mv.Every beat;

        public GenjiSurgingRapids() : base("Surging Rapids", false, MvPaths.Circle(9.0, -73, -16.25), null,
            MvFire.Of('3', 2, 3, 120, 1200).At(0, 0).Random().Every(P2),
            MvFire.Of('1', 5, 3, 120, 200, 200).At(0, 0).Ang(287, 5).Every(Pairs),
            MvFire.Of('1', 30, 3, 120, 200, 200).At(0, 0).Ang(289, 5).Every(Pairs),
            MvFire.Of('3', 15, 4, 90, 1600, 400).At(0, 0).Random().Every(P15),
            MvFire.Of('3', 16, 3, 120, 1600, 800).At(0, 0).Random().Every(P16),
            MvFire.Of(' ', 2, 3, 20, 2000, 3850).Bearing(139).Arcs(3))
        {
        }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            streams = null;
            beat = new Mv.Every(600, 8080);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (streams == null && T >= 7850) streams = Helper("MV Pattern Helper A", CX, CY - 10) ?? C.Dancer;
            int due = beat.Due(Ms);
            if (streams == null) return;
            for (int n = due; n > 0; n--)
            {
                int k = Interregnum.Rand.Next(8);
                Stream(k);
                C.After(200, () => Stream(k));
            }
        }

        private void Stream(int k)
        {
            if (streams == null || streams.Owner == null) return;
            Mv.Volley(streams, C.Now, 0, 1, 0, 90, new Position { X = CX + k, Y = CY - 10 });
            Mv.Volley(streams, C.Now, 0, 1, 0, 90, new Position { X = CX + k - 7, Y = CY - 10 });
        }
    }

    internal sealed class GenjiTorrent : MvPlan
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        private static readonly float[] Scythes = { -7, -9, -7, -7.8f, -7, 7.8f, -7, 9, 7, -9, 7, -7.8f, 7, 7.8f, 7, 9 };
        private static readonly float[][] Stars =
        {
            new float[] { 2, 0, -6.8f, 1, 4.5f, 3.2f, 1, -4.5f, 3.2f, 1, -4.5f, -3.2f, 2, 4.5f, -3.2f, 1, 0, 6.8f },
            new float[] { 1, -3.5f, 6.2f, 1, -3.5f, -6.2f, 2, 4.5f, 0, 1, -4.5f, 0, 2, 3.5f, -6.2f, 2, 3.5f, 6.2f },
        };
        private Entity middle;
        private Mv.Every genji, bursts, stars;

        public GenjiTorrent() : base("Torrent of Memories", true, MvPaths.Still(), MvPaths.Loop(2.6, 4, 7, -4, 7, -4, -7, 4, -7),
            MvFire.Of('4', 9, 4, 90, 1200, 6100).At(Scythes).Ang(180).Till(7400).Comes(6100),
            MvFire.Of('4', 2, 4, 90, 800, 8100).At(Scythes).Ang(180).Comes(6100),
            MvFire.Of('3', 6, 1, 0, 3200, 8100).Round(4, 12, 0, 19.1).Bearing(-167).Comes(8100),
            MvFire.Of('3', 7, 1, 0, 3200, 9300).Round(4, 12, 0, 19.1).Bearing(-154).Comes(8100),
            MvFire.Of('3', 8, 1, 0, 3200, 9300).Round(4, 12, 0, 19.1).Bearing(144).Comes(8100))
        {
        }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            middle = Helper("MV Pattern Helper 1", CX, CY);
            Warn(middle, 47);
            genji = new Mv.Every(1800, 1200);
            bursts = new Mv.Every(2600, 1000);
            stars = new Mv.Every(8090, 0);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            for (int n = genji.Due(Ms); n > 0; n--)
            {
                double a = Mv.Random(0, 360);
                for (int arm = 0; arm < 3; arm++)
                {
                    double b = a + 120 * arm;
                    Mv.Volley(C.Dancer, time, 3, 2, 30, b);
                    Mv.Volley(C.Dancer, time, 5, 2, 30, b);
                    Mv.Volley(C.Dancer, time, 4, 1, 0, b + 15);
                }
            }
            for (int n = bursts.Due(Ms); n > 0; n--)
            {
                Burst(19); Burst(20); Burst(21);
                C.After(200, () => Burst(21));
                C.After(400, () => { Burst(20); Burst(21); });
            }
            for (int n = stars.Due(Ms); n > 0; n--)
            {
                var star = Stars[(stars.Count - 1) % Stars.Length];
                for (int i = 0; i < 6; i++)
                {
                    int helper = (int)star[3 * i];
                    float x = star[3 * i + 1], y = star[3 * i + 2];
                    if (i < 3) Spot(helper, x, y);
                    else C.After(1000, () => Spot(helper, x, y));
                }
            }
        }

        private void Warn(Entity h, int id)
        {
            if (h != null) C.After(1, () => { if (h.Owner != null) Mv.Volley(h, C.Now, id, 1, 0, 270); });
        }

        private void Burst(int id)
        {
            if (middle != null && middle.Owner != null) Mv.Volley(middle, C.Now, id, 2, 180, Mv.Random(0, 360));
        }

        private void Spot(int helper, float x, float y)
        {
            var h = Helper("MV Pattern Helper " + helper, CX + x, CY + y);
            if (h == null) return;
            Warn(h, helper == 1 ? 47 : 35);
            double a = Math.Atan2(-y, -x) * 180 / Math.PI;
            C.After(1000, () =>
            {
                if (h.Owner == null) return;
                foreach (var side in new[] { -35, 0, 35 }) Mv.Volley(h, C.Now, helper == 1 ? 21 : 20, 2, 180, a + side);
            });
            C.After(2630, () => Mv.Remove(h));
        }
    }

    internal static class MvDances
    {
        private static MvFire F(char from, int id, int shots, double gap, int period, int first = 0)
        {
            return MvFire.Of(from, id, shots, gap, period, first);
        }

        public static Func<MvPhase>[] Damage(string dancer)
        {
            switch (dancer)
            {
                case "MV Dancer Miko": return new Func<MvPhase>[] { () => new MikoNaturesCycle(), FallingPetals, FloralBurst, YouthfulSpring };
                case "MV Drummer Kaguya": return new Func<MvPhase>[] { () => new KaguyaThunderDome(), LightningRod, SonicProjection, UnfalteringDrums };
                default: return new Func<MvPhase>[] { BurstingFountain, CrashingWaves, ConvergingTides, SurgingRapids };
            }
        }

        public static Func<MvPhase>[] Lantern(string dancer)
        {
            switch (dancer)
            {
                case "MV Dancer Miko": return new Func<MvPhase>[] { () => new MikoVestiges(), LifesEverlastingBloom, BeautyIsSolitary };
                case "MV Drummer Kaguya": return new Func<MvPhase>[] { () => new KaguyaRhythm(), ChorusOfThunderingDrums };
                default: return new Func<MvPhase>[] { UnyieldingWaterOnStone, TorrentOfMemories, DownpourOnTheBarrenFields };
            }
        }

        public static readonly string[] StageNames = { "Gentle", "Moderate", "Intense", "Climax" };
        public static readonly int[] StageColours = { 0x3F48EE, 0x7E38EE, 0xC53FEE, 0xF82D9E };

        public static int[] Stages(string title)
        {
            if (title == "Tears in the Rain") return new[] { 0, 13300, 23000, 35800 };
            if (title == "Light within the Storm") return new[] { 0, 12100, 27300, 39400 };
            if (title == "Petals carried by the Wind") return new[] { 0, MikoPetalsCarriedByTheWind.Moderate, MikoPetalsCarriedByTheWind.Intense, MikoPetalsCarriedByTheWind.Climax };
            return new int[0];
        }

        public static uint Tint(string dancer, bool finale)
        {
            if (finale) return 0x0A0F14;
            return dancer == "MV Dancer Miko" ? 0xFE7BFAu : dancer == "MV Drummer Kaguya" ? 0xE5DF2Fu : 0x3078C1u;
        }

        private static IEnumerable<MvFire> PetalColumns()
        {
            yield return F('2', 16, 3, 15, 800).At(4.8f, -10).Ang(30).Jitter(17.5);
            yield return F('2', 16, 3, 15, 800).At(-4.8f, -10).Ang(120).Jitter(17.5);
            yield return F('2', 16, 3, 15, 800).At(-4.8f, 10).Ang(210).Jitter(17.5);
            yield return F('2', 16, 3, 15, 800).At(4.8f, 10).Ang(300).Jitter(17.5);
            yield return F('3', 5, 3, 15, 1000, 1000).At(8, -6.8f).Ang(210).Jitter(17.5);
            yield return F('3', 5, 3, 15, 1000, 1000).At(-8, -6.8f).Ang(300).Jitter(17.5);
            yield return F('3', 5, 3, 15, 1000, 1000).At(-8, 6.8f).Ang(30).Jitter(17.5);
            yield return F('3', 5, 3, 15, 1000, 1000).At(8, 6.8f).Ang(120).Jitter(17.5);
        }

        internal static MvFire[] MikoRing(int first)
        {
            switch (Interregnum.Rand.Next(4))
            {
                case 0: return new[] { F('A', 38, 2, 20, 2000, first).Round(4, 10, 45, -18.7).Bearing(-154) };
                case 1: return new[] { F('A', 22, 1, 0, 600, first).Round(2, 12, 180, 38.2).Bearing(180) };
                case 2:
                    return new[]
                    {
                        F('A', 25, 1, 0, 2400, first).Round(3, 12, 0, 19.2).Bearing(180),
                        F('B', 6, 1, 0, 2400, first + 1200).Round(3, 12, 60, 19.2).Bearing(180)
                    };
                default:
                    return new[]
                    {
                        F('A', 24, 5, 72, 3200, first + 900).Round(2, 2, 0, 43.1).Ang(24),
                        F('B', 7, 5, 72, 3200, first + 2500).Round(2, 7.5, 0, -26.8).Ang(24)
                    };
            }
        }

        public static MvPhase FallingPetals()
        {
            return new MikoFallingPetals(
                F('1', 15, 1, 0, 400).Cols(2, 2400, -10, 10, -6.6f, -2.2f, 2.2f, 6.6f),
                F('1', 15, 1, 0, 400, 1200).Cols(2, 2400, -10, 10, -4.4f, 0, 4.4f)).With(PetalColumns()).With(MikoRing(7000));
        }

        public static MvPhase FloralBurst()
        {
            return new MikoFloralBurst(PetalColumns().ToArray()).With(MikoRing(8000));
        }

        public static MvPhase YouthfulSpring()
        {
            return new MikoYouthfulSpring(
                F(' ', 27, 6, 18, 800, 3000).Bearing(160),
                F(' ', 22, 1, 0, 600, 3600).Bearing(0).Till(22400)).With(PetalColumns());
        }

        public static MvPhase LifesEverlastingBloom()
        {
            return new MikoPlan("Life's Everlasting Bloom", true, MvPaths.Circle(0.78, 0, -53.8), MvPaths.Circle(5.1, 80, 13), 0, 2, 400,
                F('1', 18, 10, 36, 1000, 1600).Round(3, 2.75, 0, 36.6).Random(),
                F('2', 17, 10, 36, 1000, 1600).Round(5, 9, 25.4, -18.2).Random(),
                F(' ', 25, 8, 45, 600, 8100).Ang(180, 18, -18));
        }

        public static MvPhase BeautyIsSolitary()
        {
            return new MvPlan("Beauty is Solitary", true, MvPaths.Still(), MvPaths.Circle(4.8, -37, 20.1),
                F(' ', 28, 5, 72, 600).Ang(306, -33),
                F(' ', 29, 5, 72, 600).Ang(342, 39),
                F('A', 34, 1, 0, 2800, 8000).Round(4, 12, 0, -20.3).Bearing(180),
                F('A', 33, 1, 0, 2800, 8000).Round(4, 12, 0, -20.3).Bearing(180),
                F('A', 36, 1, 0, 2800, 9500).Round(4, 12, 0, -20.3).Bearing(180),
                F('A', 32, 1, 0, 4200, 9500).Round(4, 12, 0, -20.3).Bearing(180),
                F('A', 35, 1, 0, 2800, 10900).Round(4, 12, 0, -20.3).Bearing(180)).With(PetalColumns());
        }

        public static MvPhase LightningRod()
        {
            return new KaguyaLightningRod();
        }

        public static MvPhase SonicProjection()
        {
            return new KaguyaSonicProjection();
        }

        public static MvPhase UnfalteringDrums()
        {
            return new KaguyaUnfalteringDrums();
        }

        public static MvPhase LightWithinTheStorm()
        {
            return new KaguyaLightWithinTheStorm();
        }

        public static MvPhase ChorusOfThunderingDrums()
        {
            return new KaguyaChorus();
        }

        public static MvPhase BurstingFountain()
        {
            return new GenjiBurstingFountain();
        }

        public static MvPhase CrashingWaves()
        {
            return new GenjiCrashingWaves();
        }

        public static MvPhase ConvergingTides()
        {
            return new MvPlan("Converging Tides", false, MvPaths.Circle(4.0, 0, 20.1), null,
                F('1', 0, 1, 0, 200).Round(4, 12, 0, 57.1).Bearing(180),
                F('2', 0, 1, 0, 1200).Round(1, 6, 0, 20).Bearing(149),
                F('2', 15, 1, 0, 1200).Round(1, 6, 0, 20).Bearing(174),
                F('2', 14, 1, 0, 1200, 3600).Round(1, 6, 0, 20).Bearing(163),
                F('3', 33, 10, 36, 8100, 4200).Round(1, 3.7, 0, 18.3).Ang(18),
                F('A', 2, 2, 162, 400, 6600).Round(2, 9.8, 0, 11.4, true).Bearing(151),
                F('B', 0, 2, 175, 400, 6600).Round(2, 9.8, 180, 11.7, true).Bearing(-176));
        }

        public static MvPhase SurgingRapids()
        {
            return new GenjiSurgingRapids();
        }

        public static MvPhase UnyieldingWaterOnStone()
        {
            return new GenjiUnyieldingWater();
        }

        public static MvPhase TorrentOfMemories()
        {
            return new GenjiTorrent();
        }

        public static MvPhase DownpourOnTheBarrenFields()
        {
            return new GenjiDownpour();
        }

        public static MvPhase TearsInTheRain()
        {
            return new GenjiTearsInTheRain();
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
