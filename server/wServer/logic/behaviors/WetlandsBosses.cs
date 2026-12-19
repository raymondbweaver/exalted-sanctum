using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.terrain;
using db;

namespace wServer.logic.behaviors
{
    internal static class WetlandsShots
    {
        internal static void Volley(Entity host, RealmTime time, int id, double x, double y, double firstDeg, double gapDeg, int count)
        {
            if (host.Owner == null) return;
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null) return;
            int dmg = Enemy.ScaleShot(host, Behavior.Random.Next(desc.MinDamage, desc.MaxDamage));
            DazedVolley.Send(host, desc, dmg, time, new Position { X = (float)x, Y = (float)y }, firstDeg * Math.PI / 180, gapDeg * Math.PI / 180, count);
        }

        internal static void Volley(Entity host, RealmTime time, int id, double firstDeg, double gapDeg, int count)
        {
            Volley(host, time, id, host.X, host.Y, firstDeg, gapDeg, count);
        }

        internal static void Aoe(Entity host, double x, double y, float radius, int damage, ConditionEffectIndex cond, int condMs, int rgb, bool pierce)
        {
            if (host.Owner == null) return;
            SanctuaryBlast.Burst(host.Owner, new Position { X = (float)x, Y = (float)y }, radius, damage, cond, condMs, host, 0, Tuple.Create(rgb, pierce));
        }

        internal static List<Player> Players(Entity host, double range)
        {
            if (host.Owner == null) return new List<Player>();
            return host.Owner.Players.Values.Where(p => p.Owner == host.Owner && !p.HasConditionEffect(ConditionEffects.Invisible)
                && Dist(host, p.X, p.Y) <= range).OrderBy(p => Dist(host, p.X, p.Y)).ToList();
        }

        internal static double Dist(Entity host, double x, double y)
        {
            double dx = x - host.X, dy = y - host.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        internal static double AngleTo(double fx, double fy, double tx, double ty)
        {
            return Math.Atan2(ty - fy, tx - fx) * 180 / Math.PI;
        }

        internal static Entity Make(World w, string name, double x, double y)
        {
            Entity e = Entity.Resolve(w.Manager, name);
            if (e == null) return null;
            e.Move((float)x, (float)y);
            w.EnterWorld(e);
            return e;
        }

        internal static void Leave(Entity e)
        {
            if (e != null && e.Owner != null) e.Owner.LeaveWorld(e);
        }

        internal static void Log(string text)
        {
        }
    }

    internal sealed class WetlandsClock
    {
        private readonly List<NestRhythm> rhythms = new List<NestRhythm>();
        private readonly List<KeyValuePair<int, Action>> later = new List<KeyValuePair<int, Action>>();
        private int ms;

        internal int Ms { get { return ms; } }

        internal void Every(int start, int period, Action<int> act)
        {
            rhythms.Add(new NestRhythm(ms + start, period, act));
        }

        internal void At(int delay, Action act)
        {
            later.Add(new KeyValuePair<int, Action>(ms + delay, act));
        }

        internal void Clear()
        {
            rhythms.Clear();
            later.Clear();
        }

        internal void Run(int dt)
        {
            ms += dt;
            foreach (var r in rhythms.ToArray()) r.Run(ms);
            var due = later.Where(l => l.Key <= ms).ToList();
            foreach (var l in due) later.Remove(l);
            foreach (var l in due) l.Value();
        }
    }

    internal class HeartOfTheWetlands : Behavior
    {
        internal enum Attack { Asleep, Waking, Spinners, StarBombs, ThornLines, Spiral, Rings, SlowSpiral, Dead }

        internal const double WakeRange = 10;
        internal const double Reach = 25;
        internal static readonly double[] Thresholds = { 0.85, 0.675, 0.50, 0.34, 0.17 };
        internal const string Guard = "SulfW murderBallEdgeGuard";
        internal const double GuardRadius = 12, GuardSpeed = 2.0;

