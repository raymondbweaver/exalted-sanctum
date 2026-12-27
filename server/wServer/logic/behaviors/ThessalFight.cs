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

    internal class ThessalFight : Behavior
    {
        public const double WakeRange = 15, ShotRange = 25;
        public const string Answer = "he lives and reigns and conquers the world";
        public const int AnswerWaitMs = 16000;
        private static readonly string[] PhaseLines = { "PERISH!", "FALL!", "DIE!" };
        private const int Swirl = 0, SmallTrident = 1, BigTrident = 2, Wall = 3, Bubble = 8, AuraBig = 9, AuraSmall = 10, HangingWall = 12,
            Arrow = 4, SlowArrow = 11, SideArrow = 7, Music = 5, WideMusic = 6;

        private enum Phase { Asleep, Woken, First, Switch, Second, Final, Dying, Asking, Truth, Lies, Dead }
        internal enum Sub { A, B, C }
        internal enum Weapon { Trident, Bow, Sing }
        internal static readonly string[] WeaponStyles = { "SetTrident", "SetBow", "SetSing" };

        private sealed class Fight
        {
            public Phase Phase = Phase.Asleep;
            public int Ms;
            public int SubMs = -1;
            public Sub First, Second, Current;
            public float SpotX, SpotY;
            public Weapon Weapon;
            public int SmallWait, SmallLeft, AuraWait, AuraLeft, AuraGap;
            public double AuraAngle;
            public int SwirlWait, SwirlCount, BombWait, BombCount, SpiralWait, SpiralVolley, SpiralHalf, WallWait, TridentWait, TridentAngle,
                FishWait, AuraFishWait, AuraFishLeft, BurstWait, BurstLeft, ShieldFlashWait, BeastWait;
            public double CircleAngle = -1;
            public bool BeastsGone, ShieldDown;
            public int ShieldOffAt = -1;
            public Entity Fish;
            public float FishX, FishY;
            public readonly List<Entity> Helpers = new List<Entity>();
            public readonly List<Entity> Beasts = new List<Entity>();
            public bool Dying;
            public bool Heard;
            public Random Random => wServer.logic.Behavior.Random;
        }

        internal enum Role { Circle, Final }
        private static readonly ConditionalWeakTable<Entity, RoleBox> roles = new ConditionalWeakTable<Entity, RoleBox>();
        private sealed class RoleBox { public Role Role; public float X, Y; public Entity Thessal; public int Index; }

        internal static bool RoleOf(Entity e, out Role role, out float x, out float y, out Entity thessal, out int index)
        {
            RoleBox b;
            if (roles.TryGetValue(e, out b)) { role = b.Role; x = b.X; y = b.Y; thessal = b.Thessal; index = b.Index; return true; }
            role = Role.Circle; x = y = 0; thessal = null; index = 0;
            return false;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight { SpotX = host.X, SpotY = host.Y };
            f.Weapon = Forced(host) ?? (Weapon) f.Random.Next(3);
            host.SetPresentationStyle(WeaponStyles[(int) f.Weapon], time);
            On(host, ConditionEffectIndex.Invulnerable, true);
            state = f;
        }

        private static Weapon? Forced(Entity host)
        {
            var trench = host.Owner as OceanTrench;
            int i = trench == null ? -1 : Array.IndexOf(new[] { "trident", "bow", "sing" }, trench.Style);
            return i < 0 ? (Weapon?) null : (Weapon) i;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            var e = host as Enemy;
            if (f == null || e == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            f.Ms += dt;
            f.Helpers.RemoveAll(h => h.Owner == null);
            double hp = e.HP / (double) e.MaxHP;
            switch (f.Phase)
            {
                case Phase.Asleep:
                    if (host.GetNearestEntity(WakeRange, null) == null) return;
                    Go(f, Phase.Woken);
                    var forced = Forced(host);
                    if (forced != null && forced.Value != f.Weapon) { f.Weapon = forced.Value; host.SetPresentationStyle(WeaponStyles[(int) f.Weapon], time); }
                    Say(host, "Those from the surface are not welcomed here!", 5);
                    LibraryShots.Flash(host, 1f, 5f, 0xFF0000);
                    var trench = host.Owner as OceanTrench;
                    string order = trench != null ? trench.Order : "";
                    f.First = order.Length > 0 ? (Sub) (order[0] - 'A') : (Sub) f.Random.Next(3);
                    var rest = new List<Sub> { Sub.A, Sub.B, Sub.C };
                    rest.Remove(f.First);
                    f.Second = order.Length > 1 ? (Sub) (order[1] - 'A') : rest[f.Random.Next(rest.Count)];
                    return;
                case Phase.Woken:
                    if (f.Ms >= 5030) { Go(f, Phase.First); f.Ms = 5030; StartSub(host, f, f.First, time); Always(host, f, time, 0); RunSub(host, f, time, 0); }
                    return;
                case Phase.First:
                    if (f.Ms >= 8250 && f.Ms - dt < 8250) On(host, ConditionEffectIndex.Invulnerable, false);
                    if (hp <= 0.25) { PhaseTaunt(host, f, time); return; }
                    if (hp <= 2.0 / 3) { Go(f, Phase.Switch); LibraryShots.Flash(host, 1f, 3f, 0xFF0000); return; }
                    Always(host, f, time, dt);
                    RunSub(host, f, time, dt);
                    return;
                case Phase.Switch:
                    if (f.Ms >= 200 && f.Ms - dt < 200) { On(host, ConditionEffectIndex.Invulnerable, true); ClearHelpers(host, f); }
                    if (f.Ms >= 3000)
                    {
                        int ms = f.Ms;
                        Go(f, Phase.Second);
                        f.Ms = ms;
                        StartSub(host, f, f.Second, time);
                        Always(host, f, time, 0);
                        RunSub(host, f, time, 0);
                    }
                    return;
                case Phase.Second:
                    if (f.Ms >= 6220 && f.Ms - dt < 6220) On(host, ConditionEffectIndex.Invulnerable, false);
                    if (hp <= 0.25) { PhaseTaunt(host, f, time); return; }
                    if (f.Ms >= 4300) Circle(host, f, dt);
                    Always(host, f, time, dt);
                    RunSub(host, f, time, dt);
                    return;
                case Phase.Final:
                    RunFinal(host, e, f, time, dt);
                    return;
                case Phase.Dying:
                    RunDying(host, f, time, dt);
                    return;
                case Phase.Asking:
                    if (f.Heard)
                    {
                        Go(f, Phase.Truth);
                        Listen(host, null);
                        Thanks(host, f, time);
                        return;
                    }
                    if (f.Ms >= 210 && f.Ms - dt < 210) host.SetPresentationStyle("SetWeak", time);
                    if (f.Ms >= AnswerWaitMs) { Go(f, Phase.Lies); Listen(host, null); Liar(host, f, time); }
                    return;
                case Phase.Truth:
                    if (f.Ms >= 200 && f.Ms - dt < 200) host.SetPresentationStyle("SetTruth", time);
                    if (f.Ms >= 1610 && f.Ms - dt < 1610) Gifts(host, f);
                    if (f.Ms >= 3230 && f.Ms - dt < 3230) On(host, ConditionEffectIndex.Invulnerable, false);
                    if (f.Ms >= 3840 && f.Ms - dt < 3840) Portal(host, f);
                    if (f.Ms >= 4240) Die(host, f, time);
                    return;
                case Phase.Lies:
                    RunLies(host, f, time, dt);
                    return;
            }
        }

        private static void Go(Fight f, Phase p) { f.Phase = p; f.Ms = 0; }

        private static void StartAlways(Fight f, bool final)
        {
            f.SmallWait = 0;
            f.SmallLeft = 0;
            f.AuraLeft = 0;
            switch (f.Weapon)
            {
                case Weapon.Trident: f.AuraWait = final ? 5230 : 5250; break;
                case Weapon.Bow: f.AuraWait = 5000; break;
                default: f.AuraWait = 2000; break;
            }
        }

        private static void Always(Entity host, Fight f, RealmTime time, int dt)
        {
            switch (f.Weapon)
            {
                case Weapon.Trident:
                    if ((f.SmallWait -= dt) <= 0)
                    {
                        Aimed(host, time, SmallTrident, 3, 30);
                        f.SmallWait += 1615;
                    }
                    if (f.AuraLeft > 0 && (f.AuraGap -= dt) <= 0)
                    {
                        Aimed(host, time, AuraSmall, 3, 5);
                        f.AuraLeft--;
                        f.AuraGap += 1010;
                    }
                    if ((f.AuraWait -= dt) <= 0)
                    {
                        f.AuraLeft = 3;
                        f.AuraGap = 0;
                        f.AuraWait += 8065;
                    }
                    return;
                case Weapon.Bow:
                    if ((f.SmallWait -= dt) <= 0)
                    {
                        var p = host.GetNearestEntity(ShotRange, null);
                        if (p != null)
                        {
                            double a = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
                            LibraryShots.Fire(host, Arrow, host.X, host.Y, a, time, 2, 15);
                            LibraryShots.Fire(host, SlowArrow, host.X, host.Y, a, time, 2, 15);
                            f.AuraAngle = a - 7.5;
                        }
                        f.SmallLeft++;
                        f.SmallWait += f.SmallLeft % 4 == 0 ? 5000 - 3 * 800 : 800;
                    }
                    if (f.AuraLeft > 0 && (f.AuraGap -= dt) <= 0)
                    {
                        Sides(host, time, f.AuraAngle);
                        f.AuraLeft--;
                        f.AuraGap += 1210;
                    }
                    if ((f.AuraWait -= dt) <= 0)
                    {
                        f.AuraLeft = 3;
                        f.AuraGap = 0;
                        f.AuraWait += 8065;
                    }
                    return;
                default:
                    if ((f.SmallWait -= dt) <= 0)
                    {
                        Aimed(host, time, Music, 1, 0);
                        f.SmallLeft++;
                        f.SmallWait += f.SmallLeft % 6 == 0 ? 5040 - 5 * 200 : 200;
                    }
                    if ((f.AuraWait -= dt) <= 0)
                    {
                        Aimed(host, time, WideMusic, 3, 25);
                        f.AuraWait += 5040;
                    }
                    return;
            }
        }

        private static void Sides(Entity host, RealmTime time, double first)
        {
            foreach (double a in new[] { first, first + 15 })
            {
                double r = a * Math.PI / 180, px = -Math.Sin(r) * 1.5, py = Math.Cos(r) * 1.5;
                LibraryShots.Fire(host, SideArrow, host.X + px, host.Y + py, a, time);
                LibraryShots.Fire(host, SideArrow, host.X - px, host.Y - py, a, time);
            }
        }

        private static void StartSub(Entity host, Fight f, Sub s, RealmTime time)
        {
            f.Current = s;
            f.SubMs = 0;
            StartAlways(f, false);
            f.SwirlWait = 0; f.SwirlCount = 0;
            f.BombWait = 0; f.BombCount = 0;
            f.SpiralWait = 0; f.SpiralVolley = 0; f.SpiralHalf = 0;
            f.BeastWait = 610; f.TridentWait = 810; f.TridentAngle = 280;
            f.FishWait = 1610; f.AuraFishLeft = 0;
            if (s == Sub.B)
            {
                int k = 0;
                foreach (var a in new[] { 270.0, 180.0, 90.0, 0.0 })
                    host.Owner.Timers.Add(new WorldTimer(610, (w, t) =>
                    {
                        if (host.Owner == null || f.Current != Sub.B || f.Phase == Phase.Switch || f.Phase == Phase.Final) return;
                        var b = Make(host, "OT Thessal Bubble Helper", f.SpotX + (float) (12 * Math.Cos(a * Math.PI / 180)), f.SpotY + (float) (12 * Math.Sin(a * Math.PI / 180)));
                        roles.Add(b, new RoleBox { Role = Role.Circle, X = f.SpotX, Y = f.SpotY, Thessal = host, Index = k++ });
                        f.Helpers.Add(b);
                    }));
            }
        }

        private static void CircleBeasts(Entity host, Fight f)
        {
            int k = 0;
            foreach (var d in new[] { new[] { 0, -10 }, new[] { 10, 0 }, new[] { 0, 10 }, new[] { -10, 0 } })
            {
                var b = Make(host, "OT Deep Sea Beast", f.SpotX + d[0], f.SpotY + d[1]);
                roles.Add(b, new RoleBox { Role = Role.Circle, X = f.SpotX, Y = f.SpotY, Thessal = host, Index = k++ });
                f.Helpers.Add(b);
            }
        }

        private static void RunSub(Entity host, Fight f, RealmTime time, int dt)
        {
            if (f.SubMs < 0) return;
            f.SubMs += dt;
            switch (f.Current)
            {
                case Sub.A:
                    Swirls(host, f, time, dt);
                    Bombs(host, f, time, dt, 3625);
                    return;
                case Sub.B:
                    if ((f.SpiralWait -= dt) > 0) return;
                    double a = f.SpiralHalf == 0 ? 192 + 12 * f.SpiralVolley : 168 - 12 * f.SpiralVolley;
                    Fan(host, time, Bubble, a, 4, 90);
                    Fan(host, time, Bubble, a + 10, 4, 90);
                    f.SpiralVolley++;
                    if (f.SpiralVolley < 11) { f.SpiralWait += 404; return; }
                    Walls(host, time, 180);
                    f.SpiralVolley = 0;
                    f.SpiralHalf ^= 1;
                    f.SpiralWait += 2430;
                    return;
                case Sub.C:
                    if (f.BeastWait > 0 && (f.BeastWait -= dt) <= 0) CircleBeasts(host, f);
                    if ((f.TridentWait -= dt) <= 0)
                    {
                        for (int q = 0; q < 4; q++) Fan(host, time, BigTrident, f.TridentAngle + 90 * q, 2, 15, true);
                        f.TridentAngle = (f.TridentAngle + 340) % 360;
                        f.TridentWait += 1010;
                    }
                    if ((f.FishWait -= dt) <= 0)
                    {
                        double back = f.CircleAngle - 1.6 * 2 / 4;
                        bool later = f.Fish != null && f.CircleAngle >= 0;
                        float fx = later ? f.SpotX - 0.5f + (float) (4 * Math.Cos(back)) : f.SpotX, fy = later ? f.SpotY + (float) (4 * Math.Sin(back)) : f.SpotY;
                        f.Fish = Make(host, "OT Thessal Fish Target", fx, fy);
                        f.Helpers.Add(f.Fish);
                        f.FishWait += 11120;
                        f.AuraFishWait = 4440;
                        f.AuraFishLeft = 8;
                    }
                    if (f.Fish != null && f.Fish.Owner != null) { f.FishX = f.Fish.X; f.FishY = f.Fish.Y; }
                    if (f.AuraFishLeft > 0 && (f.AuraFishWait -= dt) <= 0)
                    {
                        Fan(host, time, AuraBig, Math.Atan2(f.FishY - host.Y, f.FishX - host.X) * 180 / Math.PI, 1, 0);
                        f.AuraFishLeft--;
                        f.AuraFishWait += 400;
                    }
                    return;
            }
        }

        private static void Swirls(Entity host, Fight f, RealmTime time, int dt)
        {
            if ((f.SwirlWait -= dt) > 0) return;
            bool big = f.SwirlCount % 5 == 4;
            Fan(host, time, Swirl, 270, big ? 12 : 6, big ? 15 : 30);
            Fan(host, time, Swirl, 90, big ? 12 : 6, big ? 15 : 30);
            f.SwirlCount++;
            f.SwirlWait += big ? 3220 : 3020;
        }

        private static void Bombs(Entity host, Fight f, RealmTime time, int dt, int period)
        {
            if ((f.BombWait -= dt) > 0) return;
            bool diagonal = f.BombCount % 2 == 1;
            f.BombCount++;
            f.BombWait += period;
            float cx = host.X, cy = host.Y;
            for (int q = 0; q < 4; q++)
            {
                double a = (diagonal ? 45 : 0) + 90 * q;
                double r = diagonal ? 10.182 * Math.Sqrt(2) : 10;
                float bx = cx + (float) (r * Math.Cos(a * Math.PI / 180)), by = cy + (float) (r * Math.Sin(a * Math.PI / 180));
                host.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Throw, TargetId = host.Id, PosA = new Position { X = bx, Y = by },
                    PosB = new Position { X = cx, Y = cy }, Color = new ARGB(0xF46AA1), Duration = 0.6f
                }, null);
                host.Owner.Timers.Add(new WorldTimer(610, (w, t) =>
                {
                    if (host.Owner == null) return;
                    f.Helpers.Add(Make(host, "OT Thessal Big Coral Bomb", bx, by));
                }));
            }
        }

        private static void Walls(Entity host, RealmTime time, double first)
        {
            Fan(host, time, Wall, first, 12, 30);
            Fan(host, time, HangingWall, first + 30, 12, 30);
        }

        private static void Circle(Entity host, Fight f, int dt)
        {
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            if (f.CircleAngle < 0) f.CircleAngle = Math.Atan2(host.Y - f.SpotY, host.X - f.SpotX);
            double r = Math.Sqrt((host.X - f.SpotX) * (host.X - f.SpotX) + (host.Y - f.SpotY) * (host.Y - f.SpotY));
            double step = 2.0 * dt / 1000;
            double tx, ty;
            if (r < 3.9)
            {
                f.CircleAngle += step / 4;
                tx = f.SpotX + 4 * Math.Cos(f.CircleAngle);
                ty = f.SpotY + 4 * Math.Sin(f.CircleAngle);
                double dx = tx - host.X, dy = ty - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d > step) { tx = host.X + dx / d * step; ty = host.Y + dy / d * step; }
            }
            else
            {
                f.CircleAngle += step / 4;
                tx = f.SpotX + 4 * Math.Cos(f.CircleAngle);
                ty = f.SpotY + 4 * Math.Sin(f.CircleAngle);
            }
            host.ValidateAndMove((float) tx, (float) ty);
            host.UpdateCount++;
        }

        private static void PhaseTaunt(Entity host, Fight f, RealmTime time)
        {
            Go(f, Phase.Final);
            Say(host, PhaseLines[f.Random.Next(PhaseLines.Length)], 3);
            LibraryShots.Flash(host, 1f, 3f, 0xFF0000);
            f.SubMs = -1;
        }

        private static void RunFinal(Entity host, Enemy e, Fight f, RealmTime time, int dt)
        {
            int ms = f.Ms, was = ms - dt;
            Func<int, bool> at = t => ms >= t && was < t;
            if (at(200))
            {
                On(host, ConditionEffectIndex.Invulnerable, true);
                ClearHelpers(host, f);
            }
            if (ms >= 200 && (host.X.CompareTo(f.SpotX) != 0 || host.Y.CompareTo(f.SpotY) != 0))
            {
                double dx = f.SpotX - host.X, dy = f.SpotY - host.Y, d = Math.Sqrt(dx * dx + dy * dy), step = 15.0 * dt / 1000;
                if (d <= step) host.ValidateAndMove(f.SpotX, f.SpotY);
                else host.ValidateAndMove(host.X + (float) (dx / d * step), host.Y + (float) (dy / d * step));
                host.UpdateCount++;
            }
            if (e.HP <= e.MaxHP * 0.01) { Death(host, f, time); return; }
            if (ms < 3020) return;
            if (at(3020))
            {
                f.SwirlWait = 0; f.SwirlCount = 0; f.BombWait = 0; f.BombCount = 0;
                StartAlways(f, true);
                f.WallWait = 5030 - 3020; f.BurstLeft = 0; f.ShieldFlashWait = 3800 - 3020;
            }
            if (at(3220)) On(host, ConditionEffectIndex.Invulnerable, false);
            if (at(3640))
            {
                int k = 0;
                foreach (var d in new[] { new[] { 0, -3 }, new[] { 3, 0 }, new[] { 0, 3 }, new[] { -3, 0 } })
                {
                    var b = Make(host, "OT Deep Sea Beast", f.SpotX + d[0], f.SpotY + d[1]);
                    roles.Add(b, new RoleBox { Role = Role.Final, X = f.SpotX, Y = f.SpotY, Thessal = host, Index = k++ });
                    f.Beasts.Add(b);
                }
            }
            if (at(4020)) On(host, ConditionEffectIndex.Invulnerable, true);
            if (ms > 4020 && !f.ShieldDown)
            {
                if ((f.ShieldFlashWait -= dt) <= 0 && !f.BeastsGone)
                {
                    f.ShieldFlashWait += 1010;
                    if (f.Beasts.TrueForAll(b => b.Owner == null)) { f.BeastsGone = true; f.ShieldOffAt = ms + 400; }
                    else LibraryShots.Flash(host, 1f, 1f, 0xFF0000);
                }
                if (f.BeastsGone && ms >= f.ShieldOffAt) { f.ShieldDown = true; On(host, ConditionEffectIndex.Invulnerable, false); }
            }
            else if (ms <= 4020 && (f.ShieldFlashWait -= dt) <= 0) { LibraryShots.Flash(host, 1f, 1f, 0xFF0000); f.ShieldFlashWait += 1010; }
            Swirls(host, f, time, dt);
            Bombs(host, f, time, dt, 3230);
            Always(host, f, time, dt);
            WallsAndTridents(host, f, time, dt);
        }

        private static void WallsAndTridents(Entity host, Fight f, RealmTime time, int dt)
        {
            if ((f.WallWait -= dt) <= 0)
            {
                Walls(host, time, 210);
                f.WallWait += 6450;
                f.BurstWait = 2020;
                f.BurstLeft = 3;
            }
            if (f.BurstLeft > 0 && (f.BurstWait -= dt) <= 0)
            {
                foreach (var a in new[] { 310, 40, 130, 220 }) Fan(host, time, BigTrident, a, 2, 25);
                f.BurstLeft--;
                f.BurstWait += f.BurstLeft == 1 ? 1210 : 1200;
            }
        }

        private static void Death(Entity host, Fight f, RealmTime time)
        {
            Go(f, Phase.Dying);
            var trench = host.Owner as OceanTrench;
            f.Dying = trench != null ? trench.RollDying(f.Random) : f.Random.NextDouble() < OceanTrench.DyingChance;
            On(host, ConditionEffectIndex.Invulnerable, true);
            var e = host as Enemy;
            if (e != null && e.HP > 1) { e.HP = 1; host.UpdateCount++; }
            ClearHelpers(host, f, false);
        }

        private static void RunDying(Entity host, Fight f, RealmTime time, int dt)
        {
            int ms = f.Ms, was = ms - dt;
            Func<int, bool> at = t => ms >= t && was < t;
            if (!f.Dying)
            {
                if (at(400)) Say(host, "Unforgivable...", 3);
                if (at(3250)) Portal(host, f);
                if (ms >= 3650) Die(host, f, time);
                return;
            }
            if (at(400)) Say(host, "GRAH!", 3);
            if (at(600)) host.SetPresentationStyle("SetShock", time);
            if (at(800)) Say(host, "...", 4);
            if (at(1000)) host.SetPresentationStyle("SetWeak", time);
            if (at(3840)) Say(host, "Tell me...", 4);
            if (at(4050)) host.SetPresentationStyle("", time);
            if (at(4060)) host.SetPresentationStyle("SetWeak", time);
            if (ms >= 7070)
            {
                Say(host, "Is King Alexander alive?", 16);
                Go(f, Phase.Asking);
                host.SetPresentationStyle("", time);
                Listen(host, (p, text) =>
                {
                    if (p.Dist(host) <= 20 && Normal(text) == Answer) f.Heard = true;
                });
            }
        }

        internal static string Normal(string text)
        {
            var b = new System.Text.StringBuilder();
            foreach (char c in text.ToLowerInvariant())
            {
                if (char.IsLetter(c)) b.Append(c);
                else if (char.IsWhiteSpace(c) && b.Length > 0 && b[b.Length - 1] != ' ') b.Append(' ');
            }
            return b.ToString().Trim();
        }

        private static void Thanks(Entity host, Fight f, RealmTime time)
        {
            Say(host, "Thank you, kind sailor.", 4);
            foreach (var g in GiftSpots(f))
                host.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Throw, TargetId = host.Id, PosA = new Position { X = host.X, Y = host.Y },
                    PosB = new Position { X = g[0], Y = g[1] }, Color = new ARGB(0xFFC600), Duration = 1.6f
                }, null);
        }

        private static IEnumerable<float[]> GiftSpots(Fight f)
        {
            double[] angles = { 90, 210, 330 }, reach = { 5.57, 6.70, 6.00 };
            for (int i = 0; i < 3; i++)
                yield return new[] { f.SpotX + (float) (reach[i] * Math.Cos(angles[i] * Math.PI / 180)), f.SpotY + (float) (reach[i] * Math.Sin(angles[i] * Math.PI / 180)) };
        }

        private static void Gifts(Entity host, Fight f)
        {
            foreach (var g in GiftSpots(f)) Make(host, "OT Coral Gift", g[0], g[1]);
        }

        private const int LiarMs = 1350, RageMs = 10000;
        private const int RagePace = 2;
        private const double BlastReach = 1;

        private static void Liar(Entity host, Fight f, RealmTime time)
        {
            host.SetPresentationStyle("SetLiar", time);
            Say(host, "You speak LIES!", 3);
            On(host, ConditionEffectIndex.Invulnerable, true);
            f.SwirlWait = 0; f.SwirlCount = 0; f.BombWait = 0; f.BombCount = 0;
            StartAlways(f, true);
            f.WallWait = 0; f.BurstLeft = 0;
        }

        private static void RunLies(Entity host, Fight f, RealmTime time, int dt)
        {
            if (f.Ms < LiarMs) return;
            if (f.Ms - dt < LiarMs) host.SetPresentationStyle("SetRage", time);
            if (f.Ms < LiarMs + RageMs)
            {
                int fast = dt * RagePace;
                Swirls(host, f, time, fast);
                Bombs(host, f, time, fast, 3230);
                Always(host, f, time, fast);
                WallsAndTridents(host, f, time, fast);
                return;
            }
            foreach (var p in host.Owner.Players.Values.ToArray())
                if (p.Dist(host) <= BlastReach) p.Damage(50000, host, true);
            Portal(host, f);
            ClearHelpers(host, f, true);
            Die(host, f, time);
        }

        private static void Portal(Entity host, Fight f)
        {
            Make(host, "Realm Portal", host.X - 0.9f, host.Y - 1.1f);
        }

        private static void Die(Entity host, Fight f, RealmTime time)
        {
            if (f.Phase == Phase.Dead) return;
            f.Phase = Phase.Dead;
            Listen(host, null);
            On(host, ConditionEffectIndex.Invulnerable, false);
            var world = host.Owner;
            (host as Enemy)?.Death(time);
            string missions = f.Dying ? MissionsDying : MissionsNormal;
            if (world != null)
                foreach (var p in world.Players.Values) p.Client.SendPacket(new MissionProgressPacket { Text = missions });
        }

        internal const string MissionsNormal = "pool/#prog/55,204,1|57,1004,1", MissionsDying = "pool/#prog/55,204,1";

        private static void ClearHelpers(Entity host, Fight f, bool bombsToo = false)
        {
            foreach (var h in f.Helpers)
            {
                if (h.Owner == null) continue;
                if (!bombsToo && h.ObjectDesc != null && h.ObjectDesc.ObjectId == "OT Thessal Big Coral Bomb") continue;
                h.Owner.LeaveWorld(h);
            }
            f.Helpers.RemoveAll(h => h.Owner == null);
            f.Fish = null;
            foreach (var b in f.Beasts) if (b.Owner != null && f.Phase == Phase.Dying) b.Owner.LeaveWorld(b);
        }

        private static void Listen(Entity host, Action<Player, string> listener)
        {
            var trench = host.Owner as OceanTrench;
            if (trench != null) trench.Listener = listener;
        }

        internal static void Fan(Entity host, RealmTime time, int id, double first, int count, double gap, bool turning = false)
        {
            LibraryShots.Fire(host, id, host.X, host.Y, first + gap * (count - 1) / 2, time, count, gap, turning: turning);
        }

        private static void Aimed(Entity host, RealmTime time, int id, int count, double gap)
        {
            var p = host.GetNearestEntity(ShotRange, null);
            if (p == null) return;
            LibraryShots.Fire(host, id, host.X, host.Y, Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI, time, count, gap);
        }

        internal static Entity Make(Entity host, string name, float x, float y)
        {
            Entity e = Entity.Resolve(host.Manager, name);
            var helper = e as Enemy;
            if (helper != null && name.StartsWith("OT Thessal ")) helper.MaxHP = helper.HP = 100;
            e.Move(x, y);
            host.Owner.EnterWorld(e);
            return e;
        }

        internal static void Say(Entity host, string text, int bubble)
        {
            host.Owner?.BroadcastPacket(new TextPacket
            {
                Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.ObjectId), ObjectId = host.Id, Stars = -1, BubbleTime = (byte) bubble,
                Recipient = "", Text = text, CleanText = ""
            }, null);
        }

        internal static void On(Entity host, ConditionEffectIndex effect, bool on)
        {
            host.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = on ? -1 : 0 });
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
