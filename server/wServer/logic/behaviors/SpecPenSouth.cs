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

    internal sealed class GretchFight : Behavior
    {
        public enum Phase { Scythe, Axe, Shovel }
        private enum Mode { Asleep, Intro, Change, Fight, Dying }

        public const int PhaseMs = 30240, ChangeMs = 2800, IntroMs = 9850, Vulnerable = 3420;
        public const double WakeRange = 5;
        private const double Range = 25;
        private const double CapShare = 0.5;
        private const double DeathShare = 0.01;

        public const string Flower = "SpecPen Gretch Helper 1", Tree = "SpecPen Gretch Helper 4", Axe = "SpecPen Gretch Axe Minion",
            Digger = "SpecPen Gretch Helper 3", Spawner = "SpecPen Gretch Helper 3 Dirtbomb Spawner",
            Telegraph = "SpecPen Gretch Dirtbomb Telegraph";

        private static readonly string[] Lines =
        {
            "You reap what you sow!", "You're next on the chopping block!", "I'll put you in the ground!"
        };
        public const string Illusions = "Enough illusions! The Warden has no time for your games.";
        public const string Dying1 = "Auurrgh!", Dying2 = "Lively spirits... may you rest in the Warden's hands now.";

        private static readonly double[][] FlowerRings =
        {
            new[] { 4.0, 8, 0 }, new[] { 8.0, 16, 0 }, new[] { 12.0, 24, 0 }, new[] { 13.6, 4, 36 }, new[] { 13.6, 4, 54 },
            new[] { 15.6, 4, 45 }
        };

        private static readonly ConditionalWeakTable<Entity, object> woken = new ConditionalWeakTable<Entity, object>();

        internal static void Wake(Entity host)
        {
            if (host != null) woken.GetValue(host, k => new object());
        }

        private sealed class Fight
        {
            public Mode Mode = Mode.Asleep;
            public Phase Phase;
            public int Next;
            public int Ms;
            public float Cx, Cy;
            public RealmTime Time;
            public readonly List<Every> Clocks = new List<Every>();
            public readonly List<Entity> Helpers = new List<Entity>();
            public int PhaseHp = -1;
            public bool Said;
            public double DashX, DashY;
            public int DashUntil = int.MinValue, HoldUntil = int.MinValue;
            public bool First = true;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            SpecPenCells.Condition(host, ConditionEffectIndex.Invincible, true);
            state = new Fight();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            var e = host as Enemy;
            if (f == null || e == null || host.Owner == null) return;
            f.Time = time;
            int dt = time.thisTickTimes;
            if (f.Mode == Mode.Asleep)
            {
                object woke;
                bool garden = host.Owner is ISpecPenGarden;
                if (!woken.TryGetValue(host, out woke) && (garden || host.GetNearestEntity(WakeRange, null) == null)) return;
                f.Cx = e.SpawnPoint.X; f.Cy = e.SpawnPoint.Y;
                f.Mode = Mode.Intro;
                f.Ms = 0;
                SpecPenCells.Condition(host, ConditionEffectIndex.Invulnerable, true);
                return;
            }
            f.Ms += dt;
            if (f.Mode == Mode.Intro)
            {
                if (f.Ms >= IntroMs) Open(host, f, 0);
            }
            else if (f.Mode == Mode.Change)
            {
                if (f.Ms >= ChangeMs) Open(host, f, f.Next);
            }
            else if (f.Mode == Mode.Fight)
            {
                if (e.HP <= Math.Max(1, (int) (e.MaxHP * DeathShare))) { Die(host, f); return; }
                if (f.PhaseHp < 0 && f.Ms >= (f.First ? 4380 : Vulnerable)) f.PhaseHp = e.HP;
                bool capped = f.PhaseHp >= 0 && f.PhaseHp - e.HP >= e.MaxHP * CapShare;
                if (capped || f.Ms >= PhaseMs) { Change(host, f, ((int) f.Phase + 1) % 3); return; }
                Illusion(host, f);
            }
            Walk(host, f, dt);
            Every.Run(f.Clocks, f.Ms);
        }

        private static void Add(Fight f, int first, int period, Action<int> act, int last = int.MaxValue)
        {
            f.Clocks.Add(new Every(first, period, act, last));
        }

        private static void Change(Entity host, Fight f, int next)
        {
            f.Mode = Mode.Change;
            f.Next = next;
            f.Ms = 0;
            f.Clocks.Clear();
            ClearHelpers(f);
            SpecPenCells.Condition(host, ConditionEffectIndex.Invincible, true);
            SpecPenCells.Condition(host, ConditionEffectIndex.Invulnerable, true);
        }

        private static void Open(Entity host, Fight f, int phase)
        {
            bool first = f.Mode == Mode.Intro;
            f.Mode = Mode.Fight;
            f.First = first;
            f.Phase = (Phase) phase;
            f.Ms = 0;
            f.PhaseHp = -1;
            f.Clocks.Clear();
            f.DashUntil = f.HoldUntil = int.MinValue;
            Marble.Say(host, Lines[phase]);
            if (first)
            {
                Add(f, 3580, 0, n => SpecPenCells.Condition(host, ConditionEffectIndex.Invulnerable, false));
                Add(f, 4380, 0, n => SpecPenCells.Condition(host, ConditionEffectIndex.Invincible, false));
            }
            else
            {
                Add(f, 200, 0, n => SpecPenCells.Condition(host, ConditionEffectIndex.Invincible, false));
                Add(f, Vulnerable, 0, n => SpecPenCells.Condition(host, ConditionEffectIndex.Invulnerable, false));
            }
            switch (f.Phase)
            {
                case Phase.Scythe: Scythe(host, f, first ? 4580 : Vulnerable + 200); break;
                case Phase.Axe: AxePhase(host, f); break;
                case Phase.Shovel: ShovelPhase(host, f); break;
            }
        }

        private static void Scythe(Entity host, Fight f, int start)
        {
            Add(f, 1000, 0, n =>
            {
                foreach (var ring in FlowerRings)
                    for (int i = 0; i < (int) ring[1]; i++)
                    {
                        double a = (ring[2] + 360.0 / ring[1] * i) * Math.PI / 180;
                        if (ring[0] > 13) a = (ring[2] + 90.0 * i) * Math.PI / 180;
                        double dx = Math.Cos(a) * ring[0], dy = Math.Sin(a) * ring[0];
                        if (ring[0] < 5) { dx = Math.Round(dx); dy = Math.Round(dy); }
                        f.Helpers.Add(Marble.Spawn(host, Flower, f.Cx + dx, f.Cy + dy));
                    }
            });
            Add(f, 3980, 200, n =>
            {
                var idle = f.Helpers.Where(h => h.Owner != null && h.ObjectDesc?.ObjectId == Flower && !GretchFlower.Armed(h)).ToList();
                int count = 1 + Random.Next(2);
                for (int i = 0; i < count && idle.Count > 0; i++)
                {
                    int k = Random.Next(idle.Count);
                    GretchFlower.Arm(idle[k]);
                    idle.RemoveAt(k);
                }
            });
            for (int k = 0; start + 9800 * k < PhaseMs; k++) ScytheRound(host, f, start + 9800 * k);
        }

        private static void ScytheRound(Entity host, Fight f, int at)
        {
            if (at > 4580) Add(f, at, 0, n => SpecPenCells.Condition(host, ConditionEffectIndex.Invincible, false));
            Add(f, at, 800, n => Marble.Fire(host, f.Time, 9, Random.NextDouble() * 360, 12, 30), at + 5600);
            Add(f, at, 1400, n => Aim(host, f, 0, 7, 30), at + 5600);
            for (int k = 0; k < 3; k++)
                Add(f, at + 5800 + 200 * k, 0, n => { Aim(host, f, 2, 1, 0); Aim(host, f, 3, 2, 20); });
            Add(f, at + 6400, 0, n =>
            {
                double a = AimAngle(host);
                Marble.Fire(host, f.Time, 1, a, 8, 45);
                for (int i = 0; i < 8; i++) Marble.Fire(host, f.Time, 11, a, 1, 0);
            });
            Add(f, at + 6600, 0, n =>
            {
                SpecPenCells.Condition(host, ConditionEffectIndex.Invincible, true);
                double a = Random.NextDouble() * Math.PI * 2;
                f.DashX = f.Cx + Math.Cos(a) * 12; f.DashY = f.Cy + Math.Sin(a) * 12;
                f.DashUntil = f.Ms + 3000;
            });
        }

        private static void AxePhase(Entity host, Fight f)
        {
            for (int i = -3; i <= 3; i++)
                for (int j = -3; j <= 3; j++)
                    if (Lattice(i, j)) f.Helpers.Add(Marble.Spawn(host, Tree, f.Cx + 3 * i, f.Cy + 3 * j));
            foreach (var c in new[] { new[] { -12, -12 }, new[] { 12, -12 }, new[] { -12, 12 }, new[] { 12, 12 } })
            {
                Throw(host, Axe, f.Cx + c[0], f.Cy + c[1], f.Cx, f.Cy, 400);
                double x = f.Cx + c[0], y = f.Cy + c[1];
                Add(f, 400, 0, n => f.Helpers.Add(Shooter(host, Axe, x, y)));
            }
            Add(f, 2010, 1000, n => { if (f.Ms >= f.HoldUntil) Aim(host, f, 6, 5, 30); });
            Cut(host, f, 15230);
        }

        internal static bool Lattice(int i, int j)
        {
            return Math.Abs(i) <= 3 && Math.Abs(j) <= 3 && (i + j) % 2 == 0 && !(i == 0 && j == 0);
        }

        private static void Cut(Entity host, Fight f, int at)
        {
            Entity tree = null;
            Add(f, at, 0, n =>
            {
                tree = f.Helpers.Where(h => h.Owner != null && h.ObjectDesc?.ObjectId == Tree).OrderBy(h => h.Dist(host)).FirstOrDefault();
                if (tree == null) return;
                f.DashX = tree.X; f.DashY = tree.Y;
                f.DashUntil = f.Ms + 1200;
                f.HoldUntil = f.Ms + 1200 + 2000;
            });
            Add(f, at + 1200, 0, n =>
            {
                if (tree == null || tree.Owner == null) return;
                double a = tree.Dist(host) < 0.5 ? AimAngle(host) : Math.Atan2(tree.Y - host.Y, tree.X - host.X) * 180 / Math.PI;
                Marble.Fire(host, f.Time, 6, a, 1, 0);
                GretchTree.Cut(tree, a);
            });
        }

        private static void ShovelPhase(Entity host, Fight f)
        {
            foreach (double dx in new[] { -8.5, 0, 8.5 })
            {
                double x = f.Cx + dx, y = f.Cy - 11;
                Throw(host, Digger, x, y, f.Cx, f.Cy, 400);
                Add(f, 400, 0, n => f.Helpers.Add(Shooter(host, Digger, x, y)));
                Add(f, 2430, 0, n => f.Helpers.Add(Shooter(host, Spawner, x, y)));
            }
            Add(f, 1020, 0, n => Marble.Flash(host, 1f, 1, 0xFF00FF));
            Add(f, 1980, 0, n => Marble.Flash(host, 1f, 1, 0xFF0000));
            Add(f, 3210, 1000, n => Aim(host, f, 5, 7, 15));
        }

        private static void Illusion(Entity host, Fight f)
        {
            if (f.Said) return;
            foreach (var o in host.Owner.StaticObjects.Values)
                if (o is Decoy && o.Dist(host) <= 15)
                {
                    f.Said = true;
                    Add(f, f.Ms + 1400, 0, n => Marble.Say(host, Illusions));
                    return;
                }
        }

        private static void Die(Entity host, Fight f)
        {
            f.Mode = Mode.Dying;
            f.Ms = 0;
            f.Clocks.Clear();
            ClearHelpers(f);
            SpecPenCells.Condition(host, ConditionEffectIndex.Invulnerable, false);
            SpecPenCells.Condition(host, ConditionEffectIndex.Invincible, true);
            Marble.Say(host, Dying1);
            Add(f, 2000, 0, n => { var e = host as Enemy; if (e != null) { e.HP = 1; e.UpdateCount++; } });
            Add(f, 3200, 0, n => Marble.Say(host, Dying2));
            Add(f, 5400, 0, n =>
            {
                var e = host as Enemy;
                if (e != null) e.Death(f.Time); else host.Owner?.LeaveWorld(host);
            });
        }

        private static void ClearHelpers(Fight f)
        {
            foreach (var h in f.Helpers)
            {
                if (h.Owner == null) continue;
                h.Owner.SeenEverywhere.Remove(h);
                h.Owner.LeaveWorld(h);
            }
            f.Helpers.Clear();
        }

        private static void Walk(Entity host, Fight f, int dt)
        {
            if (f.Mode != Mode.Fight) return;
            if (f.Ms < f.DashUntil) { Marble.MoveTo(host, f.DashX, f.DashY, 5, dt); return; }
            if (f.Ms < f.HoldUntil) return;
            var p = host.GetNearestEntity(Range, null);
            if (p != null && p.Dist(host) > 6) Marble.MoveTo(host, p.X, p.Y, 2.0, dt);
        }

        private static double AimAngle(Entity host)
        {
            var p = host.GetNearestEntity(Range, null);
            return p == null ? Random.NextDouble() * 360 : Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
        }

        private static void Aim(Entity host, Fight f, int id, int count, double gap)
        {
            double a = AimAngle(host);
            Marble.Fire(host, f.Time, id, a - gap * (count - 1) / 2, count, gap);
        }

        private static void Throw(Entity host, string kind, double fromX, double fromY, double toX, double toY, int ms)
        {
            ushort type;
            if (host.Owner == null || !host.Manager.GameData.IdToObjectType.TryGetValue(kind, out type)) return;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall, TargetId = host.Id, PosA = new Position { X = (float) toX, Y = (float) toY },
                PosB = new Position { X = (float) fromX, Y = (float) fromY }, Color = new ARGB(type), Duration = ms / 1000f
            }, null);
        }

        private static Entity Shooter(Entity host, string kind, double x, double y)
        {
            var e = Marble.Spawn(host, kind, x, y);
            if (host.Owner != null && !host.Owner.SeenEverywhere.Contains(e)) host.Owner.SeenEverywhere.Add(e);
            return e;
        }

    }

    internal sealed class GretchFlower : Behavior
    {
        private static readonly ConditionalWeakTable<Entity, int[]> armed = new ConditionalWeakTable<Entity, int[]>();

        internal static void Arm(Entity e) { armed.GetValue(e, k => new int[1])[0] = 1; }

        internal static bool Armed(Entity e)
        {
            int[] a;
            return armed.TryGetValue(e, out a) && a[0] > 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int[] a;
            if (host.Owner == null || !armed.TryGetValue(host, out a) || a[0] == 0) return;
            if (a[0] == 1)
            {
                Interregnum.Effect(host, EffectType.CircleTelegraph, 2.4f, 1.5f);
                a[0] = 2;
                state = 0;
                return;
            }
            int ms = (state as int?) ?? 0;
            int now = ms + time.thisTickTimes;
            int size = Math.Min(100, 60 + 10 * (now / 200));
            if (host.Size != size) { host.Size = size; host.UpdateCount++; }
            if (ms < 2400 && now >= 2400)
            {
                Interregnum.Aoe(host, new Position { X = host.X, Y = host.Y }, 2.5f, 100, ConditionEffectIndex.Sick, 3000, 0xFFFFFF, true);
                a[0] = 0;
                host.Size = 0;
                host.UpdateCount++;
            }
            state = now;
        }
    }

    internal sealed class GretchTree : Behavior
    {
        private sealed class TreeState { public int Ms; public double CutAt = double.NaN; public int Since = -1; }
        private static readonly ConditionalWeakTable<Entity, TreeState> trees = new ConditionalWeakTable<Entity, TreeState>();

        internal static void Cut(Entity tree, double angle)
        {
            var s = trees.GetValue(tree, k => new TreeState());
            s.CutAt = angle;
            s.Since = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            var s = trees.GetValue(host, k => new TreeState());
            s.Ms += time.thisTickTimes;
            int size = Math.Min(100, 60 + 20 * (s.Ms / 200));
            if (host.Size != size && s.Since < 0) { host.Size = size; host.UpdateCount++; }
            if (s.Since < 0) return;
            int before = s.Since;
            s.Since += time.thisTickTimes;
            for (int k = 0; k < 4; k++)
            {
                int at = 860 + 200 * k;
                if (before >= at || s.Since < at) continue;
                for (int id = 0; id < 6; id++)
                    for (int i = 0; i < 2; i++)
                        Marble.Fire(host, time, id, s.CutAt + Random.NextDouble() * 70 - 35, 1, 0);
                if (k == 3)
                {
                    host.Owner.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.NovaNoAoe, TargetId = host.Id, PosA = new Position { X = 1, Y = 0 }, Color = new ARGB(0x744700)
                    }, null);
                    host.Owner.SeenEverywhere.Remove(host);
                    host.Owner.LeaveWorld(host);
                    return;
                }
            }
        }
    }

    internal sealed class GretchDirtbombSpawner : Behavior
    {
        private sealed class Walker { public int Ms; public float Sx, Sy; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Walker { Sx = host.X, Sy = host.Y, Ms = -1 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = state as Walker;
            if (w == null || host.Owner == null) return;
            int before = w.Ms;
            w.Ms += time.thisTickTimes;
            if (before < 0 || before / 600 != w.Ms / 600)
                foreach (double dx in new[] { -2.5, 0, 2.5 })
                    Marble.Spawn(host, GretchFight.Telegraph, host.X + dx, host.Y + 1);
            if (host.Y - w.Sy >= 22) { host.Move(w.Sx, w.Sy); host.UpdateCount++; w.Ms = -1; return; }
            Marble.MoveTo(host, host.X, w.Sy + 30, 3.3, time.thisTickTimes);
        }
    }

    internal sealed class SouthHazard : Behavior
    {
        private readonly int aoeMs, goneMs, damage, effectMs;
        private readonly float radius;
        private readonly ConditionEffectIndex effect;

        public SouthHazard(int aoeMs, int goneMs, float radius, int damage, ConditionEffectIndex effect, int effectMs)
        {
            this.aoeMs = aoeMs; this.goneMs = goneMs; this.radius = radius; this.damage = damage; this.effect = effect; this.effectMs = effectMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = 0; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            int ms = (int) state, now = ms + time.thisTickTimes;
            if (ms < aoeMs && now >= aoeMs)
                Interregnum.Aoe(host, new Position { X = host.X, Y = host.Y }, radius, damage, effect, effectMs, 0xFFFFFF, false);
            state = now;
            if (now >= goneMs) host.Owner.LeaveWorld(host);
        }
    }

    internal sealed class BlightedRootLines : Behavior
    {
        public const string Roots = "SpecPen Blighted Roots";
        private sealed class Lines { public int Ms; public double[] Angles = new double[0]; public int Laid = 6; public float X, Y; }
        private readonly double sight;
        private readonly int periodMs;

        public BlightedRootLines(double sight, int periodMs) { this.sight = sight; this.periodMs = periodMs; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new Lines { Ms = periodMs - 1000 }; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var l = state as Lines;
            if (l == null || host.Owner == null) return;
            if (host.GetNearestEntity(sight, null) == null) return;
            l.Ms += time.thisTickTimes;
            if (l.Ms >= periodMs)
            {
                l.Ms = 0;
                l.X = host.X; l.Y = host.Y;
                l.Angles = host.Owner.Players.Values.Where(p => p.Dist(host) <= sight).OrderBy(p => p.Dist(host)).Take(2)
                    .Select(p => Math.Atan2(p.Y - host.Y, p.X - host.X)).ToArray();
                l.Laid = 0;
            }
            while (l.Laid < 6 && l.Ms >= 200 * l.Laid)
            {
                double d = 3 + 1.5 * l.Laid;
                foreach (double a in l.Angles)
                    Marble.Spawn(host, Roots, l.X + Math.Cos(a) * d, l.Y + Math.Sin(a) * d);
                l.Laid++;
            }
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