        internal static readonly string[] FloodMask =
        {
            ".......22222222222.......",
            "....22222222222222222....",
            "...22222.........22222...",
            "..22222...........22222..",
            ".2221112.........2111222.",
            ".2221001.........1001222.",
            ".22210012.......21001222.",
            "222.21112.......21112.222",
            "22....222.......222....22",
            "22.....................22",
            "22.....................22",
            "22.....................22",
            "22.....................22",
            "22.....................22",
            "22.....................22",
            "22.....................22",
            "22....222.......222....22",
            "222.21112.......21112.222",
            ".22210012.......21001222.",
            ".2221001.........1001222.",
            ".2221112.........2111222.",
            "..22222...........22222..",
            "...22222.........22222...",
            "....22222222222222222....",
            ".......22222222222.......",
        };
        internal static readonly int[] FloodStepMs = { 200, 1000, 1800 };
        internal static readonly string[] Land = { "SulfW RandomMudAlt1", "SulfW RandomMud1 BOSS", "SulfW DyingReeds1 BOSS", "SulfW RandomReed1 BOSS" };
        internal const string Acid = "SulfW Acidwater3 ROOMS ONLY", RockCovered = "SulfW Acidwater3 Rock Covered", Splitstone = "SulfW splitstone3";

        internal static readonly string[] Regrowth =
        {
            "............r.........r............",
            "...................................",
            "........r...gg.......gg...r.r......",
            ".........GTTTg.......gTTTG.........",
            "........TTTA...........ATTT........",
            ".....rRTTL...............LTTRr.....",
            ".....RTTW....f.......f....WTTR.....",
            ".....TT.....................TT.....",
            "..r.TTW.f.................f.WTT.r..",
            "...GTA.......................ATG...",
            "...TT.........................TT...",
            "...TL.........................LT...",
            "r.gT...........................Tg.r",
            "..gg..f.....................f..gg..",
            "...................................",
            "...................................",
            "...................................",
            "...................................",
            "...................................",
            "...................................",
            "...................................",
            "..gg..f.....................f..gg..",
            "r.gT...........................Tg.r",
            "...TL.........................LT...",
            "...TT.........................TT...",
            "...GTA.......................ATG...",
            "..r.TTW.f.................f.WTT.r..",
            ".....TT.....................TT.....",
            ".....RTTW....f.......f....WTTR.....",
            ".....rRTTL...............LTTRr.....",
            "........TTTA...........ATTT........",
            ".........GTTTg.......gTTTG.........",
            "......r.r...gg.......gg.....r......",
            "...................................",
            "............r.........r............",
        };
        internal static readonly Dictionary<char, string> RegrowthKinds = new Dictionary<char, string>
        {
            { 'T', "SulfW trees1" }, { 'g', "SulfW small grass" }, { 'r', "SulfW rocks" }, { 'f', "SulfW flowers" },
            { 'G', "SulfW mushrooms grey" }, { 'R', "SulfW mushrooms red" }, { 'W', "SulfW mushrooms white" },
            { 'L', "SulfW shroom logs" }, { 'A', "SulfW shroom logs alt" }
        };

        internal sealed class Fight
        {
            public Attack Attack = Attack.Asleep;
            public int Next;
            public double CX, CY;
            public readonly WetlandsClock Clock = new WetlandsClock(), GuardClock = new WetlandsClock();
            public RealmTime Time;
            public readonly List<Attack> PhaseOne = new List<Attack>();
            public readonly List<Entity> Guards = new List<Entity>();
            public readonly List<double> GuardAngles = new List<double>();
            public int GuardGrowMs = -1;
            public readonly Dictionary<IntPoint, ushort> Flooded = new Dictionary<IntPoint, ushort>();
            public double Angle, Angle2;
            public int Attacks;
        }

        private static readonly object Key = new object();

        internal static Fight Of(Entity host)
        {
            object st;
            return host.StateStorage.TryGetValue(Key, out st) ? st as Fight : null;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) => Died(e.Host);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight { CX = host.X, CY = host.Y };
            f.PhaseOne.AddRange(new[] { Attack.Spinners, Attack.StarBombs, Attack.ThornLines, Attack.Spiral }.OrderBy(a => Random.Next()));
            state = f;
            host.StateStorage[Key] = f;
            host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            if (f == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            f.Time = time;
            f.Clock.Run(dt);
            MoveGuards(f, dt);
            f.GuardClock.Run(dt);
            var enemy = host as Enemy;
            double share = enemy == null || enemy.MaxHP <= 0 ? 1 : (double)enemy.HP / enemy.MaxHP;
            switch (f.Attack)
            {
                case Attack.Asleep:
                    if (WetlandsShots.Players(host, WakeRange).Count > 0) Wake(host, f, time);
                    return;
                case Attack.Waking:
                case Attack.Dead:
                    return;
            }
            if (f.Next < Thresholds.Length && share <= Thresholds[f.Next])
            {
                f.Next++;
                Begin(host, f, time, f.Next <= 3 ? f.PhaseOne[f.Next] : f.Next == 4 ? Attack.Rings : Attack.SlowSpiral);
            }
        }

