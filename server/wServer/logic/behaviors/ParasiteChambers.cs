using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{
    internal static class Chambers
    {
        internal const string LightTop = "pD Creepasite Light Top", MawOpen = "pD Wall Maw", MawShut = "pD Wall Maw Close";
        internal static readonly string[] Colonies = { "pD Blob Colony", "pD Pterasite Colony", "pD Swarm Colony" };

        internal static void SetGround(World w, int x, int y, string ground)
        {
            ushort type;
            if (w?.Map == null || x < 0 || y < 0 || x >= w.Map.Width || y >= w.Map.Height) return;
            if (!w.Manager.GameData.IdToTileType.TryGetValue(ground, out type) || w.Map[x, y].TileId == type) return;
            var tile = w.Map[x, y].Clone();
            tile.TileId = type;
            w.Map[x, y] = tile;
        }

        internal static void SwapObject(World w, int x, int y, string from, string to)
        {
            if (w?.Map == null || x < 0 || y < 0 || x >= w.Map.Width || y >= w.Map.Height) return;
            var data = w.Manager.GameData;
            ushort f, t;
            if (!data.IdToObjectType.TryGetValue(from, out f) || !data.IdToObjectType.TryGetValue(to, out t) || w.Map[x, y].ObjType != f) return;
            var tile = w.Map[x, y].Clone();
            tile.ObjType = t;
            tile.ObjectDesc = data.ObjectDescs[t];
            w.Map[x, y] = tile;
        }

        internal static void Light(World w, int x0, int y0, int x1, int y1)
        {
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                    SetGround(w, x, y, LightTop);
        }

        internal static int ColoniesAlive(World w)
        {
            if (w == null) return 0;
            return w.Enemies.Values.Count(e => e.ObjectDesc != null && Array.IndexOf(Colonies, e.ObjectDesc.ObjectId) >= 0);
        }
    }

    internal class ChambersHealthScale : Behavior
    {
        internal const int Free = 8;
        internal const double Share = 0.33;

        internal static double Factor(int players)
        {
            return players <= Free ? 1 : 1 + Share * (players - Free);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null || !(host.Owner is ParasiteChambers) || enemy.ObjectDesc == null) return;
            host.StateStorage[HeroicHealthScale.Key] = true;
            int players = Math.Max(1, host.Owner.Players.Count);
            if (state != null && (int)state == players) return;
            state = players;
            int max = (int)Math.Round(enemy.BaseMaxHP * Factor(players));
            if (max == enemy.MaxHP || enemy.MaxHP <= 0) return;
            enemy.HP = (int)Math.Max(1, (long)enemy.HP * max / enemy.MaxHP);
            enemy.MaxHP = max;
            enemy.UpdateCount++;
        }
    }

    internal class ColonyLights : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                int x = (int)e.Host.X, y = (int)e.Host.Y;
                Chambers.Light(e.Host.Owner, x - 2, y - 2, x + 2, y + 2);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class ObstacleFuse : Behavior
    {
        private const double Reach = 3;
        private const int FuseMs = 200;
        private const string Burst = "ObstacleFuse";

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) => Fire(e.Host);
        }

        private static void Fire(Entity host)
        {
            if (host.Owner == null || host.StateStorage.ContainsKey(Burst)) return;
            host.StateStorage[Burst] = true;
            NestFire.Make(host.Owner, "pD Obstacle Explosion", host.X, host.Y);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            if (state == null)
            {
                if (NestFire.Nearest(host, Reach) == null) return;
                Fire(host);
                state = 0;
                return;
            }
            int ms = (int)state + time.thisTickTimes;
            state = ms;
            if (ms >= FuseMs) (host as Enemy)?.Death(time);
        }
    }

    internal class RingOnce : Behavior
    {
        private readonly int id, count;
        private readonly double gap;
        private readonly double[] centres;

        public RingOnce(int id, int count, double gap, params double[] centres)
        {
            this.id = id;
            this.count = count;
            this.gap = gap;
            this.centres = centres;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state != null || host.Owner == null) return;
            state = true;
            NestFire.Fan(host, time, id, centres[NestFire.Rand.Next(centres.Length)], count, gap);
        }
    }

    internal class NightmareColonyFight : Behavior
    {
        internal enum Phase { Asleep, Spreads1, Streams1, Spreads2a, Walls1, Spreads2b, Walls2, Spreads2c, Streams2 }

        private static readonly double[] Ends = { 0, 0.90, 0.75, 0.65, 0.50, 0.40, 0.25, 0.15, 0 };
        private const int WallShot = 0, MawShot2 = 1, MawShot3 = 2, SlowShot = 3, BossShot = 4;
        private const int Wheel = 3;
        internal const double SupportDy = 7, PortalDy = 6;
        internal const double RoomHalfWidth = 9.5, RoomNorth = 3.5, RoomSouth = 14.5;
        internal const int EntryWakeMs = 2800;

        internal sealed class Fight
        {
            public Phase Phase = Phase.Asleep;
            public int Ms, PhaseMs, InvulnerableUntil = -1, FlashNext, SupportNext = -1, SupportVolleys;
            public bool Held;
            public int EnteredAt = -1;
            public Entity Support;
            public readonly List<NestRhythm> Rhythms = new List<NestRhythm>();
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
            var f = new Fight();
            state = f;
            host.StateStorage[Key] = f;
            Hold(host, f);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            var boss = host as Enemy;
            if (f == null || boss == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            f.Ms += dt;
            f.PhaseMs += dt;
            if (f.Held && !host.HasConditionEffect(ConditionEffects.Invulnerable))
            {
                f.Held = false;
                NestFire.Log("Nightmare Colony: a barrel in " + f.Phase);
                if (f.Phase == Phase.Asleep) Wake(host, f, time);
            }
            if (f.InvulnerableUntil >= 0 && f.Ms >= f.InvulnerableUntil)
            {
                f.InvulnerableUntil = -1;
                if (!f.Held) NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            }
            if (f.Phase == Phase.Asleep)
            {
                if (f.EnteredAt < 0 && host.Owner.Players.Values.Any(p => InRoom(host, p))) f.EnteredAt = f.Ms;
                if (f.EnteredAt >= 0 && f.Ms - f.EnteredAt >= EntryWakeMs)
                {
                    f.Held = false;
                    NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
                    NestFire.Log("Nightmare Colony: a player in her room");
                    Wake(host, f, time);
                    return;
                }
                Pulse(host, f);
                return;
            }
            if (f.Held && f.PhaseMs >= 1000) Pulse(host, f);
            double end = Ends[(int)f.Phase];
            boss.HpFloor = end > 0 ? (int)Math.Ceiling(boss.MaxHP * end) : 0;
            if (end > 0 && boss.HP <= boss.HpFloor) Next(host, f, time);
            SupportTick(host, f, time);
            for (int i = 0; i < f.Rhythms.Count; i++) f.Rhythms[i].Run(f.PhaseMs);
        }

        internal static bool InRoom(Entity host, Entity p)
        {
            double dx = p.X - host.X, dy = p.Y - host.Y;
            return Math.Abs(dx) <= RoomHalfWidth && dy >= -RoomNorth && dy <= RoomSouth;
        }

        private static void Pulse(Entity host, Fight f)
        {
            if (f.Ms < f.FlashNext) return;
            f.FlashNext = f.Ms - f.FlashNext < 810 ? f.FlashNext + 810 : f.Ms + 810;
            NestFire.Flash(host, 0x2b47fe, 0.8, 1);
        }

        private static void Hold(Entity host, Fight f)
        {
            f.Held = true;
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
        }

        private static void Brief(Entity host, Fight f)
        {
            f.InvulnerableUntil = f.Ms + 1000;
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
        }

        private static void Enter(Entity host, Fight f, Phase phase)
        {
            f.Phase = phase;
            f.PhaseMs = 0;
            f.Rhythms.Clear();
            Maws(host, false);
            NestFire.Log("Nightmare Colony " + phase + " at " + (NestFire.Share(host) * 100).ToString("0.0") + "%");
        }

        private static void Wake(Entity host, Fight f, RealmTime time)
        {
            f.Support = NestFire.Make(host.Owner, "pD Boss Support", host.X, host.Y + SupportDy);
            Enter(host, f, Phase.Spreads1);
            Spreads(host, f, time, 400, false);
        }

        private static void Next(Entity host, Fight f, RealmTime time)
        {
            var next = f.Phase + 1;
            Enter(host, f, next);
            switch (next)
            {
                case Phase.Streams1:
                case Phase.Streams2:
                    Brief(host, f);
                    Streams(host, f, time, next == Phase.Streams1 ? 2620 : 1000);
                    if (f.SupportNext < 0) f.SupportNext = f.Ms;
                    break;
                case Phase.Walls1:
                case Phase.Walls2:
                    Brief(host, f);
                    Walls(host, f, time);
                    break;
                default:
                    Hold(host, f);
                    Spreads(host, f, time, 800, true);
                    break;
            }
        }

        private static readonly double[] SpreadFirsts = { 0, 352.5, 0, 7.5 };

        private static void Spreads(Entity host, Fight f, RealmTime time, int start, bool second)
        {
            f.Rhythms.Add(new NestRhythm(start, 800, n =>
            {
                int slot = n % 5;
                if (slot < 4) NestFire.Fan(host, time, BossShot, SpreadFirsts[slot] + 90, 7, 30);
            }));
            if (second) f.Rhythms.Add(new NestRhythm(start, 1400, n => NestFire.Fan(host, time, SlowShot, 15 + 75, 6, 30)));
        }

        private static readonly double[][] StreamOpening =
        {
            new double[] { 0, 180 }, new double[] { 10, 170 }, new double[] { 20, 160 }, new double[] { 30, 150 },
            new double[] { 0, 40, 140, 180 }, new double[] { 10, 50, 130, 170 }, new double[] { 20, 60, 120, 160 },
            new double[] { 25, 65, 115, 155 }, new double[] { 30, 70, 110, 150 }, new double[] { 27.5, 67.5, 107.5, 147.5 },
        };

        private static readonly double[] StreamPhases = BuildPhases();
        private const int StreamPhaseStart = 13;

        private static double[] BuildPhases()
        {
            var l = new List<double>();
            for (double p = 90; p >= -30; p -= 5) l.Add(p);
            l.AddRange(new[] { -32.5, -35, -35, -32.5 });
            for (double p = -30; p <= 90; p += 5) l.Add(p);
            l.AddRange(new[] { 92.5, 95, 95, 92.5 });
            return l.ToArray();
        }

        internal static IEnumerable<double> StreamAngles(int step)
        {
            if (step < StreamOpening.Length) return StreamOpening[step];
            double a = StreamPhases[(StreamPhaseStart + step - StreamOpening.Length) % StreamPhases.Length];
            while (a - 40 >= -5) a -= 40;
            while (a < -5) a += 40;
            var angles = new List<double>();
            for (; a <= 185; a += 40) angles.Add(a);
            return angles;
        }

        private const double BombReach = 20;

        private static void Streams(Entity host, Fight f, RealmTime time, int bombEvery)
        {
            f.Rhythms.Add(new NestRhythm(1000, 200, n =>
            {
                foreach (double a in StreamAngles(n))
                {
                    NestFire.Fan(host, time, MawShot2, a, 1, 0);
                    NestFire.Fan(host, time, MawShot3, a, 2, 0);
                }
            }));
            f.Rhythms.Add(new NestRhythm(800, bombEvery, n =>
            {
                var players = host.Owner.Players.Values.Where(p => p.Dist(host) < BombReach).ToList();
                if (players.Count == 0) return;
                var p0 = players[NestFire.Rand.Next(players.Count)];
                double d = Math.Sqrt((p0.X - host.X) * (p0.X - host.X) + (p0.Y - host.Y) * (p0.Y - host.Y));
                double a = Math.Atan2(p0.Y - host.Y, p0.X - host.X);
                foreach (double off in new[] { -36.9, 0, 36.9 })
                {
                    double b = a + off * Math.PI / 180;
                    NestFire.Bomb(host, host.X + d * Math.Cos(b), host.Y + d * Math.Sin(b), 0xffff0000, 2, 100, ConditionEffectIndex.Nothing, 0);
                }
            }));
        }

        private static readonly string[] WallOpening = { "...XXX...", "..XX.XX..", ".XX.X.XX.", "...XXX...", "..XXXXX.." };
        private static readonly string[] WallRound = { "X..XXX..X", "XX..X..XX", "XXX...XXX", "XX..X..XX", "X..XXX..X", "..XXXXX.." };

        internal static string WallRow(int n)
        {
            return n < WallOpening.Length ? WallOpening[n] : WallRound[(n - WallOpening.Length) % WallRound.Length];
        }

        private static void Walls(Entity host, Fight f, RealmTime time)
        {
            f.Rhythms.Add(new NestRhythm(1000, 0, n => Maws(host, true)));
            f.Rhythms.Add(new NestRhythm(1400, 600, n =>
            {
                string row = WallRow(n);
                double y = host.Y - 0.4;
                for (int k = -4; k <= 4; k++)
                    if (row[k + 4] == 'X') LibraryShots.Fire(host, WallShot, host.X + k, y, 90, time);
                if (n < 2) return;
                LibraryShots.Fire(host, WallShot, host.X - 5, y, 90 + 13.2, time, 5, 6.6);
                LibraryShots.Fire(host, WallShot, host.X + 5, y, 63.4 + 13.2, time, 5, 6.6);
            }));
        }

        private static void Maws(Entity host, bool open)
        {
            int x = (int)host.X, y = (int)host.Y - 1;
            for (int k = -5; k <= 5; k++)
            {
                if (k == 0) continue;
                if (open) Chambers.SwapObject(host.Owner, x + k, y, Chambers.MawShut, Chambers.MawOpen);
                else Chambers.SwapObject(host.Owner, x + k, y, Chambers.MawOpen, Chambers.MawShut);
            }
        }

        private const int SupportBeat = 13000;
        private const double SupportReach = 20;

        internal static int SupportMs(World w)
        {
            return SupportBeat / Math.Max(1, Chambers.ColoniesAlive(w));
        }

        private static void SupportTick(Entity host, Fight f, RealmTime time)
        {
            var s = f.Support;
            if (f.SupportNext < 0 || s == null || s.Owner == null || f.Ms < f.SupportNext) return;
            f.SupportNext += SupportMs(host.Owner);
            NestFire.Fan(s, time, Wheel, (f.SupportVolleys++ % 2 == 0 ? 306 : 270) + 144, 5, 72);
            var p = s.GetNearestEntity(SupportReach, null);
            if (p != null) NestFire.Bomb(s, p.X, p.Y, 0xff6084e0, 3, 10, ConditionEffectIndex.Quiet, 4000);
        }

        private static void Died(Entity host)
        {
            var w = host.Owner;
            if (w == null) return;
            var f = Of(host);
            int x = (int)host.X, y = (int)host.Y;
            Maws(host, false);
            Chambers.Light(w, x - 2, y - 1, x + 2, y + 2);
            NestFire.Make(w, "Realm Portal", host.X, host.Y + PortalDy);
            var support = f?.Support;
            if (support != null)
                w.Timers.Add(new WorldTimer(600, (world, t) => { if (support.Owner != null) world.LeaveWorld(support); }));
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
