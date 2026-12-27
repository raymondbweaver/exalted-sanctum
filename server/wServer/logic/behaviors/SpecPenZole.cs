using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal sealed class ZoleFight : Behavior
    {
        public enum Stage { Depression, Acceptance, Bargaining, Denial, Anger }
        private enum Mode { Asleep, Intro, Fight, Dying }
        private enum Feet { Still, Home, Pace, Follow }

        public const int StageMs = 33060, ExaltTick = 203;
        private const double WakeRange = 27;
        private const double Range = 30;
        private const int ChangeMs = 3000, Live = 2600, Vulnerable = 3460;
        private const double HomeSpeed = 10;
        private const double CapShare = 0.5;
        private const int CapEndMs = 7600;
        private const float ArriveDy = 2;

        public const string M1 = "SpecPen Zole Minion 1", M2 = "SpecPen Zole Minion 2", M3 = "SpecPen Zole Minion 3", M4 = "SpecPen Zole Minion 4",
            M5 = "SpecPen Zole Minion 5", M6 = "SpecPen Zole Minion 6", M7 = "SpecPen Zole Minion 7", M8 = "SpecPen Zole Minion 8",
            Charge = "SpecPen Zole Minion 6 Charge", Crosshair = "SpecPen Zole Helper 2", HelperLeft = "SpecPen Zole Helper 3 Left",
            HelperRight = "SpecPen Zole Helper 3 Right", Counter = "SpecPen Zole Bargaining Counter", Spike = "SpecPen Bone Spike Attack";

        private static readonly string[] Taunts =
        {
            "My soldiers will carve a depression in your skull!", "The only thing I'll accept is your defeat!",
            "I'll have you bargain for your life!", "Soldiers, deny their ground!", "Your insubordination angers me!"
        };

        private static readonly double[][] Corners = { new[] { 11.0, 11, 180 }, new[] { -11.0, 11, 270 }, new[] { -11.0, -11, 0 }, new[] { 11.0, -11, 90 } };

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, object> woken =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Entity, object>();

        internal static void Wake(Entity host)
        {
            if (host != null) woken.GetValue(host, k => new object());
        }

        private sealed class Guard
        {
            public Entity E;
            public string Kind;
            public double Ox, Oy;
            public int Next;
            public bool Charging;
        }

        private sealed class Fight
        {
            public Mode Mode = Mode.Asleep;
            public Stage Stage;
            public int Ms;
            public int Gen;
            public float Cx, Cy;
            public RealmTime Time;
            public readonly List<Every> Clocks = new List<Every>();
            public readonly List<Guard> Guards = new List<Guard>();
            public readonly List<Entity> Others = new List<Entity>();
            public readonly List<Entity> Charges = new List<Entity>();
            public readonly List<Entity> Counters = new List<Entity>();
            public Feet Feet = Feet.Still;
            public double Speed;
            public bool Paced;
            public double PaceDir = 1;
            public int DashUntil = int.MinValue;
            public double DashX, DashY, DashSpeed;
            public int HoldUntil = int.MinValue;
            public int QuietUntil = int.MinValue;
            public int AimUntil = int.MinValue;
            public Entity Aim;
            public Entity Left, Right;
            public bool Striking;
            public int StageHp = -1;
            public bool Capped;
            public readonly List<Stage> Bag = new List<Stage>();
            public int Drawn;
            public readonly List<Stage> Forced = new List<Stage>();
        }

        private static Stage Draw(Fight f)
        {
            if (f.Forced.Count > 0)
            {
                var first = f.Forced[0];
                f.Forced.RemoveAt(0);
                f.Bag.Remove(first);
                return first;
            }
            if (f.Bag.Count == 0) f.Bag.AddRange((Stage[]) Enum.GetValues(typeof(Stage)));
            var s = f.Bag[Random.Next(f.Bag.Count)];
            f.Bag.Remove(s);
            return s;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            Marble.On(host, ConditionEffectIndex.Invulnerable, true);
            var e = host as Enemy;
            if (e != null && e.AltTextureIndex != 1) { e.AltTextureIndex = 1; host.UpdateCount++; }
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
                bool cells = host.Owner is ISpecPenCells;
                if ((cells || host.GetNearestEntity(WakeRange, null) == null) && !woken.TryGetValue(host, out woke)) return;
                var c = e.SpawnPoint;
                f.Cx = c.X; f.Cy = c.Y;
                Intro(host, f);
            }
            f.Ms += dt;
            if (f.Mode == Mode.Fight && e.HP <= 1) Die(host, f);
            else if (f.Mode == Mode.Fight) Cap(host, f, e);
            Walk(host, f, dt);
            MoveGuards(f, dt);
            Run(f);
        }

        private static void Add(Fight f, int first, int period, Action<int> act, int last = int.MaxValue)
        {
            f.Clocks.Add(new Every(first, period, act, last));
        }

        private static void Run(Fight f)
        {
            int gen = f.Gen;
            foreach (var c in f.Clocks.ToArray())
            {
                while (c.Next <= f.Ms && c.Next <= c.Last)
                {
                    c.Act(c.N++);
                    if (f.Gen != gen) return;
                    if (c.Period <= 0) { c.Next = int.MaxValue; break; }
                    c.Next += c.Period;
                }
            }
            f.Clocks.RemoveAll(c => c.Next == int.MaxValue || c.Next > c.Last);
        }

        private static void Intro(Entity host, Fight f)
        {
            f.Mode = Mode.Intro;
            f.Ms = 0;
            if (host.Owner != null && !host.Owner.SeenEverywhere.Contains(host)) host.Owner.SeenEverywhere.Add(host);
            Marble.Say(host, "Grr...aaAAAHHH! What's going on out there? I'm not sensing enough grief!");
            Add(f, 7150, 0, n => Marble.Say(host, "Ah, it seems that the new prisoners are causing quite a ruckus."));
            Add(f, 10200, 0, n => Marble.Say(host, "How pitifully futile. I will put a stop this little riot of yours at once."));
            Add(f, 13300, 0, n =>
            {
                Marble.Say(host, "After all, somebody has to keep the grief!");
                Marble.Flash(host, 3, 1, 0xFF0000);
                var e = host as Enemy;
                if (e != null) { e.AltTextureIndex = 0; host.UpdateCount++; }
            });
            Add(f, 20430 - ChangeMs, 0, n => { Gather(host, f); Begin(host, f, Draw(f)); });
        }

        private static void Gather(Entity host, Fight f)
        {
            if (host.Owner == null) return;
            foreach (var p in host.Owner.Players.Values.ToList()) p.ServerTeleport(f.Cx, f.Cy + ArriveDy);
        }

        private static void Begin(Entity host, Fight f, Stage s)
        {
            f.Gen++;
            f.Drawn++;
            f.Clocks.Clear();
            f.Mode = Mode.Fight;
            f.Stage = s;
            f.Ms = -ChangeMs;
            f.Feet = Feet.Home;
            f.DashUntil = f.HoldUntil = f.QuietUntil = f.AimUntil = int.MinValue;
            f.Paced = false; f.Striking = false; f.Capped = false; f.StageHp = -1;
            f.Aim = null; f.Left = f.Right = null;
            Marble.On(host, ConditionEffectIndex.ArmorBroken, false);
            Marble.Flash(host, 3, 1, 0xFFFFFF);
            var old = f.Guards.Select(g => g.E).Concat(f.Others).ToList();
            f.Guards.Clear(); f.Others.Clear(); f.Charges.Clear(); f.Counters.Clear();
            Marble.On(host, ConditionEffectIndex.SlowedImmune, true);
            Add(f, -600, 0, n => Marble.On(host, ConditionEffectIndex.SlowedImmune, false));
            Add(f, -2800, 0, n => Marble.On(host, ConditionEffectIndex.Invulnerable, true));
            Add(f, -2000, 0, n => { foreach (var o in old) Leave(o); });
            var spots = Spots(s);
            Add(f, 0, 0, n =>
            {
                Marble.Say(host, Taunts[(int) s]);
                foreach (var p in spots) ThrowBone(host, f.Cx, f.Cy, f.Cx + p.Item2, f.Cy + p.Item3, 600);
            });
            Add(f, 600, 0, n =>
            {
                var born = spots.Select(p => Put(host, f, p.Item1, p.Item2, p.Item3)).ToList();
                Grow(f, born);
            });
            Add(f, Vulnerable, 0, n =>
            {
                Marble.On(host, ConditionEffectIndex.Invulnerable, false);
                var e = host as Enemy;
                f.StageHp = e != null ? e.HP : -1;
            });
            Add(f, StageMs - ChangeMs, 0, n => Begin(host, f, Draw(f)));
            switch (s)
            {
                case Stage.Depression: Depression(host, f); break;
                case Stage.Acceptance: Acceptance(host, f); break;
                case Stage.Bargaining: Bargaining(host, f); break;
                case Stage.Denial: Denial(host, f); break;
                case Stage.Anger: Anger(host, f); break;
            }
        }

        private static void Cap(Entity host, Fight f, Enemy e)
        {
            if (f.Capped || f.StageHp < 0 || f.StageHp - e.HP < e.MaxHP * CapShare) return;
            f.Capped = true;
            Marble.On(host, ConditionEffectIndex.Invulnerable, true);
            if (f.Ms + CapEndMs < StageMs - ChangeMs) Add(f, f.Ms + CapEndMs, 0, n => Begin(host, f, Draw(f)));
        }

        internal static string Info(Entity host)
        {
            var f = host != null && host.StateStorage != null ? Find(host) : null;
            return f == null || f.Mode == Mode.Asleep || f.Mode == Mode.Intro ? "" : f.Stage + " #" + f.Drawn + (f.Capped ? " capped" : "");
        }

        private static Fight Find(Entity host)
        {
            foreach (var v in host.StateStorage.Values) { var f = v as Fight; if (f != null) return f; }
            return null;
        }

        private static List<Tuple<string, double, double>> Spots(Stage s)
        {
            var l = new List<Tuple<string, double, double>>();
            Action<string, double, double> add = (k, x, y) => l.Add(Tuple.Create(k, x, y));
            switch (s)
            {
                case Stage.Depression:
                    foreach (var c in Corners) add(M4, c[0], c[1]);
                    foreach (int x in new[] { -11, 11 }) foreach (int y in new[] { -9, -7, 7, 9 }) add(M5, x, y);
                    for (int x = -9; x <= 9; x += 3) add(M6, x, -6);
                    break;
                case Stage.Acceptance:
                    foreach (var c in Corners) add(M4, c[0], c[1]);
                    for (int y = -9; y <= 9; y += 3) add(M7, -11, y);
                    for (double y = -10.5; y <= 10.5; y += 3) add(M8, 11, y);
                    break;
                case Stage.Bargaining:
                    foreach (int y in new[] { -11, 11 }) foreach (int x in new[] { -5, 0, 5 }) add(M3, x, y);
                    break;
                case Stage.Denial:
                    foreach (int x in new[] { -8, 8 }) foreach (int y in new[] { -8, 8 }) add(M1, x, y);
                    break;
                case Stage.Anger:
                    for (int i = 0; i < 8; i++) add(M2, 2.5 * Math.Cos(i * Math.PI / 4), 2.5 * Math.Sin(i * Math.PI / 4));
                    break;
            }
            return l;
        }

        private static void Depression(Entity host, Fight f)
        {
            Add(f, Vulnerable, 0, n => f.Feet = Feet.Pace);
            Add(f, 1600, 0, n => { CornerShots(f, 0); SideShots(f, 0); });
            Add(f, Live, ExaltTick, n => { CornerShots(f, 1); SideShots(f, 1); });
            Add(f, Live, 2 * ExaltTick, n => { foreach (var g in Of(f, M6)) Marble.FireFrom(g.E, f.Time, 0, g.E.X, g.E.Y, 90, 1, 0); });
            Add(f, 9900, 3050, n =>
            {
                var p = host.GetNearestEntity(Range, null);
                double px = p != null ? p.X : f.Cx;
                var pick = Of(f, M6).Where(g => !g.Charging).OrderBy(g => Math.Abs(g.E.X - px)).FirstOrDefault();
                if (pick == null) return;
                pick.Charging = true;
                Marble.FireFrom(pick.E, f.Time, 1, pick.E.X, pick.E.Y, 90, 1, 0);
                Add(f, f.Ms + 600, 0, k => ChargeOut(host, f, pick));
            });
        }

        private static void CornerShots(Fight f, int id)
        {
            foreach (var g in Of(f, M4))
            {
                double sx = Math.Sign(g.Ox), sy = Math.Sign(g.Oy);
                double start = Corners.First(c => Math.Abs(c[0] - g.Ox) < 0.01 && Math.Abs(c[1] - g.Oy) < 0.01)[2];
                for (int k = -1; k <= 1; k++)
                    Marble.FireFrom(g.E, f.Time, id, g.E.X + sx * 0.71 * k, g.E.Y + sy * 0.71 * k, start, 2, 90);
            }
        }

        private static void SideShots(Fight f, int id)
        {
            foreach (var g in Of(f, M5))
                for (int k = -1; k <= 1; k++) Marble.FireFrom(g.E, f.Time, id, g.E.X, g.E.Y + k, 0, 2, 180);
        }

        private static void ChargeOut(Entity host, Fight f, Guard pick)
        {
            f.Guards.Remove(pick);
            Leave(pick.E);
            var c = Shooter(host, Charge, f.Cx + pick.Ox, f.Cy + pick.Oy);
            f.Others.Add(c);
            f.Charges.Add(c);
            int born = f.Ms;
            Add(f, born, 2 * ExaltTick, k =>
            {
                if (c.Owner == null) return;
                Marble.FireFrom(c, f.Time, 0, c.X, c.Y, 90, 1, 0);
                Marble.FireFrom(c, f.Time, 0, c.X, c.Y, 0, 2, 180);
            }, born + 4300 - 1);
            Add(f, born + 4300, 0, k => { f.Charges.Remove(c); Leave(c); });
            Add(f, born + 5700, 0, k => Grow(f, new List<Guard> { Put(host, f, M6, pick.Ox, pick.Oy) }));
        }

        private static void Acceptance(Entity host, Fight f)
        {
            Add(f, Vulnerable, 0, n => { f.Feet = Feet.Follow; f.Speed = 2; });
            Add(f, 1600, 0, n => CornerShots(f, 0));
            Add(f, Live, ExaltTick, n => CornerShots(f, 1));
            Add(f, Live, 2 * ExaltTick, n =>
            {
                foreach (var g in f.Guards.Where(g => g.Kind == M7 || g.Kind == M8))
                    for (int k = -1; k <= 1; k++) Marble.FireFrom(g.E, f.Time, 2, g.E.X, g.E.Y + k, g.Kind == M7 ? 180 : 0, 1, 0);
            });
            Add(f, Live, ExaltTick, n =>
            {
                foreach (var g in f.Guards.Where(g => g.Kind == M7 || g.Kind == M8))
                {
                    if (g.Next == 0) g.Next = Live + Random.Next(0, 3500);
                    if (f.Ms < g.Next) continue;
                    g.Next = f.Ms + 2500 + Random.Next(0, 2001);
                    var guard = g;
                    double across = g.Kind == M7 ? 0 : 180;
                    Marble.FireFrom(g.E, f.Time, 0, g.E.X, g.E.Y, across, 1, 0);
                    Add(f, f.Ms + ExaltTick, ExaltTick, k => { if (guard.E.Owner != null) Marble.FireFrom(guard.E, f.Time, 1, guard.E.X, guard.E.Y, across, 1, 0); },
                        f.Ms + 2 * ExaltTick);
                }
            });
            Add(f, 5100, 814, n => { foreach (int id in new[] { 6, 7, 8 }) Marble.Aimed(host, f.Time, id, 1, 0); });
            Add(f, 5100, 3040, n =>
            {
                foreach (int id in new[] { 12, 13, 14 }) Marble.Aimed(host, f.Time, id, 3, 20);
                Dash(host, f, 10.6);
            });
            Add(f, Live, ExaltTick, n => Interregnum.Aoe(host, new Position { X = host.X, Y = host.Y }, 1.5f, 50, ConditionEffectIndex.Quiet, 1000,
                0xFF0000, false));
            Add(f, Live, 3000, n => Marble.Flash(host, 3.2f, 1, 0xFF0000));
            Add(f, Live + 1500, 3000, n => Marble.Flash(host, 0.2f, 3, 0xFFFFFF));
            foreach (var at in new[] { 5700, 19500 }) Add(f, at, 0, n => Sweep(host, f, true));
            foreach (var at in new[] { 13200, 29200 }) Add(f, at, 0, n => Sweep(host, f, false));
        }

        private static void Sweep(Entity host, Fight f, bool east)
        {
            double from = east ? 9.85 : -9.6, to = east ? -11.9 : 11.2;
            var rows = new List<double>();
            for (double y = east ? -10.5 : -9; y <= (east ? 10.5 : 9) + 0.01; y += 3) rows.Add(y);
            for (int c = 0; c < 12; c++)
            {
                double x = from + (to - from) * c / 11;
                Add(f, f.Ms + 610 * c, 0, n =>
                {
                    foreach (var y in rows.Skip(east ? 2 : 0)) Marble.Spawn(host, Spike, f.Cx + x, f.Cy + y);
                });
                if (east)
                    Add(f, f.Ms + 610 * c + ExaltTick, 0, n => { foreach (var y in rows.Take(2)) Marble.Spawn(host, Spike, f.Cx + x, f.Cy + y); });
            }
        }

        private static void Bargaining(Entity host, Fight f)
        {
            Add(f, Vulnerable, 0, n => { f.Feet = Feet.Follow; f.Speed = 3; });
            Add(f, 1000, 0, n =>
            {
                f.Left = Marble.Spawn(host, HelperLeft, f.Cx - 6.5, f.Cy);
                f.Right = Marble.Spawn(host, HelperRight, f.Cx + 6.5, f.Cy);
                f.Others.Add(f.Left); f.Others.Add(f.Right);
            });
            Add(f, Live, ExaltTick, n => { foreach (var g in Of(f, M3)) Marble.FireFrom(g.E, f.Time, 3, g.E.X, g.E.Y, g.Oy < 0 ? 90 : 270, 1, 0); });
            Add(f, Live, 1420, n =>
            {
                int at = f.Ms;
                for (int id = 0; id < 3; id++)
                {
                    int shot = id;
                    Add(f, at + id * ExaltTick, 0, k =>
                    {
                        foreach (var g in Of(f, M3)) Marble.FireFrom(g.E, f.Time, shot, g.E.X, g.E.Y, g.Oy < 0 ? 90 : 270, 1, 0);
                    });
                }
            });
            Add(f, Vulnerable, 2840, n => Marble.Fire(host, f.Time, 9, 0, 10, 36));
            Add(f, Vulnerable + 1420, 2840, n => Marble.Fire(host, f.Time, 10, 0, 10, 36));
            Add(f, Vulnerable, 2430, n =>
            {
                foreach (int id in new[] { 6, 7, 8 }) Marble.Aimed(host, f.Time, id, 1, 0);
                Add(f, f.Ms + 1200, 0, k => { foreach (int id in new[] { 6, 7, 8 }) Marble.Aimed(host, f.Time, id, 2, 25); });
            });
            Add(f, Vulnerable, 1830, n => DropCounter(host, f));
        }

        private static void DropCounter(Entity host, Fight f)
        {
            var c = Marble.Spawn(host, Counter, host.X, host.Y + 0.6);
            f.Others.Add(c);
            f.Counters.Add(c);
            if (f.Striking) return;
            int left = f.Counters.Count(k => k.X < f.Cx), right = f.Counters.Count - left;
            if (left < 3 && right < 3) return;
            Strike(f, right >= 3 ? f.Right : f.Left, right >= 3 ? 1 : -1);
        }

        private static void Strike(Fight f, Entity helper, int sign)
        {
            if (helper == null || helper.Owner == null) return;
            f.Striking = true;
            var gone = f.Counters.ToList();
            f.Counters.Clear();
            foreach (var c in gone) Marble.Flash(c, 0.4f, 5, 0xFF0000);
            Marble.Flash(helper, 1.0f, 2, 0xFF0000);
            Add(f, f.Ms + ExaltTick, ExaltTick, n =>
            {
                int size = Math.Max(0, 75 - 8 * (n + 1));
                foreach (var c in gone) SetSize(c, size);
                if (size == 0) foreach (var c in gone) { f.Others.Remove(c); Leave(c); }
            }, f.Ms + 10 * ExaltTick);
            int at = f.Ms;
            Add(f, at, 810, n => HalfShots(f, helper, sign, 1), at + 2 * 810);
            Add(f, at + 2100, ExaltTick, n => HalfShots(f, helper, sign, 2), at + StrikeMs + ExaltTick - 1);
            var marks = MarkHalf(f, helper, sign);
            Add(f, at + StrikeMs, 0, n =>
            {
                f.Striking = false;
                foreach (var m in marks) { f.Others.Remove(m); Leave(m); }
            });
        }

        private const int StrikeMs = 5120;

        private static List<Entity> MarkHalf(Fight f, Entity helper, int sign)
        {
            var marks = new List<Entity>();
            var w = helper.Owner;
            for (int k = 1; k <= 12; k++)
                for (int row = -12; row <= 12; row++)
                {
                    int x = (int) Math.Floor(f.Cx + sign * k), y = (int) Math.Floor(f.Cy + row);
                    if (x < 0 || y < 0 || x >= w.Map.Width || y >= w.Map.Height) continue;
                    var tile = w.Map[x, y];
                    TileDesc ground;
                    ObjectDesc on;
                    if (tile.TileId == 0xff || !w.Manager.GameData.Tiles.TryGetValue(tile.TileId, out ground) || ground.NoWalk) continue;
                    if (w.Manager.GameData.ObjectDescs.TryGetValue(tile.ObjType, out on) && on.FullOccupy) continue;
                    marks.Add(Marble.Spawn(helper, "SpecPen Tile Overlay Indicator", x + 0.5, y + 0.5));
                }
            f.Others.AddRange(marks);
            return marks;
        }

        private static void HalfShots(Fight f, Entity helper, int sign, int id)
        {
            if (helper.Owner == null) return;
            for (int k = 1; k <= 12; k++)
            {
                double x = f.Cx + sign * k;
                Marble.FireFrom(helper, f.Time, id, x, f.Cy - 12, 90, 1, 0);
                Marble.FireFrom(helper, f.Time, id, x, f.Cy + 12, 270, 1, 0);
            }
        }

        private const double DenialDegPerSec = -360 / 10.15, AngerDegPerSec = -28.6;

        private static void Denial(Entity host, Fight f)
        {
            Add(f, Vulnerable, 0, n => { f.Feet = Feet.Follow; f.Speed = 3.9; });
            Add(f, Live, ExaltTick, n =>
            {
                foreach (var g in Of(f, M1))
                {
                    double r = Math.Atan2(g.E.Y - f.Cy, g.E.X - f.Cx) * 180 / Math.PI;
                    Marble.FireFrom(g.E, f.Time, 0, g.E.X, g.E.Y, r + 100, 2, 160);
                    Marble.FireFrom(g.E, f.Time, 0, g.E.X, g.E.Y, r + 300, 3, 60);
                }
            });
            Add(f, Live, 2030, n => { foreach (var g in Of(f, M1)) Marble.Aimed(g.E, f.Time, 1, n % 2 == 0 ? 4 : 3, n % 2 == 0 ? 30 : 40); });
            Add(f, Vulnerable, 3050, n => Marble.Aimed(host, f.Time, 0, 5, 35));
            Add(f, Vulnerable, 812, n => { foreach (int id in new[] { 6, 7, 8 }) Marble.Aimed(host, f.Time, id, 1, 0); });
        }

        private static void Anger(Entity host, Fight f)
        {
            Add(f, 2000, 0, n => { f.Feet = Feet.Follow; f.Speed = AngerWalk; });
            AngerRun(f, 2000, 3);
            AngerRun(f, 4200, 4);
            AngerRun(f, 6690, 3);
            Add(f, Live, 2030, n =>
            {
                RingShots(f, new[] { 3 }, 180);
                Add(f, f.Ms + 1200, 0, k => RingShots(f, new[] { 0, 1, 2 }, 0));
            });
            Add(f, Vulnerable, 1020, n => { if (f.Ms >= f.QuietUntil) Marble.Aimed(host, f.Time, 2, 6, 30); });
            Add(f, Vulnerable, 3050, n =>
            {
                if (f.Ms < f.QuietUntil) return;
                for (int k = 1; k <= 3; k++)
                {
                    int count = k;
                    Add(f, f.Ms + (k - 1) * ExaltTick, 0, m => Marble.Aimed(host, f.Time, 3, count, 30));
                }
            });
            Add(f, 7300, 10400, n =>
            {
                f.Speed = 4.0;
                Add(f, f.Ms + 2000, 0, k => f.Speed = AngerWalk);
                AimAndStorm(host, f);
            });
        }

        private const double AngerWalk = 2.5;

        private static void AngerRun(Fight f, int at, int ticks)
        {
            Add(f, at, 10400, n => f.Speed = 7.6);
            Add(f, at + ticks * ExaltTick, 10400, n => f.Speed = AngerWalk);
        }

        private static void RingShots(Fight f, int[] ids, double turn)
        {
            foreach (var g in Of(f, M2))
            {
                double r = Math.Atan2(g.E.Y - f.Cy, g.E.X - f.Cx) * 180 / Math.PI + turn;
                foreach (int id in ids) Marble.FireFrom(g.E, f.Time, id, g.E.X, g.E.Y, r, 1, 0);
            }
        }

        private static void AimAndStorm(Entity host, Fight f)
        {
            var p = host.GetNearestEntity(Range, null);
            if (p == null) return;
            Marble.Say(host, "AAAIIIIMMM...");
            int at = f.Ms;
            f.QuietUntil = at + 5000;
            f.AimUntil = at + 2000;
            var aim = f.Aim = Marble.Spawn(host, Crosshair, p.X, p.Y);
            f.Others.Add(aim);
            Add(f, at, ExaltTick, n => AtAim(host, f, aim, 4, 3, 25), at + 2000 - 1);
            Add(f, at, 1200, n => AtAim(host, f, aim, 2, 10, 36), at + 1200);
            Add(f, at + 2000, 0, n =>
            {
                Marble.Say(host, "BBBBBBBBONNNNEEEESTORRMMMMM!!!");
                f.HoldUntil = at + 5000;
                Marble.On(host, ConditionEffectIndex.ArmorBroken, true);
            });
            Add(f, at + 2000, ExaltTick, n => AtAim(host, f, aim, 5, 5, 10), at + 5000 - 1);
            Add(f, at + 5000, 0, n =>
            {
                Marble.On(host, ConditionEffectIndex.ArmorBroken, false);
                f.Others.Remove(aim);
                Leave(aim);
            });
        }

        private static void AtAim(Entity host, Fight f, Entity aim, int id, int count, double gap)
        {
            if (aim.Owner == null) return;
            double a = Math.Atan2(aim.Y - host.Y, aim.X - host.X) * 180 / Math.PI;
            Marble.Fire(host, f.Time, id, a - gap * (count - 1) / 2, count, gap);
        }

        private static void Die(Entity host, Fight f)
        {
            f.Gen++;
            f.Clocks.Clear();
            f.Mode = Mode.Dying;
            f.Ms = 0;
            f.Feet = Feet.Home;
            f.DashUntil = f.HoldUntil = f.AimUntil = int.MinValue;
            Marble.On(host, ConditionEffectIndex.Invulnerable, true);
            Marble.On(host, ConditionEffectIndex.ArmorBroken, false);
            foreach (var e in f.Guards.Select(g => g.E).Concat(f.Others).ToList()) Leave(e);
            f.Guards.Clear(); f.Others.Clear(); f.Charges.Clear(); f.Counters.Clear();
            Marble.Say(host, "ERKGH... well done... The Warden will be very happy with your performance here.");
            Add(f, 3280, 0, n => Marble.Say(host, "Unfortunately it seems that the grief has spread..."));
            Add(f, 5530, 0, n => Marble.Say(host, "TO ME!"));
            Add(f, 6150, 0, n => Marble.Say(host, "HERGKH!"));
            Add(f, 6780, 0, n =>
            {
                for (int i = 0; i < 12; i++)
                {
                    double a = Random.NextDouble() * 2 * Math.PI, d = Random.NextDouble() * 5;
                    ThrowBone(host, host.X + Math.Cos(a) * d, host.Y + Math.Sin(a) * d, host.X, host.Y, 1600);
                }
            });
            Add(f, 7390, 0, n =>
            {
                host.Owner?.SeenEverywhere.Remove(host);
                var e = host as Enemy;
                if (e != null) e.Death(f.Time);
            });
        }

        private static void Dash(Entity host, Fight f, double speed)
        {
            var p = host.GetNearestEntity(Range, null);
            if (p == null) return;
            f.DashX = p.X; f.DashY = p.Y; f.DashSpeed = speed;
            f.DashUntil = f.Ms + 3 * ExaltTick;
        }

        private static void Walk(Entity host, Fight f, int dt)
        {
            if (f.Aim != null && f.Ms < f.AimUntil)
            {
                var p = host.GetNearestEntity(Range, null);
                if (p != null && f.Aim.Owner != null) { f.Aim.Move(p.X, p.Y); f.Aim.UpdateCount++; }
            }
            if (f.Ms < f.HoldUntil) return;
            switch (f.Feet)
            {
                case Feet.Home:
                    Marble.MoveTo(host, f.Cx, f.Cy, HomeSpeed, dt);
                    return;
                case Feet.Pace:
                    if (!f.Paced) { f.Paced = Marble.MoveTo(host, f.Cx, f.Cy - 5.1, 3.0, dt); return; }
                    if (Marble.MoveTo(host, f.Cx + 10 * f.PaceDir, f.Cy - 5.1, 3.0, dt)) f.PaceDir = -f.PaceDir;
                    return;
                case Feet.Follow:
                    if (f.Ms < f.DashUntil) { Marble.MoveTo(host, f.DashX, f.DashY, f.DashSpeed, dt); return; }
                    var q = host.GetNearestEntity(Range, null);
                    if (q != null && q.Dist(host) > 1) Marble.MoveTo(host, q.X, q.Y, f.Speed, dt);
                    return;
            }
        }

        private static void MoveGuards(Fight f, int dt)
        {
            if (f.Mode != Mode.Fight || f.Ms < Live) return;
            foreach (var g in f.Guards)
            {
                if (g.E.Owner == null) continue;
                switch (g.Kind)
                {
                    case M7:
                    case M8:
                        g.E.Move((float) (g.E.X + (g.Kind == M7 ? 1 : -1) * 0.165 * dt / 1000), g.E.Y);
                        g.E.UpdateCount++;
                        break;
                    case M1:
                        Marble.Orbit(g.E, f.Cx, f.Cy, 8, DenialDegPerSec, 4.95, dt);
                        break;
                    case M2:
                        Marble.Orbit(g.E, f.Cx, f.Cy, 2.5, AngerDegPerSec, 2.5, dt);
                        break;
                }
            }
            foreach (var c in f.Charges) if (c.Owner != null) Marble.MoveTo(c, c.X, f.Cy + 10, 5, dt);
        }

        private static IEnumerable<Guard> Of(Fight f, string kind) { return f.Guards.Where(g => g.Kind == kind && g.E.Owner != null).ToList(); }

        private static Guard Put(Entity host, Fight f, string kind, double ox, double oy)
        {
            var g = new Guard { E = Shooter(host, kind, f.Cx + ox, f.Cy + oy), Kind = kind, Ox = ox, Oy = oy };
            f.Guards.Add(g);
            return g;
        }

        private static void Grow(Fight f, List<Guard> born)
        {
            int at = f.Ms;
            Add(f, at + ExaltTick, ExaltTick, n => { foreach (var g in born) SetSize(g.E, 60 + 20 * n); }, at + 3 * ExaltTick);
        }

        private static void SetSize(Entity e, int size)
        {
            if (e.Owner == null || e.Size == size) return;
            e.Size = size;
            e.UpdateCount++;
        }

        private static Entity Shooter(Entity host, string kind, double x, double y)
        {
            var e = Marble.Spawn(host, kind, x, y);
            if (host.Owner != null && !host.Owner.SeenEverywhere.Contains(e)) host.Owner.SeenEverywhere.Add(e);
            return e;
        }

        private static void Leave(Entity e)
        {
            if (e == null || e.Owner == null) return;
            e.Owner.SeenEverywhere.Remove(e);
            e.Owner.LeaveWorld(e);
        }

        private static void ThrowBone(Entity host, double fromX, double fromY, double toX, double toY, int ms)
        {
            ushort type;
            if (host.Owner == null || !host.Manager.GameData.IdToObjectType.TryGetValue("SpecPen Bone Shot", out type)) return;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall, TargetId = host.Id, PosA = new Position { X = (float) toX, Y = (float) toY },
                PosB = new Position { X = (float) fromX, Y = (float) fromY }, Color = new ARGB(type), Duration = ms / 1000f
            }, null);
        }
    }

    internal sealed class ZoleBoneSpike : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = -1; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            int ms = (int) state;
            if (ms < 0) { Interregnum.Effect(host, EffectType.CircleTelegraph, 1.0f, 0.5f); state = 0; return; }
            int now = ms + time.thisTickTimes;
            if (ms < 1000 && now >= 1000)
                Interregnum.Aoe(host, new Position { X = host.X, Y = host.Y }, 1f, 150, ConditionEffectIndex.Exposed, 3000, 0xFFFFFF, false);
            state = now;
            if (now >= 2400) host.Owner.LeaveWorld(host);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