        private static void Wake(Entity host, Fight f, RealmTime time)
        {
            f.Attack = Attack.Waking;
            WetlandsShots.Log("Heart wakes");
            host.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
            f.Clock.At(3000, () => host.ForceConditionEffect(ConditionEffectIndex.Invincible, false));
            f.Clock.At(6000, () => Begin(host, f, time, f.PhaseOne[0]));
        }

        internal static void Begin(Entity host, Fight f, RealmTime time, Attack attack)
        {
            f.Clock.Clear();
            bool first = f.Attack == Attack.Waking;
            f.Attack = attack;
            f.Attacks++;
            f.Angle = Random.NextDouble() * 360;
            WetlandsShots.Log("Heart attack " + attack + " at " + f.Next);
            host.ForceConditionEffect(ConditionEffectIndex.Armored, first);
            host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
            int invulnerable = first ? 1400 : attack == Attack.Rings ? 4800 : 3400;
            if (attack == Attack.SlowSpiral) f.Clock.At(2000, () => host.ForceConditionEffect(ConditionEffectIndex.Armored, true));
            f.Clock.At(invulnerable, () => host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false));
            if (f.Next == 2) SpawnGuards(host, f);
            switch (attack)
            {
                case Attack.Spinners: Spinners(host, f, time, first ? 0 : 2000); break;
                case Attack.StarBombs: StarBombs(host, f, time); break;
                case Attack.ThornLines: ThornLines(host, f, time); break;
                case Attack.Spiral: Spiral(host, f, time); break;
                case Attack.Rings: Flood(host, f); Rings(host, f, time); break;
                case Attack.SlowSpiral: SlowSpiral(host, f, time); break;
            }
        }

        private static void Spinners(Entity host, Fight f, RealmTime time, int start)
        {
            f.Clock.Every(start, 800, k => WetlandsShots.Volley(host, f.Time, 5, f.Angle, 36, 10));
            f.Clock.Every(start + 200, 800, k => WetlandsShots.Volley(host, f.Time, 5, f.Angle + 18, 36, 10));
            f.Clock.Every(start + 600, 800, k =>
            {
                var p = WetlandsShots.Players(host, Reach).FirstOrDefault();
                if (p == null) return;
                double a = WetlandsShots.AngleTo(host.X, host.Y, p.X, p.Y), r = (a + 90) * Math.PI / 180;
                double ox = Math.Cos(r), oy = Math.Sin(r);
                WetlandsShots.Volley(host, f.Time, 3, host.X + ox, host.Y + oy, a - 10, 0, 1);
                WetlandsShots.Volley(host, f.Time, 3, a, 0, 1);
                WetlandsShots.Volley(host, f.Time, 3, host.X - ox, host.Y - oy, a + 10, 0, 1);
            });
        }

        internal static readonly double[][] StarRings = { new[] { 2.5, 2 }, new[] { 5.5, 2 }, new[] { 8.5, 2.5 }, new[] { 11.5, 3 } };

        private static void StarBombs(Entity host, Fight f, RealmTime time)
        {
            f.Clock.Every(2000, 1000, k => WetlandsShots.Volley(host, f.Time, 3, Random.NextDouble() * 360, 24, 15));
            f.Clock.Every(3800, 1400, k =>
            {
                for (int arm = 0; arm < 5; arm++)
                {
                    double a = (40 * k + 72 * arm) * Math.PI / 180;
                    foreach (var ring in StarRings)
                        WetlandsShots.Aoe(host, f.CX + Math.Cos(a) * ring[0], f.CY + Math.Sin(a) * ring[0], (float)ring[1], 100,
                            ConditionEffectIndex.Bleeding, 4000, 0xe20000, false);
                }
            });
        }

        private static void ThornLines(Entity host, Fight f, RealmTime time)
        {
            f.Clock.Every(2000, 800, k =>
            {
                var targets = WetlandsShots.Players(host, Reach).Take(6).ToList();
                for (int i = 0; i < 6; i++)
                {
                    double a = i < targets.Count ? WetlandsShots.AngleTo(f.CX, f.CY, targets[i].X, targets[i].Y) : Random.NextDouble() * 360;
                    for (int id = 88; id <= 93; id++) WetlandsShots.Volley(host, f.Time, id, f.CX, f.CY, a, 0, 1);
                }
            });
        }

