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

    internal static class Mv
    {
        public static MoonlightVillage World(Entity host)
        {
            return host.Owner as MoonlightVillage;
        }

        public static void Say(Entity host, string name, string text, int bubble = 5)
        {
            if (host == null || host.Owner == null) return;
            host.Owner.BroadcastPacket(new TextPacket
            {
                Name = "#" + name, ObjectId = host.Id, Stars = -1, BubbleTime = (byte)bubble, Recipient = "", Text = text, CleanText = ""
            }, null);
        }

        public static bool Heard(Entity host)
        {
            return host != null && host.StateStorage.Remove(MvHeard.Key);
        }

        public static void Volley(Entity host, RealmTime time, int id, int count, double gap, double first, Position? from = null)
        {
            if (host == null || host.Owner == null) return;
            Interregnum.Volley(host, time, id, count, gap, first, from ?? new Position { X = host.X, Y = host.Y });
        }

        public static Player NearestPlayer(Entity host, double range)
        {
            Player best = null;
            double bd = range * range;
            foreach (var p in host.Owner.Players.Values)
            {
                if (p.HasConditionEffect(ConditionEffects.Invisible) || !p.IsVisibleToEnemy()) continue;
                double dx = p.X - host.X, dy = p.Y - host.Y, d = dx * dx + dy * dy;
                if (d < bd) { bd = d; best = p; }
            }
            return best;
        }

        public static void Aimed(Entity host, RealmTime time, int id, int count, double gap, double range = 20)
        {
            if (host == null || host.Owner == null) return;
            var p = NearestPlayer(host, range);
            if (p == null) return;
            double a = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
            Volley(host, time, id, count, gap, a - gap * (count - 1) / 2);
        }

        public static double Random(double lo, double hi)
        {
            return lo + Interregnum.Rand.NextDouble() * (hi - lo);
        }

        public static Position Around(float cx, float cy, double radius, double degrees)
        {
            double a = degrees * Math.PI / 180;
            return new Position { X = cx + (float)(radius * Math.Cos(a)), Y = cy + (float)(radius * Math.Sin(a)) };
        }

        public static bool Walk(Entity e, float x, float y, double speed, int ms)
        {
            if (e == null) return true;
            double dx = x - e.X, dy = y - e.Y, d = Math.Sqrt(dx * dx + dy * dy), step = speed * ms / 1000.0;
            if (d <= step || d < 0.01) { e.Move(x, y); e.UpdateCount++; return true; }
            e.Move((float)(e.X + dx / d * step), (float)(e.Y + dy / d * step));
            e.UpdateCount++;
            return false;
        }

        public static void Orbit(Entity e, float cx, float cy, double radius, double speed, int ms, int dir)
        {
            if (e == null) return;
            double step = speed * ms / 1000.0, a = Math.Atan2(e.Y - cy, e.X - cx) + dir * step / radius;
            double tx = cx + radius * Math.Cos(a), ty = cy + radius * Math.Sin(a), dx = tx - e.X, dy = ty - e.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d <= step || d < 1e-6) e.Move((float)tx, (float)ty);
            else e.Move((float)(e.X + dx / d * step), (float)(e.Y + dy / d * step));
            e.UpdateCount++;
        }

        public static void Place(Entity e, Position at)
        {
            if (e == null || e.Owner == null) return;
            e.Move(at.X, at.Y);
            e.UpdateCount++;
        }

        public static void Remove(Entity e)
        {
            if (e != null && e.Owner != null) e.Owner.LeaveWorld(e);
        }

        public static void Give(Player p, ConditionEffectIndex effect, int ms)
        {
            p.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = ms });
        }

        public static bool PlayerWithin(World w, float x, float y, double degrees, double tolerance)
        {
            foreach (var p in w.Players.Values)
            {
                double d = (Math.Atan2(p.Y - y, p.X - x) * 180 / Math.PI - degrees) % 360;
                if (d < -180) d += 360; else if (d > 180) d -= 360;
                if (Math.Abs(d) <= tolerance) return true;
            }
            return false;
        }

        public static IEnumerable<Player> Near(World w, float x, float y, double range)
        {
            foreach (var p in w.Players.Values)
            {
                double dx = p.X - x, dy = p.Y - y;
                if (dx * dx + dy * dy <= range * range) yield return p;
            }
        }

        public static string Glow(double fraction)
        {
            return fraction < 0.2 ? "UnLit" : fraction < 0.4 ? "LowLit" : fraction < 0.6 ? "HalfLit" : fraction < 0.8 ? "FullLit" : "MaxLit";
        }

        internal sealed class Every
        {
            private readonly int period;
            private int left;

            public Every(int periodMs, int firstMs = 0)
            {
                period = periodMs;
                left = firstMs;
            }

            public int Count { get; private set; }

            public int Due(int ms)
            {
                left -= ms;
                int n = 0;
                while (left <= 0 && n < 5)
                {
                    left += period;
                    n++;
                    Count++;
                }
                return n;
            }
        }
    }

    internal class MvTutorial : Behavior
    {
        private const string Umi = "Village Girl Umi";

        private static readonly float[] LanternX = { 45.5f, 55.5f, 65.5f };
        private const float LanternY = 113.5f, UmiY = 108.5f;
        private static readonly float[] UmiX = { 40.5f, 48.2f, 58.2f };

        private const double Range = 4, Passive = 0.005;
        private static readonly double[] CloseRate = { 0.14, 0.083, 0.06 };

        private static readonly double[][] FlameStart = { new[] { 0.0, 180 }, new[] { 330.0, 150 }, new[] { 60.0, 180, 300 } };
        private static readonly double[] FlameSpeed = { 2.75, 2.75, 2.25 };

        private sealed class Tut
        {
            public int T, PartT, Part, Phase;
            public int FollowAt = 8800;
            public bool Started;
            public Entity Umi, Lantern;
            public readonly List<Entity> Helpers = new List<Entity>();
            public double Charge;
            public int Steps;
            public float WalkX, WalkY;
            public bool Walking;
            public readonly HashSet<int> Said = new HashSet<int>();
            public Mv.Every Aimed, Random, Spiral, Glow;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Tut();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (Tut)state;
            var w = Mv.World(host);
            if (w == null || s.Phase == 4) return;
            if (w.TutorialDone && !s.Started) { s.Phase = 4; return; }
            if (!s.Started)
            {
                if (w.Players.Count == 0) return;
                s.Started = true;
                s.Umi = w.Find("MV Kitsune Umi");
                if (s.Umi != null) s.Umi.SetPresentationStyle("VillagerSleep", time);
            }
            int ms = time.thisTickTimes;
            s.T += ms;
            if (s.Walking && Mv.Walk(s.Umi, s.WalkX, s.WalkY, 3.5, ms)) s.Walking = false;

            switch (s.Phase)
            {
                case 0:
                    Line(s, 1, 1800, "Uoh!");
                    if (s.T >= 2000 && s.Umi != null && s.Umi.PresentationStyle == "VillagerSleep") s.Umi.SetPresentationStyle("Villager", time);
                    Line(s, 2, 3400, "Uhh, hi! I fell asleep, sorry! You're here for the festival, right?");
                    if (Mv.Heard(s.Umi) && s.Said.Contains(2) && !s.Said.Contains(3) && !s.Said.Contains(4))
                    {
                        s.Said.Add(4);
                        s.FollowAt = s.T + 3000;
                        Mv.Say(s.Umi, Umi, "I knew it! You don't really look like spirits though...");
                    }
                    Line(s, 3, s.FollowAt, "Follow me and I'll show you the way!");
                    if (s.T >= s.FollowAt + 400) { WalkTo(s, UmiX[0], UmiY); s.Phase = 1; }
                    break;
                case 1:
                    if (s.T >= s.FollowAt + 6300) StartPart(host, w, s, time, 1);
                    break;
                case 2:
                    RunPart(host, w, s, time, ms);
                    break;
                case 3:
                    s.PartT += ms;
                    if (s.Part == 3)
                    {
                        if (!s.Said.Contains(30)) Mv.Heard(s.Umi);
                        Line(s, 30, s.PartT >= 200 ? 0 : int.MaxValue, "Hey, are you new to the festival?");
                        if (s.Said.Contains(30) && Mv.Heard(s.Umi))
                        {
                            Mv.Say(s.Umi, Umi, "Use this if you'd like a more relaxed festival experience. Good luck!");
                            s.Phase = 4;
                            break;
                        }
                        Line(s, 31, s.PartT >= 5200 ? 0 : int.MaxValue, "If not, it looks like the festival is just about to start. Go on up ahead and have fun!");
                        if (s.PartT >= 5200) s.Phase = 4;
                    }
                    else if (s.PartT >= 2200) StartPart(host, w, s, time, s.Part + 1);
                    break;
            }
            w.TutorialPart = s.Part;
        }

        private void Line(Tut s, int key, int atMs, string text)
        {
            if (s.T < atMs || s.Said.Contains(key)) return;
            s.Said.Add(key);
            Mv.Say(s.Umi, Umi, text);
        }

        private static void WalkTo(Tut s, float x, float y)
        {
            s.WalkX = x;
            s.WalkY = y;
            s.Walking = true;
        }

        private void StartPart(Entity host, MoonlightVillage w, Tut s, RealmTime time, int part)
        {
            s.Part = part;
            s.Phase = 2;
            s.PartT = 0;
            s.Charge = 0;
            s.Steps = 0;
            float lx = LanternX[part - 1];
            s.Lantern = w.Add("MV Tutorial Lantern", lx, LanternY);
            if (s.Lantern != null)
            {
                s.Lantern.SetPresentationStyle("UnLit", time);
                var le = s.Lantern as Enemy;
                if (le != null) { le.HP = 1; le.UpdateCount++; }
            }
            int n = FlameStart[part - 1].Length;
            for (int i = 0; i < n; i++)
            {
                var at = Mv.Around(lx, LanternY, 0.1, FlameStart[part - 1][i]);
                var h = w.Add("MV Tutorial Helper", at.X, at.Y);
                if (h == null) continue;
                h.SetPresentationStyle(i % 2 == 0 ? "PurpleFlame" : "RedFlame", time);
                s.Helpers.Add(h);
            }
            s.Aimed = new Mv.Every(800, 800);
            s.Random = new Mv.Every(1000, 1000);
            s.Spiral = new Mv.Every(400, 400);
            s.Glow = new Mv.Every(200);
            w.ShowBar("Lantern Tutorial - Part " + part, 5);
        }

        private void RunPart(Entity host, MoonlightVillage w, Tut s, RealmTime time, int ms)
        {
            s.PartT += ms;
            int part = s.Part;
            float lx = LanternX[part - 1], ly = LanternY;
            if (part == 1) { LinePart(s, 10, 1600, "Oh! It looks like the spirits are reacting to your energy. If you walk up to the lanterns, I think something good will happen!"); LinePart(s, 11, 8650, "Try walking next to this lantern!"); }
            if (part == 2) { LinePart(s, 20, 1600, "The spirits sure are lively tonight!"); LinePart(s, 21, 6600, "The closer you are in range of the lantern, the faster it lights up."); }
            if (part == 3) { LinePart(s, 22, 1600, "Look even the lantern is up and moving now!"); LinePart(s, 23, 6600, "The lantern's energy will tend to your wounds, don't be shy!"); }

            if (part == 3 && s.Lantern != null)
                Mv.Orbit(s.Lantern, lx, ly, 2.2, 1.4, ms, 1);
            float cx = s.Lantern != null ? s.Lantern.X : lx, cy = s.Lantern != null ? s.Lantern.Y : ly;

            foreach (var h in s.Helpers) Mv.Orbit(h, lx, ly, 5, FlameSpeed[part - 1], ms, -1);
            if (part >= 2)
            {
                int a = s.Aimed.Due(ms), b = s.Random.Due(ms), c = s.Spiral.Due(ms);
                for (int i = 0; i < s.Helpers.Count; i++)
                {
                    var h = s.Helpers[i];
                    for (int k = 0; k < a; k++)
                    {
                        if (part == 2) Mv.Aimed(h, time, 0, 1, 0);
                        else Mv.Volley(h, time, 0, 1, 0, new[] { 59.0, 299, 179 }[i] - 20.7 * (s.Aimed.Count - a + k));
                    }
                    for (int k = 0; k < b; k++) Mv.Volley(h, time, 1, 1, 0, Mv.Random(0, 360));
                    for (int k = 0; k < c; k++)
                    {
                        int v = s.Spiral.Count - c + k;
                        if (part == 2) Mv.Volley(h, time, 2, 1, 0, new[] { 25.0, 205 }[i] - 12.7 * v);
                        else Mv.Volley(h, time, 2, 1, 0, new[] { 239.0, 119, 359 }[i] - 10.4 * v);
                    }
                }
            }

            double add = 0;
            foreach (var p in Mv.Near(w, cx, cy, Range))
            {
                double d = Math.Sqrt((p.X - cx) * (p.X - cx) + (p.Y - cy) * (p.Y - cy));
                add += CloseRate[part - 1] * Closeness(d);
                if (s.Glow.Count % 5 == 0) Mv.Give(p, ConditionEffectIndex.Healing, 1000);
            }
            s.Glow.Due(ms);
            s.Charge = Math.Min(1, s.Charge + Math.Max(add, Passive) * ms / 1000.0);
            int steps = (int)Math.Floor(s.Charge * 5 + 1e-9);
            var lantern = s.Lantern as Enemy;
            if (lantern != null)
            {
                lantern.SetPresentationStyle(Mv.Glow(s.Charge), time);
                int hp = Math.Max(1, (int)(s.Charge * lantern.MaxHP));
                if (hp != lantern.HP) { lantern.HP = hp; lantern.UpdateCount++; }
            }
            if (steps != s.Steps) { s.Steps = steps; w.StepBar(steps); }
            if (steps >= 5) EndPart(host, w, s, time);
        }

        internal static double Closeness(double d)
        {
            return Math.Max(0.42, Math.Min(1, 1 - 0.15 * (d - 0.4)));
        }

        private void LinePart(Tut s, int key, int atMs, string text)
        {
            if (s.PartT < atMs || s.Said.Contains(key)) return;
            s.Said.Add(key);
            Mv.Say(s.Umi, Umi, text);
        }

        private void EndPart(Entity host, MoonlightVillage w, Tut s, RealmTime time)
        {
            foreach (var h in s.Helpers) Mv.Remove(h);
            s.Helpers.Clear();
            Mv.Remove(s.Lantern);
            s.Lantern = null;
            w.HideBar();
            s.Phase = 3;
            s.PartT = 0;
            if (s.Part == 1) Mv.Say(s.Umi, Umi, "You did it! I'm so proud of you.");
            if (s.Part < 3) WalkTo(s, UmiX[s.Part], UmiY);
            else
            {
                w.OpenStreet();
                w.TutorialDone = true;
            }
        }
    }

    internal abstract class MvPhase
    {
        public string Title;
        public bool Lantern;
        public bool AllAuras;
        protected MvDanceContext C;
        protected int Ms => C.Ms;
        protected int T => C.PhaseT;

        public void Bind(MvDanceContext c)
        {
            C = c;
        }

        public virtual void Start(RealmTime time) { }
        public abstract void Tick(RealmTime time);
        public virtual void End(RealmTime time) { }

        protected static void Follow(Entity dancer, Position at, int ms)
        {
            Mv.Walk(dancer, at.X, at.Y, 8, ms);
        }

        protected Entity Helper(string id, float x, float y)
        {
            var e = C.W.Add(id, x, y);
            if (e != null) C.Helpers.Add(e);
            return e;
        }
    }

    internal sealed class MvDanceContext
    {
        public MoonlightVillage W;
        public Entity Host, Dancer, Lantern;
        public int Ms, PhaseT;
        public RealmTime Now;
        public readonly List<Entity> Helpers = new List<Entity>();
        public readonly List<KeyValuePair<int, Action>> Later = new List<KeyValuePair<int, Action>>();

        public void After(int ms, Action a)
        {
            Later.Add(new KeyValuePair<int, Action>(ms, a));
        }

        public void RunLater(int ms)
        {
            for (int i = Later.Count - 1; i >= 0; i--)
            {
                var k = Later[i];
                int left = k.Key - ms;
                if (left <= 0) { Later.RemoveAt(i); k.Value(); }
                else Later[i] = new KeyValuePair<int, Action>(left, k.Value);
            }
        }
    }

    internal sealed class MikoNaturesCycle : MvPlan
    {
        private Mv.Every bolts, rings, centre;
        private Entity middle;
        private double angle0;

        public MikoNaturesCycle() : base("Nature's Cycle", false, null, null, MvDances.MikoRing(7000)) { }

        public override void Start(RealmTime time)
        {
            base.Start(time);
            bolts = new Mv.Every(600);
            rings = new Mv.Every(1400, 1800);
            centre = new Mv.Every(200);
            middle = Helper("MV Pattern Helper 1", MoonlightVillage.CentreX, MoonlightVillage.CentreY);
            angle0 = Math.Atan2(C.Dancer.Y - MoonlightVillage.CentreY, C.Dancer.X - MoonlightVillage.CentreX) * 180 / Math.PI;
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            double secs = T / 1000.0;
            Follow(C.Dancer, Mv.Around(MoonlightVillage.CentreX, MoonlightVillage.CentreY, 6.1, angle0 + secs * 360 / 13), Ms);
            for (int n = bolts.Due(Ms); n > 0; n--) Mv.Volley(C.Dancer, time, 22, 2, 20, 190 - 16.7 * (bolts.Count - n));
            for (int n = rings.Due(Ms); n > 0; n--)
            {
                Mv.Volley(C.Dancer, time, 23, 10, 36, Mv.Random(0, 360));
                Mv.Volley(C.Dancer, time, 24, 10, 36, Mv.Random(0, 360));
            }
            for (int n = centre.Due(Ms); n > 0; n--)
            {
                int v = centre.Count - n;
                Mv.Volley(middle, time, 16, 3, 120, 359 + 10 * v);
                double a = 5 + 5 * v;
                for (int k = 0; k < 5; k++)
                {
                    double ak = a + 72 * k;
                    Mv.Volley(middle, time, 17, 1, 0, ak, Mv.Around(MoonlightVillage.CentreX, MoonlightVillage.CentreY, 7, ak));
                }
            }
        }
    }

    internal sealed class MikoVestiges : MvPhase
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        private static readonly int[] DropIds = { 12, 9, 10, 11 };

        private sealed class Shooter
        {
            public Entity E;
            public int Id, Shots, Left, Lo, Hi;
            public double Angle;
        }

        private readonly List<Shooter> shooters = new List<Shooter>();
        private Mv.Every bolts, spikes, inward;
        private Entity walker1, walker2;

        public MikoVestiges() { Title = "Vestiges of Bygone Seasons"; Lantern = true; }

        public override void Start(RealmTime time)
        {
            bolts = new Mv.Every(600, 1800);
            spikes = new Mv.Every(400, 9400);
            inward = new Mv.Every(2600, 1800);
            foreach (var x in new[] { -6.5f, 6.5f })
            {
                var h = Helper("MV Pattern Helper 3", CX + x, CY - 10);
                for (int i = 0; i < 4; i++) Add(h, DropIds[i], 1, Mv.Random(83, 97), 200 * (i + 1), 1000, 3000);
            }
            walker1 = Helper("MV Pattern Helper 1", CX + EdgeX(0), CY - 10);
            walker2 = Helper("MV Pattern Helper 2", CX + EdgeX(-1.6), CY - 10);
            int[] ids1 = { 23, 23, 24, 24, 25, 26 }, ids2 = { 22, 22, 23, 23, 24, 25 }, firsts1 = { 470, 1070, 660, 660, 870, 470 };
            for (int i = 0; i < 6; i++)
            {
                int shots = i % 2 == 0 ? 1 : 2;
                Add(walker1, ids1[i], shots, shots == 1 ? Mv.Random(79, 101) : Mv.Random(50, 70), firsts1[i], 1000, 3200);
                Add(walker2, ids2[i], shots, shots == 1 ? Mv.Random(79, 101) : Mv.Random(50, 70), 8400 + (int)Mv.Random(0, 1400), 1400, 4200);
            }
        }

        private void Add(Entity e, int id, int shots, double angle, int first, int lo, int hi)
        {
            if (e != null) shooters.Add(new Shooter { E = e, Id = id, Shots = shots, Angle = angle, Left = first, Lo = lo, Hi = hi });
        }

        private static float EdgeX(double secs)
        {
            double u = ((8.5 + 2.5 * secs) % 26 + 26) % 26;
            return (float)(u <= 13 ? u - 6.5 : 19.5 - u);
        }

        private double Bearing()
        {
            return Math.Atan2(C.Dancer.Y - CY, C.Dancer.X - CX) * 180 / Math.PI;
        }

        public override void Tick(RealmTime time)
        {
            double secs = T / 1000.0;
            Mv.Place(walker1, new Position { X = CX + EdgeX(secs), Y = CY - 10 });
            Mv.Place(walker2, new Position { X = CX + EdgeX(secs - 1.6), Y = CY - 10 });
            foreach (var s in shooters)
            {
                if (s.E.Owner == null) continue;
                s.Left -= Ms;
                for (int n = 0; s.Left <= 0 && n < 5; n++)
                {
                    Mv.Volley(s.E, time, s.Id, s.Shots, 30, s.Angle);
                    s.Left += (int)Mv.Random(s.Lo, s.Hi);
                }
            }
            var d = C.Dancer;
            if (d == null || d.Owner == null) return;
            if (T < 1800) Mv.Walk(d, CX, CY - 5.4f, 3, Ms);
            else Follow(d, Mv.Around(CX, CY, 5.45, -90 + 31.2 * (secs - 1.8)), Ms);
            double b = Bearing();
            if (T < 9400)
                for (int n = bolts.Due(Ms); n > 0; n--) Mv.Volley(d, time, 22, 2, 20, b - 10);
            for (int n = spikes.Due(Ms); n > 0; n--)
            {
                Mv.Volley(d, time, 26, 2, 20, b - 10);
                Mv.Volley(d, time, 27, 3, 25, b - 25);
            }
            for (int n = inward.Due(Ms); n > 0; n--)
            {
                Mv.Volley(d, time, 27, 3, 35, b + 145);
                C.After(400, () => { if (d.Owner != null) Mv.Volley(d, C.Now, 27, 2, 35, Bearing() + 162.5); });
                if (T >= 9400) C.After(800, () => { if (d.Owner != null) Mv.Volley(d, C.Now, 27, 3, 35, Bearing() + 145); });
            }
        }
    }

    internal sealed class KaguyaThunderDome : MvPhase
    {
        private Mv.Every spikes, marks;
        private double spike = 270;
        private int gapA, gapB, nextDome, domes;

        public KaguyaThunderDome() { Title = "Thunder Dome"; }

        public override void Start(RealmTime time)
        {
            spikes = new Mv.Every(800);
            nextDome = 2600;
            domes = 0;
            marks = new Mv.Every(2810, 8450);
        }

        public override void Tick(RealmTime time)
        {
            double secs = T / 1000.0;
            Follow(C.Dancer, Mv.Around(MoonlightVillage.CentreX, MoonlightVillage.CentreY, 1.15, secs * -35.8), Ms);
            for (int n = spikes.Due(Ms); n > 0; n--)
            {
                Mv.Volley(C.Dancer, time, 4, 3, 120, spike);
                spike += (spikes.Count % 2 == 1) ? 60 : -30;
            }
            while (T >= nextDome)
            {
                nextDome += ++domes % 7 == 0 ? 2800 : 1800;
                gapA = 2 * Interregnum.Rand.Next(12);
                gapB = (gapA + 12) % 24;
                int id = Interregnum.Rand.Next(2) == 0 ? 3 : 2;
                Dome(time, id, 0);
                float cx = C.Dancer.X, cy = C.Dancer.Y;
                C.After(200, () => Dome(C.Now, id, 7.5, cx, cy));
                var tele = C.W.Add("MV Telegraph 1", C.Dancer.X, C.Dancer.Y);
                C.After(1000, () => Mv.Remove(tele));
            }
            for (int n = marks.Due(Ms); n > 0; n--)
            {
                var at = Mv.Around(MoonlightVillage.CentreX, MoonlightVillage.CentreY, 6, 30 + 100 * (marks.Count - n));
                var h = Helper("MV Pattern Helper A", at.X, at.Y);
                if (h == null) continue;
                h.SetPresentationStyle("KaguyaHelper", time);
                C.After(1380, () => { for (int k = 0; k < 5; k++) Mv.Volley(h, C.Now, 12, 2, 15, -15 + 72 * k); });
                C.After(1580, () => Mv.Volley(h, C.Now, 13, 12, 30, 180));
                C.After(1800, () => Mv.Remove(h));
            }
        }

        private void Dome(RealmTime time, int id, double turn, float? cx = null, float? cy = null)
        {
            if (C.Dancer == null || C.Dancer.Owner == null) return;
            float x = cx ?? C.Dancer.X, y = cy ?? C.Dancer.Y;
            for (int k = 0; k < 24; k++)
            {
                if (InGap(k, gapA) || InGap(k, gapB)) continue;
                double a = k * 15 + turn;
                Mv.Volley(C.Dancer, time, id, 1, 0, a + (id == 3 ? 225 : 135), Mv.Around(x, y, 12, a));
            }
        }

        private static bool InGap(int k, int start)
        {
            return ((k - start + 24) % 24) < 3;
        }
    }

    internal sealed class KaguyaRhythm : MvPhase
    {
        private const float CX = MoonlightVillage.CentreX, CY = MoonlightVillage.CentreY;
        private Mv.Every streams, walls, stations, pulse, beatsLine, beatsCross, runners;
        private Entity wheel4, wheel2, anchor, pulser;
        private double anchorFrom, station0;
        private int anchorDir, sinceWall;

        private const int SweepFrom = 1000;
        private readonly List<Entity> sweepX = new List<Entity>(), sweepY = new List<Entity>();
        private double sweepAtX, sweepAtY;

        private sealed class Runner
        {
            public double X, Y, Dx, Dy, Edge;
            public int Left;
        }

        private readonly List<Runner> run = new List<Runner>();

        public KaguyaRhythm() { Title = "Rhythm of an Empty Heart"; Lantern = true; }

        public override void Start(RealmTime time)
        {
            streams = new Mv.Every(200);
            walls = new Mv.Every(2820);
            stations = new Mv.Every(5830, 8400);
            pulse = new Mv.Every(13700, 200);
            beatsLine = new Mv.Every(3600);
            beatsCross = new Mv.Every(3600, 1000);
            runners = new Mv.Every(200);
            wheel4 = Helper("MV Pattern Helper 4", CX, CY);
            wheel2 = null;
            pulser = Helper("MV Pattern Helper D", CX, CY);
            anchorFrom = Mv.Random(0, 360);
            anchorDir = 0;
            sinceWall = 0;
            var a = Mv.Around(CX, CY, 3, anchorFrom);
            anchor = Helper("MV Pattern Helper 1", a.X, a.Y);
            station0 = Mv.Random(0, 360);
            sweepX.Clear(); sweepY.Clear();
            sweepAtX = sweepAtY = 0;
            foreach (var x in new[] { -8f, 8f })
            {
                foreach (var y in new[] { -10f, 10f }) Helper("MV Pattern Helper B", CX + x, CY + y);
                foreach (var y in new[] { -10f, -3.3f, 3.3f, 10f }) Helper("MV Pattern Helper C", CX + x, CY + y);
            }
        }

        public override void Tick(RealmTime time)
        {
            double secs = T / 1000.0;
            if (C.Lantern != null) Mv.Place(C.Lantern, Mv.Around(CX, CY, 3, 180 + secs * 360 / 21));
            var go = Mv.Around(CX, CY, 7, StationAt(T));
            Mv.Walk(C.Dancer, go.X, go.Y, 6, Ms);
            sinceWall += Ms;
            Drift();
            bool came = wheel2 == null && T >= 2000;
            if (came) wheel2 = Helper("MV Pattern Helper 2", CX, CY);
            for (int n = streams.Due(Ms); n > 0; n--)
            {
                MvPlan.Pinwheel(wheel4, time, 0, 11, false);
                if (wheel2 != null && !came) MvPlan.Pinwheel(wheel2, time, 13, 9, false);
            }
            for (int n = walls.Due(Ms); n > 0; n--)
            {
                anchorFrom += 23 * anchorDir;
                anchorDir = Interregnum.Rand.Next(2) == 0 ? -1 : 1;
                sinceWall = 0;
                Drift();
                Walls();
            }
            for (int n = stations.Due(Ms); n > 0; n--)
            {
                Rings(20, 183);
                C.After(410, () => Rings(20, 183));
                C.After(1210, () => Rings(21, 201));
                C.After(1620, () => Rings(21, 201));
                C.After(2420, () => Rings(20, 183));
            }
            for (int n = pulse.Due(Ms); n > 0; n--) Mv.Volley(pulser, time, 2, 60, 6, Mv.Random(0, 360));
            Sweep();
            for (int n = beatsLine.Due(Ms); n > 0; n--) BeatLine(beatsLine.Count - n == 0);
            for (int n = beatsCross.Due(Ms); n > 0; n--) BeatCross();
            for (int n = runners.Due(Ms); n > 0; n--) StepRunners(time);
        }

        private double StationAt(int t)
        {
            if (t < 7900) return station0;
            int m = (t - 7900) / 5830;
            double u = t - 7900 - 5830.0 * m, b = station0 - 86.3 * m;
            return u <= 3000 ? b : b - 86.3 * (u - 3000) / 2830;
        }

        private void Rings(int id, double a)
        {
            Mv.Volley(C.Dancer, C.Now, id, 10, 36, a);
            Mv.Volley(C.Dancer, C.Now, id, 10, 36, a - 6);
        }

        private void Drift()
        {
            int steps = sinceWall < 1400 ? 0 : Math.Min(8, (sinceWall - 1400) / 200 + 1);
            double anchorDeg = anchorFrom + anchorDir * 23 * steps / 8.0;
            Mv.Place(anchor, Mv.Around(CX, CY, 3, anchorDeg));
        }

        private void Walls()
        {
            float ax = anchor != null && anchor.Owner != null ? anchor.X : CX, ay = anchor != null && anchor.Owner != null ? anchor.Y : CY;
            int sx = Interregnum.Rand.Next(2) == 0 ? -1 : 1, sy = Interregnum.Rand.Next(2) == 0 ? -1 : 1;
            var h = Helper("MV Pattern Helper 3", ax, ay + 10 * sy);
            var v = Helper("MV Pattern Helper 3", ax + 10 * sx, ay);
            foreach (int wait in new[] { 180, 380, 580, 800, 1000 })
                C.After(wait, () =>
                {
                    if (wait == 180) { Wall(h, 20, true, sy < 0 ? 90 : 270); Wall(v, 20, false, sx < 0 ? 0 : 180); }
                    Wall(h, 19, true, sy < 0 ? 90 : 270);
                    Wall(v, 19, false, sx < 0 ? 0 : 180);
                });
            C.After(1100, () => { Mv.Remove(h); Mv.Remove(v); });
        }

        private void Wall(Entity e, int id, bool across, double angle)
        {
            if (e == null || e.Owner == null) return;
            for (int i = -4; i <= 4; i++)
                Mv.Volley(e, C.Now, id, 1, 0, angle, new Position { X = e.X + (across ? 2.8f * i : 0), Y = e.Y + (across ? 0 : 2.8f * i) });
        }

        private void Sweep()
        {
            if (T < SweepFrom) return;
            if (sweepX.Count == 0)
            {
                foreach (var y in new[] { -10f, 10f }) { var h = Helper("MV Pattern Helper A", CX, CY + y); if (h != null) sweepX.Add(h); }
                foreach (var x in new[] { -8f, 8f }) { var h = Helper("MV Pattern Helper A", CX + x, CY); if (h != null) sweepY.Add(h); }
            }
            double u = (T - SweepFrom) / 1000.0;
            sweepAtX = KaguyaSonicProjection.Bounce(u, 2.8, -6.4, 7.0, -1);
            sweepAtY = KaguyaSonicProjection.Bounce(u, 3.8, -3.3, 10, -1);
            foreach (var h in sweepX) Mv.Place(h, new Position { X = CX + (float)sweepAtX, Y = h.Y });
            foreach (var h in sweepY) Mv.Place(h, new Position { X = h.X, Y = CY + (float)sweepAtY });
        }

        private void BeatLine(bool first)
        {
            if (first)
            {
                foreach (double x in new[] { -8.0, 8.0 }) { AddSide(x, true, -1); AddSide(x, true, 1); }
                return;
            }
            double d = Math.Round(sweepAtX, 1);
            AddSide(d, true, -1);
            AddSide(d, true, 1);
            AddSide(-d, true, -1);
        }

        private void BeatCross()
        {
            double x = Math.Round(sweepAtX, 1), y = Math.Round(sweepAtY, 1);
            AddSide(x, true, -1);
            AddSide(x, true, 1);
            AddSide(y, false, -1);
            AddSide(y, false, 1);
        }

        private void AddSide(double offset, bool vertical, int side)
        {
            double inner = vertical ? 9 : 7, edge = vertical ? (side < 0 ? 15.5 : 14) : (side < 0 ? 14.5 : 13);
            int across = (int)Math.Floor(2 * inner / 1.5 + 1e-6) + 1, outward = 0;
            double w = inner + 2;
            for (; w <= edge + 0.01; w += 1.5) outward++;
            bool toEdge = edge - (w - 1.5) >= 1;
            double ox = vertical ? offset : side * inner, oy = vertical ? side * inner : offset;
            double dx = vertical ? 0 : -side, dy = vertical ? -side : 0;
            run.Add(new Runner { X = ox, Y = oy, Dx = dx, Dy = dy, Left = across });
            double px = vertical ? offset : side * (inner + 2), py = vertical ? side * (inner + 2) : offset;
            run.Add(new Runner { X = px, Y = py, Dx = -dx, Dy = -dy, Left = outward, Edge = toEdge ? edge : 0 });
        }

        private void StepRunners(RealmTime time)
        {
            for (int i = run.Count - 1; i >= 0; i--)
            {
                var r = run[i];
                Strike(time, MoonlightVillage.CentreX + (float)r.X, MoonlightVillage.CentreY + (float)r.Y);
                r.X += r.Dx * 1.5;
                r.Y += r.Dy * 1.5;
                if (--r.Left > 0) continue;
                if (r.Edge > 0)
                {
                    if (r.Dx != 0) r.X = Math.Sign(r.Dx) * r.Edge; else r.Y = Math.Sign(r.Dy) * r.Edge;
                    r.Left = 1;
                    r.Edge = 0;
                    continue;
                }
                run.RemoveAt(i);
            }
        }

        private void Strike(RealmTime time, float x, float y)
        {
            var tele = C.W.Add("MV Telegraph 1", x, y);
            if (tele == null) return;
            var host = C.Host;
            tele.Size = -1;
            C.After(200, () =>
            {
                if (tele.Owner != null)
                    C.W.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.CircleTelegraph, TargetId = tele.Id, PosA = new Position { X = 0.8f, Y = 0.4f } }, null);
            });
            C.After(1200, () =>
            {
                if (tele.Owner == null) return;
                tele.Size = 60;
                tele.UpdateCount++;
                tele.SetPresentationStyle("Lightning", C.Now);
                Interregnum.Aoe(host, new Position { X = x, Y = y }, 0.8f, 90, ConditionEffectIndex.Slowed, 2000, 0xFFFFFF, true);
            });
            C.After(1400, () => { if (tele.Owner != null) { tele.Size = 120; tele.UpdateCount++; } });
            C.After(3200, () => Mv.Remove(tele));
        }
    }

    internal class MvDance : Behavior
    {
        internal const int BarSteps = 30;

        private const int DamageTickMs = 200;
        private const double PassiveShare = 1 / 45.0, StepShare = 1 / 30.0;

        private const int LanternTickMs = 200;
        private const double Close = 1.75, Near = 3.5, CloseCharge = 30000, NearCharge = 20000, PassiveCharge = 18000, StepCharge = 180000;

        private static readonly string[] Dancers = { "MV Dancer Miko", "MV Drummer Kaguya", "MV Sage Genji" };
        private static readonly string[] FlameStyles = { "BlackFlame", "RedFlame", "YellowFlame", "GreenFlame", "BlueFlame", "PurpleFlame" };

        private static readonly Dictionary<string, double[]> Circling = new Dictionary<string, double[]>
        {
            { "MV Dancer Miko", new[] { 9.0, -23.9 } }, { "MV Drummer Kaguya", new[] { 8.9, 20.9 } }, { "MV Sage Genji", new[] { 9.32, 27.6 } }
        };

        private static string Name(string id)
        {
            return id == "MV Dancer Miko" ? "Dancer Miko" : id == "MV Drummer Kaguya" ? "Drummer Kaguya" : "Sage Genji";
        }

        private sealed class Flame
        {
            public Entity E;
            public double R, Speed;
            public string Style;
            public bool Home;
        }

        private sealed class Wisp
        {
            public Entity E;
            public float Cx, Cy;
            public int Dir;
        }

        private sealed class Dance
        {
            public int Stage;
            public int T, StageT, WaitMs;
            public readonly MvDanceContext C = new MvDanceContext();
            public readonly Dictionary<string, Enemy> Cast = new Dictionary<string, Enemy>();
            public readonly List<string> Order = new List<string>();
            public int DancerIndex = -1;
            public readonly List<MvPhase> Phases = new List<MvPhase>();
            public int PhaseIndex;
            public MvPhase Phase;
            public bool Finale;
            public int StagesSent;
            public double Charge, StepSum;
            public int LastHP, LastMaxHP, LanternMs, StepTicks, Steps;
            public readonly HashSet<int> Said = new HashSet<int>();
            public Mv.Every Fog, Aura;
            public int SupportKind, SupportT, SupportCount;
            public double SupportBearing;
            public int SupportLeg = -1;
            public Position? SupportTo;
            public readonly List<Entity> Fogs = new List<Entity>();
            public readonly List<Flame> Flames = new List<Flame>();
            public readonly List<Wisp> Wisps = new List<Wisp>();
            public readonly List<Entity> Fireflies = new List<Entity>();
            public int FireflyMs;
            public readonly Dictionary<Entity, Position> Homes = new Dictionary<Entity, Position>();
            public bool Walking;
            public readonly HashSet<string> Talked = new HashSet<string>(), Answered = new HashSet<string>();
            public bool UmiTalked;
            public bool Skip;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Dance();
        }

        internal static bool SkipPhase(Entity host)
        {
            object st;
            if (host == null || !host.StateStorage.TryGetValue(Key, out st)) return false;
            var d = st as Dance;
            if (d == null || d.Stage != 3) return false;
            d.Skip = true;
            return true;
        }

        private const string Key = "MvDance";

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var d = (Dance)state;
            host.StateStorage[Key] = d;
            var w = Mv.World(host);
            if (w == null) return;
            if (d.Stage == 5)
            {
                d.C.Now = time;
                FlamesTick(d, time.thisTickTimes);
                EndTick(d, time, time.thisTickTimes);
                d.C.RunLater(time.thisTickTimes);
                return;
            }
            w.DanceTicked = time.tickCount;
            int ms = time.thisTickTimes;
            d.C.W = w;
            d.C.Host = host;
            d.C.Ms = ms;
            d.C.Now = time;
            d.T += ms;
            d.StageT += ms;
            d.C.RunLater(ms);
            if (d.Fog != null) FogTick(host, w, d, time, ms);
            FlamesTick(d, ms);
            if (d.DancerIndex >= 0) CircleTick(d, ms);

            switch (d.Stage)
            {
                case 0:
                    if (!w.TutorialDone) return;
                    Appear(host, w, d, time);
                    break;
                case 1:
                    Intro(host, w, d, time);
                    break;
                case 2:
                    Between(host, w, d, time);
                    break;
                case 3:
                    RunPhase(host, w, d, time, ms);
                    break;
                case 4:
                    if (d.StageT >= 10400) Finish(host, w, d, time);
                    break;
            }
        }

        private void Appear(Entity host, MoonlightVillage w, Dance d, RealmTime time)
        {
            foreach (var id in Dancers)
            {
                var spot = MoonlightVillage.Rest[id];
                var e = w.Add(id, spot.X, spot.Y) as Enemy;
                if (e == null) continue;
                e.SetPresentationStyle("Idle", time);
                Guard(e, true);
                d.Cast[id] = e;
            }
            var left = Dancers.ToList();
            foreach (var first in w.PlanOrder.Count > 0 ? w.PlanOrder : new List<string> { w.StartAt })
            {
                string id = first == "kaguya" ? "MV Drummer Kaguya" : first == "miko" ? "MV Dancer Miko" : first == "genji" ? "MV Sage Genji" : null;
                if (id != null && left.Remove(id)) d.Order.Add(id);
            }
            while (left.Count > 0)
            {
                int i = Interregnum.Rand.Next(left.Count);
                d.Order.Add(left[i]);
                left.RemoveAt(i);
            }
            w.Order.Clear();
            w.Order.AddRange(d.Order.Select(Name));
            d.Stage = 1;
            d.StageT = 0;
            w.Stage = "intro";
            if (w.StartAt == "end" || w.StartAt == "fish") { Gather(host, w, d, time); Finish(host, w, d, time); }
        }

        private void Intro(Entity host, MoonlightVillage w, Dance d, RealmTime time)
        {
            bool quick = w.StartAt != "";
            int t = quick ? d.StageT + 6600 : d.StageT;
            Line(d, 1, t >= 6600, "MV Sage Genji", "A timeless ritual for the spirits before us...");
            Line(d, 2, t >= 8000, "MV Drummer Kaguya", "A great beat sounded through the ages...");
            Line(d, 3, t >= 9100, "MV Dancer Miko", "And the graceful dance of our patron god...");
            if (t >= 10600 && !d.Said.Contains(4))
            {
                d.Said.Add(4);
                foreach (var id in Dancers) Say(d, id, "Witness our form! Witness our grace! Witness the beauty, of the Moonlight Dance!");
                foreach (var e in d.Cast.Values) e.SetPresentationStyle("Walk", time);
            }
            if (t >= 10700 && !d.Said.Contains(5))
            {
                d.Said.Add(5);
                foreach (var p in w.Players.Values) Goto(p, MoonlightVillage.GatherX, MoonlightVillage.GatherY);
            }
            if (t >= 11400 && w.FloorState == 0 && d.Fog == null) w.Floor(1);
            if (t >= 13600 && d.Fog == null) Gather(host, w, d, time);
            if (t >= 13800 && w.FloorState == 1) w.Floor(2);
            if (t >= 17000) NextDancer(host, w, d, time);
        }

        private void Gather(Entity host, MoonlightVillage w, Dance d, RealmTime time)
        {
            if (d.Fog != null) return;
            for (int i = 0; i + 1 < MoonlightVillage.Boundary.Length; i += 2)
            {
                var f = w.Add("MV Arena Boundary", MoonlightVillage.Boundary[i], MoonlightVillage.Boundary[i + 1]);
                if (f != null) d.Fogs.Add(f);
            }
            d.Fog = new Mv.Every(3000, 3000);
            d.Aura = new Mv.Every(500);
        }

        private void FogTick(Entity host, MoonlightVillage w, Dance d, RealmTime time, int ms)
        {
            if (d.Fog.Due(ms) == 0) return;
            foreach (var p in w.Players.Values.ToList())
            {
                if (MoonlightVillage.InArena(p) || p.HasConditionEffect(ConditionEffects.Invincible)) continue;
                p.Damage(60, host, true);
                Mv.Give(p, ConditionEffectIndex.Sick, 5000);
                Mv.Give(p, ConditionEffectIndex.Silenced, 5000);
            }
        }

        private static void Goto(Player p, float x, float y)
        {
            p.ServerTeleport(x, y);
        }

        private void Line(Dance d, int key, bool due, string id, string text)
        {
            if (!due || d.Said.Contains(key)) return;
            d.Said.Add(key);
            Say(d, id, text);
        }

        private void Say(Dance d, string id, string text)
        {
            Enemy e;
            if (d.Cast.TryGetValue(id, out e)) Mv.Say(e, Name(id), text);
        }

        private static void Guard(Enemy e, bool on)
        {
            e.HpFloor = 1;
            e.ForceConditionEffect(ConditionEffectIndex.Invincible, on);
            e.ForceConditionEffect(ConditionEffectIndex.Invulnerable, on);
            e.ForceConditionEffect(ConditionEffectIndex.ArmorBroken, !on);
        }

        private void CircleTick(Dance d, int ms)
        {
            foreach (var kv in d.Cast)
            {
                if (kv.Value == d.C.Dancer || kv.Value.Owner == null) continue;
                if (SupportWalk(d, kv.Key, kv.Value, ms)) continue;
                var c = Circling[kv.Key];
                var at = Mv.Around(MoonlightVillage.CentreX, MoonlightVillage.CentreY, c[0], Array.IndexOf(Dancers, kv.Key) * 120 + c[1] * d.T / 1000.0);
                Mv.Walk(kv.Value, at.X, at.Y, 8, ms);
            }
        }

        private static bool SupportWalk(Dance d, string id, Entity e, int ms)
        {
            if (d.Stage != 3 || d.Phase == null || d.Phase.Lantern || d.SupportKind < 0 || d.Order[d.DancerIndex - 1] != id) return false;
            int t = d.C.PhaseT, k = d.SupportKind;
            const float cx = MoonlightVillage.CentreX, cy = MoonlightVillage.CentreY;
            if (k == 28 || k == 13 || k == 33) { Mv.Orbit(e, cx, cy, 8.5, 3.0, ms, -1); return true; }
            bool rings = k == 32 || k == 27;
            int leg = t < 4800 ? -1 : (t - 4800) / (rings ? 1 : 6000);
            if (leg < 0 || !rings && leg % 2 == 1) { Mv.Orbit(e, cx, cy, 9.0, 9.0 * 22 * Math.PI / 180, ms, -1); return true; }
            if (rings)
            {
                if (d.SupportTo == null || (Math.Abs(e.X - d.SupportTo.Value.X) < 0.01 && Math.Abs(e.Y - d.SupportTo.Value.Y) < 0.01))
                    d.SupportTo = Mv.Around(cx, cy, Mv.Random(3, 8), Mv.Random(0, 360));
            }
            else if (d.SupportLeg != leg)
            {
                d.SupportLeg = leg;
                d.SupportTo = Mv.Around(cx, cy, 9.0, Math.Atan2(e.Y - cy, e.X - cx) * 180 / Math.PI + 180);
            }
            Mv.Walk(e, d.SupportTo.Value.X, d.SupportTo.Value.Y, 3.0, ms);
            return true;
        }

        private void NextDancer(Entity host, MoonlightVillage w, Dance d, RealmTime time)
        {
            d.DancerIndex++;
            if (d.DancerIndex >= d.Order.Count)
            {
                d.Stage = 4;
                d.StageT = 0;
                w.Stage = "finale";
                return;
            }
            string id = d.Order[d.DancerIndex];
            d.C.Dancer = d.Cast.ContainsKey(id) ? d.Cast[id] : null;
            w.Dancer = Name(id);
            d.Phases.Clear();
            var damage = Pick(w, MvDances.Damage(id));
            var lantern = Pick(w, MvDances.Lantern(id));
            int pairs = d.DancerIndex == 0 ? 1 : 2;
            for (int i = 0; i < pairs; i++)
            {
                d.Phases.Add(damage[i % damage.Count]);
                d.Phases.Add(lantern[i % lantern.Count]);
            }
            if (d.DancerIndex == d.Order.Count - 1) d.Phases.Add(Finale(id));
            d.PhaseIndex = 0;
            string line = OpeningLine(d, id);
            if (line != null) Say(d, id, line);
            d.Stage = 2;
            d.StageT = 0;
            d.WaitMs = 1000;
            w.Stage = "between";
        }

        private static List<MvPhase> Pick(MoonlightVillage w, Func<MvPhase>[] pool)
        {
            var all = pool.Select(f => f()).OrderBy(p => Interregnum.Rand.Next()).ToList();
            var planned = w.Plan.Select(t => all.FirstOrDefault(p => p.Title == t)).Where(p => p != null).ToList();
            foreach (var p in planned) w.Plan.Remove(p.Title);
            return planned.Concat(all.Where(p => !planned.Contains(p))).ToList();
        }

        private static MvPhase Finale(string id)
        {
            var last = id == "MV Sage Genji" ? MvDances.TearsInTheRain() : id == "MV Drummer Kaguya" ? MvDances.LightWithinTheStorm() : new MikoPetalsCarriedByTheWind();
            last.AllAuras = true;
            return last;
        }

        private string OpeningLine(Dance d, string id)
        {
            string before = d.DancerIndex > 0 ? d.Order[d.DancerIndex - 1] : null;
            if (id == "MV Dancer Miko" && d.DancerIndex == 0)
                return "Our guests seem weary of the troubles behind them. Perhaps a display of natural elegance shall entertain them?";
            if (id == "MV Sage Genji" && d.DancerIndex == 0)
                return "What more could we ask from a brave audience willing to perform alongside us? Let us begin!";
            if (id == "MV Drummer Kaguya" && d.DancerIndex == 0) return "Let me start! I'll show these guests a thundering open act!";
            if (d.DancerIndex == 2)
            {
                if (id == "MV Drummer Kaguya") return "Watching the others before me has revitalized my soul. I will give it my all for the spirits here tonight!";
                if (id == "MV Sage Genji") return "The other dancers have paved the way to this final part of the festival. I will give it my all for the spirits here tonight!";
                if (id == "MV Dancer Miko") return "I am honored to be the final dancer. May my dance please the spirits that have gathered here tonight.";
            }
            if (d.DancerIndex == 1 && before == "MV Dancer Miko")
            {
                if (id == "MV Drummer Kaguya")
                    return Interregnum.Rand.Next(2) == 0 ? "That was a thrilling performance, I hope to be able to match the pace!" : "If you were moved by Miko's dance then you'll love mine!";
                if (id == "MV Sage Genji") return "Miko's dance is as gracious as ever, now bear witness to mine.";
            }
            if (d.DancerIndex == 1 && before == "MV Sage Genji" && id == "MV Dancer Miko")
                return "Genji has been honing his dance over time, but so have I!";
            if (d.DancerIndex == 1 && before == "MV Drummer Kaguya" && id == "MV Dancer Miko")
                return Interregnum.Rand.Next(2) == 0 ? "Kaguya has been honing her dance over time, but so have I!" : "Were you captivated by Kaguya's drum performance? I hope mine will prove adequate.";
            if (d.DancerIndex == 1 && before == "MV Drummer Kaguya" && id == "MV Sage Genji")
                return "Were you captivated by Kaguya's performance? I shall further aim to enhance the festival's atmosphere.";
            if (d.DancerIndex == 1 && before == "MV Sage Genji" && id == "MV Drummer Kaguya")
                return Interregnum.Rand.Next(2) == 0 ? "Did you enjoy Genji's performance? I shall get you up and moving with mine!" : "If you were moved by Genji's dance then you will be in awe of mine!";
            return null;
        }

        private void Between(Entity host, MoonlightVillage w, Dance d, RealmTime time)
        {
            if (d.StageT < d.WaitMs) return;
            StartPhase(host, w, d, time);
        }

        private void StartPhase(Entity host, MoonlightVillage w, Dance d, RealmTime time)
        {
            var ph = d.Phases[d.PhaseIndex];
            string id = d.Order[d.DancerIndex];
            d.Phase = ph;
            d.Finale = d.DancerIndex == d.Order.Count - 1 && d.PhaseIndex == d.Phases.Count - 1;
            ph.Bind(d.C);
            d.C.PhaseT = 0;
            d.Steps = 0;
            d.Charge = d.StepSum = 0;
            d.LanternMs = d.StepTicks = 0;
            d.Skip = false;
            var dancer = d.C.Dancer as Enemy;
            if (dancer != null)
            {
                dancer.SetPresentationStyle("MobileAttack", time);
                if (ph.Lantern) Guard(dancer, true);
                else
                {
                    Guard(dancer, false);
                    dancer.HP = dancer.MaxHP;
                    dancer.UpdateCount++;
                }
                d.LastHP = dancer.HP;
            }
            if (ph.Lantern)
            {
                d.C.Lantern = w.Add("MV Lantern System", MoonlightVillage.CentreX, MoonlightVillage.CentreY);
                if (d.C.Lantern != null) d.C.Lantern.SetPresentationStyle("UnLit", time);
                w.LanternStyle = "UnLit";
                Tint(w, MvDances.Tint(id, d.Finale), true);
            }
            StartSupport(d);
            ph.Start(time);
            w.ShowBar(ph.Title, BarSteps);
            d.Stage = 3;
            d.StageT = 0;
            w.Stage = (ph.Lantern ? "danmaku:" : "damage:") + ph.Title;
            int lanternIndex = d.Phases.Take(d.PhaseIndex + 1).Count(p => p.Lantern);
            if (ph.Lantern && !d.Finale && d.DancerIndex == 2 && lanternIndex == 1)
            {
                if (id == "MV Sage Genji") Say(d, id, "Your tenacity is admirable. I will honour you with my own fervour!");
                if (id == "MV Drummer Kaguya") Say(d, id, "You have done well to reach this point, now show me what you've got!");
                if (id == "MV Dancer Miko") Say(d, id, "You have my praise for making it this far.");
            }
            if (ph.Lantern && d.DancerIndex == 1 && lanternIndex == 2)
            {
                if (id == "MV Drummer Kaguya") Say(d, id, "As my part in the festival draws to a close, my wish is to have invigorated your spirit!");
                if (id == "MV Sage Genji") Say(d, id, "My section of the festival is almost over. I hope my contribution refreshed your spirit.");
                if (id == "MV Dancer Miko") Say(d, id, "My role in the festival will soon finish. My wish is that you were inspired by my dance.");
            }
            if (d.Finale) d.C.After(200, () => { foreach (var c in Dancers) Say(d, c, "Let us begin the final dance!"); });
            d.StagesSent = 0;
            FinaleStages(w, d);
        }

        private static void FinaleStages(MoonlightVillage w, Dance d)
        {
            if (!d.Finale || d.Phase == null) return;
            var at = MvDances.Stages(d.Phase.Title);
            for (; d.StagesSent < at.Length && d.C.PhaseT >= at[d.StagesSent]; d.StagesSent++)
                w.Behavior(MvDances.StageNames[d.StagesSent], d.C.Dancer != null ? d.C.Dancer.Id : 0, MvDances.StageColours[d.StagesSent]);
        }

        private void RunPhase(Entity host, MoonlightVillage w, Dance d, RealmTime time, int ms)
        {
            var ph = d.Phase;
            d.C.PhaseT += ms;
            FinaleStages(w, d);
            ph.Tick(time);
            int steps;
            if (ph.Lantern)
            {
                Auras(w, d, ph, ms);
                steps = LanternTick(w, d, time, ms);
            }
            else
            {
                Support(d, time, ms);
                steps = DamageTick(d, ms);
            }
            if (d.Skip) steps = BarSteps;
            if (steps > d.Steps)
            {
                d.Steps = Math.Min(BarSteps, steps);
                w.StepBar(d.Steps);
                var e = d.C.Dancer as Enemy;
                if (!ph.Lantern && e != null && e.MaxHP > 0)
                {
                    e.HP = Math.Max(1, (int)(e.MaxHP * (1 - d.Steps / (double)BarSteps)));
                    e.UpdateCount++;
                    d.LastHP = e.HP;
                }
            }
            if (d.Steps >= BarSteps) EndPhase(host, w, d, time);
        }

        private int DamageTick(Dance d, int ms)
        {
            if (d.Steps == 0) return 1;
            var e = d.C.Dancer as Enemy;
            if (e == null || e.MaxHP <= 0) return 1 + d.C.PhaseT / 1000;
            if (e.MaxHP != d.LastMaxHP) { d.LastMaxHP = e.MaxHP; d.LastHP = e.HP; }
            for (d.LanternMs += ms; d.LanternMs >= DamageTickMs; d.LanternMs -= DamageTickMs)
            {
                d.Charge += Math.Max(0, d.LastHP - e.HP) + e.MaxHP * PassiveShare * DamageTickMs / 1000;
                d.LastHP = e.HP;
                if (d.Charge < e.MaxHP * StepShare) continue;
                d.Charge = 0;
                d.LanternMs -= DamageTickMs;
                return d.Steps + 1;
            }
            return d.Steps;
        }

        private static readonly Dictionary<string, int[]> SupportKinds = new Dictionary<string, int[]>
        {
            { "MV Dancer Miko", new[] { 32, 31, 33 } }, { "MV Drummer Kaguya", new[] { 26, 27, 28 } }, { "MV Sage Genji", new[] { 11, 13 } }
        };

        private void StartSupport(Dance d)
        {
            d.SupportT = 0;
            d.SupportCount = 0;
            d.SupportLeg = -1;
            d.SupportTo = null;
            d.C.W.SupportKind = 0;
            if (d.DancerIndex <= 0 || d.Phase == null || d.Phase.Lantern) { d.SupportKind = -1; return; }
            var kinds = SupportKinds[d.Order[d.DancerIndex - 1]];
            d.SupportKind = kinds[Interregnum.Rand.Next(kinds.Length)];
            d.C.W.SupportKind = d.SupportKind;
        }

        private void Support(Dance d, RealmTime time, int ms)
        {
            if (d.SupportKind < 0) return;
            Enemy e;
            if (!d.Cast.TryGetValue(d.Order[d.DancerIndex - 1], out e)) return;
            bool quartet = d.SupportKind == 33 || d.SupportKind == 13;
            int start = d.SupportKind == 33 ? 2000 : d.SupportKind == 13 ? 2200 : d.SupportKind == 28 ? 2620 : 5000;
            d.SupportT += ms;
            if (d.SupportT < start) return;
            int t = d.SupportT - start, cycle = t % 12000;
            bool rings = d.SupportKind == 32 || d.SupportKind == 27;
            int group = rings ? 3 : d.SupportKind == 11 ? 5 : 6;
            int due = quartet ? t / 2400 + 1 : d.SupportKind == 28 ? t / 2420 + 1
                : (t / 12000) * group + Math.Min(group, cycle / (rings ? 2000 : 1000) + 1);
            double bearing = Math.Atan2(e.Y - MoonlightVillage.CentreY, e.X - MoonlightVillage.CentreX) * 180 / Math.PI;
            for (; d.SupportCount < due; d.SupportCount++)
            {
                if (d.SupportKind == 28) { Mv.Volley(e, time, 28, 2, 32, bearing + 164); Mv.Volley(e, time, 28, 2, 32, bearing - 16); }
                else if (rings) { if (d.SupportCount % 2 == 0) Mv.Volley(e, time, d.SupportKind, 5, 72, bearing + 36); else Mv.Volley(e, time, d.SupportKind, 4, 90, bearing + 45); }
                else if (quartet) Mv.Volley(e, time, d.SupportKind, 4, 32, bearing + 164);
                else
                {
                    if (d.SupportCount % group == 0) d.SupportBearing = bearing + 90;
                    Mv.Volley(e, time, d.SupportKind, 2, 180, d.SupportBearing);
                }
            }
        }

        private void Auras(MoonlightVillage w, Dance d, MvPhase ph, int ms)
        {
            if (d.Aura.Due(ms) == 0) return;
            string id = d.Order[d.DancerIndex];
            foreach (var p in w.Players.Values)
            {
                if (ph.AllAuras || id == "MV Dancer Miko") { Mv.Give(p, ConditionEffectIndex.Sick, 1000); Mv.Give(p, ConditionEffectIndex.Drought, 1000); }
                if (ph.AllAuras || id == "MV Drummer Kaguya") { p.ActivePet?.PetStasis(1000); Mv.Give(p, ConditionEffectIndex.InCombat, 1000); }
                if (ph.AllAuras || id == "MV Sage Genji") { Mv.Give(p, ConditionEffectIndex.Silenced, 1000); Mv.Give(p, ConditionEffectIndex.InCombat, 1000); }
            }
        }

        internal static string GlowFor(double meanCharge)
        {
            return meanCharge < 6000 ? "UnLit" : meanCharge < 14000 ? "LowLit" : meanCharge < 22000 ? "HalfLit" : "MaxLit";
        }

        private int LanternTick(MoonlightVillage w, Dance d, RealmTime time, int ms)
        {
            var lantern = d.C.Lantern as Enemy;
            if (lantern == null) return d.Steps;
            if (d.Aura.Count % 2 == 0)
                foreach (var p in Mv.Near(w, lantern.X, lantern.Y, Near))
                {
                    Mv.Give(p, ConditionEffectIndex.Healing, 1000);
                    if (p.HasConditionEffect(ConditionEffects.Bleeding)) Mv.Give(p, ConditionEffectIndex.Bleeding, 0);
                }
            int steps = d.Steps;
            for (d.LanternMs += ms; d.LanternMs >= LanternTickMs; d.LanternMs -= LanternTickMs)
            {
                double sum = 0;
                int n = 0;
                foreach (var p in w.Players.Values)
                {
                    double dx = p.X - lantern.X, dy = p.Y - lantern.Y, dist = Math.Sqrt(dx * dx + dy * dy);
                    sum += dist <= Close ? CloseCharge : dist <= Near ? NearCharge : 0;
                    n++;
                }
                double charge = n == 0 ? 0 : sum / n, add = Math.Max(PassiveCharge, charge);
                d.StepSum += charge;
                d.StepTicks++;
                d.Charge += add;
                int hp = (int)d.Charge;
                if (d.Charge >= StepCharge)
                {
                    steps++;
                    d.Charge = 0;
                    hp = (int)add;
                    string glow = GlowFor(d.StepSum / d.StepTicks);
                    d.StepSum = 0;
                    d.StepTicks = 0;
                    d.C.After(1, () =>
                    {
                        if (lantern.Owner == null || lantern.PresentationStyle == glow) return;
                        lantern.SetPresentationStyle(glow, d.C.Now);
                        w.LanternStyle = glow;
                    });
                }
                if (hp != lantern.HP) { lantern.HP = Math.Max(1, hp); lantern.UpdateCount++; }
            }
            return steps;
        }

        private static void Tint(MoonlightVillage w, uint rgb, bool fadeIn)
        {
            for (int i = 0; i < (fadeIn ? 20 : 10); i++)
            {
                int pct = fadeIn ? 2 + 2 * i : 36 - 4 * i;
                float duration = fadeIn ? (i == 19 ? 500f : 1f) : (i == 9 ? 500f : 1f);
                var pkt = new ShowEffectPacket { EffectType = EffectType.Overlay, Color = new ARGB(((uint)Math.Max(0, pct) << 24) | (pct <= 0 ? 0 : rgb)), Duration = duration };
                w.Timers.Add(new WorldTimer(i * 200, (world, t) => world.BroadcastPacket(pkt, null)));
            }
        }

        private static readonly double[] FirstDamageTimers = { 21.0, 26.0, 32.2 }, SecondDamageTimers = { 22.3, 27.3, 33.2 },
            LanternTimers = { 39.3, 45.4, 55 }, FinaleTimers = { 39.3, 40.4, 41.4 };

        internal static int FlamesFor(bool lantern, double secs, bool secondDamage = false, bool finale = false)
        {
            if (secs > 90) return 0;
            var timers = finale ? FinaleTimers : lantern ? LanternTimers : secondDamage ? SecondDamageTimers : FirstDamageTimers;
            return Math.Max(2, 8 - 2 * timers.Count(t => secs > t));
        }

        private void AddFlames(MoonlightVillage w, Dance d, int n, RealmTime time)
        {
            double a0 = Mv.Random(0, 360);
            for (int i = 0; i < n; i++)
            {
                var e = w.Add("MV Total Counter", MoonlightVillage.CentreX, MoonlightVillage.CentreY);
                if (e == null) continue;
                double a = (a0 + 360.0 * i / n) * Math.PI / 180;
                Mv.Place(e, new Position { X = MoonlightVillage.CentreX + (float)(0.1 * Math.Cos(a)), Y = MoonlightVillage.CentreY + (float)(0.1 * Math.Sin(a)) });
                d.Flames.Add(new Flame { E = e, R = Mv.Random(9.4, 12.6), Speed = Mv.Random(1.6, 3.3), Style = FlameStyles[Interregnum.Rand.Next(FlameStyles.Length)] });
                e.SetPresentationStyle(d.Flames[d.Flames.Count - 1].Style, time);
            }
        }

        private void FlamesTick(Dance d, int ms)
        {
            for (int i = d.Flames.Count - 1; i >= 0; i--)
            {
                var f = d.Flames[i];
                if (f.E.Owner == null) { d.Flames.RemoveAt(i); continue; }
                if (f.Home) Mv.Walk(f.E, MoonlightVillage.CentreX, MoonlightVillage.CentreY, f.Speed, ms);
                else Mv.Orbit(f.E, MoonlightVillage.CentreX, MoonlightVillage.CentreY, f.R, f.Speed, ms, 1);
            }
        }

        private void EndTick(Dance d, RealmTime time, int ms)
        {
            foreach (var wi in d.Wisps) Mv.Orbit(wi.E, wi.Cx, wi.Cy, 3.65, 2.23, ms, wi.Dir);
            d.FireflyMs += ms;
            for (; d.FireflyMs >= 200; d.FireflyMs -= 200)
                foreach (var e in d.Fireflies)
                    Mv.Place(e, new Position { X = e.X + 0.45f * Interregnum.Rand.Next(-1, 2), Y = e.Y + 0.45f * Interregnum.Rand.Next(-1, 2) });
            if (!d.Walking) return;
            foreach (var kv in d.Homes.ToList())
                if (Mv.Walk(kv.Key, kv.Value.X, kv.Value.Y, 3.5, ms))
                {
                    kv.Key.SetPresentationStyle("Idle", time);
                    d.Homes.Remove(kv.Key);
                }
            Talk(d);
        }

        private const double TalkRange = 6.4;
        private const string UmiName = "Village Girl Umi";
        private static readonly Dictionary<string, string[]> Talks = new Dictionary<string, string[]>
        {
            { "MV Dancer Miko", new[] { "Your form and attention to our dance has piqued my interest. It would be a pleasure for us to exchange some words.", null } },
            { "MV Drummer Kaguya", new[] { "A festival as lively as this really puts me in the mood for talking. Whaddya say?",
                "That energy... that lust for battle! How do such little people like you hold so much vigor? I look forward to our rematch!" } },
            { "MV Sage Genji", new[] { "Good evening, young spirits. Would you like to talk?",
                "I once was a warrior monk, who trained in the northern mountains. I spoke out against evil and immoral acts in the castle up high, only to be silenced by a man I trusted to listen." } }
        };

        private void Talk(Dance d)
        {
            foreach (var kv in d.Cast)
            {
                var e = kv.Value;
                if (e.Owner == null || d.Homes.ContainsKey(e) || d.Answered.Contains(kv.Key)) continue;
                bool yes = Mv.Heard(e);
                if (!d.Talked.Contains(kv.Key))
                {
                    if (Mv.NearestPlayer(e, TalkRange) == null) continue;
                    d.Talked.Add(kv.Key);
                    Mv.Say(e, Name(kv.Key), Talks[kv.Key][0]);
                }
                else if (yes && Talks[kv.Key][1] != null)
                {
                    d.Answered.Add(kv.Key);
                    Mv.Say(e, Name(kv.Key), Talks[kv.Key][1], 10);
                }
            }
            var umi = Mv.World(d.C.Host)?.Find("MV Kitsune Umi");
            if (umi == null || Mv.World(umi).Fishing.Stage != "" || d.UmiTalked || Mv.NearestPlayer(umi, TalkRange) == null) return;
            d.UmiTalked = true;
            Mv.Say(umi, UmiName, "I saw how you did out there! Usually people just die and go all grumpy into the spirit realm. But you didn't! Congratulations!");
            d.C.After(6000, () => Mv.Say(umi, UmiName, "How did you find tonight's performance? It looked extremely fun, I couldn't help cheering you on!"));
            d.C.After(11000, () => Mv.Say(umi, UmiName, "Did you have a favourite dancer?"));
            d.C.After(26000, () => Mv.Say(umi, UmiName, "Well, I best not hold you up here. Go on and enjoy tonight's festival!"));
        }

        private void EndFog(MoonlightVillage w, Dance d)
        {
            if (d.Fog == null && d.Fogs.Count == 0) return;
            foreach (var f in d.Fogs) Mv.Remove(f);
            d.Fogs.Clear();
            d.Fog = null;
            w.Floor(1);
            d.C.After(2400, () => w.Floor(0));
            d.C.After(4400, () => { foreach (var f in d.Flames) f.Home = true; });
        }

        private void EndPhase(Entity host, MoonlightVillage w, Dance d, RealmTime time)
        {
            var ph = d.Phase;
            ph.End(time);
            foreach (var h in d.C.Helpers) Mv.Remove(h);
            d.C.Helpers.Clear();
            d.C.Later.Clear();
            Mv.Remove(d.C.Lantern);
            d.C.Lantern = null;
            w.LanternStyle = "";
            w.HideBar();
            string id = d.Order[d.DancerIndex];
            double secs = d.C.PhaseT / 1000.0;
            int flames = FlamesFor(ph.Lantern, secs, !ph.Lantern && d.PhaseIndex >= 2, d.Finale);
            w.Spirits += flames;
            w.PhasesDone.Add(ph.Title + ":" + (int)secs + "s:" + flames);
            d.C.After(200, () => AddFlames(w, d, flames, d.C.Now));
            var dancer = d.C.Dancer as Enemy;
            if (dancer != null) { Guard(dancer, true); dancer.SetPresentationStyle("Idle", time); }
            if (ph.Lantern)
            {
                Tint(w, MvDances.Tint(id, d.Finale), false);
                foreach (var p in w.Players.Values) { Mv.Give(p, ConditionEffectIndex.Healing, 3000); Mv.Give(p, ConditionEffectIndex.Energized, 3000); }
            }
            d.PhaseIndex++;
            d.Stage = 2;
            d.StageT = 0;
            w.Stage = "between";
            if (d.Finale)
            {
                d.Stage = 4;
                w.Stage = "finale";
                d.C.After(400, () => Say(d, "MV Sage Genji", "This concludes the Moonlight Dance."));
                d.C.After(600, () => EndFog(w, d));
                d.C.After(4400, () => Say(d, "MV Dancer Miko", "Thank you all for coming tonight."));
                d.C.After(8400, () => Say(d, "MV Drummer Kaguya", "We hope to perform for you again in the next festival!"));
                return;
            }
            if (d.PhaseIndex >= d.Phases.Count)
            {
                if (d.DancerIndex == 0 && id == "MV Dancer Miko")
                    d.C.After(4800, () => Say(d, id, "Our time together will close soon. Fear not, for this is just the opening act."));
                if (d.DancerIndex == 0 && id == "MV Sage Genji")
                    d.C.After(5000, () => Say(d, id, "Our guests are quite tenacious, my friends! Let us close this opening act, and see where the tide leads us next!"));
                if (d.DancerIndex == 1 && id == "MV Drummer Kaguya")
                    d.C.After(2600, () => Say(d, id, "You're full of surprises! The final act is now upon us."));
                if (d.DancerIndex == 1 && id == "MV Sage Genji")
                    d.C.After(2600, () => Say(d, id, "Our final dancer will now greet you, please enjoy the final performances."));
                if (d.DancerIndex == 1 && id == "MV Dancer Miko")
                    d.C.After(2600, () => Say(d, id, "You have made it to the final act, but it shall be the most demanding yet!"));
                d.C.Dancer = null;
                d.Stage = 6;
                d.C.After(9000, () => { if (d.Stage == 6) NextDancer(host, w, d, d.C.Now); });
                return;
            }
            if (d.PhaseIndex == d.Phases.Count - 1 && d.DancerIndex == d.Order.Count - 1)
            {
                d.C.After(id == "MV Drummer Kaguya" ? 2800 : 2700, () => Say(d, id, "My final dance will now bring this festival to a close!"));
                d.C.After(5500, () => { foreach (var c in Dancers) Say(d, c, "By the grace of our patron Goddess..."); });
                d.WaitMs = 7300;
                return;
            }
            if (!ph.Lantern && d.DancerIndex == 0 && id == "MV Dancer Miko")
            {
                d.C.After(200, () => Say(d, id, "The spirits are reacting well with your movement."));
                d.C.After(4200, () => Say(d, id, "Focus and remain at peace, for the danmaku dance shall begin."));
            }
            if (!ph.Lantern && d.DancerIndex == 0 && id == "MV Sage Genji")
            {
                d.C.After(200, () => Say(d, id, "Your performance has brought out curious spirit seeking to follow along with us!"));
                d.C.After(4200, () => Say(d, id, "A danmaku dance may be what we need to lift this festival!"));
            }
            d.WaitMs = ph.Lantern ? 5400 : 5200;
        }

        private void Finish(Entity host, MoonlightVillage w, Dance d, RealmTime time)
        {
            if (d.Stage == 5) return;
            d.Stage = 5;
            w.Stage = "done";
            w.HideBar();
            EndFog(w, d);
            foreach (var f in d.Flames)
            {
                Mv.Remove(f.E);
                var wisp = w.Add("MV Festival Wisp", 55.5f, 113.5f);
                if (wisp == null) continue;
                double a = Mv.Random(0, 2 * Math.PI), r = Mv.Random(0, 2.5), b = Mv.Random(0, 2 * Math.PI);
                var wi = new Wisp { E = wisp, Cx = 55.5f + (float)(r * Math.Cos(a)), Cy = 113.5f + (float)(r * Math.Sin(a)), Dir = Interregnum.Rand.Next(2) == 0 ? 1 : -1 };
                Mv.Place(wisp, new Position { X = wi.Cx + (float)(3.65 * Math.Cos(b)), Y = wi.Cy + (float)(3.65 * Math.Sin(b)) });
                if (f.Style != null) wisp.SetPresentationStyle(f.Style, time);
                d.Wisps.Add(wi);
            }
            d.Flames.Clear();
            w.Add("MV Festival Yagura", 55.5f, 113.5f);
            foreach (float x in new[] { 53.5f, 57.5f })
                foreach (float y in new[] { 111.5f, 115.5f })
                    w.Add("MV Festival Lanterns", x, y);
            for (int i = 0; i < MoonlightVillage.Fireflies.Length; i += 2)
            {
                var fly = w.Add("MV Firefly", MoonlightVillage.Fireflies[i], MoonlightVillage.Fireflies[i + 1]);
                if (fly != null) d.Fireflies.Add(fly);
            }
            int tier = w.Spirits >= 78 ? 4 : w.Spirits >= 58 ? 3 : w.Spirits >= 40 ? 2 : w.Spirits >= 2 ? 1 : 3;
            w.LootTier = tier;
            string loot = "MV Regular Loot " + tier;
            var chest = w.Add(loot, MoonlightVillage.CentreX + 2.5f, MoonlightVillage.CentreY + 2.9f) as Enemy;
            if (chest != null)
            {
                foreach (var e in d.Cast.Values) chest.DamageCounter.Absorb(e.DamageCounter);
                var hitters = chest.DamageCounter.GetPlayerData().Select(h => h.Item1).ToList();
                string last = d.Order.Count > 0 ? d.Order[d.Order.Count - 1] : null;
                string exalt = last == "MV Sage Genji" ? "Moonlight Life Exaltation" : last == "MV Drummer Kaguya" ? "Moonlight Mana Exaltation" : last == "MV Dancer Miko" ? "Moonlight Attack Exaltation" : null;
                if (exalt != null)
                {
                    var banner = Entity.Resolve(host.Manager, exalt) as Enemy;
                    if (banner != null) foreach (var p in hitters) p.ExaltationKill(banner);
                }
                var done = w.Add("MV Dungeon Complete", MoonlightVillage.CentreX, MoonlightVillage.CentreY) as Enemy;
                if (done != null)
                {
                    ModSpawnOnDeath.Death(done, chest.DamageCounter.GetPlayerData(), exalt == null ? null
                        : exalt == "Moonlight Life Exaltation" ? "ExaltationBanner_LIFE" : exalt == "Moonlight Mana Exaltation" ? "ExaltationBanner_MANA" : "ExaltationBanner_ATT");
                    Mv.Remove(done);
                }
                chest.Death(time);
            }
            var extra = w.Add("MV Extra Loot " + tier, MoonlightVillage.CentreX + 2.5f, MoonlightVillage.CentreY + 2.9f) as Enemy;
            if (extra != null) extra.Death(time);
            w.LootOpened = loot + "," + "MV Extra Loot " + tier;
            foreach (var e in d.Cast.Values) { Guard(e, true); e.SetPresentationStyle("Idle", time); }
            w.OpenStairs();
            d.C.After(10100, () => w.Add("Gate of Departure", MoonlightVillage.CentreX, MoonlightVillage.CentreY + 3));
            var homes = new List<Position> { new Position { X = 67.5f, Y = 118.5f }, new Position { X = 44.5f, Y = 107.5f }, new Position { X = 50.5f, Y = 149.5f } };
            foreach (var e in d.Cast.Values)
            {
                if (homes.Count == 0) break;
                int k = Interregnum.Rand.Next(homes.Count);
                d.Homes[e] = homes[k];
                homes.RemoveAt(k);
            }
            var umi = w.Find("MV Kitsune Umi");
            if (umi != null && (w.StartAt == "fish" || w.StartAt != "end" && Interregnum.Rand.Next(2) == 0)) MvFishing.Open(w, umi);
            else if (umi != null) Mv.Place(umi, new Position { X = 195.5f, Y = 113.5f });
            d.C.After(2200, () => { d.Walking = true; foreach (var e in d.Homes.Keys) e.SetPresentationStyle("Walk", d.C.Now); });
        }
    }

    internal class MvHeard : Behavior
    {
        internal static readonly object Key = new object();

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { host.StateStorage[Key] = true; }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class MvDancerHealth : Behavior
    {
        private const int MostPlayers = 14;

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null || host.Owner == null) return;
            host.StateStorage[HeroicHealthScale.Key] = true;
            int players = Math.Min(MostPlayers, Math.Max(1, host.Owner.Players.Count));
            if (state != null && (int)state == players) return;
            state = players;
            int max = (int)((long)enemy.BaseMaxHP * players / MostPlayers);
            if (max == enemy.MaxHP || enemy.MaxHP <= 0) return;
            enemy.HP = (int)Math.Max(1, (long)enemy.HP * max / enemy.MaxHP);
            enemy.MaxHP = max;
            enemy.UpdateCount++;
        }
    }

    internal class MvIdle : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
