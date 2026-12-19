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

    internal class ShaitanFight : Behavior
    {
        internal const string PhaseKey = "ShaitanPhase";
        internal const float Cx = 32.5f, Cy = 41.5f;
        internal const float LeftX = 24.5f, RightX = 40.5f;
        internal const float SouthY = 46.6f;
        internal const string Head = "md2 Head of Shaitan", LeftHand = "md2 Left Hand of Shaitan", RightHand = "md2 Right Hand of Shaitan",
            CreepyHands = "md2 CreepyHands", CreepyHead = "md2 CreepyHead";
        internal const int FireStorm = 0, Firewave = 1, FireBall = 2, Web = 4, LaserBody = 5, LaserTail = 7, LaserHead = 8;
        internal const double WakeRange = 15;
        internal const string WakeLine = "You disturb an ancient evil...", UpsetLine = "YOU ARE BEGINNING TO UPSET ME. ENJOY A FAST DEATH!",
            FistsLine = "Let loose the fists of war!", FoolishLine = "You make a foolish mistake, mortal.", ConsumedLine = "BE CONSUMED BY FLAMES!",
            ChaosLine = "YOU DO NOT KNOW CHAOS!", MadGodLine = "THE MAD GOD SHALL KNOW OF THESE TRANSGRESSIONS!";
        internal static readonly string[] HandsLines =
        {
            "Yes, little mortals. Meet your doom at the hands of SHAITAN!",
            "My firey fingers of frustrating flame force foes to fumble, fall, and fail!"
        };
        private static readonly float[][] Steps = { new[] { 39.5f, 41.5f }, new[] { 32.5f, 48.5f }, new[] { 25.5f, 41.5f }, new[] { 32.5f, 34.5f } };
        private static readonly float[][] Heads70 = { new[] { 40.5f, 41.5f }, new[] { 28.5f, 48.43f }, new[] { 28.5f, 34.57f } };
        private static readonly float[][] Heads50 = { new[] { 38.157f, 47.157f }, new[] { 26.843f, 47.157f }, new[] { 26.843f, 35.843f }, new[] { 37.089f, 34.947f } };
        private static readonly int[] Upset2 = { 250, 220, 210, 220, 250, 210, 260, 210, 230 };
        private static readonly int[] Foolish0 = { 340, 70, 25, 295 };

        internal enum Phase { Dormant, Waking, Hands93, Cycle, Centre, P80, P70, P61, P50, P41, P30, Consumed, P20, P10, Dead }

        private sealed class Fight
        {
            public Phase Phase = Phase.Dormant;
            public int Ms;
            public double Next = 112000.0 / 120000;
            public int HandsDeadAt = -1;
            public int CycleMs = -1;
            public int Volley;
            public double Turn;
            public int Lasers = -1;
            public double LaserAngle;
            public int WaveAt = -1, ArmorAt = -1;
            public int NextHead = -1;
            public float SlideTo = RightX - 4;
            public readonly Entity[] HandsOf = new Entity[2];
            public readonly Entity[] Creeps = new Entity[4];
            public int CreepsAt = -1;
            public int CreepsBackAt = -1;
            public bool CreepsOn;
            public int[] HandBack = { -1, -1 };
            public readonly List<Entity> Heads = new List<Entity>();
            public int Clock;
            public readonly List<KeyValuePair<int, Action>> Later = new List<KeyValuePair<int, Action>>();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight();
            state = f;
            host.Size = 0;
            host.UpdateCount++;
            host.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
            host.StateStorage[PhaseKey] = Phase.Dormant;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            var e = host as Enemy;
            if (f == null || e == null || host.Owner == null || f.Phase == Phase.Dead) return;
            int dt = time.thisTickTimes;
            f.Ms += dt;
            f.Clock += dt;
            host.StateStorage[PhaseKey] = f.Phase;
            double hp = e.HP / (double) e.MaxHP;
            foreach (var later in f.Later.Where(l => l.Key <= f.Clock).ToArray()) { f.Later.Remove(later); later.Value(); }
            Creeps(host, f);
            HandsBack(host, f);
            var before = f.Phase;
            Run(host, e, f, dt, time, hp);
            if (f.Phase != before && f.Phase != Phase.Dead) Run(host, e, f, 1, time, hp);
        }

        private static void Run(Entity host, Enemy e, Fight f, int dt, RealmTime time, double hp)
        {
            switch (f.Phase)
            {
                case Phase.Dormant:
                    if (!host.Owner.Players.Values.Any(p => p.Dist(host) <= WakeRange)) { f.Ms = 0; return; }
                    if (dt == 1) return;
                    Go(host, f, Phase.Waking);
                    return;
                case Phase.Waking: Waking(host, f, dt, time, hp); return;
                case Phase.Hands93: Hands93(host, f, dt, time); return;
                case Phase.Cycle: Cycle(host, f, dt, time, hp); return;
                case Phase.Centre: Centre(host, f, dt, time, hp); return;
                case Phase.P80: P80(host, f, dt, time, hp); return;
                case Phase.P70: P70(host, f, dt, time, hp); return;
                case Phase.P61: P61(host, f, dt, time); return;
                case Phase.P50: P50(host, f, dt, time, hp); return;
                case Phase.P41: P41(host, f, dt, time); return;
                case Phase.P30: P30(host, f, dt, time); return;
                case Phase.Consumed: Consumed(host, f, dt, time, hp); return;
                case Phase.P20: P20(host, f, dt, time, hp); return;
                case Phase.P10: P10(host, e, f, dt, time); return;
            }
        }

        private static void Go(Entity host, Fight f, Phase p)
        {
            f.Phase = p;
            f.Ms = 0;
            f.Volley = 0;
            host.StateStorage[PhaseKey] = p;
        }

        private static bool At(Fight f, int dt, int ms) { return f.Ms >= ms && f.Ms - dt < ms; }

        private static bool Every(Fight f, int dt, int from, int period)
        {
            if (f.Ms < from) return false;
            int was = f.Ms - dt;
            return was < from || (f.Ms - from) / period != (was - from) / period;
        }

        private static void Cond(Entity host, ConditionEffectIndex c, bool on) { host.ForceConditionEffect(c, on); }

        private static bool Open(Entity host)
        {
            return !host.HasConditionEffect(ConditionEffects.Invulnerable) && !host.HasConditionEffect(ConditionEffects.Invincible);
        }

        private static void Waking(Entity host, Fight f, int dt, RealmTime time, double hp)
        {
            if (At(f, dt, 5440)) { Cond(host, ConditionEffectIndex.Invincible, false); Cond(host, ConditionEffectIndex.Invulnerable, true); }
            if (f.Ms > 5440 && host.Size < 250 && Every(f, dt, 5640, 200)) { host.Size = Math.Min(250, host.Size + 10); host.UpdateCount++; }
            if (At(f, dt, 12300)) Say(host, WakeLine, 1);
            if (Every(f, dt, 12500, 1000))
            {
                double a = new[] { 300, 145, 30 }[f.Volley++ % 3];
                Fan(host, time, FireStorm, a, 5, 30);
                Fan(host, time, FireStorm, a + 180, 5, 30);
            }
            if (At(f, dt, 15530)) Cond(host, ConditionEffectIndex.Invulnerable, false);
            if (f.Ms >= 15530 && hp <= f.Next)
            {
                Go(host, f, Phase.Hands93);
                Say(host, HandsLines[Random.Next(HandsLines.Length)], 1);
                SpawnHands(host, f, ShaitanHand.Mode.Swing);
            }
        }

        private static void Hands93(Entity host, Fight f, int dt, RealmTime time)
        {
            HandsWait(host, f, dt);
            if (f.Phase != Phase.Hands93) return;
            if (Every(f, dt, 200, 2000)) Fan(host, time, FireBall, f.Volley++ % 2 == 0 ? 180 : 195, 12, 30);
            if (Every(f, dt, 200, 600)) Aimed(host, time, FireStorm, 1, 0, 0, 6.5);
            f.Next = 0.8;
        }

        private static void HandsWait(Entity host, Fight f, int dt)
        {
            if (At(f, dt, 200)) Cond(host, ConditionEffectIndex.Invulnerable, true);
            bool alive = f.HandsOf.Any(h => h != null && h.Owner != null) || f.HandBack[0] >= 0 || f.HandBack[1] >= 0;
            if (alive || f.Ms < 200) return;
            if (f.HandsDeadAt < 0)
            {
                f.HandsDeadAt = f.Ms;
                f.CreepsAt = f.Clock + 5000;
                return;
            }
            if (f.Ms - f.HandsDeadAt < 200) return;
            f.HandsDeadAt = -1;
            Cond(host, ConditionEffectIndex.Invulnerable, false);
            Go(host, f, Phase.Cycle);
            f.CycleMs = 0;
            f.Turn = 240;
        }

        private static void Cycle(Entity host, Fight f, int dt, RealmTime time, double hp)
        {
            int step = f.Ms / 4000, s = f.Ms % 4000, was = s - dt;
            if (step >= 4)
            {
                if (At(f, dt, 16000)) { Cond(host, ConditionEffectIndex.Invulnerable, true); host.SetPresentationStyle("", time); }
                MoveTo(host, Cx, Cy, 10, dt);
                if (f.Ms >= 18000) { Cond(host, ConditionEffectIndex.Invulnerable, false); Go(host, f, Phase.Centre); f.Turn = 240; }
                return;
            }
            if (was < 0) { Cond(host, ConditionEffectIndex.Invincible, true); host.SetPresentationStyle("SetAlt1", time); }
            if (s < 2000) { MoveTo(host, Steps[step][0], Steps[step][1], 10, dt); return; }
            if (was < 2000) { Cond(host, ConditionEffectIndex.Invincible, false); host.SetPresentationStyle("", time); }
            if (was < 2000 || (s >= 3200 && was < 3200)) Aimed(host, time, FireStorm, 5, 30, Random.Next(-60, 61), 20);
            foreach (int at in new[] { 2200, 2600, 3000, 3400 })
                if (s >= at && was < at) { Fan(host, time, Firewave, f.Turn, 4, 90); f.Turn += 22.5; }
            if (s >= 2000) Threshold(host, f, hp, time);
        }

        private static void Centre(Entity host, Fight f, int dt, RealmTime time, double hp)
        {
            if (Every(f, dt, 0, 1200)) Aimed(host, time, FireStorm, 5, 30, Random.Next(-60, 61), 20);
            if (Every(f, dt, 200, 400)) { Fan(host, time, Firewave, f.Turn, 4, 90); f.Turn += 22.5; }
            Threshold(host, f, hp, time);
        }

        private static void Threshold(Entity host, Fight f, double hp, RealmTime time)
        {
            if (hp > f.Next || !Open(host)) return;
            f.CycleMs = -1;
            host.SetPresentationStyle("", time);
            if (f.Next >= 0.8) { Go(host, f, Phase.P80); Cond(host, ConditionEffectIndex.Invulnerable, true); f.CreepsOn = true; f.Next = 0.7; }
            else if (f.Next >= 0.5) { StartP50(host, f); }
            else { StartP30(host, f); }
        }

        private static void P80(Entity host, Fight f, int dt, RealmTime time, double hp)
        {
            MoveTo(host, Cx, Cy, 10, dt);
            if (At(f, dt, 1620)) Cond(host, ConditionEffectIndex.Invulnerable, false);
            if (Every(f, dt, 1410, 1200)) LavaThrow(host, f);
            if (At(f, dt, 2220)) FillCreeps(host, f);
            if (f.Ms >= 2620)
            {
                int c = (f.Ms - 2620) % 2000, w = c - dt;
                int[] at = { 0, 200, 400, 600 }, angle = { 216, 234, 252, 258 };
                for (int i = 0; i < 4; i++)
                    if (c >= at[i] && w < at[i]) Fan(host, time, FireStorm, angle[i], 5, 72);
            }
            if (f.Ms >= 1620 && hp <= 0.7 && Open(host)) StartP70(host, f);
        }

        private static void StartP70(Entity host, Fight f)
        {
            Go(host, f, Phase.P70);
            f.CreepsOn = false;
            Cond(host, ConditionEffectIndex.Invulnerable, true);
            (host.Owner as Shaitan)?.Relay("Upset");
        }

        private static void P70(Entity host, Fight f, int dt, RealmTime time, double hp)
        {
            MoveTo(host, Cx, Cy, 10, dt);
            if (At(f, dt, 1410)) { Say(host, UpsetLine, 2); Flash(host); }
            if (At(f, dt, 4440)) foreach (var p in Heads70) Throw(host, p[0], p[1], 0.6f);
            if (At(f, dt, 5040)) foreach (var p in Heads70) f.Heads.Add(Spawn(host, CreepyHead, p[0], p[1]));
            if (At(f, dt, 5450)) Cond(host, ConditionEffectIndex.Invulnerable, false);
            if (Every(f, dt, 5250, 600)) Aimed(host, time, FireStorm, 1, 0, 0, 20);
            if (f.Ms >= 5850)
            {
                int c = (f.Ms - 5850) % 1000, w = c - dt;
                foreach (int at in new[] { 0, 200, 400 })
                    if (c >= at && w < at) Fan(host, time, FireBall, Upset2[f.Volley % Upset2.Length], 4, 90);
                if (c >= 400 && w < 400) f.Volley++;
            }
            if (f.Ms > 5040) ArmorAfterHeads(host, f);
            if (f.Ms >= 5450 && hp <= 0.61 && Open(host))
            {
                Go(host, f, Phase.P61);
                f.ArmorAt = -1;
                Cond(host, ConditionEffectIndex.ArmorBroken, false);
                Say(host, FistsLine, 1);
                SpawnHands(host, f, ShaitanHand.Mode.Patrol);
                f.Next = 0.5;
            }
        }

        private static void ArmorAfterHeads(Entity host, Fight f)
        {
            f.Heads.RemoveAll(h => h == null || h.Owner == null);
            if (f.Heads.Count > 0) { f.ArmorAt = -1; return; }
            if (host.HasConditionEffect(ConditionEffects.ArmorBroken)) return;
            if (f.ArmorAt < 0) f.ArmorAt = f.Ms + 200;
            else if (f.Ms >= f.ArmorAt) { f.ArmorAt = -1; Cond(host, ConditionEffectIndex.ArmorBroken, true); }
        }

        private static void P61(Entity host, Fight f, int dt, RealmTime time)
        {
            if (f.Ms >= 200)
            {
                int c = (f.Ms - 200) % 3000, w = c - dt;
                if (w < 0) Fan(host, time, FireStorm, new[] { 300, 120, 30, 210 }[f.Volley++ % 4], 5, 30);
                if (c >= 1600 && w < 1600) Fan(host, time, FireStorm, new[] { 300, 120, 30, 210 }[f.Volley++ % 4], 5, 30);
            }
            HandsWait(host, f, dt);
        }

        private static void StartP50(Entity host, Fight f)
        {
            Go(host, f, Phase.P50);
            f.CreepsOn = false;
            Cond(host, ConditionEffectIndex.Invulnerable, true);
            f.WaveAt = 2000;
            f.Turn = 0;
            f.Next = 0.41;
        }

        private static void P50(Entity host, Fight f, int dt, RealmTime time, double hp)
        {
            MoveTo(host, Cx, Cy, 10, dt);
            int w = f.WaveAt;
            if (w >= 0)
            {
                if (At(f, dt, w)) foreach (var p in Heads50) Throw(host, p[0], p[1], 0.6f);
                if (At(f, dt, w + 220)) { Cond(host, ConditionEffectIndex.ArmorBroken, false); Cond(host, ConditionEffectIndex.Armored, true); Cond(host, ConditionEffectIndex.Invulnerable, true); }
                if (At(f, dt, w + 620)) foreach (var p in Heads50) f.Heads.Add(Spawn(host, CreepyHead, p[0], p[1]));
                if (At(f, dt, w + 1020)) { Cond(host, ConditionEffectIndex.Armored, false); Cond(host, ConditionEffectIndex.Invulnerable, false); }
                if (f.Ms >= w + 820 && !host.HasConditionEffect(ConditionEffects.ArmorBroken) && Every(f, dt, w + 820, 1200)) LavaThrow(host, f);
                if (f.Ms >= w + 1020 && !host.HasConditionEffect(ConditionEffects.ArmorBroken))
                {
                    ArmorAfterHeads(host, f);
                    if (host.HasConditionEffect(ConditionEffects.ArmorBroken)) f.WaveAt = f.Ms + 3630;
                }
            }
            if (Every(f, dt, 2820, 600)) Aimed(host, time, FireStorm, 1, 0, 0, 20);
            if (Every(f, dt, 2820, 1000))
            {
                double a = 180 + 10 * f.Volley, b = 270 - 10 * f.Volley;
                f.Volley++;
                Fan(host, time, FireBall, a, 4, 90);
                if (((a - b) % 90 + 90) % 90 > 0.5) Fan(host, time, FireBall, b, 4, 90);
            }
            if (hp <= 0.41 && !host.HasConditionEffect(ConditionEffects.Invulnerable) && f.Ms > 2000)
            {
                Go(host, f, Phase.P41);
                f.WaveAt = f.ArmorAt = -1;
                Cond(host, ConditionEffectIndex.ArmorBroken, false);
                Cond(host, ConditionEffectIndex.Armored, false);
                Cond(host, ConditionEffectIndex.Invulnerable, true);
                SpawnHands(host, f, ShaitanHand.Mode.Orbit);
                f.Next = 0.3;
            }
        }

        private static void P41(Entity host, Fight f, int dt, RealmTime time)
        {
            if (At(f, dt, 200)) { foreach (var h in f.Heads) if (h.Owner != null) h.Owner.LeaveWorld(h); f.Heads.Clear(); }
            if (Every(f, dt, 0, 2000) && f.HandsDeadAt < 0) LavaThrow(host, f);
            HandsWait(host, f, dt);
        }

        private static void StartP30(Entity host, Fight f)
        {
            Go(host, f, Phase.P30);
            f.CreepsOn = false;
            Cond(host, ConditionEffectIndex.Invulnerable, true);
            f.SlideTo = Cx + 4;
            (host.Owner as Shaitan)?.Relay("Foolish");
        }

        private static void P30(Entity host, Fight f, int dt, RealmTime time)
        {
            if (At(f, dt, 1410)) { Say(host, FoolishLine, 5); Flash(host); }
            if (At(f, dt, 5850)) SpawnHands(host, f, ShaitanHand.Mode.Slide);
            if (f.Ms < 6450) MoveTo(host, Cx, Cy, 10, dt);
            else
            {
                if (MoveTo(host, f.SlideTo, Cy, 3, dt)) f.SlideTo = f.SlideTo > Cx ? Cx - 4 : Cx + 4;
            }
            if (Every(f, dt, 6050, 1000))
            {
                double a = Foolish0[f.Volley++ % Foolish0.Length];
                Fan(host, time, FireStorm, a, 3, 20);
                Fan(host, time, FireStorm, a + 180, 3, 20);
            }
            if (Every(f, dt, 6450, 3000)) Aimed(host, time, FireBall, 3, 30, 30, 20);
            if (f.Ms < 5850 + dt) return;
            if (f.HandsOf.Any(h => h != null && h.Owner != null)) return;
            Go(host, f, Phase.Consumed);
            Say(host, ConsumedLine, 5);
            f.NextHead = 0;
        }

        private static void Consumed(Entity host, Fight f, int dt, RealmTime time, double hp)
        {
            MoveTo(host, Cx, Cy, 10, dt);
            if (f.NextHead >= 0 && f.Ms >= f.NextHead)
            {
                float x = host.X, y = 49.5f;
                Throw(host, x, y, 0.6f);
                f.NextHead = f.Ms + 15000;
                f.Later.Add(new KeyValuePair<int, Action>(f.Clock + 600, () => { if (host.Owner != null) f.Heads.Add(Spawn(host, CreepyHead, x, y)); }));
            }
            if (At(f, dt, 2210)) Cond(host, ConditionEffectIndex.Invulnerable, false);
            if (Every(f, dt, 1200, 1200)) LavaThrow(host, f);
            if (f.Ms >= 1410)
            {
                int c = (f.Ms - 1410) % 3600, w2 = c - dt;
                for (int i = 0; i < 3; i++)
                    if (c >= i * 1000 && w2 < i * 1000) Fan(host, time, FireStorm, 255 + 40 * i, 3, 120);
            }
            if (f.Ms >= 2210 && hp <= 0.2 && Open(host))
            {
                Go(host, f, Phase.P20);
                Cond(host, ConditionEffectIndex.Invulnerable, true);
                (host.Owner as Shaitan)?.Relay("Chaos");
            }
        }

        private static void P20(Entity host, Fight f, int dt, RealmTime time, double hp)
        {
            if (At(f, dt, 1000)) Say(host, ChaosLine, 5);
            int[] styleAt = { 200, 810, 1210, 1410, 1610, 1810, 2220 };
            string[] styles = { "SetAlt10", "SetAlt11", "SetAlt12", "SetAlt13", "SetAlt14", "SetAlt15", "SetAlt9" };
            for (int i = 0; i < styleAt.Length; i++) if (At(f, dt, styleAt[i])) host.SetPresentationStyle(styles[i], time);
            if (At(f, dt, 6430)) Cond(host, ConditionEffectIndex.Invulnerable, false);
            if (f.Ms >= 7440)
            {
                int c = (f.Ms - 7440) % 5850, w = c - dt;
                if (w < 0) Cond(host, ConditionEffectIndex.ArmorBroken, true);
                if (c >= 2200 && w < 2200) { Cond(host, ConditionEffectIndex.ArmorBroken, false); Cond(host, ConditionEffectIndex.Invulnerable, true); }
                if (c >= 3800 && w < 3800) Cond(host, ConditionEffectIndex.Invulnerable, false);
            }
            if (Every(f, dt, 3620, 5850)) for (int i = 0; i < 4; i++) Spawn(host, CreepyHands, Cx, Cy);
            if (Every(f, dt, 3620, 800)) Aimed(host, time, FireStorm, 4, 90, 45, 20);
            if (Every(f, dt, 3620, 1200)) LavaThrow(host, f);
            if (f.Ms >= 6230)
            {
                int c = (f.Ms - 6230) % 5850, w = c - dt;
                if (w < 0)
                {
                    var p = host.GetNearestEntity(30, true);
                    f.LaserAngle = p == null ? 90 : Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
                }
                for (int i = 0; i < 6; i++) if (c >= i * 200 && w < i * 200) Fan(host, time, Web, f.LaserAngle, 3, 120);
                if (c >= 1000 && w < 1000) Fan(host, time, LaserHead, f.LaserAngle, 3, 120);
                for (int i = 0; i < 10; i++) if (c >= 1200 + i * 200 && w < 1200 + i * 200) Fan(host, time, LaserBody, f.LaserAngle, 3, 120);
                if (c >= 3200 && w < 3200) Fan(host, time, LaserTail, f.LaserAngle, 3, 120);
            }
            if (hp <= 0.1 && f.Ms > 6430)
            {
                Go(host, f, Phase.P10);
                Cond(host, ConditionEffectIndex.ArmorBroken, false);
                Cond(host, ConditionEffectIndex.Invulnerable, true);
                Say(host, MadGodLine, 2);
            }
        }

        private static void P10(Entity host, Enemy e, Fight f, int dt, RealmTime time)
        {
            if (At(f, dt, 3020)) Fan(host, time, FireStorm, 0, 5, 72);
            if (f.Ms < 3230) return;
            f.Phase = Phase.Dead;
            host.StateStorage[PhaseKey] = Phase.Dead;
            var world = host.Owner as Shaitan;
            Spawn(host, "Realm Portal", Cx, Cy);
            Cond(host, ConditionEffectIndex.Invulnerable, false);
            e.Death(time);
            world?.Gone();
        }

        private static void SpawnHands(Entity host, Fight f, ShaitanHand.Mode mode)
        {
            f.HandsDeadAt = -1;
            f.HandBack[0] = f.HandBack[1] = -1;
            f.HandsOf[0] = Hand(host, LeftHand, LeftX, mode);
            f.HandsOf[1] = Hand(host, RightHand, RightX, mode);
        }

        private static Entity Hand(Entity host, string name, float x, ShaitanHand.Mode mode)
        {
            Entity h = Entity.Resolve(host.Manager, name);
            h.StateStorage[ShaitanHand.ModeKey] = mode;
            h.StateStorage[ShaitanHand.HeadKey] = host;
            h.Move(x, Cy);
            host.Owner.EnterWorld(h);
            return h;
        }

        private static void HandsBack(Entity host, Fight f)
        {
            bool waiting = f.Phase == Phase.Hands93 || f.Phase == Phase.P61 || f.Phase == Phase.P41;
            for (int i = 0; i < 2; i++)
            {
                var h = f.HandsOf[i];
                var other = f.HandsOf[1 - i];
                if (!waiting) { f.HandBack[i] = -1; continue; }
                if (h != null && h.Owner == null && f.HandBack[i] < 0 && other != null && other.Owner != null) f.HandBack[i] = f.Clock + 9070;
                if (f.HandBack[i] >= 0 && (other == null || other.Owner == null) && f.Clock < f.HandBack[i]) f.HandBack[i] = -1;
                if (f.HandBack[i] >= 0 && f.Clock >= f.HandBack[i])
                {
                    f.HandBack[i] = -1;
                    var mode = h != null && h.StateStorage.TryGetValue(ShaitanHand.ModeKey, out object m) ? (ShaitanHand.Mode) m : ShaitanHand.Mode.Swing;
                    f.HandsOf[i] = Hand(host, i == 0 ? LeftHand : RightHand, i == 0 ? LeftX : RightX, mode);
                }
            }
        }

        private static void Creeps(Entity host, Fight f)
        {
            if (f.CreepsAt >= 0 && f.Clock >= f.CreepsAt) { f.CreepsAt = -1; f.CreepsOn = true; FillCreeps(host, f); }
            if (!f.CreepsOn) { f.CreepsBackAt = -1; return; }
            int alive = f.Creeps.Count(c => c != null && c.Owner != null);
            if (alive == 0) { f.CreepsBackAt = -1; return; }
            if (alive == 1 && f.CreepsBackAt < 0) f.CreepsBackAt = f.Clock + 2400;
            if (f.CreepsBackAt >= 0 && f.Clock >= f.CreepsBackAt) { f.CreepsBackAt = -1; FillCreeps(host, f); }
        }

        private static void FillCreeps(Entity host, Fight f)
        {
            float[][] at = { new[] { 25.5f, 41.5f }, new[] { 39.5f, 41.5f }, new[] { 32.5f, 34.5f }, new[] { 32.5f, 48.5f } };
            for (int i = 0; i < 4; i++)
                if (f.Creeps[i] == null || f.Creeps[i].Owner == null) f.Creeps[i] = Spawn(host, CreepyHands, at[i][0], at[i][1]);
        }

        private static void LavaThrow(Entity host, Fight f)
        {
            var players = host.Owner.Players.Values.Where(p => p.Dist(host) <= 20).ToArray();
            if (players.Length == 0) return;
            var p = players[Random.Next(players.Length)];
            Throw(host, p.X, p.Y, 1.6f);
            (host.Owner as Shaitan)?.LavaAt((int) p.X, (int) p.Y, 1800, 10100);
        }

        internal static bool MoveTo(Entity host, float x, float y, double speed, int dt)
        {
            double dx = x - host.X, dy = y - host.Y, d = Math.Sqrt(dx * dx + dy * dy), step = speed * dt / 1000;
            if (d < 0.01) return true;
            if (d <= step) host.Move(x, y);
            else host.Move((float) (host.X + dx / d * step), (float) (host.Y + dy / d * step));
            host.UpdateCount++;
            return d <= step;
        }

        internal static void Fan(Entity host, RealmTime time, int id, double first, int count, double gap)
        {
            LibraryShots.Fire(host, id, host.X, host.Y, first + gap * (count - 1) / 2, time, count, gap);
        }

        internal static void Aimed(Entity host, RealmTime time, int id, int count, double gap, double offset, double range)
        {
            var p = host.GetNearestEntity(range, true);
            if (p == null) return;
            LibraryShots.Fire(host, id, host.X, host.Y, Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI + offset, time, count, gap);
        }

        internal static Entity Spawn(Entity host, string name, float x, float y)
        {
            if (host.Owner == null) return null;
            Entity e = Entity.Resolve(host.Manager, name);
            e.Move(x, y);
            host.Owner.EnterWorld(e);
            return e;
        }

        internal static void Throw(Entity host, float x, float y, float seconds)
        {
            host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw, TargetId = host.Id, PosA = new Position { X = x, Y = y },
                PosB = new Position { X = host.X, Y = host.Y }, Color = new ARGB(0xFFC600), Duration = seconds
            }, null);
        }

        private static void Flash(Entity host) { LibraryShots.Flash(host, 0.8f, 4f, 0xFF0000); }

        internal static void Say(Entity host, string text, int bubble)
        {
            host.Owner?.BroadcastPacket(new TextPacket
            {
                Name = "#Shaitan the Advisor", ObjectId = host.Id, Stars = -1, BubbleTime = (byte) bubble, Recipient = "", Text = text, CleanText = ""
            }, null);
        }
    }

    internal class ShaitanHand : Behavior
    {
        internal const string ModeKey = "ShaitanHandMode", HeadKey = "ShaitanHandHead";
        internal enum Mode { Swing, Patrol, Orbit, Slide }
        internal const int PatrolStillMs = 9000;
        private static readonly int[] Gaps = { 20, 35, 40, 50, 70, 90, 110, 130 };

        private sealed class S { public int Ms; public double Angle, Turn; public int Gap; public bool Left; public float HomeX; public int Dir = 1; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            bool left = host.ObjectDesc.ObjectId == ShaitanFight.LeftHand;
            state = new S { Left = left, HomeX = host.X, Angle = left ? 180 : 0, Turn = left ? 195 : 285 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            int dt = time.thisTickTimes, now = s.Ms, was = now - dt;
            s.Ms += dt;
            object m;
            var mode = host.StateStorage.TryGetValue(ModeKey, out m) ? (Mode) m : Mode.Swing;
            Func<int, int, bool> every = (from, period) => now >= from && (was < from || (now - from) / period != (was - from) / period);
            switch (mode)
            {
                case Mode.Swing:
                {
                    int leg = now / 2800, c = now % 2800;
                    bool out_ = leg % 2 == 0;
                    double frac = Math.Min(1, (c + 200) / 2400.0), sweep = out_ ? frac : 1 - frac;
                    double a = s.Left ? 180 - 61 * sweep : 61 * sweep;
                    Place(host, a);
                    if (c < 2000 && every(0, 200))
                    {
                        int n = c / 200;
                        double dir = (s.Left ? -1 : 1) * (out_ ? 1 : -1);
                        double start = out_ ? (s.Left ? 195 : 285) : (s.Left ? 195 - 108 : 285 + 108);
                        ShaitanFight.Fan(host, time, 0, start + dir * 12 * n, 2, 120);
                    }
                    break;
                }
                case Mode.Orbit:
                {
                    int c = now % 1600;
                    if (c < 800)
                    {
                        s.Angle += (s.Left ? -1 : 1) * 29.0 * dt / 1000;
                        Place(host, s.Angle);
                    }
                    else if (every(800, 200)) Pair(host, time, s, c - dt < 800);
                    break;
                }
                case Mode.Patrol:
                {
                    if (now >= PatrolStillMs)
                    {
                        if (host.Y < ShaitanFight.SouthY - 0.01f) ShaitanFight.MoveTo(host, s.HomeX, ShaitanFight.SouthY, 1.5, dt);
                        else if (ShaitanFight.MoveTo(host, s.Dir > 0 ? (s.Left ? ShaitanFight.RightX : ShaitanFight.LeftX) : s.HomeX, ShaitanFight.SouthY, 1.5, dt)) s.Dir = -s.Dir;
                    }
                    int c = (now - 200) % 1200;
                    if (now >= 200 && c < 1000 && every(200, 200)) Pair(host, time, s, c < 200);
                    break;
                }
                case Mode.Slide:
                {
                    float to = s.Dir > 0 ? ShaitanFight.SouthY : ShaitanFight.Cy;
                    if (ShaitanFight.MoveTo(host, s.HomeX, to, 1.5, dt)) s.Dir = -s.Dir;
                    if (every(0, 1200)) ShaitanFight.Fan(host, time, 0, 180, 4, 90);
                    if (every(400, 1200)) ShaitanFight.Fan(host, time, 0, 225, 4, 90);
                    break;
                }
            }
            if (every(400, 400)) ShaitanFight.Aimed(host, time, 1, 4, 90, 0, 6);
        }

        private static void Pair(Entity host, RealmTime time, S s, bool burst)
        {
            if (burst) s.Gap = Gaps[Random.Next(Gaps.Length)];
            object h;
            var head = host.StateStorage.TryGetValue(HeadKey, out h) ? h as Entity : null;
            double to = head == null ? 0 : Math.Atan2(head.Y - host.Y, head.X - host.X) * 180 / Math.PI;
            ShaitanFight.Fan(host, time, 0, to - s.Gap / 2.0, 2, s.Gap);
        }

        private static void Place(Entity host, double degrees)
        {
            double r = degrees * Math.PI / 180;
            host.Move((float) (ShaitanFight.Cx + 8 * Math.Cos(r)), (float) (ShaitanFight.Cy + 8 * Math.Sin(r)));
            host.UpdateCount++;
        }
    }

    internal class ShaitanCreepy : Behavior
    {
        private readonly bool head;
        public ShaitanCreepy(bool head) { this.head = head; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = 0; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            int dt = time.thisTickTimes, was = (int) state, ms = was + dt;
            state = ms;
            var p = host.GetNearestEntity(20, true);
            if (p != null && p.Dist(host) > 0.5)
            {
                double speed = head ? 4.0 : 3.8, dx = p.X - host.X, dy = p.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy), step = Math.Min(d - 0.5, speed * dt / 1000);
                if (step > 0) { host.ValidateAndMove((float) (host.X + dx / d * step), (float) (host.Y + dy / d * step)); host.UpdateCount++; }
            }
            int period = head ? 1000 : 600;
            if (ms / period == was / period && was != 0) return;
            if (head)
            {
                if (p != null) ShaitanFight.Fan(host, time, 1, Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI, 4, 90);
            }
            else ShaitanFight.Fan(host, time, 0, 185, 6, 60);
        }
    }

    internal class ShaitanLava : Behavior
    {
        private sealed class S { public int Ms, Bubble = -1, Wait; public float Tx, Ty; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var s = new S { Tx = host.X, Ty = host.Y };
            s.Wait = Random.Next(2200, 6601);
            host.SetPresentationStyle("SetAlt1", time);
            state = s;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            s.Ms += dt;
            if (ShaitanFight.MoveTo(host, s.Tx, s.Ty, 1.75, dt))
            {
                double a = Random.NextDouble() * Math.PI * 2, r = 1 + Random.NextDouble() * 2;
                float x = (float) (host.X + r * Math.Cos(a)), y = (float) (host.Y + r * Math.Sin(a));
                double dx = x - ShaitanFight.Cx, dy = y - ShaitanFight.Cy, d = Math.Sqrt(dx * dx + dy * dy);
                if (d > 10) { x = (float) (ShaitanFight.Cx + dx / d * 10); y = (float) (ShaitanFight.Cy + dy / d * 10); }
                s.Tx = x; s.Ty = y;
            }
            if (s.Bubble < 0)
            {
                s.Wait -= dt;
                if (s.Wait > 0) return;
                s.Bubble = 0;
            }
            else s.Bubble += dt;
            int step = s.Bubble / 200;
            if (step <= 9) host.SetPresentationStyle("SetAlt" + (2 + 2 * step), time);
            else if (s.Bubble >= 2200) { host.SetPresentationStyle("SetAlt1", time); s.Bubble = -1; s.Wait = Random.Next(2200, 6601); }
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