        private static void Spiral(Entity host, Fight f, RealmTime time)
        {
            f.Angle2 = f.Angle + 15;
            f.Clock.Every(1800, 1200, k =>
            {
                for (int j = 0; j < 3; j++) WetlandsShots.Volley(host, f.Time, 3, f.CX, f.CY, f.Angle + 30 * k - 15 * j, 120, 3);
            });
            f.Clock.Every(2200, 600, k =>
            {
                for (int i = 0; i < 8; i++)
                {
                    double o = (15 + 45 * i) * Math.PI / 180;
                    WetlandsShots.Volley(host, f.Time, 5, f.CX + Math.Cos(o), f.CY + Math.Sin(o), f.Angle2 + 30 * k, 120, 3);
                }
            });
        }

        internal static readonly int[] RingIds = { 1, 84, 57 };
        internal static readonly double[] RingRadii = { 4, 7, 11 };

        internal static bool RingSpot(int ring, int step)
        {
            return ring != 0 || (step * 15 - 45) % 60 != 0;
        }

        private static void Rings(Entity host, Fight f, RealmTime time)
        {
            f.Clock.Every(3200, 11000, k =>
            {
                for (int ring = 0; ring < 3; ring++)
                    for (int s = 0; s < 24; s++)
                    {
                        if (!RingSpot(ring, s)) continue;
                        double a = s * 15 * Math.PI / 180;
                        WetlandsShots.Volley(host, f.Time, 75, f.CX + Math.Cos(a) * RingRadii[ring], f.CY + Math.Sin(a) * RingRadii[ring], s * 15, 0, 1);
                    }
                f.Clock.At(2000, () =>
                {
                    for (int ring = 0; ring < 3; ring++)
                        for (int s = 0; s < 24; s++)
                        {
                            if (!RingSpot(ring, s)) continue;
                            double a = s * 15 * Math.PI / 180;
                            WetlandsShots.Volley(host, f.Time, RingIds[ring], f.CX + Math.Cos(a) * RingRadii[ring], f.CY + Math.Sin(a) * RingRadii[ring], s * 15, 0, 1);
                        }
                });
            });
            f.Clock.Every(5000, 2000, k =>
            {
                double a = Random.NextDouble() * 360;
                for (int arm = 0; arm < 5; arm++) WetlandsShots.Volley(host, f.Time, 0, f.CX, f.CY, a + 72 * arm, 6, 5);
            });
        }

        private static void SlowSpiral(Entity host, Fight f, RealmTime time)
        {
            f.Angle2 = Random.NextDouble() * 360;
            f.Clock.Every(2000, 400, k => WetlandsShots.Volley(host, f.Time, 17, f.CX, f.CY, f.Angle - 12 * k, 72, 5));
            f.Clock.Every(2600, 1400, k => WetlandsShots.Volley(host, f.Time, 94, f.CX, f.CY, f.Angle2 + 36 * k, 72, 5));
            f.Clock.Every(3400, 1000, k =>
            {
                for (int i = 0; i < 3; i++)
                {
                    double a = (f.Angle + 30 * k + 120 * i) * Math.PI / 180;
                    WetlandsShots.Aoe(host, f.CX + Math.Cos(a) * 0.5, f.CY + Math.Sin(a) * 0.5, 2, 85, ConditionEffectIndex.Nothing, 0, 0xe20000, false);
                }
            });
        }

        private static void SpawnGuards(Entity host, Fight f)
        {
            if (f.Guards.Count > 0) return;
            f.Clock.At(400, () =>
            {
                for (int i = 0; i < 4; i++)
                {
                    double a = (-90 + 90 * i) * Math.PI / 180;
                    var g = WetlandsShots.Make(host.Owner, Guard, f.CX + Math.Cos(a) * GuardRadius, f.CY + Math.Sin(a) * GuardRadius);
                    if (g == null) continue;
                    g.Size = 60;
                    f.Guards.Add(g);
                    f.GuardAngles.Add(a);
                }
                f.GuardGrowMs = 0;
                f.GuardClock.Every(2400, 400, k => EachGuard(f, g => WetlandsShots.Volley(g, f.Time, 2, Random.NextDouble() * 360, 0, 1)));
                f.GuardClock.Every(4000, 3600, k => GuardAim(f));
                f.GuardClock.Every(4200, 3600, k => GuardAim(f));
                f.GuardClock.Every(4400, 3600, k => EachGuard(f, g => WetlandsShots.Volley(g, f.Time, 1, Random.NextDouble() * 360, 60, 6)));
            });
        }

