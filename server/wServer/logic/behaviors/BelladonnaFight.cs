using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{
    internal class BelladonnaFight : Behavior
    {
        internal const string Key = "BelladonnaFight";
        private const int Asleep = 0, Desperate = 10;
        private static readonly double[] Ends = { 0, 0.88, 0.76, 0, 0.62, 0.48, 0.36, 0.24, 0, 0.07 };
        private const double WakeAt = 0.95;
        private const int ShortestMs = 5000;
        private const uint BerryBlue = 0x4060ff;
        private const string SeedName = "Bella Seed";
        private static readonly string[] BudNames = { "vlntns Bella Bud 1", "vlntns Bella Bud 2", "vlntns Bella Bud 3", "vlntns Bella Bud 4" };
        private static readonly string[] FlowerNames = { "vlntns Red", "vlntns White", "vlntns Yellow" };
        private static readonly string[] Lines =
        {
            null, "You dare terrorize my beautiful home!? Begone, insects!", "You will be as food to my children!", "Be consumed by my young!",
            "Roots, flowers, vines, destroy these villains!", "You are nothing more than nutriment for my roots!",
            "My thorns will drive you away like the locusts you are!", "I will not be silenced, I will not be destroyed!",
            "My children…aid me…", "YOU WILL NOT LEAVE HERE ALIVE!"
        };

        private sealed class Mind
        {
            public int Phase, Ms, Was, Beat, Volley, Spin = 1, Awake;
            public double Angle, Ring, Tx, Ty;
            public readonly List<Entity> Seeds = new List<Entity>(), Buds = new List<Entity>(), Flowers = new List<Entity>();

            public bool At(int t) { return Ms >= t && Was < t; }
            public bool Every(int period, int first = 0)
            {
                return Ms >= first && (Was < first || (Ms - first) / period != (Was - first) / period);
            }
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Mind { Tx = host.X, Ty = host.Y };
            Picture(host, 4);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var m = state as Mind;
            var me = host as Enemy;
            if (m == null || me == null || host.Owner == null) return;
            m.Was = m.Ms;
            m.Ms += time.thisTickTimes;
            foreach (var list in new[] { m.Seeds, m.Buds, m.Flowers }) list.RemoveAll(e => e.Owner != host.Owner);
            if (m.Phase == Asleep)
            {
                Sleep(me, m, time);
                return;
            }
            if (Over(me, m)) Enter(me, m, m.Phase + 1);
            switch (m.Phase)
            {
                case 1: Dance(host, m, time); break;
                case 2: Seeds(host, m, time, false); break;
                case 3: Seeds(host, m, time, true); break;
                case 4: Garden(host, m); Medley(host, m, time); break;
                case 5: Garden(host, m); Roam(host, m, time); break;
                case 6: Orbit(host, m, time); break;
                case 7: case 8: Corners(host, m, time); break;
                case 9: Lunge(me, m, time); break;
                default: Garden(host, m); Desperation(host, m, time); break;
            }
        }

        private static void Sleep(Enemy me, Mind m, RealmTime time)
        {
            if (m.Awake == 0)
            {
                if (me.HP > WakeAt * me.MaxHP) return;
                m.Awake = 1;
                m.Ms = 0;
                LibraryShots.Condition(me, ConditionEffectIndex.Invulnerable, true);
                Picture(me, 3);
                return;
            }
            if (m.At(350)) Picture(me, 2);
            if (m.At(700)) Picture(me, 1);
            if (m.Ms < 1050) return;
            Picture(me, 0);
            me.HP = me.MaxHP;
            LibraryShots.Condition(me, ConditionEffectIndex.Invulnerable, false);
            Enter(me, m, 1);
        }

        private static bool Over(Enemy me, Mind m)
        {
            if (m.Phase >= Desperate || m.Ms < ShortestMs) return false;
            if (m.Phase == 3) return m.Seeds.Count == 0;
            if (m.Phase == 8) return m.Buds.Count == 0;
            return me.HP <= Ends[m.Phase] * me.MaxHP;
        }

        private static void Enter(Enemy me, Mind m, int phase)
        {
            m.Phase = phase;
            m.Ms = m.Was = m.Beat = m.Volley = 0;
            me.StateStorage[Key] = phase;
            if (phase < Lines.Length) ThessalFight.Say(me, Lines[phase], 0);
            LibraryShots.Condition(me, ConditionEffectIndex.Armored, false);
            LibraryShots.Condition(me, ConditionEffectIndex.Invulnerable, phase == 3);
            LibraryShots.Condition(me, ConditionEffectIndex.Invincible, phase == 8);
            if (phase == 3) foreach (var s in m.Seeds) LibraryShots.Condition(s, ConditionEffectIndex.Invulnerable, false);
            if (phase == 6)
            {
                Wilt(m);
                for (int i = 0; i < 4; i++)
                {
                    var bud = LibraryShots.Spawn(me, BudNames[i], me.X, me.Y);
                    LibraryShots.Condition(bud, ConditionEffectIndex.Invincible, true);
                    m.Buds.Add(bud);
                }
            }
            if (phase == 8) foreach (var b in m.Buds) LibraryShots.Condition(b, ConditionEffectIndex.Invincible, false);
        }

        private static void Dance(Entity host, Mind m, RealmTime time)
        {
            int part = m.Ms / 4000 % 2, round = m.Ms / 8000;
            if (part == 0)
            {
                m.Angle += 200.0 * time.thisTickTimes / 1000;
                Walk(host, X0 + 1.5 * Cos(m.Angle), Y0 + 1.5 * Sin(m.Angle), 6, time);
                if (m.Every(200)) ThessalFight.Fan(host, time, 0, m.Angle / 4, 4, 90, true);
                if (m.Every(1000)) Ways(host, time, 3, 45 + m.Angle / 4, 3, 12);
                return;
            }
            Walk(host, X0, Y0, 6, time);
            if (round % 2 == 0)
            {
                if (m.Every(1000)) Ring(host, time, 3, 12, m.Volley++ * 15);
                if (m.Every(1000, 500)) Ring(host, time, 2, 8, m.Volley * 22.5);
            }
            else if (m.Every(1000)) Ring(host, time, 1, 16, m.Volley++ * 11.25);
        }

        private static void Seeds(Entity host, Mind m, RealmTime time, bool beams)
        {
            const double radius = 6;
            Walk(host, X0, Y0, 6, time);
            if (!beams)
            {
                if (m.At(1))
                    for (int i = 0; i < 12; i++)
                        host.Owner.BroadcastPacket(new networking.svrPackets.ShowEffectPacket
                        {
                            EffectType = EffectType.Throw, Color = new ARGB(0xff905030), TargetId = host.Id, Duration = 1,
                            PosA = new Position { X = (float) (X0 + radius * Cos(30 * i)), Y = (float) (Y0 + radius * Sin(30 * i)) },
                            PosB = new Position { X = host.X, Y = host.Y }
                        }, null);
                if (m.At(1000))
                    for (int i = 0; i < 12; i++)
                    {
                        var seed = LibraryShots.Spawn(host, SeedName, X0 + radius * Cos(30 * i), Y0 + radius * Sin(30 * i));
                        LibraryShots.Condition(seed, ConditionEffectIndex.Invulnerable, true);
                        seed.StateStorage[Key] = 30.0 * i;
                        m.Seeds.Add(seed);
                        m.Ring = 0;
                    }
                for (int k = 1; k <= 4; k++)
                    if (m.At(1000 + 350 * k)) foreach (var s in m.Seeds) Picture(s, k);
                if (m.Ms < 2500) return;
            }
            if (m.Every(beams ? 4000 : 6000, beams ? 4000 : 8000)) m.Spin = -m.Spin;
            m.Ring += m.Spin * 35.0 * time.thisTickTimes / 1000;
            bool petals = m.Every(700), spears = m.Every(1400, 300), tight = m.Ms / 2800 % 2 == 1;
            foreach (var s in m.Seeds)
            {
                double a = m.Ring + (double) s.StateStorage[Key];
                Walk(s, X0 + radius * Cos(a), Y0 + radius * Sin(a), 8, time);
                double inward = a + 180;
                if (petals) LibraryShots.Fire(s, 0, s.X, s.Y, tight ? inward + 40 : inward, time);
                if (spears) LibraryShots.Fire(s, 1, s.X, s.Y, a, time, 3, 15);
            }
            if (m.Every(beams ? 2000 : 3500, 1000)) Bombs(host, beams ? 9 : 6, 3 + Random.NextDouble() * 6);
            if (beams && m.Every(200)) ThessalFight.Fan(host, time, 0, 45, 4, 90);
        }

        private static void Medley(Entity host, Mind m, RealmTime time)
        {
            Walk(host, X0, Y0, 6, time);
            if (!m.Every(800, 1000)) return;
            int kind = m.Volley / 3 % 5;
            double turn = m.Volley++ * 30;
            if (kind == 0) Ways(host, time, 0, turn, 2, 8);
            else if (kind == 1) Ways(host, time, 1, turn, 3, 15);
            else if (kind == 2) Ways(host, time, 3, turn, 3, 15);
            else Aimed(host, time, kind == 3 ? 0 : 1, 9, 12);
        }

        private static void Roam(Entity host, Mind m, RealmTime time)
        {
            Wander(host, m, 2.5, time);
            bool armored = m.Ms / 4000 % 2 == 1;
            if (armored != (m.Was / 4000 % 2 == 1)) LibraryShots.Condition(host, ConditionEffectIndex.Armored, armored);
            if (armored)
            {
                if (m.Every(1000)) Ring(host, time, 1, 24, m.Volley++ * 7.5);
                return;
            }
            if (m.Every(300)) Aimed(host, time, 3, 2, 12);
            if (m.Every(1200)) Aimed(host, time, 0, 5, 18);
        }

        private static void Orbit(Entity host, Mind m, RealmTime time)
        {
            Walk(host, X0, Y0, 6, time);
            m.Ring += 60.0 * time.thisTickTimes / 1000;
            bool fire = m.Every(1200, 1500);
            for (int i = 0; i < m.Buds.Count; i++)
            {
                double radius = 2.5 + 2 * i, a = m.Ring * (i % 2 == 0 ? 1 : -0.7) + 90 * i;
                Walk(m.Buds[i], X0 + radius * Cos(a), Y0 + radius * Sin(a), 10, time);
                if (fire) ThessalFight.Fan(m.Buds[i], time, 0, a, 6, 60, true);
            }
            var p = host.GetNearestEntity(20, null);
            if (p != null && m.Every(1500, 1000)) Berry(host, p.X, p.Y);
        }

        private static void Corners(Entity host, Mind m, RealmTime time)
        {
            Walk(host, X0, Y0, 6, time);
            const double c = BelladonnaGarden.Half - 0.5;
            bool there = m.Phase == 8 || m.Ms > 2500, spiral = there && m.Every(250), petals = there && m.Every(1800);
            if (there) m.Angle += 45.0 * time.thisTickTimes / 1000;
            foreach (var b in m.Buds)
            {
                int i = Array.IndexOf(BudNames, b.ObjectDesc.ObjectId);
                double a = 45 + 90 * i;
                Walk(b, X0 + c * Math.Sign(Cos(a)), Y0 + c * Math.Sign(Sin(a)), 8, time);
                if (spiral) ThessalFight.Fan(b, time, 2, m.Angle, 4, 90, true);
                if (petals) ThessalFight.Fan(b, time, 1, a + 180 + 60, 7, 40);
            }
            if (m.Every(2400, 1200))
            {
                int[] leaves = { 4, 6, 7 };
                foreach (int id in leaves) Ring(host, time, id, 10, m.Volley * 18);
                m.Volley++;
            }
            if (m.Every(4000, 2000)) { Ring(host, time, 8, 8, 0); Ring(host, time, 9, 8, 22.5); }
            if (m.Phase == 8 && m.Every(5000, 1000)) Ring(host, time, 10, 36, 0);
        }

        private static void Lunge(Enemy me, Mind m, RealmTime time)
        {
            const int round = 2400;
            int now = m.Ms % round, was = now - (m.Ms - m.Was);
            Func<int, bool> at = t => now >= t && was < t;
            if (at(0))
            {
                var p = me.GetNearestEntity(30, null);
                double x = p == null ? X0 : p.X, y = p == null ? Y0 : p.Y;
                m.Tx = Inside(x, X0);
                m.Ty = Inside(y, Y0);
            }
            if (now < 700) Walk(me, m.Tx, m.Ty, 11, time);
            if (at(700))
            {
                switch (Random.Next(4))
                {
                    case 0: Ring(me, time, 12, 16, 0); break;
                    case 1: Ring(me, time, 11, 14, 0); break;
                    case 2: Ring(me, time, 13, 5, -90); Ring(me, time, 14, 5, -54); break;
                    default: Ring(me, time, 13, 4, 0); Ring(me, time, 14, 4, 45); break;
                }
            }
            if (at(1300)) LibraryShots.Condition(me, ConditionEffectIndex.Invincible, true);
            if (at(1600)) Aimed(me, time, 5, 1, 0);
            if (at(2000)) LibraryShots.Condition(me, ConditionEffectIndex.Invincible, false);
        }

        private static void Desperation(Entity host, Mind m, RealmTime time)
        {
            Wander(host, m, 5, time);
            if (m.Every(900)) Bombs(host, 6, 2 + m.Volley++ % 3 * 2);
        }

        private static void Garden(Entity host, Mind m)
        {
            if (!m.Every(150) || m.Flowers.Count >= 20) return;
            for (int tries = 0; tries < 10; tries++)
            {
                double x = Math.Floor(X0 - 9 + Random.NextDouble() * 19) + 0.5, y = Math.Floor(Y0 - 9 + Random.NextDouble() * 19) + 0.5;
                if (m.Flowers.Any(f => Math.Abs(f.X - x) < 2 && Math.Abs(f.Y - y) < 2)) continue;
                m.Flowers.Add(LibraryShots.Spawn(host, FlowerNames[Random.Next(3)], x, y));
                return;
            }
        }

        private static void Wilt(Mind m)
        {
            foreach (var f in m.Flowers) f.Owner?.LeaveWorld(f);
            m.Flowers.Clear();
        }

        internal static void Fell(Entity host)
        {
            foreach (var e in host.Owner.Enemies.Values.ToArray())
                if (e != host && (e.ObjectDesc.ObjectId == SeedName || BudNames.Contains(e.ObjectDesc.ObjectId) || FlowerNames.Contains(e.ObjectDesc.ObjectId)))
                    host.Owner.LeaveWorld(e);
        }

        private const double X0 = BelladonnaGarden.MiddleX, Y0 = BelladonnaGarden.MiddleY;

        internal static void Picture(Entity host, int index)
        {
            var e = (Enemy) host;
            if (e.AltTextureIndex == index) return;
            e.AltTextureIndex = index;
            host.UpdateCount++;
        }

        private static double Cos(double degrees) { return Math.Cos(degrees * Math.PI / 180); }
        private static double Sin(double degrees) { return Math.Sin(degrees * Math.PI / 180); }
        private static double Inside(double v, double middle) { return Math.Max(middle - 9, Math.Min(middle + 9, v)); }

        private static void Walk(Entity host, double x, double y, double tps, RealmTime time)
        {
            Trench.Step(host, x, y, tps, time.thisTickTimes);
        }

        private static void Wander(Entity host, Mind m, double tps, RealmTime time)
        {
            if (m.Every(1500))
            {
                m.Tx = X0 - 7 + Random.NextDouble() * 14;
                m.Ty = Y0 - 7 + Random.NextDouble() * 14;
            }
            Walk(host, m.Tx, m.Ty, tps, time);
        }

        private static void Ring(Entity host, RealmTime time, int id, int count, double first)
        {
            ThessalFight.Fan(host, time, id, first, count, 360.0 / count);
        }

        private static void Ways(Entity host, RealmTime time, int id, double angle, int count, double gap)
        {
            for (int k = 0; k < 4; k++) LibraryShots.Fire(host, id, host.X, host.Y, angle + 90 * k, time, count, gap);
        }

        private static void Aimed(Entity host, RealmTime time, int id, int count, double gap)
        {
            Trench.Aimed(host, time, id, count, gap, 30);
        }

        private static void Berry(Entity host, double x, double y)
        {
            FungalFire.Throw(host, x, y, 2, 200, BerryBlue, 1000);
        }

        private static void Bombs(Entity host, int count, double radius)
        {
            double from = Random.NextDouble() * 360;
            for (int i = 0; i < count; i++) Berry(host, host.X + radius * Cos(from + 360.0 * i / count), host.Y + radius * Sin(from + 360.0 * i / count));
        }
    }

    internal class BellaFlower : Behavior
    {
        private const int DotMs = 1000, StepMs = 120, FireMs = 900, LifeMs = 8000;

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
            BelladonnaFight.Picture(host, 1);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            int was = (int) state, ms = was + time.thisTickTimes;
            state = ms;
            if (ms >= LifeMs)
            {
                host.Owner.LeaveWorld(host);
                return;
            }
            if (ms >= DotMs) BelladonnaFight.Picture(host, Math.Min(6, 2 + (ms - DotMs) / StepMs));
            const int open = DotMs + 5 * StepMs;
            if (ms >= open && (was < open || (ms - open) / FireMs != (was - open) / FireMs)) ThessalFight.Fan(host, time, 0, 0, 4, 90);
        }
    }

    internal class BellaFell : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) => { if (e.Host.Owner != null) BelladonnaFight.Fell(e.Host); };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
