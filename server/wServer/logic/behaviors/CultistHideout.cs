using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal static class Cult
    {
        public const string Controller = "LH Cult Controller", Portrait = "LH Cult Portrait", Circle = "LH Cultists Spawner",
            Malus = "LH Malus", Malus2 = "LH Malus 2", Molek = "LH Molek", Flame = "LH Molek Flame", Balaam = "LH Balaam";
        public static readonly string[] Five = { "LH Malus", "LH Argus", "LH Gaius", "LH Basaran", "LH Dirge" };
        public static readonly string[] Followers = { "Red", "Blue", "Yellow", "White", "Purple" };
        public const double Room = 20.5;

        public const string Normal = "", Alt1 = "SetAlt1", Alt2 = "SetAlt2", Alt3 = "SetAlt3", Alt4 = "SetAlt4", Alt5 = "SetAlt5",
            Alt6 = "SetAlt6", Alt7 = "SetAlt7", Alt12 = "SetAlt12";

        public static readonly double[][] Circle8 = Ring(8, 1.0, 0);
        public static readonly double[][] Pentagon = Ring(5, 1.0, 90);
        public static readonly double[][] Triangle =
            { new[] { 0.0, -1.0 }, new[] { 0.0, 0.0 }, new[] { 0.0, 1.0 }, new[] { 0.5, -0.5 }, new[] { 0.5, 0.5 }, new[] { 1.0, 0.0 } };
        public static readonly double[][] Cross =
        {
            new[] { 0.0, 0.0 }, new[] { 0.5, 0.5 }, new[] { 0.5, -0.5 }, new[] { -0.5, 0.5 }, new[] { -0.5, -0.5 },
            new[] { 1.0, 1.0 }, new[] { 1.0, -1.0 }, new[] { -1.0, 1.0 }, new[] { -1.0, -1.0 }
        };
        public static readonly double[][] Square =
        {
            new[] { 1.0, 1.0 }, new[] { 1.0, 0.0 }, new[] { 1.0, -1.0 }, new[] { 0.0, 1.0 }, new[] { 0.0, -1.0 },
            new[] { -1.0, 1.0 }, new[] { -1.0, 0.0 }, new[] { -1.0, -1.0 }
        };

        private static double[][] Ring(int n, double r, double first)
        {
            var pts = new double[n][];
            for (int i = 0; i < n; i++)
            {
                double a = (first + 360.0 * i / n) * Math.PI / 180;
                pts[i] = new[] { Math.Round(r * Math.Cos(a), 4), Math.Round(r * Math.Sin(a), 4) };
            }
            return pts;
        }

        public static void Shape(Entity host, int id, double[][] pts, double turn, double aim, int count, double gap, RealmTime time,
            double ox, double oy, bool turning = false)
        {
            double r = turn * Math.PI / 180, c = Math.Cos(r), s = Math.Sin(r);
            foreach (double[] p in pts)
                LibraryShots.Fire(host, id, ox + p[0] * c - p[1] * s, oy + p[0] * s + p[1] * c, aim, time, count, gap, turning: turning);
        }

        public static void Say(Entity host, string text, int bubble)
        {
            host.Owner?.BroadcastPacket(new TextPacket
            {
                Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.ObjectId), ObjectId = host.Id, Stars = -1, BubbleTime = (byte)bubble,
                Recipient = "", Text = text, CleanText = ""
            }, null);
        }

        public static void Style(Entity host, string style, RealmTime time)
        {
            host.SetPresentationStyle(style, time);
        }

        public static void Invincible(Entity host, bool on)
        {
            LibraryShots.Condition(host, ConditionEffectIndex.Invincible, on);
        }

        public static void Invulnerable(Entity host, bool on)
        {
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, on);
        }

        public static Entity Nearest(Entity host, double range)
        {
            return host.GetNearestEntity(range, null);
        }

        public static double Aim(Entity host, double range, double x, double y, double otherwise = 90)
        {
            Entity p = Nearest(host, range);
            return p == null ? otherwise : Math.Atan2(p.Y - y, p.X - x) * 180 / Math.PI;
        }

        public static bool InRoom(Entity e, double cx, double cy, double margin = 0)
        {
            return Math.Abs(e.X - cx) <= Room - margin && Math.Abs(e.Y - cy) <= Room - margin;
        }

        public static IEnumerable<Entity> Named(World w, string name)
        {
            foreach (var e in w.Enemies.Values)
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == name && e.Owner != null) yield return e;
            foreach (var e in w.StaticObjects.Values)
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == name && e.Owner != null) yield return e;
        }

        public static bool StepTo(Entity host, double tx, double ty, double speed, RealmTime time)
        {
            double dx = tx - host.X, dy = ty - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.01) return true;
            double step = speed * time.thisTickTimes / 1000.0;
            if (step >= d) host.Move((float)tx, (float)ty);
            else host.Move((float)(host.X + dx / d * step), (float)(host.Y + dy / d * step));
            host.UpdateCount++;
            return step >= d;
        }

        public static double[] Hop(Entity host, double cx, double cy, Random random, int minSteps = 1, int maxSteps = 4)
        {
            for (int tries = 0; tries < 24; tries++)
            {
                int dir = random.Next(8), steps = random.Next(minSteps, maxSteps + 1);
                double a = dir * Math.PI / 4, tx = host.X, ty = host.Y;
                bool ok = true;
                for (int k = 0; k < steps && ok; k++)
                {
                    tx += Math.Round(Math.Cos(a), 4) * 1.8;
                    ty += Math.Round(Math.Sin(a), 4) * 1.8;
                    ok = Math.Abs(tx - cx) <= Room - 1.5 && Math.Abs(ty - cy) <= Room - 1.5 && host.Owner.IsPassable((int)tx, (int)ty);
                }
                if (ok) return new[] { tx, ty };
            }
            return new double[] { host.X, host.Y };
        }

        private static readonly ConditionalWeakTable<World, CultFight.Fight> fights = new ConditionalWeakTable<World, CultFight.Fight>();

        public static CultFight.Fight FightIn(World w)
        {
            CultFight.Fight f;
            return w != null && fights.TryGetValue(w, out f) ? f : null;
        }

        public static void Register(World w, CultFight.Fight f)
        {
            fights.Remove(w);
            fights.Add(w, f);
        }

        private static readonly ConditionalWeakTable<Entity, object> raised = new ConditionalWeakTable<Entity, object>();
        public static void MarkRaised(Entity e) { raised.Add(e, true); }
        public static bool Raised(Entity e) { object o; return raised.TryGetValue(e, out o); }
    }

    internal class CultFight : Behavior
    {
        public enum Stage { Waiting, Intro, Round, RoundOver, Molek, AfterMolek, Balaam, AfterBalaam, Combine, Final, Over }

        public sealed class Fight
        {
            public readonly Entity[] Raised = new Entity[4];
            public double CX, CY;
            public Stage Stage;
            public long At;
            public int Round;
            public double Threshold;
            public readonly Dictionary<string, CultistBoss.Cultist> Bosses = new Dictionary<string, CultistBoss.Cultist>();
            public Entity Demon, Final;
            public bool Said, Hidden, Shown, Walked, Sacrificed, Removed, Summoned, CirclesShown;
            public long LastDone, FinalAt, NextWave;
            public int Waves;
            public readonly HashSet<string> SaidLines = new HashSet<string>();
            public Random Random => wServer.logic.Behavior.Random;
        }

        private static readonly double[] Cuts = { 0.85, 0.65, 0.25 };

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight { CX = host.X, CY = host.Y };
            state = f;
            Cult.Register(host.Owner, f);
            Cult.Invincible(host, true);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            if (f == null || host.Owner == null) return;
            long now = time.tickTimes, t = now - f.At;
            switch (f.Stage)
            {
                case Stage.Waiting:
                    foreach (var p in host.Owner.Players.Values)
                        if (Cult.InRoom(p, f.CX, f.CY))
                        {
                            foreach (var e in Cult.Named(host.Owner, Cult.Portrait).ToList()) host.Owner.LeaveWorld(e);
                            Go(f, Stage.Intro, now);
                            return;
                        }
                    break;
                case Stage.Intro:
                    Line(f, t, 2400, "LH Argus", "What is this?", 2);
                    Line(f, t, 2600, "LH Gaius", "Intruders?!", 2);
                    Line(f, t, 2800, "LH Basaran", "Have they finally found us?", 2);
                    Line(f, t, 3000, "LH Dirge", "So there are still wandering souls in those accursed halls...", 2);
                    Line(f, t, 5400, "LH Malus", "SILENCE!", 10);
                    Line(f, t, 7400, "LH Malus", "These people are here to destroy us, followers of Azamoth! We cannot allow this to happen!", 2);
                    if (t >= 10600) StartRound(f, 1, now);
                    break;
                case Stage.Round:
                    bool allDone = true;
                    foreach (var c in f.Bosses.Values)
                        if (!c.Done) { allDone = false; break; }
                    if (allDone)
                    {
                        f.LastDone = now;
                        Go(f, Stage.RoundOver, now);
                    }
                    break;
                case Stage.RoundOver:
                    if (f.Round == 1) Line(f, t, 600, "LH Malus", "Deities of the underworld, grant us a champion to fight for us!", 2);
                    else if (f.Round == 3) Line(f, t, 600, "LH Malus", "Azamoth, we require the assistance of another warrior so that we may bring glory to you!", 2);
                    else
                    {
                        Line(f, t, 800, "LH Malus", "Argus, Gaius, Basaran, Dirge, we must combine our powers!", 10);
                        if (t >= 800) Go(f, Stage.Combine, now);
                        break;
                    }
                    if (t >= 3600)
                    {
                        f.Demon = LibraryShots.Spawn(host, f.Round == 1 ? Cult.Molek : Cult.Balaam, f.CX, f.CY);
                        Go(f, f.Round == 1 ? Stage.Molek : Stage.Balaam, now);
                    }
                    break;
                case Stage.Molek:
                case Stage.Balaam:
                    if (!f.Hidden && t >= 200)
                    {
                        f.Hidden = true;
                        foreach (var c in f.Bosses.Values) c.Hide(now);
                    }
                    if (DemonsGone(host, f))
                    {
                        if (f.Stage == Stage.Molek)
                            foreach (var flame in Cult.Named(host.Owner, Cult.Flame).ToList()) flame.Owner.LeaveWorld(flame);
                        Go(f, f.Stage == Stage.Molek ? Stage.AfterMolek : Stage.AfterBalaam, now);
                    }
                    break;
                case Stage.AfterMolek:
                case Stage.AfterBalaam:
                    if (!f.Shown && t >= 400)
                    {
                        f.Shown = true;
                        foreach (var c in f.Bosses.Values) c.Show(now);
                    }
                    if (f.Stage == Stage.AfterMolek) Line(f, t, 600, "LH Malus", "Our strength has only grown from this distraction!", 1);
                    else Line(f, t, 600, "LH Malus", "We shall not let those gifts be in vain!", 1);
                    if (t >= 2200) StartRound(f, f.Stage == Stage.AfterMolek ? 3 : 5, now);
                    break;
                case Stage.Combine:
                    CultistBoss.Cultist malus;
                    f.Bosses.TryGetValue(Cult.Malus, out malus);
                    if (!f.Walked && t >= 400 && malus != null)
                    {
                        f.Walked = true;
                        malus.WalkTo(f.CX, f.CY, now);
                    }
                    if (!f.Sacrificed && t >= 600)
                    {
                        f.Sacrificed = true;
                        Say(f, "LH Gaius", "I pray that our sacrifices are worthy!", 10);
                        Say(f, "LH Dirge", "Defend the ritual!", 10);
                        Say(f, "LH Argus", "May this please Azamoth!", 10);
                        Say(f, "LH Basaran", "My essence is yours, Malus!", 10);
                    }
                    if (!f.Removed && t >= 2800)
                    {
                        f.Removed = true;
                        foreach (var kv in f.Bosses.ToList())
                            if (kv.Key != Cult.Malus) kv.Value.Consume(time);
                    }
                    if (t >= 3000) Line(f, t, 3000, "LH Malus", "This power... it is overwhelming! IT PULSES THROUGH ME!", 10);
                    if (!f.Summoned && t >= 5000)
                    {
                        f.Summoned = true;
                        f.Final = LibraryShots.Spawn(host, Cult.Malus2, f.CX, f.CY);
                        f.FinalAt = now;
                        f.NextWave = now + 6000;
                    }
                    if (t >= 5200)
                    {
                        if (malus != null) malus.Leave();
                        Go(f, Stage.Final, now);
                    }
                    break;
                case Stage.Final:
                    if (!f.CirclesShown && now - f.FinalAt >= 1200)
                    {
                        f.CirclesShown = true;
                        foreach (var c in Cult.Named(host.Owner, Cult.Circle)) Cult.Style(c, Cult.Normal, time);
                    }
                    if (f.Final == null || f.Final.Owner == null)
                    {
                        Go(f, Stage.Over, now);
                        break;
                    }
                    if (now >= f.NextWave)
                    {
                        f.NextWave += 20000;
                        f.Waves++;
                        for (int k = 0; k < FollowerSpots.Length; k++)
                        {
                            int[] spot = FollowerSpots[k];
                            if (f.Raised[k] != null && f.Raised[k].Owner != null) continue;
                            var e = Entity.Resolve(host.Manager, "LH " + Cult.Followers[f.Random.Next(Cult.Followers.Length)] + " Cultist");
                            e.Move((float)(f.CX + spot[0]), (float)(f.CY + spot[1]));
                            Cult.MarkRaised(e);
                            f.Raised[k] = e;
                            host.Owner.EnterWorld(e);
                        }
                    }
                    break;
            }
        }

        private static readonly int[][] FollowerSpots = { new[] { -14, 0 }, new[] { 0, -14 }, new[] { 0, 14 }, new[] { 14, 0 } };

        private static void Go(Fight f, Stage stage, long now)
        {
            f.Stage = stage;
            f.At = now;
            f.Said = false;
            f.Hidden = false;
            f.Shown = false;
            f.SaidLines.Clear();
        }

        private static void Line(Fight f, long t, long at, string who, string text, int bubble)
        {
            if (t < at) return;
            string key = f.Stage + "|" + at + "|" + who;
            if (!f.Bosses.ContainsKey(who) || !f.SaidLines.Add(key)) return;
            if (f.Bosses[who].Host.Owner != null) Cult.Say(f.Bosses[who].Host, text, bubble);
        }

        private static void Say(Fight f, string who, string text, int bubble)
        {
            CultistBoss.Cultist c;
            if (f.Bosses.TryGetValue(who, out c) && c.Host.Owner != null) Cult.Say(c.Host, text, bubble);
        }

        private static void StartRound(Fight f, int shapes, long now)
        {
            f.Round = shapes;
            f.Threshold = Cuts[shapes / 2];
            foreach (var c in f.Bosses.Values) c.StartRound(shapes, f.Threshold, now);
            Go(f, Stage.Round, now);
        }

        private static bool DemonsGone(Entity host, Fight f)
        {
            if (f.Demon != null && f.Demon.Owner != null) return false;
            if (f.Stage == Stage.Balaam)
                foreach (var e in host.Owner.Enemies.Values)
                    if (e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith("LH Balaam")) return false;
            return true;
        }
    }

    internal class CultistBoss : Behavior
    {
        private readonly double[][] shape;
        private readonly double gap;
        private readonly string[] lines;

        public CultistBoss(double[][] shape, double gap, params string[] lines)
        {
            this.shape = shape;
            this.gap = gap;
            this.lines = lines;
        }

        public enum Mode { Idle, Shooting, Fading, Hopping, Coming, Waiting, Returning, Home, Hiding, Hidden, Showing, Walking, Gone }

        public sealed class Cultist
        {
            public Entity Host;
            public double HomeX, HomeY, CX, CY;
            public Mode Mode = Mode.Idle;
            public long At, NextShot;
            public int Shapes, Steps;
            public double Threshold, TX, TY;
            public bool Done, Spoke, FirstVolley;
            public int Round;
            public Random Random => wServer.logic.Behavior.Random;

            public void StartRound(int shapes, double threshold, long now)
            {
                Shapes = shapes;
                Threshold = threshold;
                Done = false;
                Spoke = false;
                FirstVolley = true;
                Mode = Mode.Shooting;
                At = now;
                NextShot = now;
                Round = shapes;
            }

            public void Hide(long now) { Mode = Mode.Hiding; At = now; }
            public void Show(long now) { Mode = Mode.Showing; At = now; }
            public void WalkTo(double x, double y, long now) { TX = x; TY = y; Mode = Mode.Walking; At = now; }

            public void Consume(RealmTime time)
            {
                Mode = Mode.Gone;
                var e = Host as Enemy;
                if (e != null && Host.Owner != null) e.Death(time);
                else Leave();
            }

            public void Leave()
            {
                Mode = Mode.Gone;
                if (Host.Owner != null) Host.Owner.LeaveWorld(Host);
            }
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var c = new Cultist { Host = host, HomeX = host.X, HomeY = host.Y };
            state = c;
            Cult.Invincible(host, true);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = state as Cultist;
            if (c == null || host.Owner == null) return;
            var f = Cult.FightIn(host.Owner);
            if (f == null) return;
            if (!f.Bosses.ContainsKey(host.ObjectDesc.ObjectId))
            {
                f.Bosses[host.ObjectDesc.ObjectId] = c;
                c.CX = f.CX;
                c.CY = f.CY;
            }
            var enemy = host as Enemy;
            long now = time.tickTimes, t = now - c.At;
            bool malus = host.ObjectDesc.ObjectId == Cult.Malus;
            switch (c.Mode)
            {
                case Mode.Shooting:
                    if (now >= c.NextShot && !host.HasConditionEffect(ConditionEffects.Stunned))
                    {
                        double aim = Cult.Aim(host, 30, host.X, host.Y);
                        Cult.Shape(host, 0, shape, aim, aim, c.Shapes, gap, time, host.X, host.Y);
                        c.NextShot = long.MaxValue;
                        c.At = now;
                    }
                    if (c.FirstVolley && c.NextShot == long.MaxValue && now - c.At >= 200)
                    {
                        c.FirstVolley = false;
                        Cult.Invincible(host, false);
                    }
                    if (c.NextShot == long.MaxValue && now - c.At >= 1000) Fade(c, now, time);
                    else if (Below(c, enemy)) Fade(c, now, time);
                    break;
                case Mode.Fading:
                    if (t >= 200 && t < 400) Cult.Style(host, Cult.Alt2, time);
                    if (t >= 400 && t < 600) Cult.Style(host, Cult.Alt1, time);
                    if (t >= 1000)
                    {
                        double[] spot = Cult.Hop(host, c.CX, c.CY, c.Random);
                        c.TX = spot[0];
                        c.TY = spot[1];
                        double d = Math.Sqrt((c.TX - host.X) * (c.TX - host.X) + (c.TY - host.Y) * (c.TY - host.Y));
                        c.Steps = Math.Max(1, (int)Math.Round(d / 1.8));
                        c.Mode = Mode.Hopping;
                        c.At = now;
                    }
                    break;
                case Mode.Hopping:
                    if (Cult.StepTo(host, c.TX, c.TY, 9, time) && t >= 200 * c.Steps)
                    {
                        c.Mode = Mode.Coming;
                        c.At = now;
                    }
                    break;
                case Mode.Coming:
                    if (t < 200) Cult.Style(host, Cult.Alt2, time);
                    else if (t < 400) Cult.Style(host, Cult.Alt3, time);
                    else
                    {
                        Cult.Style(host, Cult.Normal, time);
                        Cult.Invincible(host, false);
                        c.Mode = Mode.Shooting;
                        c.NextShot = now + 800;
                        c.At = now;
                    }
                    break;
                case Mode.Returning:
                    if (t >= 200 && t < 400) Cult.Style(host, Cult.Alt2, time);
                    if (t >= 400 && t < 3400) Cult.Style(host, Cult.Alt4, time);
                    if (t >= 800) Cult.StepTo(host, c.HomeX, c.HomeY, 10, time);
                    if (t >= 3400 && t < 3600) Cult.Style(host, Cult.Alt2, time);
                    if (t >= 3600 && !c.Spoke)
                    {
                        c.Spoke = true;
                        Cult.Style(host, Cult.Alt3, time);
                        int round = c.Round / 2;
                        if (!malus && lines.Length > round) Cult.Say(host, lines[round], 1);
                        if (!malus) c.Done = true;
                    }
                    if (t >= 3800)
                    {
                        host.Move((float)c.HomeX, (float)c.HomeY);
                        host.UpdateCount++;
                        Cult.Style(host, Cult.Normal, time);
                        c.Mode = Mode.Home;
                        c.Done = true;
                    }
                    break;
                case Mode.Hiding:
                    if (t < 200) Cult.Style(host, Cult.Alt3, time);
                    else if (t < 400) Cult.Style(host, Cult.Alt2, time);
                    else
                    {
                        Cult.Style(host, Cult.Alt4, time);
                        c.Mode = Mode.Hidden;
                    }
                    break;
                case Mode.Showing:
                    if (t < 200) Cult.Style(host, Cult.Alt2, time);
                    else if (t < 400) Cult.Style(host, Cult.Alt3, time);
                    else
                    {
                        Cult.Style(host, Cult.Normal, time);
                        c.Mode = Mode.Home;
                    }
                    break;
                case Mode.Walking:
                    Cult.StepTo(host, c.TX, c.TY, 9, time);
                    break;
            }
        }

        private static bool Below(Cultist c, Enemy enemy)
        {
            return enemy != null && enemy.MaxHP > 0 && enemy.HP < enemy.MaxHP * c.Threshold;
        }

        private static void Fade(Cultist c, long now, RealmTime time)
        {
            var enemy = c.Host as Enemy;
            Cult.Style(c.Host, Cult.Alt3, time);
            Cult.Invincible(c.Host, true);
            c.At = now;
            if (Below(c, enemy))
            {
                if (enemy.HP < enemy.MaxHP * c.Threshold - 1)
                {
                    enemy.HP = Math.Max(1, (int)(enemy.MaxHP * c.Threshold) - 1);
                    enemy.UpdateCount++;
                }
                c.Mode = Mode.Returning;
            }
            else c.Mode = Mode.Fading;
        }
    }

    internal class MolekFight : Behavior
    {
        private const int SecondAt = 6200, ChaseAt = 6600, SecondSpreadMs = 1400, BigRingAt = 8600, BigRingMs = 4200;
        private const double ChaseSpeed = 7, ChaseStop = 2;

        private sealed class S
        {
            public long Start, NextRing, NextSpread, NextThrow, NextBig;
            public int Spreads;
            public bool Second;
            public readonly List<Tuple<long, double, double>> Landing = new List<Tuple<long, double, double>>();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            long now = time.tickTimes;
            state = new S { Start = now, NextRing = now + 1200, NextSpread = now + 1200, NextThrow = now + 400, NextBig = now + BigRingAt };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            long now = time.tickTimes;
            if (!s.Second && now - s.Start >= SecondAt)
            {
                s.Second = true;
                s.NextSpread = now;
            }
            if (s.Second)
            {
                if (now >= s.NextSpread)
                {
                    s.NextSpread += SecondSpreadMs;
                    LibraryShots.Fire(host, 2, host.X, host.Y, Cult.Aim(host, 30, host.X, host.Y), time, 4, 20);
                }
                if (now >= s.NextBig)
                {
                    s.NextBig += BigRingMs;
                    LibraryShots.Fire(host, 0, host.X, host.Y, Cult.Aim(host, 30, host.X, host.Y), time, 10, 36);
                }
                Entity target = Cult.Nearest(host, 30);
                if (now - s.Start >= ChaseAt && target != null)
                {
                    double dx = target.X - host.X, dy = target.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
                    if (d > ChaseStop) Cult.StepTo(host, host.X + dx / d * (d - ChaseStop), host.Y + dy / d * (d - ChaseStop), ChaseSpeed, time);
                }
            }
            else
            {
                if (now >= s.NextRing)
                {
                    s.NextRing += 2800;
                    LibraryShots.Fire(host, 0, host.X, host.Y, Cult.Aim(host, 30, host.X, host.Y), time, 24, 15);
                }
                if (now >= s.NextSpread)
                {
                    s.NextSpread += 600;
                    LibraryShots.Fire(host, 2, host.X, host.Y, Cult.Aim(host, 30, host.X, host.Y), time, s.Spreads++ % 2 == 0 ? 3 : 2, 40);
                }
            }
            if (now >= s.NextThrow)
            {
                s.NextThrow += 3000;
                Entity p = Cult.Nearest(host, 30);
                if (p != null)
                {
                    host.Owner.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.Throw, TargetId = host.Id, PosA = new Position { X = p.X, Y = p.Y },
                        PosB = new Position { X = host.X, Y = host.Y }, Color = new ARGB(0xFFFFA500), Duration = 1.6f
                    }, null);
                    s.Landing.Add(Tuple.Create(now + 1600, (double)p.X, (double)p.Y));
                }
            }
            for (int i = s.Landing.Count - 1; i >= 0; i--)
                if (now >= s.Landing[i].Item1)
                {
                    LibraryShots.Spawn(host, Cult.Flame, s.Landing[i].Item2, s.Landing[i].Item3);
                    s.Landing.RemoveAt(i);
                }
        }
    }

    internal class BalaamOpening : Behavior
    {
        private sealed class S { public long Next; public bool Red; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Next = time.tickTimes + 1000, Red = Random.Next(4) == 0 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null || time.tickTimes < s.Next) return;
            double aim = Cult.Aim(host, 30, host.X, host.Y);
            if (s.Red) LibraryShots.Fire(host, 2, host.X, host.Y, aim, time, 3, 144);
            else LibraryShots.Fire(host, 1, host.X, host.Y, aim, time, 5, 28);
            s.Next += s.Red ? 1400 : 800;
        }
    }

    internal class WingedRing : Behavior
    {
        private sealed class S { public long Next; public int Volleys; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Next = time.tickTimes + 800 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            var f = Cult.FightIn(host.Owner);
            if (f != null) Cult.StepTo(host, f.CX, f.CY, 3.2, time);
            if (time.tickTimes < s.Next) return;
            s.Next += 1600;
            double first = s.Volleys++ % 2 == 0 ? 180 : 195;
            LibraryShots.Fire(host, 0, host.X, host.Y, first + 30 * 5.5, time, 12, 30);
        }
    }

    internal class MalusFinal : Behavior
    {
        private static readonly string[] ColourStyle = { Cult.Normal, Cult.Alt2, Cult.Alt3, Cult.Alt4, Cult.Alt5 };
        private static readonly string[] Between = { "SetAlt7", "SetAlt8", "SetAlt9", "SetAlt10", "SetAlt11" };
        private const int Red = 0, Purple = 1, Blue = 2, Yellow = 3, White = 4;

        private enum P { Opening, Colour, Change, Sixty, Fifteen, Rings, Open }

        private sealed class S
        {
            public P Phase;
            public long Start, At, Next;
            public int Colour, NextColour, Volleys;
            public bool Late, Said, Moved;
            public double TX, TY, CX, CY, Turn;
            public int Fired;
            public Random Random => wServer.logic.Behavior.Random;
        }

        private static readonly long[] RingAt = { 2400, 3600, 4800, 6000, 7200 };
        private static readonly int[] RingColours = { Red, Purple, Yellow, Blue, White };

        private static bool Once(S s, int step, bool due)
        {
            if (!due || (s.Fired & step) != 0) return false;
            s.Fired |= step;
            return true;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            long now = time.tickTimes;
            state = new S { Phase = P.Opening, Start = now, At = now, CX = host.X, CY = host.Y };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            var enemy = host as Enemy;
            if (s == null || enemy == null || host.Owner == null) return;
            long now = time.tickTimes, t = now - s.At;
            switch (s.Phase)
            {
                case P.Opening:
                    if (Once(s, 1, t >= 200)) Cult.Invincible(host, true);
                    if (t >= 800 && !s.Said)
                    {
                        s.Said = true;
                        Cult.Say(host, "Rise, my friends! Strike them down!", 10);
                    }
                    if (Once(s, 2, t >= 2000))
                    {
                        Cult.Invincible(host, false);
                        Cult.Invulnerable(host, true);
                    }
                    if (t >= 3200)
                    {
                        s.Phase = P.Colour;
                        s.Fired = 0;
                        s.Colour = Red;
                        s.At = now - 800;
                        s.Next = now;
                        s.Volleys = 0;
                    }
                    break;
                case P.Colour:
                    if (!s.Late && enemy.HP < enemy.MaxHP * 0.60 && !host.HasConditionEffect(ConditionEffects.Invulnerable))
                    {
                        Begin(s, P.Sixty, now, host, time);
                        break;
                    }
                    if (s.Late && enemy.HP < enemy.MaxHP * 0.15)
                    {
                        Begin(s, P.Fifteen, now, host, time);
                        break;
                    }
                    if (now >= s.Next) Attack(host, s, time);
                    if (t >= 4800)
                    {
                        Cult.Invulnerable(host, false);
                        s.NextColour = Pick(s);
                        Begin(s, P.Change, now, host, time);
                    }
                    break;
                case P.Change:
                    if (t >= 200 && t < 400) Cult.Style(host, Cult.Alt6, time);
                    if (t >= 400 && t < 1600) Cult.Style(host, Cult.Alt1, time);
                    if (t >= 600 && !s.Moved)
                    {
                        s.Moved = true;
                        double[] spot = Cult.Hop(host, s.CX, s.CY, s.Random, 2, 4);
                        s.TX = spot[0];
                        s.TY = spot[1];
                    }
                    if (s.Moved) Cult.StepTo(host, s.TX, s.TY, 9, time);
                    if (t >= 1600 && t < 1800) Cult.Style(host, Cult.Alt6, time);
                    if (t >= 1800 && t < 2000) Cult.Style(host, Between[s.NextColour], time);
                    if (t >= 2000) SetColour(host, s, now, time);
                    break;
                case P.Sixty:
                    if (t >= 200 && t < 400) Cult.Style(host, Cult.Alt6, time);
                    if (t >= 400 && t < 800) Cult.Style(host, Cult.Alt1, time);
                    if (Once(s, 1, t >= 800))
                    {
                        Cult.Style(host, Cult.Alt12, time);
                        SetHealth(enemy, 0.60);
                    }
                    if (t >= 1000 && t < 1200) Cult.Style(host, Cult.Alt6, time);
                    if (t >= 1200 && !s.Said)
                    {
                        s.Said = true;
                        Cult.Style(host, Cult.Alt7, time);
                        Cult.Say(host, "Azamoth will protect me!", 10);
                    }
                    if (Once(s, 2, t >= 1400))
                    {
                        Cult.Style(host, Cult.Normal, time);
                        Cult.Invincible(host, false);
                        Cult.Invulnerable(host, true);
                    }
                    if (Once(s, 4, t >= 2000))
                    {
                        Cult.Invulnerable(host, false);
                        Cult.Invincible(host, true);
                        Cult.Style(host, Cult.Alt7, time);
                    }
                    if (t >= 2200 && t < 2400) Cult.Style(host, Cult.Alt6, time);
                    if (t >= 2400 && t < 2600) Cult.Style(host, Cult.Alt12, time);
                    if (t >= 2600 && t < 3000) Cult.Style(host, Cult.Alt1, time);
                    if (t >= 3000 && t < 3200) Cult.Style(host, Cult.Alt6, time);
                    if (t >= 3200 && t < 3400)
                    {
                        if (s.NextColour < 0) s.NextColour = Pick(s);
                        Cult.Style(host, Between[s.NextColour], time);
                    }
                    if (t >= 3400)
                    {
                        s.Late = true;
                        if (s.NextColour < 0) s.NextColour = Pick(s);
                        SetColour(host, s, now, time);
                    }
                    break;
                case P.Fifteen:
                    if (t >= 200 && t < 400) Cult.Style(host, Cult.Alt6, time);
                    if (t >= 400 && t < 4600) Cult.Style(host, Cult.Alt1, time);
                    if (t >= 400) Cult.StepTo(host, s.CX, s.CY, 9, time);
                    if (Once(s, 1, t >= 1000)) SetHealth(enemy, 0.15);
                    if (t >= 4600 && t < 4800) Cult.Style(host, Cult.Alt6, time);
                    if (t >= 4800 && t < 5000) Cult.Style(host, Cult.Alt7, time);
                    if (t >= 5000)
                    {
                        Cult.Style(host, Cult.Normal, time);
                        Cult.Say(host, "Even if you are victorious, that... that THING still crawls within the halls! You make an irredeemable mistake by defeating the only people keeping it suppressed!", 3);
                        s.Phase = P.Rings;
                        s.At = now;
                        s.Fired = 0;
                        s.Volleys = 0;
                    }
                    break;
                case P.Rings:
                    if (s.Volleys < 5 && t >= RingAt[s.Volleys])
                    {
                        FinalRing(host, s.Volleys, time);
                        s.Volleys++;
                    }
                    for (int k = 1; k < 5; k++)
                        if (Once(s, 1 << k, t >= RingAt[k] + 200)) Cult.Style(host, ColourStyle[RingColours[k]], time);
                    if (t >= 8600)
                    {
                        Cult.Style(host, Cult.Normal, time);
                        Cult.Invincible(host, false);
                        s.Phase = P.Open;
                        s.Fired = 0;
                        s.At = now;
                    }
                    break;
                case P.Open:
                    if (t >= 4800)
                    {
                        Cult.Invincible(host, true);
                        s.Phase = P.Rings;
                        s.At = now - 2400;
                        s.Fired = 0;
                        s.Volleys = 0;
                    }
                    break;
            }
        }

        private static void SetHealth(Enemy enemy, double share)
        {
            enemy.HP = Math.Max(1, (int)(enemy.MaxHP * share));
            enemy.UpdateCount++;
        }

        private void Begin(S s, P phase, long now, Entity host, RealmTime time)
        {
            Cult.Style(host, Between[s.Colour], time);
            Cult.Invincible(host, true);
            Cult.Invulnerable(host, false);
            s.Phase = phase;
            s.At = now;
            s.Fired = 0;
            s.Said = false;
            s.Moved = false;
            if (phase == P.Sixty) s.NextColour = -1;
        }

        private static void SetColour(Entity host, S s, long now, RealmTime time)
        {
            s.Colour = s.NextColour;
            Cult.Style(host, ColourStyle[s.Colour], time);
            Cult.Invincible(host, false);
            s.Phase = P.Colour;
            s.At = now;
            s.Fired = 0;
            s.Next = now + 800;
            s.Volleys = 0;
            s.Turn = 0;
        }

        private static readonly int[] EarlyColours = { Red, Purple, Yellow, White };

        private static int Pick(S s)
        {
            bool early = !s.Late && s.Phase != P.Sixty;
            int c;
            do c = early ? EarlyColours[s.Random.Next(EarlyColours.Length)] : s.Random.Next(5); while (c == s.Colour);
            return c;
        }

        private static readonly long[] EarlyYellowAt = { 800, 2200, 3400 };
        private static readonly long[] LatePurpleAt = { 800, 1600, 2400 };
        private static readonly long[] LateWhiteAt = { 800, 1800, 2400, 3400 };

        private static void NextAt(S s, long[] at)
        {
            s.Next = s.Volleys + 1 < at.Length ? s.At + at[s.Volleys + 1] : long.MaxValue;
        }

        private static void Attack(Entity host, S s, RealmTime time)
        {
            double aim = Cult.Aim(host, 30, host.X, host.Y);
            if (!s.Late)
            {
                switch (s.Colour)
                {
                    case Red:
                        LibraryShots.Fire(host, 5, host.X, host.Y, aim, time, s.Volleys % 2 == 0 ? 8 : 7, 20);
                        s.Next += 400;
                        break;
                    case Purple:
                        LibraryShots.Fire(host, 9, host.X, host.Y, 270 + 22.5 * 7.5, time, 16, 22.5);
                        s.Next += 1400;
                        break;
                    case White:
                        int k = s.Volleys % 10;
                        double mid = 330 + 12 * (k <= 5 ? k : 10 - k);
                        LibraryShots.Fire(host, 8, host.X, host.Y, mid, time, 6, 60);
                        s.Next += 200;
                        break;
                    case Yellow:
                        LibraryShots.Fire(host, 7, host.X, host.Y, aim, time, 1, 0);
                        LibraryShots.Fire(host, 7, host.X, host.Y, aim, time, 1, 0);
                        LibraryShots.Fire(host, 7, host.X, host.Y, aim - 25, time, 1, 0);
                        NextAt(s, EarlyYellowAt);
                        break;
                    default:
                        s.Next += 1000;
                        break;
                }
                s.Volleys++;
                return;
            }
            switch (s.Colour)
            {
                case Yellow:
                    if (s.Volleys >= 6) { s.Next = long.MaxValue; return; }
                    Cult.Shape(host, 2, Cult.Pentagon, aim, aim, 3, 30, time, host.X, host.Y);
                    s.Next += 600;
                    break;
                case Blue:
                    for (int d = 0; d < 8; d++)
                        Cult.Shape(host, 3, Cult.Triangle, s.Turn + 45 * d, s.Turn + 45 * d, 1, 0, time, host.X, host.Y);
                    s.Turn = s.Turn == 0 ? 22.5 : 0;
                    s.Next += 1400;
                    break;
                case Red:
                    if (s.Volleys >= 4) { s.Next = long.MaxValue; return; }
                    Cult.Shape(host, 0, Cult.Circle8, 0, 0, 7, 50, time, host.X, host.Y);
                    s.Next += 1200;
                    break;
                case Purple:
                    Cult.Shape(host, 1, Cult.Cross, aim, aim, 5, 40, time, host.X, host.Y);
                    NextAt(s, LatePurpleAt);
                    break;
                case White:
                    Cult.Shape(host, 4, Cult.Square, 45 * s.Volleys, 45 * s.Volleys + 135, 4, 90, time, host.X, host.Y, turning: true);
                    NextAt(s, LateWhiteAt);
                    break;
            }
            s.Volleys++;
        }

        private static void FinalRing(Entity host, int k, RealmTime time)
        {
            switch (k)
            {
                case 0: Cult.Shape(host, 0, Cult.Circle8, 0, 210 + 150, 7, 50, time, host.X, host.Y); break;
                case 1: Cult.Shape(host, 1, Cult.Cross, 19.9, 220 + 160, 9, 40, time, host.X, host.Y); break;
                case 2: Cult.Shape(host, 2, Cult.Pentagon, 0, 216 + 144, 5, 72, time, host.X, host.Y); break;
                case 3:
                    for (int d = 0; d < 8; d++) Cult.Shape(host, 3, Cult.Triangle, 45 * d, 45 * d, 1, 0, time, host.X, host.Y);
                    break;
                case 4: Cult.Shape(host, 4, Cult.Square, 0, 180 + 150, 6, 60, time, host.X, host.Y); break;
            }
        }
    }

    internal class CultistWake : Transition
    {
        private readonly double range;

        public CultistWake(string targetState, double range = 11) : base(targetState)
        {
            this.range = range;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            long since = state is long ? (long)state : (long)(state = time.tickTimes);
            if (Cult.Raised(host)) return time.tickTimes - since >= 400;
            return host.GetNearestEntity(range, null) != null;
        }
    }

    internal class SwingingCross : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new long[] { time.tickTimes, 0 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as long[];
            if (s == null || time.tickTimes < s[0] || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            if (host.GetNearestEntity(20, null) == null) { s[0] = time.tickTimes + 400; return; }
            int k = (int)(s[1]++ % 10);
            double first = 180 + 18 * (k <= 5 ? k : 10 - k);
            LibraryShots.Fire(host, 0, host.X, host.Y, first + 135, time, 4, 90);
            s[0] += 400;
            if (s[0] < time.tickTimes) s[0] = time.tickTimes + 400;
        }
    }

    internal class CultistHeal : Behavior
    {
        private const int Amount = 1500, Every = 10000, Look = 1000;
        private const double Reach = 8;

        private static readonly HashSet<string> Healed = new HashSet<string>
        {
            "LH White Cultist", "LH Red Cultist", "LH Blue Cultist", "LH Yellow Cultist", "LH Purple Cultist", "LH Black Cultist", "LH Green Cultist"
        };

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = time.tickTimes + Every; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!(state is long) || time.tickTimes < (long)state) return;
            bool healed = false;
            foreach (Enemy e in host.Owner.EnemiesCollision.HitTest(host.X, host.Y, (float)Reach).OfType<Enemy>().ToList())
            {
                if (!e.IsValid() || e.Dist(host) > Reach || e.HP <= 0 || e.HP >= e.MaxHP || e.ObjectDesc == null || !Healed.Contains(e.ObjectDesc.ObjectId)) continue;
                healed = true;
                int n = Math.Min(Amount, e.MaxHP - e.HP);
                e.HP += n;
                e.UpdateCount++;
                host.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Trail, TargetId = e.Id, PosA = new Position { X = host.X, Y = host.Y }, Color = new ARGB(0xffffffff)
                }, null);
                host.Owner.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Potion, TargetId = e.Id, Color = new ARGB(0xffffffff) }, null);
                host.Owner.BroadcastPacket(new NotificationPacket
                {
                    ObjectId = e.Id, Text = "{\"key\":\"blank\",\"tokens\":{\"data\":\"+" + n + "\"}}", Color = new ARGB(0xff00ff00)
                }, null);
            }
            state = (long)state + (healed ? Every : Look);
        }
    }

    internal class DemonKeeper : Behavior
    {
        private static readonly string[] Kinds = { "LH Fire Demon", "LH Ice Demon", "LH Lightning Demon" };

        private sealed class S { public readonly Entity[] Demons = new Entity[3]; public readonly long[] Dead = new long[3]; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null || host.GetNearestEntity(20, null) == null) return;
            long now = time.tickTimes;
            for (int i = 0; i < 3; i++)
            {
                if (s.Demons[i] != null && s.Demons[i].Owner != null) continue;
                if (s.Demons[i] != null && s.Dead[i] == 0) s.Dead[i] = now;
                if (s.Demons[i] != null && now - s.Dead[i] < 400) continue;
                double a = Random.NextDouble() * Math.PI * 2, r = 0.6 + Random.NextDouble() * 1.9;
                double x = host.X + Math.Cos(a) * r, y = host.Y + Math.Sin(a) * r;
                if (!host.Owner.IsPassable((int)x, (int)y)) { x = host.X; y = host.Y; }
                s.Demons[i] = LibraryShots.Spawn(host, Kinds[i], x, y);
                s.Dead[i] = 0;
            }
        }
    }
}

namespace wServer.logic.behaviors
{
    internal class SideStep : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            var p = host.GetNearestEntity(30, null);
            if (p == null) return;
            double dx = p.X - host.X, dy = p.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            double off = Math.Max(18, Math.Min(105, 90 + 30 * (3 - d))), speed = d < 2 ? 1.9 : d <= 3.8 ? 4.4 : 6.0;
            double a = Math.Atan2(dy, dx) - off * Math.PI / 180, step = speed * time.thisTickTimes / 1000.0;
            host.ValidateAndMove((float)(host.X + Math.Cos(a) * step), (float)(host.Y + Math.Sin(a) * step));
            host.UpdateCount++;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