        private static void EachGuard(Fight f, Action<Entity> act)
        {
            foreach (var g in f.Guards)
                if (g.Owner != null) act(g);
        }

        private static void GuardAim(Fight f)
        {
            EachGuard(f, g =>
            {
                var p = WetlandsShots.Players(g, Reach).FirstOrDefault();
                if (p != null) WetlandsShots.Volley(g, f.Time, 0, WetlandsShots.AngleTo(g.X, g.Y, p.X, p.Y), 0, 1);
            });
        }

        private static void MoveGuards(Fight f, int dt)
        {
            if (f.GuardGrowMs < 0) return;
            f.GuardGrowMs += dt;
            for (int i = 0; i < f.Guards.Count; i++)
            {
                var g = f.Guards[i];
                if (g.Owner == null) continue;
                if (f.GuardGrowMs <= 2000)
                {
                    g.Size = Math.Min(150, 60 + 10 * (f.GuardGrowMs / 200));
                    g.UpdateCount++;
                    continue;
                }
                f.GuardAngles[i] += GuardSpeed / GuardRadius * dt / 1000.0;
                g.Move((float)(f.CX + Math.Cos(f.GuardAngles[i]) * GuardRadius), (float)(f.CY + Math.Sin(f.GuardAngles[i]) * GuardRadius));
                g.UpdateCount++;
            }
        }

        private static void Flood(Entity host, Fight f)
        {
            var w = host.Owner;
            var dat = host.Manager.GameData;
            var land = new HashSet<ushort>(Land.Select(n => dat.IdToTileType[n]));
            ushort acid = dat.IdToTileType[Acid], rock = dat.IdToTileType[RockCovered], stone = dat.IdToTileType[Splitstone];
            int bx = (int)Math.Floor(f.CX), by = (int)Math.Floor(f.CY);
            for (int step = 0; step < FloodStepMs.Length; step++)
            {
                int s = step;
                f.Clock.At(FloodStepMs[step], () =>
                {
                    if (w != host.Owner) return;
                    for (int dy = -12; dy <= 12; dy++)
                        for (int dx = -12; dx <= 12; dx++)
                        {
                            if (FloodMask[dy + 12][dx + 12] != (char)('0' + s)) continue;
                            int x = bx + dx, y = by + dy;
                            if (x < 0 || y < 0 || x >= w.Map.Width || y >= w.Map.Height) continue;
                            var t = w.Map[x, y];
                            if (!land.Contains(t.TileId)) continue;
                            f.Flooded[new IntPoint(x, y)] = t.TileId;
                            var c = t.Clone();
                            c.TileId = acid;
                            w.Map[x, y] = c;
                        }
                    if (s != 0) return;
                    for (int y = by - 19; y <= by + 19; y++)
                        for (int x = bx - 19; x <= bx + 19; x++)
                        {
                            if (x < 0 || y < 0 || x >= w.Map.Width || y >= w.Map.Height || w.Map[x, y].TileId != rock) continue;
                            var c = w.Map[x, y].Clone();
                            c.TileId = stone;
                            w.Map[x, y] = c;
                        }
                });
            }
        }

        private static void Died(Entity host)
        {
            var f = Of(host);
            var w = host.Owner;
            if (f == null || w == null) return;
            f.Attack = Attack.Dead;
            f.Clock.Clear();
            foreach (var kv in f.Flooded)
            {
                var c = w.Map[kv.Key.X, kv.Key.Y].Clone();
                c.TileId = kv.Value;
                w.Map[kv.Key.X, kv.Key.Y] = c;
            }
            f.Flooded.Clear();
            int bx = (int)Math.Floor(f.CX), by = (int)Math.Floor(f.CY);
            for (int dy = -17; dy <= 17; dy++)
                for (int dx = -17; dx <= 17; dx++)
                {
                    string kind;
                    if (!RegrowthKinds.TryGetValue(Regrowth[dy + 17][dx + 17], out kind)) continue;
                    WetlandsShots.Make(w, kind, bx + dx + 0.5, by + dy + 0.5);
                }
            var guards = f.Guards.ToList();
            w.Timers.Add(new WorldTimer(1000, (ww, t) => { foreach (var g in guards) WetlandsShots.Leave(g); }));
            WetlandsShots.Log("Heart dead: floor dried, regrowth placed");
        }

