using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal static class VoidShots
    {
        internal const double Reach = 32;

        internal static Player RandomPlayer(Entity host, Random r, double reach = Reach)
        {
            if (host.Owner == null) return null;
            var near = host.Owner.Players.Values.Where(p => p.Owner != null && !p.HasConditionEffect(ConditionEffects.Invisible)
                && p.Dist(host) <= reach).ToList();
            return near.Count == 0 ? null : near[r.Next(near.Count)];
        }

        internal static Player Nearest(Entity host, double reach)
        {
            if (host.Owner == null) return null;
            Player best = null;
            double d = reach;
            foreach (var p in host.Owner.Players.Values)
            {
                if (p.Owner == null || p.HasConditionEffect(ConditionEffects.Invisible)) continue;
                double e = p.Dist(host);
                if (e <= d) { d = e; best = p; }
            }
            return best;
        }

        internal static double? Aim(Entity host, Random r)
        {
            var p = RandomPlayer(host, r);
            if (p == null) return null;
            return Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
        }

        internal static void From(Entity host, RealmTime time, int id, double first, int count = 1, double gap = 0, bool turning = false)
        {
            LibraryShots.Fire(host, id, host.X, host.Y, first + gap * (count - 1) / 2, time, count, gap, turning: turning);
        }

        internal static void Round(Entity host, RealmTime time, int id, double centre, int count = 1, double gap = 0)
        {
            LibraryShots.Fire(host, id, host.X, host.Y, centre, time, count, gap);
        }

        internal static void Throw(Entity host, string name, double x, double y)
        {
            var w = host.Owner;
            if (w == null) return;
            ushort type;
            if (!host.Manager.GameData.IdToObjectType.TryGetValue(name, out type)) return;
            w.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = (EffectType) 16, TargetId = host.Id, PosA = new Position { X = (float) x, Y = (float) y },
                PosB = new Position { X = host.X, Y = host.Y }, Color = new ARGB(type), Duration = 1.6f
            }, null);
            w.Timers.Add(new WorldTimer(1600, (ww, t) =>
            {
                Entity e = Entity.Resolve(ww.Manager, name);
                e.Move((float) x, (float) y);
                ww.EnterWorld(e);
            }));
        }

        internal static void ThrowAtNearest(Entity host, string name)
        {
            var p = Nearest(host, 12);
            if (p != null) { Throw(host, name, p.X, p.Y); return; }
            double a = Math.Atan2(TheVoid.MidY - host.Y, TheVoid.MidX - host.X);
            Throw(host, name, host.X + 4 * Math.Cos(a), host.Y + 4 * Math.Sin(a));
        }

        internal static void Say(Entity host, string text, int bubble, int objectId = 0)
        {
            host.Owner?.BroadcastPacket(new TextPacket
            {
                Name = "#Void Entity", ObjectId = objectId == 0 ? host.Id : objectId, Stars = -1, BubbleTime = (byte) bubble,
                Recipient = "", Text = text, CleanText = ""
            }, null);
        }

        internal static void On(Entity host, ConditionEffectIndex effect, bool on)
        {
            host.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = on ? -1 : 0 });
        }

        internal static bool Cross(int ms, int dt, int at) => ms >= at && ms - dt < at;

        internal static void Sink(Entity host, int ms, RealmTime time)
        {
            if (ms < 0) return;
            string s = ms < 200 ? "SetAlt26" : ms < 400 ? "SetAlt27" : ms < 600 ? "SetAlt28" : ms < 800 ? "SetAlt29" : ms < 1200 ? "SetAlt18" : "SetAlt30";
            host.SetPresentationStyle(s, time);
        }

        private static readonly string[] RiseStyles = { "SetAlt18", "SetAlt19", "SetAlt20", "SetAlt21", "SetAlt22", "SetAlt23", "SetAlt24", "SetAlt25" };

        internal static void Rise(Entity host, int ms, RealmTime time)
        {
            if (ms < 0) return;
            host.SetPresentationStyle(ms >= 1600 ? "" : RiseStyles[ms / 200], time);
        }

        internal static void MoveToward(Entity host, double x, double y, double step)
        {
            double dx = x - host.X, dy = y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d <= step) host.Move((float) x, (float) y);
            else host.Move((float) (host.X + dx / d * step), (float) (host.Y + dy / d * step));
            host.UpdateCount++;
        }

        internal static bool Near(Entity host, double x, double y, double within = 0.05)
        {
            double dx = x - host.X, dy = y - host.Y;
            return dx * dx + dy * dy <= within * within;
        }
    }

    internal class VoidEntityFight : Behavior
    {
        private static readonly double[] Thresholds = { 0.85, 0.70, 0.55, 0.40, 0.25, 0.10 };
        private static readonly double[] Speeds = { 5, 6, 7, 8, 9, 12.5 };
        private static readonly string[][] Lines =
        {
            new[] { "The essence of time favors me!", "My strength cannot be comprehended by mortal minds!" },
            new[] { "My army will put an end to your meaningless lives.", "Spirits of transgression, I command you to swarm these blights!" },
            new[] { "Feel the might of darkness!", "The anguish you feel is the wrath of your own creation!" },
            new[] { "You will pay for freeing the Marble Colossus!", "The likes of Esben and the Forgotten King were expendable vessels, just as you shall be!" },
            new[] { "Experience the pain of sin!", "Yes, become one with the void!" },
            new[] { "I have fed off the sorrow and hatred of the lost souls... AND I WILL FEED AGAIN!", "HA HA HA! You shall be enveloped by darkness!" },
            new[] { "ALL NOW ENDS!" }
        };
        internal const int PatternMs = 10040, PatternGap = 1210, AfterLine = 1400, ThrowEvery = 5010, ShrinkEvery = 75600;
        internal const int CornerEvery = 2200, CornerCap = 8;
        private static readonly double[] EndsTwo = { -90.0, 90 }, EndsFour = { -90.0, 0, 90, 180 };

        private static int Minions(World w)
        {
            int n = 0;
            foreach (var e in w.Enemies.Values)
            {
                string id = e.ObjectDesc?.ObjectId;
                if (id == "LH Void Fragment" || id == "LH Void Shade" || id == "LH Greater Void Shade") n++;
            }
            return n;
        }
        private static readonly int[][] Corners = { new[] { 21, 21 }, new[] { -21, 21 }, new[] { -21, -21 }, new[] { 21, -21 } };
        private static readonly double[][] Diagonals = { new[] { 9.899, 9.899 }, new[] { -9.899, 9.899 }, new[] { -9.899, -9.899 }, new[] { 9.899, -9.899 } };

        internal enum Phase { Hidden, Orbit, ToMiddle, Middle, FromMiddle, Ending, Sinking, Rising, Survival, Clones, Final, Dying, Flame }

        internal sealed class Fight
        {
            public Phase Phase = Phase.Hidden;
            public int Ms, Total;
            public bool Started;
            public int Stage = -1;
            public double Angle = -Math.PI / 2, Radius = TheVoid.OrbitReach;
            public int Pattern = -1, PatMs, PatWait = -1, LastPattern = -1, Step, C0, C1, C2;
            public int ThrowWait = -1, ShrinkMs = -1, CornerWait = -1, CornerCount;
            public double EntryAngle;
            public double EndAngle = -Math.PI / 2;
            public int Attack, LastAttack = -1, AttackMs, Volley, Blue;
            public int ArrivedMs = -1;
            public int DownAt = -1;
            public int NextShade, NextGreater;
            public readonly List<Entity> Copies = new List<Entity>();
            public readonly List<KeyValuePair<int, Action>> Later = new List<KeyValuePair<int, Action>>();
            public double FlameX, FlameY;
            public Random R => wServer.logic.Behavior.Random;
        }

        private static readonly ConditionalWeakTable<Entity, Fight> fights = new ConditionalWeakTable<Entity, Fight>();

        internal static Fight Of(Entity host)
        {
            Fight f;
            return fights.TryGetValue(host, out f) ? f : null;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var w = e.Host.Owner;
                if (w == null) return;
                VoidShots.Say(e.Host, "Naivety! You really think you have won? The inevitable has merely been delayed. One day you shall all be slain, and on that day I will claim your souls in vengeance.", 0, -1);
                w.Timers.Add(new WorldTimer(1000, (ww, t) => (ww as TheVoid)?.Add("Realm Portal", TheVoid.MidX, TheVoid.MidY)));
            };
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight();
            state = f;
            fights.Remove(host);
            fights.Add(host, f);
            host.SetPresentationStyle("SetAlt30", time);
            VoidShots.On(host, ConditionEffectIndex.Invincible, true);
            VoidShots.On(host, ConditionEffectIndex.ArmorBrokenImmune, true);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            var e = host as Enemy;
            var w = host.Owner as TheVoid;
            if (f == null || e == null || w == null) return;
            int dt = time.thisTickTimes;
            if (!f.Started)
            {
                if (w.Players.Count == 0) return;
                f.Started = true;
            }
            f.Ms += dt;
            f.Total += dt;
            for (int i = 0; i < f.Later.Count; i++)
            {
                var k = f.Later[i];
                if (k.Key > f.Total) continue;
                f.Later.RemoveAt(i--);
                k.Value();
            }
            double hp = e.HP / (double) Math.Max(1, e.MaxHP);
            switch (f.Phase)
            {
                case Phase.Hidden: Hidden(host, f, w, time, dt); return;
                case Phase.Orbit:
                case Phase.ToMiddle:
                case Phase.Middle:
                case Phase.FromMiddle:
                    if (f.Stage < 5 && hp <= Thresholds[f.Stage + 1]) { NextStage(host, e, f, w, time); if (f.Phase == Phase.Ending) return; }
                    Clocks(host, f, w, time, dt);
                    if (f.Phase == Phase.Orbit) Orbit(host, f, w, time, dt);
                    else if (f.Phase == Phase.ToMiddle) ToMiddle(host, f, w, time, dt);
                    else if (f.Phase == Phase.Middle) Middle(host, f, time, dt);
                    else FromMiddle(host, f, w, time, dt);
                    return;
                case Phase.Ending: Ending(host, f, w, time, dt); return;
                case Phase.Sinking: Sinking(host, f, time, dt); return;
                case Phase.Rising: Rising(host, f, time, dt); return;
                case Phase.Survival: Survival(host, f, w, time, dt); return;
                case Phase.Clones: Clones(host, f, w, time, dt); return;
                case Phase.Final: Final(host, e, f, w, time, dt); return;
                case Phase.Dying: Dying(host, f, w, time, dt); return;
                case Phase.Flame: Flame(host, f, dt); return;
            }
        }

        private static void Go(Fight f, Phase p) { f.Phase = p; f.Ms = 0; }

        private static void After(Fight f, int ms, Action a) { f.Later.Add(new KeyValuePair<int, Action>(f.Total + ms, a)); }

        private static void Hidden(Entity host, Fight f, TheVoid w, RealmTime time, int dt)
        {
            if (VoidShots.Cross(f.Ms, dt, 11240)) VoidShots.Say(host, "Those who enter my realm hold little value of their lives.", 0);
            if (f.Ms >= 21260) VoidShots.Rise(host, f.Ms - 21260, time);
            if (VoidShots.Cross(f.Ms, dt, 23260)) VoidShots.Say(host, "Ah, heroes, blessed souls. I shall destroy you with the power of shadow!", 2);
            if (VoidShots.Cross(f.Ms, dt, 33420))
            {
                VoidShots.Say(host, Pick(f, Lines[0]), 2);
                f.ShrinkMs = 0;
                f.PatWait = PatternGap;
            }
            if (f.Ms >= 33620)
            {
                VoidShots.On(host, ConditionEffectIndex.Invincible, false);
                Go(f, Phase.Orbit);
                f.Ms = 0;
                f.Radius = w.Orbit;
                f.Angle = Math.Atan2(host.Y - TheVoid.MidY, host.X - TheVoid.MidX);
            }
        }

        private static string Pick(Fight f, string[] lines) => lines[f.R.Next(lines.Length)];

        private static void NextStage(Entity host, Enemy e, Fight f, TheVoid w, RealmTime time)
        {
            f.Stage++;
            if (f.Stage == 5) { StartEnding(host, e, f, w, time); return; }
            VoidShots.Say(host, Pick(f, Lines[f.Stage + 1]), 2);
            f.Pattern = -1;
            f.PatWait = AfterLine;
            if (f.Stage == 0) { f.CornerWait = 0; f.CornerCount = 0; }
            if (f.Stage >= 2) f.ThrowWait = 200;
            if (f.Stage == 1)
            {
                After(f, 200, () => w.Landmarks(true));
                After(f, 1660, () => w.Banks(true));
            }
            if (f.Stage == 3)
            {
                After(f, 200, () => w.Landmarks(false));
                After(f, 1600, () => w.Banks(false));
            }
        }

        private static void Clocks(Entity host, Fight f, TheVoid w, RealmTime time, int dt)
        {
            if (f.CornerWait >= 0 && (f.CornerWait -= dt) <= 0)
            {
                if (Minions(w) < CornerCap)
                {
                    int[] c = Corners[(f.CornerCount / 2) % 4];
                    f.CornerCount++;
                    w.Add("LH Void Fragment", TheVoid.MidX + c[0], TheVoid.MidY + c[1]);
                }
                f.CornerWait += CornerEvery;
            }
            if (f.ShrinkMs >= 0)
            {
                f.ShrinkMs += dt;
                if (f.ShrinkMs >= ShrinkEvery)
                {
                    f.ShrinkMs -= ShrinkEvery;
                    if (w.Shrinks < 5) w.Shrink();
                    else if (w.Shrinks == 5) { w.Consume(); VoidShots.Say(host, "YOUR SOULS ARE MINE!", 2); }
                }
            }
            double want = w.Orbit;
            if (Math.Abs(f.Radius - want) > 0.001) f.Radius += Math.Sign(want - f.Radius) * Math.Min(Math.Abs(want - f.Radius), dt / 1000.0);
        }

        private static void Orbit(Entity host, Fight f, TheVoid w, RealmTime time, int dt)
        {
            double v = Speeds[Math.Max(0, f.Stage + 1)];
            double before = f.Angle;
            f.Angle += v * dt / 1000.0 / f.Radius;
            OnRing(host, f.Angle, f.Radius);
            if (f.ThrowWait >= 0 && (f.ThrowWait -= dt) <= 0)
            {
                VoidShots.ThrowAtNearest(host, "LH Void Fragment");
                f.ThrowWait = ThrowEvery;
            }
            Patterns(host, f, time, dt);
            if (!w.Split1) return;
            foreach (double end in w.Split2 ? EndsFour : EndsTwo)
            {
                if (!Passed(before, f.Angle, end * Math.PI / 180)) continue;
                bool go = f.R.Next(8) == 0;
                if (!go) continue;
                f.EntryAngle = end * Math.PI / 180;
                f.Pattern = -1;
                f.ArrivedMs = -1;
                Go(f, Phase.ToMiddle);
                return;
            }
        }

        private static bool Passed(double a, double b, double end)
        {
            double k = Math.Ceiling((a - end) / (2 * Math.PI));
            double e = end + 2 * Math.PI * k;
            if (e <= a) e += 2 * Math.PI;
            return e <= b;
        }

        internal static void OnRing(Entity host, double angle, double r)
        {
            host.Move((float) (TheVoid.MidX + r * Math.Cos(angle)), (float) (TheVoid.MidY + r * Math.Sin(angle)));
            host.UpdateCount++;
        }

        internal const int PatternCount = 9;

        private static void Patterns(Entity host, Fight f, RealmTime time, int dt)
        {
            if (f.Pattern < 0)
            {
                if (f.PatWait < 0 || (f.PatWait -= dt) > 0) return;
                int p;
                do p = f.R.Next(PatternCount); while (p == f.LastPattern);
                StartPattern(f, p);
            }
            f.PatMs += dt;
            if (f.PatMs > PatternMs) { f.LastPattern = f.Pattern; f.Pattern = -1; f.PatWait = PatternGap; return; }
            RunPattern(host, f, time, dt);
        }

        internal static void StartPattern(Fight f, int p)
        {
            f.Pattern = p;
            f.PatMs = 0;
            f.Step = 0;
            f.C0 = f.C1 = f.C2 = 0;
        }

        private static bool Every(ref int clock, int period, int dt)
        {
            clock -= dt;
            if (clock > 0) return false;
            clock += period;
            return true;
        }

        private static void RunPattern(Entity host, Fight f, RealmTime time, int dt)
        {
            double? a;
            switch (f.Pattern)
            {
                case 0:
                    if (!Every(ref f.C0, 600, dt) || (a = VoidShots.Aim(host, f.R)) == null) return;
                    if (f.Step++ % 3 == 0) VoidShots.Round(host, time, 4, a.Value, 5, 20);
                    int k = f.R.Next(3);
                    VoidShots.Round(host, time, 0, a.Value, k == 0 ? 1 : 2, k == 1 ? 15 : 25);
                    return;
                case 1:
                    if (!Every(ref f.C0, f.Step % 3 == 2 ? 2420 : 800, dt) || (a = VoidShots.Aim(host, f.R)) == null) return;
                    f.Step++;
                    VoidShots.Round(host, time, 6, a.Value, 8, 20);
                    return;
                case 2:
                    if (Every(ref f.C0, 600, dt) && (a = VoidShots.Aim(host, f.R)) != null)
                    {
                        VoidShots.Round(host, time, 8, a.Value);
                        if (f.C1 <= 0) { VoidShots.Round(host, time, 10, a.Value); f.C1 = 2000; }
                    }
                    f.C1 -= dt;
                    return;
                case 3:
                    if (f.Step == 0) f.C2 = (int) (Math.Atan2(TheVoid.MidY - host.Y, TheVoid.MidX - host.X) * 1800 / Math.PI) + 880;
                    if (Every(ref f.C0, 200, dt))
                    {
                        int leg = f.Step / 19, i = f.Step % 19;
                        double turn = (leg % 2 == 0 ? -i : i - 18) * 5.65;
                        VoidShots.From(host, time, 11, f.C2 / 10.0 + turn);
                        f.Step++;
                    }
                    if (Every(ref f.C1, 2000, dt)) VoidShots.From(host, time, 0, 270, 16, 22.5);
                    return;
                case 4:
                    if (Every(ref f.C0, 600, dt) && (a = VoidShots.Aim(host, f.R)) != null) VoidShots.Round(host, time, 5, a.Value, 2, 15);
                    if (Every(ref f.C1, 1400, dt) && (a = VoidShots.Aim(host, f.R)) != null) VoidShots.Round(host, time, 4, a.Value, 16, 22.5);
                    return;
                case 5:
                    if (!Every(ref f.C0, 1000, dt) || (a = VoidShots.Aim(host, f.R)) == null) return;
                    VoidShots.Round(host, time, 0, a.Value, new[] { 5, 4, 7, 6 }[f.Step++ % 4], 20);
                    return;
                case 6:
                    if (Every(ref f.C0, f.Step % 2 == 0 ? 600 : 400, dt) && (a = VoidShots.Aim(host, f.R)) != null)
                        VoidShots.Round(host, time, 3, a.Value, f.Step++ % 2 == 0 ? 4 : 3, 50);
                    if (Every(ref f.C1, 800, dt) && (a = VoidShots.Aim(host, f.R)) != null) VoidShots.Round(host, time, 16, a.Value, 2, 10);
                    return;
                case 7:
                    if (Every(ref f.C0, f.Step % 3 == 2 ? 2800 : 400, dt) && (a = VoidShots.Aim(host, f.R)) != null) { f.Step++; VoidShots.Round(host, time, 14, a.Value); }
                    if (Every(ref f.C1, 1200, dt) && (a = VoidShots.Aim(host, f.R)) != null) VoidShots.Round(host, time, 15, a.Value, 5, 10);
                    return;
                case 8:
                    if (Every(ref f.C0, 400, dt) && (a = VoidShots.Aim(host, f.R)) != null) VoidShots.Round(host, time, 12, a.Value, 4, 30);
                    if (Every(ref f.C1, 1000, dt) && (a = VoidShots.Aim(host, f.R)) != null) VoidShots.Round(host, time, 1, a.Value, 2, 75);
                    return;
            }
        }

        private static void ToMiddle(Entity host, Fight f, TheVoid w, RealmTime time, int dt)
        {
            if (f.Ms == dt) VoidShots.On(host, ConditionEffectIndex.Invincible, true);
            VoidShots.Sink(host, f.Ms - dt, time);
            if (f.Ms < 800) return;
            VoidShots.MoveToward(host, TheVoid.MidX, TheVoid.MidY, Speeds[f.Stage + 1] * dt / 1000.0);
            if (!VoidShots.Near(host, TheVoid.MidX, TheVoid.MidY)) return;
            Go(f, Phase.Middle);
            VoidShots.On(host, ConditionEffectIndex.Invulnerable, true);
            VoidShots.On(host, ConditionEffectIndex.Invincible, false);
            int last = f.LastAttack;
            do f.Attack = f.R.Next(2); while (f.Attack == last);
            f.LastAttack = f.Attack;
            f.Volley = 0;
        }

        private static void Middle(Entity host, Fight f, RealmTime time, int dt)
        {
            VoidShots.Rise(host, f.Ms, time);
            if (f.Ms >= 2200 + 400 * f.Volley && f.Volley < 18)
            {
                if (f.Attack == 0) VoidShots.From(host, time, 19, 180 + 5 * f.R.Next(9), 8, 45);
                else VoidShots.From(host, time, 18, f.Volley % 2 == 0 ? 270 : 202.5, 8, 45);
                f.Volley++;
            }
            if (VoidShots.Cross(f.Ms, dt, 2400)) VoidShots.On(host, ConditionEffectIndex.Armored, true);
            if (VoidShots.Cross(f.Ms, dt, 3000)) VoidShots.On(host, ConditionEffectIndex.Invulnerable, false);
            if (f.Ms >= 11460) { Go(f, Phase.FromMiddle); f.ArrivedMs = -1; }
        }

        private static void FromMiddle(Entity host, Fight f, TheVoid w, RealmTime time, int dt)
        {
            if (f.Ms == dt)
            {
                VoidShots.On(host, ConditionEffectIndex.Invincible, true);
                VoidShots.On(host, ConditionEffectIndex.Armored, false);
                VoidShots.On(host, ConditionEffectIndex.Invulnerable, false);
            }
            double exit = f.EntryAngle + Math.PI;
            if (f.ArrivedMs < 0)
            {
                VoidShots.Sink(host, f.Ms - 200, time);
                if (f.Ms < 1000) return;
                double r = f.Radius, x = TheVoid.MidX + r * Math.Cos(exit), y = TheVoid.MidY + r * Math.Sin(exit);
                VoidShots.MoveToward(host, x, y, Speeds[f.Stage + 1] * dt / 1000.0);
                if (VoidShots.Near(host, x, y)) f.ArrivedMs = f.Ms;
                return;
            }
            int up = f.Ms - f.ArrivedMs - 500;
            VoidShots.Rise(host, up, time);
            if (up < 1600) return;
            VoidShots.On(host, ConditionEffectIndex.Invincible, false);
            Go(f, Phase.Orbit);
            f.Angle = exit;
            if (f.Stage >= 2) f.ThrowWait = 0;
            f.PatWait = PatternGap;
        }

        private static void StartEnding(Entity host, Enemy e, Fight f, TheVoid w, RealmTime time)
        {
            VoidShots.Say(host, Lines[6][0], 2);
            e.HP = Math.Max(e.HP, (int) (e.MaxHP * 0.2));
            e.UpdateCount++;
            f.Pattern = -1;
            f.CornerWait = -1;
            f.ThrowWait = -1;
            f.ShrinkMs = -1;
            host.SetPresentationStyle("", time);
            VoidShots.On(host, ConditionEffectIndex.Armored, false);
            VoidShots.On(host, ConditionEffectIndex.Invincible, false);
            f.EndAngle = EndingEnd(Math.Atan2(host.Y - TheVoid.MidY, host.X - TheVoid.MidX));
            Go(f, Phase.Ending);
        }

        internal static double EndingEnd(double angle)
        {
            foreach (double end in EndsFour)
            {
                double e = end * Math.PI / 180, ahead = (e - angle) % (2 * Math.PI);
                if (ahead < 0) ahead += 2 * Math.PI;
                if (ahead > Math.PI / 2 && ahead <= Math.PI) return e;
            }
            return -Math.PI / 2;
        }

        private static void Ending(Entity host, Fight f, TheVoid w, RealmTime time, int dt)
        {
            if (VoidShots.Cross(f.Ms, dt, 400)) VoidShots.On(host, ConditionEffectIndex.Invulnerable, true);
            double step = 5.0 * dt / 1000;
            double nx = TheVoid.MidX + f.Radius * Math.Cos(f.EndAngle), ny = TheVoid.MidY + f.Radius * Math.Sin(f.EndAngle);
            double r = Math.Sqrt((host.X - TheVoid.MidX) * (host.X - TheVoid.MidX) + (host.Y - TheVoid.MidY) * (host.Y - TheVoid.MidY));
            if (Math.Abs(r - f.Radius) > 0.5) VoidShots.MoveToward(host, nx, ny, step);
            else
            {
                double before = f.Angle = Math.Atan2(host.Y - TheVoid.MidY, host.X - TheVoid.MidX);
                f.Angle += step / f.Radius;
                if (Passed(before, f.Angle, f.EndAngle)) f.Angle = f.EndAngle;
                OnRing(host, f.Angle, f.Radius);
            }
            if (!VoidShots.Near(host, nx, ny, 0.2) || f.Ms < 400) return;
            Go(f, Phase.Sinking);
            VoidShots.On(host, ConditionEffectIndex.Invincible, true);
            VoidShots.On(host, ConditionEffectIndex.Invulnerable, false);
        }

        private static void Sinking(Entity host, Fight f, RealmTime time, int dt)
        {
            VoidShots.Sink(host, f.Ms - dt, time);
            if (f.Ms < 800) return;
            VoidShots.MoveToward(host, TheVoid.MidX, TheVoid.MidY, 5.0 * dt / 1000);
            if (!VoidShots.Near(host, TheVoid.MidX, TheVoid.MidY)) return;
            Go(f, Phase.Rising);
            VoidShots.On(host, ConditionEffectIndex.Invulnerable, true);
            VoidShots.On(host, ConditionEffectIndex.Invincible, false);
        }

        private static void Rising(Entity host, Fight f, RealmTime time, int dt)
        {
            VoidShots.Rise(host, f.Ms, time);
            if (f.Ms < 1600 + 2210) return;
            Go(f, Phase.Survival);
            VoidShots.Say(host, "As your existence fades, remember it is an honor to have it ended by my hands!", 2);
            f.LastAttack = -1;
            f.Attack = -1;
        }

        private static void Survival(Entity host, Fight f, TheVoid w, RealmTime time, int dt)
        {
            int ms = f.Ms - dt;
            for (int k = 0; k < 4; k++)
                if (VoidShots.Cross(f.Ms, dt, 5010 * k + 1))
                {
                    int a;
                    do a = f.R.Next(3); while (a == f.LastAttack);
                    f.Attack = f.LastAttack = a;
                    f.AttackMs = 0;
                    f.Volley = 0;
                    f.Blue = 5;
                }
            if (ms == 0 || VoidShots.Cross(f.Ms, dt, 14030)) foreach (var d in Diagonals) VoidShots.Throw(host, "LH Greater Void Shade", TheVoid.MidX + d[0], TheVoid.MidY + d[1]);
            if (f.Attack >= 0)
            {
                f.AttackMs += dt;
                int every = f.Attack == 0 ? 200 : 400, count = f.Attack == 0 ? 16 : 8;
                while (f.Volley < count && f.AttackMs >= every * f.Volley + dt)
                {
                    if (f.Attack == 0) VoidShots.From(host, time, 20, 180 + 10 * (f.Blue++ % 6), 6, 60, true);
                    else if (f.Attack == 1) VoidShots.From(host, time, 19, 180 + 5 * f.R.Next(9), 8, 45);
                    else VoidShots.From(host, time, 18, f.Volley % 2 == 0 ? 270 : 202.5, 8, 45);
                    f.Volley++;
                }
            }
            if (f.Ms >= 19850)
            {
                Go(f, Phase.Clones);
                VoidShots.Say(host, "Brace yourselves, for this shall be the last battle your precious realm will ever see!", 2);
            }
        }

        private static readonly string[] CopyNames = { "LH Void Entity N", "LH Void Entity E", "LH Void Entity S", "LH Void Entity W" };
        private static readonly string[] Riddle =
        {
            "A fallen king, an imprisoned queen, an effigy of gold.", "A glacial elder who knows more than you think, and a necromancer of old.",
            "An experiment that surpassed its master, a ventriloquist's final show.", "And a white titan to conquer the Mad God..."
        };

        private static void Clones(Entity host, Fight f, TheVoid w, RealmTime time, int dt)
        {
            if (VoidShots.Cross(f.Ms, dt, 200))
            {
                VoidShots.On(host, ConditionEffectIndex.Invincible, true);
                VoidShots.On(host, ConditionEffectIndex.Invulnerable, false);
            }
            if (f.Ms >= 2200) VoidShots.Sink(host, f.Ms - 2200, time);
            if (VoidShots.Cross(f.Ms, dt, 3010))
            {
                w.Fight.Down = 0;
                w.Fight.Paused = w.Fight.ShootPaused = w.Fight.Sink = false;
                f.Copies.Clear();
                foreach (var n in CopyNames) f.Copies.Add(w.Add(n, TheVoid.MidX, TheVoid.MidY));
                f.NextShade = 9420;
                f.NextGreater = 19440;
                f.DownAt = -1;
            }
            if (f.DownAt < 0)
            {
                if (f.Ms >= f.NextShade) { foreach (var d in Diagonals) VoidShots.Throw(host, "LH Void Shade", TheVoid.MidX + d[0], TheVoid.MidY + d[1]); f.NextShade += 20050; }
                if (f.Ms >= f.NextGreater) { w.Add("LH Greater Void Shade", TheVoid.MidX, TheVoid.MidY); f.NextGreater += 20040; }
                if (f.Copies.Count == 4 && w.Fight.Down >= 4)
                {
                    f.DownAt = f.Ms;
                    w.Fight.Paused = w.Fight.ShootPaused = true;
                }
                return;
            }
            int t = f.Ms - f.DownAt;
            for (int i = 0; i < 4; i++)
                if (VoidShots.Cross(t, dt, 2400 + 1600 * i) && f.Copies[i].Owner != null) VoidShots.Say(f.Copies[i], Riddle[i], 10);
            if (VoidShots.Cross(t, dt, 8820))
                foreach (var c in f.Copies) if (c.Owner != null) VoidShots.ThrowAtNearest(c, "LH Void Fragment");
            if (t >= 9020) VoidShots.Rise(host, t - 9020, time);
            if (VoidShots.Cross(t, dt, 9220)) w.Fight.Paused = false;
            if (VoidShots.Cross(t, dt, 10020)) w.Fight.ShootPaused = false;
            if (t >= 10420)
            {
                Go(f, Phase.Final);
                VoidShots.Say(host, "ALL UNDER MY CONTROL!", 10);
            }
        }

        internal const int FinalCycle = 19430;

        private static void Final(Entity host, Enemy e, Fight f, TheVoid w, RealmTime time, int dt)
        {
            int c = f.Ms % FinalCycle, before = c - dt;
            bool at(int ms) => before < ms && c >= ms;
            if (at(200))
            {
                VoidShots.On(host, ConditionEffectIndex.Invulnerable, true);
                VoidShots.On(host, ConditionEffectIndex.Invincible, false);
                host.SetPresentationStyle("", time);
            }
            if (at(1000) || at(6020)) VoidShots.ThrowAtNearest(host, "LH Greater Void Shade");
            if (at(2200) || at(3410)) VoidShots.From(host, time, 21, 180, 24, 15);
            if (at(2810)) VoidShots.From(host, time, 21, 187.5, 24, 15);
            for (int k = 0; k < 9; k++)
                if (at(4210 + 600 * k))
                {
                    double? a = VoidShots.Aim(host, f.R);
                    double first = a ?? f.R.Next(360);
                    for (int q = 0; q < 4; q++) VoidShots.Round(host, time, 21, first + 90 * q, 4, 20);
                }
            if (at(9430)) VoidShots.On(host, ConditionEffectIndex.Invulnerable, false);
            if (c >= 9430 && e.HP <= e.MaxHP * 0.10) StartDying(host, f, w, time);
        }

        private static readonly int[] Forms = { 7, 9, 8, 10, 6, 0 };
        private static readonly int[] Ins = { 13, 15, 14, 16, 12, 17 };
        private static readonly int[] FormMs = { 810, 3820, 6840, 9840, 12860, 15880 };

        private static void StartDying(Entity host, Fight f, TheVoid w, RealmTime time)
        {
            Go(f, Phase.Dying);
            VoidShots.Say(host, "...", 17);
            w.Fight.Sink = true;
            foreach (var m in w.Enemies.Values.ToList())
                if (m.ObjectDesc != null && (m.ObjectDesc.ObjectId == "LH Void Fragment" || m.ObjectDesc.ObjectId == "LH Void Shade" || m.ObjectDesc.ObjectId == "LH Greater Void Shade"))
                    w.LeaveWorld(m);
        }

        private static void Dying(Entity host, Fight f, TheVoid w, RealmTime time, int dt)
        {
            if (VoidShots.Cross(f.Ms, dt, 200)) VoidShots.On(host, ConditionEffectIndex.Invulnerable, true);
            for (int k = 0; k < Forms.Length; k++)
            {
                int at = FormMs[k];
                if (VoidShots.Cross(f.Ms, dt, at - 610)) host.SetPresentationStyle("SetAlt" + (k == 0 ? 17 : Ins[k - 1]), time);
                if (VoidShots.Cross(f.Ms, dt, at - 410)) host.SetPresentationStyle("SetAlt11", time);
                if (VoidShots.Cross(f.Ms, dt, at - 210))
                {
                    host.SetPresentationStyle("SetAlt" + Ins[k], time);
                    if (k == 4) w.Crown();
                }
                if (VoidShots.Cross(f.Ms, dt, at))
                {
                    host.SetPresentationStyle(Forms[k] == 0 ? "" : "SetAlt" + Forms[k], time);
                    w.PaintStep(k);
                }
            }
            if (VoidShots.Cross(f.Ms, dt, 17490)) VoidShots.Say(host, "No... NO! THIS IS NOT THE END!", 2);
            if (VoidShots.Cross(f.Ms, dt, 17690)) host.SetPresentationStyle("SetAlt1", time);
            for (int s = 2; s <= 5; s++) if (VoidShots.Cross(f.Ms, dt, 19700 + 200 * (s - 2))) host.SetPresentationStyle("SetAlt" + s, time);
            if (VoidShots.Cross(f.Ms, dt, 20100)) VoidShots.Say(host, "You fools... You can never truly defeat me! I am in all of you! I AM all of you!", 2);
            if (VoidShots.Cross(f.Ms, dt, 25140)) VoidShots.Say(host, "I am the embodiment of your own sin! To destroy me would be to destroy yourselves!", 2);
            if (f.Ms >= 25340)
            {
                VoidShots.On(host, ConditionEffectIndex.Invulnerable, false);
                Go(f, Phase.Flame);
                f.FlameX = host.X;
                f.FlameY = host.Y;
            }
        }

        private const int FlameLastMs = 20000;

        private static void Flame(Entity host, Fight f, int dt)
        {
            var e = host as Enemy;
            if (e != null && e.HP > 1 && VoidShots.Cross(f.Ms, dt, FlameLastMs))
            {
                e.HP = 1;
                e.UpdateCount++;
            }
            if (VoidShots.Near(host, f.FlameX, f.FlameY, 0.05))
            {
                double a = f.R.NextDouble() * 2 * Math.PI, r = f.R.NextDouble();
                f.FlameX = TheVoid.MidX + r * Math.Cos(a);
                f.FlameY = TheVoid.MidY + r * Math.Sin(a);
            }
            VoidShots.MoveToward(host, f.FlameX, f.FlameY, 2.2 * dt / 1000);
        }
    }

    internal class VoidCopyFight : Behavior
    {
        private static readonly string[] DownLines =
        {
            "Oryx will kneel before me!", "You putrid pawns really think you can defy fate? Laughable!",
            "The end of the world is upon us! Relinquish your spirits to the Void, and watch helplessly as your universe is eradicated!",
            "Eons of meticulous planning have lead to this moment. I will not let such a mindless crowd get in my way!"
        };

        private sealed class Copy
        {
            public double Spoke, Angle;
            public int Ms, Block = -1, BlockMs, C0, Step, SinkMs = -1;
            public bool Down, Out;
            public Random R => wServer.logic.Behavior.Random;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            string id = host.ObjectDesc.ObjectId;
            char d = id[id.Length - 1];
            var c = new Copy { Spoke = d == 'N' ? -Math.PI / 2 : d == 'E' ? 0 : d == 'S' ? Math.PI / 2 : Math.PI };
            c.Angle = c.Spoke;
            state = c;
            host.SetPresentationStyle("SetAlt30", time);
            VoidShots.On(host, ConditionEffectIndex.Invincible, true);
            VoidShots.On(host, ConditionEffectIndex.ArmorBrokenImmune, true);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = state as Copy;
            var e = host as Enemy;
            var w = host.Owner as TheVoid;
            if (c == null || e == null || w == null) return;
            int dt = time.thisTickTimes;
            if (w.Fight.Sink)
            {
                if (c.SinkMs < 0) { c.SinkMs = 0; VoidShots.On(host, ConditionEffectIndex.Invulnerable, true); }
                c.SinkMs += dt;
                VoidShots.Sink(host, c.SinkMs - 200, time);
                if (c.SinkMs >= 1210) w.LeaveWorld(host);
                return;
            }
            c.Ms += dt;
            if (!c.Down && e.HP <= e.MaxHP / 2 && c.Ms > 5810)
            {
                c.Down = true;
                VoidShots.ThrowAtNearest(host, "LH Void Fragment");
                VoidShots.Say(host, DownLines[Math.Min(3, w.Fight.Down)], 10);
                w.Fight.Down++;
                VoidShots.On(host, ConditionEffectIndex.Invulnerable, true);
                e.HP = e.MaxHP;
                e.UpdateCount++;
            }
            double r = w.Orbit;
            if (!c.Out)
            {
                if (c.Ms >= 400)
                {
                    double x = TheVoid.MidX + r * Math.Cos(c.Spoke), y = TheVoid.MidY + r * Math.Sin(c.Spoke);
                    VoidShots.MoveToward(host, x, y, 5.0 * dt / 1000);
                    c.Out = VoidShots.Near(host, x, y);
                }
            }
            else if (c.Ms >= 6810 && !w.Fight.Paused)
            {
                c.Angle += 5.0 * dt / 1000 / r;
                VoidEntityFight.OnRing(host, c.Angle, r);
            }
            if (c.Ms >= 4200 && c.Ms - dt < 4200 + 1600) VoidShots.Rise(host, c.Ms - 4200, time);
            if (VoidShots.Cross(c.Ms, dt, 5810)) VoidShots.On(host, ConditionEffectIndex.Invincible, false);
            if (VoidShots.Cross(c.Ms, dt, 6410)) VoidShots.Say(host, "Join us, heroes! The Void lusts for your souls!", 2);
            if (c.Ms < 7610) return;
            if (w.Fight.ShootPaused) { c.Block = -1; return; }
            if (c.Block < 0 || c.BlockMs >= 11220)
            {
                c.Block = c.R.Next(3);
                c.BlockMs = 0;
                c.C0 = 0;
                c.Step = 0;
            }
            c.BlockMs += dt;
            c.C0 -= dt;
            if (c.C0 > 0) return;
            double? a;
            switch (c.Block)
            {
                case 0:
                    VoidShots.From(host, time, 2, 180 + 10 * (c.Step++ % 6), 6, 60, true);
                    c.C0 += 1000;
                    return;
                case 1:
                    if ((a = VoidShots.Aim(host, c.R)) != null) VoidShots.Round(host, time, 1, a.Value, new[] { 1, 4, 7, 2 }[c.Step++ % 4], 45);
                    c.C0 += 1200;
                    return;
                default:
                    if ((a = VoidShots.Aim(host, c.R)) != null) VoidShots.Round(host, time, 0, a.Value, 3, 45);
                    c.C0 += 1800;
                    return;
            }
        }
    }

    internal class VoidMinionWalk : Behavior
    {
        private readonly double pace;

        public VoidMinionWalk(double tilesPerSecond)
        {
            pace = tilesPerSecond;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.HasConditionEffect(ConditionEffects.Paralyzed) || host.HasConditionEffect(ConditionEffects.Stasis)) return;
            double step = time.thisTickTimes / 1000.0;
            if (state == null)
            {
                double dx = TheVoid.MidX - host.X, dy = TheVoid.MidY - host.Y;
                if (host.Owner is TheVoid && dx * dx + dy * dy > 14 * 14)
                {
                    VoidShots.MoveToward(host, TheVoid.MidX, TheVoid.MidY, 6 * step);
                    return;
                }
                state = true;
            }
            var p = VoidShots.Nearest(host, 40);
            if (p == null || p.Dist(host) <= 1) return;
            VoidShots.MoveToward(host, p.X, p.Y, Math.Min(pace * step, p.Dist(host) - 1));
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