        internal static string Describe(Entity host)
        {
            var f = Of(host);
            if (f == null) return "none";
            return f.Attack + " attacks=" + f.Attacks + " next=" + f.Next + " guards=" + f.Guards.Count(g => g.Owner != null) + " flooded=" + f.Flooded.Count;
        }
    }

    internal class WarpedEntFight : Behavior
    {
        internal enum Stage { Asleep, Ready, Waking, One, Two, Three, Four, Helpless }

        internal const double WakeRange = 6;
        internal const double Reach = 25, AttackerOut = 10, ArrowOut = 6;
        internal const string Attacker = "SulfW Warped Ent Attacker 1B";
        internal const double HelplessShare = 0.65;

        internal sealed class Fight
        {
            public Stage Stage = Stage.Asleep;
            public readonly WetlandsClock Clock = new WetlandsClock(), Rings = new WetlandsClock();
            public readonly List<Entity> Attackers = new List<Entity>();
            public RealmTime Time;
            public double CX, CY, Angle;
            public int Warnings, RingShots;
        }

        private static readonly object Key = new object();

        internal static Fight Of(Entity host)
        {
            object st;
            return host.StateStorage.TryGetValue(Key, out st) ? st as Fight : null;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight { CX = host.X, CY = host.Y };
            state = f;
            host.StateStorage[Key] = f;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            var e = host as Enemy;
            if (f == null || e == null || host.Owner == null) return;
            f.Time = time;
            f.Clock.Run(time.thisTickTimes);
            f.Rings.Run(time.thisTickTimes);
            double share = e.MaxHP <= 0 ? 1 : (double)e.HP / e.MaxHP;
            switch (f.Stage)
            {
                case Stage.Asleep:
                    var wet = host.Owner as wServer.realm.worlds.SulfurousWetlands;
                    if (wet != null ? !wet.EntAwake : host.HasConditionEffect(ConditionEffects.Invincible)) return;
                    f.Stage = Stage.Ready;
                    host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
                    foreach (var p in host.Owner.StaticObjects.Values.Where(o => (o as Portal)?.Descriptor.ObjectId == "Portal of Cowardice").ToList())
                        host.Owner.LeaveWorld(p);
                    return;
                case Stage.Ready:
                    if (WetlandsShots.Players(host, WakeRange).Count > 0) Wake(host, f);
                    return;
                case Stage.Helpless:
                    if (e.HP <= 1 && !host.HasConditionEffect(ConditionEffects.Invincible)) e.Death(time);
                    return;
                case Stage.Waking:
                    return;
            }
            if (e.HP <= 1) { Helpless(host, e, f); return; }
            if (f.Stage == Stage.One && share <= 0.65) Two(host, f);
            else if (f.Stage == Stage.Two && share <= 0.40) Three(host, f);
            else if (f.Stage == Stage.Three && share <= 0.25) Four(host, f);
        }

        private static void Wake(Entity host, Fight f)
        {
            f.Stage = Stage.Waking;
            WetlandsShots.Log("Ent wakes");
            f.Clock.At(4800, () =>
            {
                for (int i = 0; i < 4; i++)
                {
                    double a = 90 * i * Math.PI / 180;
                    var b = WetlandsShots.Make(host.Owner, Attacker, f.CX + Math.Cos(a) * AttackerOut, f.CY + Math.Sin(a) * AttackerOut);
                    if (b != null) f.Attackers.Add(b);
                }
            });
            f.Clock.At(5000, () => host.ForceConditionEffect(ConditionEffectIndex.Armored, true));
            f.Clock.At(8000, () => { host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false); f.Stage = Stage.One; });
            f.Angle = Random.NextDouble() * 360;
            f.Clock.Every(7000, 1000, k =>
            {
                WetlandsShots.Volley(host, f.Time, 17, f.Angle + 17 * k, 45, 8);
                WetlandsShots.Volley(host, f.Time, 17, f.Angle + 17 * k + 15, 45, 8);
            });
            f.Clock.Every(7600, 2800, k =>
            {
                for (int n = 0; n < 8; n++)
                    f.Clock.At(200 * n, () => EachAttacker(f, b => WetlandsShots.Volley(b, f.Time, 0, Toward(f, b) - 45, 45, 3)));
            });
        }

        private static double Toward(Fight f, Entity b)
        {
            return WetlandsShots.AngleTo(b.X, b.Y, f.CX, f.CY);
        }

        private static void EachAttacker(Fight f, Action<Entity> act)
        {
            foreach (var b in f.Attackers)
                if (b.Owner != null) act(b);
        }

        private static void Two(Entity host, Fight f)
        {
            f.Stage = Stage.Two;
            f.Clock.Clear();
            Invulnerable(host, f, 0, 2400);
            f.Rings.Every(810, 3400, k => Ring(host, f, false));
            f.Clock.Every(400, 3400, k => EachAttacker(f, b => WetlandsShots.Aoe(b, b.X, b.Y, 2, 25, ConditionEffectIndex.Curse, 2000, 0xff0000, true)));
            f.Clock.Every(1410, 4000, k => EachAttacker(f, b => WetlandsShots.Volley(b, f.Time, 1, Toward(f, b) - 54, 36, 4)));
        }

        private static void Three(Entity host, Fight f)
        {
            f.Stage = Stage.Three;
            f.Clock.Clear();
            f.Rings.Clear();
            host.ForceConditionEffect(ConditionEffectIndex.Armored, false);
            Invulnerable(host, f, 0, 1400);
            Invulnerable(host, f, 2010, 6810);
            f.Rings.Every(3810, 3400, k => Ring(host, f, true));
            f.Clock.Every(2610, 6800, k => EachAttacker(f, b => WetlandsShots.Volley(b, f.Time, 2, Random.NextDouble() * 360, 45, 8)));
        }

        private static void Four(Entity host, Fight f)
        {
            f.Stage = Stage.Four;
            Invulnerable(host, f, 0, 1400);
        }

        private static void Invulnerable(Entity host, Fight f, int from, int to)
        {
            if (from <= 0) host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
            else f.Clock.At(from, () => host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true));
            f.Clock.At(to, () => host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false));
        }

        private static void Ring(Entity host, Fight f, bool lines)
        {
            double gap = 30 * Random.Next(12), first = gap + 45, r = gap * Math.PI / 180;
            double ax = f.CX + Math.Cos(r) * ArrowOut, ay = f.CY + Math.Sin(r) * ArrowOut;
            f.Warnings++;
            WetlandsShots.Volley(host, f.Time, 1, f.CX, f.CY, first, 5.625, 48);
            WetlandsShots.Volley(host, f.Time, 10, ax, ay, gap + 180, 0, 1);
            f.Rings.At(1000, () => WetlandsShots.Volley(host, f.Time, 10, ax, ay, gap + 180, 0, 1));
            f.Rings.At(3000, () =>
            {
                f.RingShots++;
                WetlandsShots.Volley(host, f.Time, 2, f.CX, f.CY, first, 5.625, 48);
                foreach (int id in lines ? new[] { 18, 19, 20, 21 } : new[] { 3, 4, 12 })
                    for (int n = 0; n < (lines ? 4 : 3); n++)
                        WetlandsShots.Volley(host, f.Time, id, f.CX, f.CY, gap + (Random.NextDouble() * 2 - 1) * 40, 0, 1);
            });
        }

        private static void Helpless(Entity host, Enemy e, Fight f)
        {
            f.Stage = Stage.Helpless;
            f.Clock.Clear();
            f.Rings.Clear();
            WetlandsShots.Log("Ent helpless");
            host.ForceConditionEffect(ConditionEffectIndex.Armored, false);
            host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
            host.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
            f.Clock.At(1000, () =>
            {
                foreach (var b in f.Attackers) WetlandsShots.Leave(b);
                e.HP = (int)(e.MaxHP * HelplessShare);
                e.UpdateCount++;
                host.ForceConditionEffect(ConditionEffectIndex.Invincible, false);
            });
        }

        internal static string Describe(Entity host)
        {
            var f = Of(host);
            if (f == null) return "none";
            return f.Stage + " brambles=" + f.Attackers.Count(b => b.Owner != null) + " warnings=" + f.Warnings + " rings=" + f.RingShots;
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
