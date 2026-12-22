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

    internal sealed class ColossusRoom
    {
        public Entity Boss;
        public float Cx, Cy;
        public int Phase;
        public PillarMode Mode = PillarMode.Fixed;
        public int ModeChangedAt = -1;
        public int Clock;
        public bool Dead;
        public int Sealed;
        public Random Random => wServer.logic.Behavior.Random;
    }

    internal enum PillarMode { Fixed, Turning, Strong, Gold, Void }

    internal static class Marble
    {
        public const double Range = 30;
        public const string Colossus = "LH Marble Colossus", Defender = "LH Marble Defender", Statue = "LH Marble Defender S";
        public const string Pillar = "LH Colossus Pillar", LaserA = "LH Marble Colossus Laser A", LaserB = "LH Marble Colossus Laser B";
        public static readonly int[] Colours = { 0, 1, 2, 3, 4, 6, 7 };

        private static readonly ConditionalWeakTable<World, ColossusRoom> rooms = new ConditionalWeakTable<World, ColossusRoom>();
        private static readonly ConditionalWeakTable<Entity, object> orders = new ConditionalWeakTable<Entity, object>();

        public static ColossusRoom RoomOf(World w)
        {
            ColossusRoom r;
            return w != null && rooms.TryGetValue(w, out r) ? r : null;
        }

        public static void SetRoom(World w, ColossusRoom r)
        {
            rooms.Remove(w);
            rooms.Add(w, r);
        }

        public static void Seal(World w, int batch)
        {
            var halls = w as LostHalls;
            IEnumerable<int[]> tiles = halls != null && halls.Layout != null ? halls.Layout.BossSeal : null;
            HashSet<Entity> walls = halls != null ? halls.SealWalls : null;
            ushort noWalk = 0;
            if (tiles == null || walls == null || !w.Manager.GameData.IdToObjectType.ContainsKey("LH Main Wall")) return;
            bool floor = batch == 1 && w.Manager.GameData.IdToTileType.TryGetValue("LH Hall Tile NoWalk", out noWalk);
            foreach (int[] t in tiles)
            {
                if (t[0] < 0 || t[1] < 0 || t[0] >= w.Map.Width || t[1] >= w.Map.Height) continue;
                if (floor && t[3] == 1)
                {
                    var under = w.Map[t[0], t[1]].Clone();
                    under.TileId = noWalk;
                    w.Map[t[0], t[1]] = under;
                }
                if (t[2] != batch || w.Map[t[0], t[1]].ObjType != 0) continue;
                Entity wall = Entity.Resolve(w.Manager, "LH Main Wall");
                wall.Move(t[0] + .5f, t[1] + .5f);
                w.EnterWorld(wall);
                walls.Add(wall);
            }
        }

        public static T OrderOf<T>(Entity e) where T : class
        {
            object o;
            return orders.TryGetValue(e, out o) ? o as T : null;
        }

        public static Entity Spawn(Entity host, string name, double x, double y, object order = null)
        {
            Entity e = Entity.Resolve(host.Manager, name);
            if (order != null) orders.Add(e, order);
            e.Move((float) x, (float) y);
            host.Owner.EnterWorld(e);
            return e;
        }

        public static List<Entity> Near(Entity host, string id, double radius)
        {
            var list = new List<Entity>();
            if (host.Owner == null) return list;
            ushort type;
            if (!host.Manager.GameData.IdToObjectType.TryGetValue(id, out type)) return list;
            foreach (Entity e in host.Owner.StaticObjects.Values.Cast<Entity>().Concat(host.Owner.Enemies.Values))
                if (e.ObjectType == type && e.Dist(host) <= radius) list.Add(e);
            return list;
        }

        public static string StyleOf(int colour) { return colour == 0 ? "" : "SetAlt" + colour; }

        public static void Say(Entity host, string text) { ThessalFight.Say(host, text, 5); }

        public static void On(Entity host, ConditionEffectIndex effect, bool on) { ThessalFight.On(host, effect, on); }

        public static void Flash(Entity host, float period, float cycles, uint colour) { LibraryShots.Flash(host, period, cycles, colour); }

        public static void FireFrom(Entity host, RealmTime time, int id, double x, double y, double startDeg, int count, double gapDeg)
        {
            if (host.Owner == null) return;
            double centre = startDeg + gapDeg * (count - 1) / 2;
            ShootVolleys.Fire(host, time, new Position { X = (float) x, Y = (float) y }, centre * Math.PI / 180, id, count, gapDeg);
        }

        public static void Fire(Entity host, RealmTime time, int id, double startDeg, int count, double gapDeg)
        {
            FireFrom(host, time, id, host.X, host.Y, startDeg, count, gapDeg);
        }

        public static bool Aimed(Entity host, RealmTime time, int id, int count, double gapDeg, double offsetDeg = 0)
        {
            Entity p = host.GetNearestEntity(Range, null);
            if (p == null) return false;
            double a = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI + offsetDeg;
            Fire(host, time, id, a - gapDeg * (count - 1) / 2, count, gapDeg);
            return true;
        }

        public static bool MoveTo(Entity host, double x, double y, double speed, int dt)
        {
            double dx = x - host.X, dy = y - host.Y, d = Math.Sqrt(dx * dx + dy * dy), step = speed * dt / 1000.0;
            if (d <= step || d < 0.01) { host.Move((float) x, (float) y); host.UpdateCount++; return true; }
            host.Move((float) (host.X + dx / d * step), (float) (host.Y + dy / d * step));
            host.UpdateCount++;
            return false;
        }

        public static void Orbit(Entity host, double cx, double cy, double radius, double degPerSec, double radial, int dt)
        {
            double dx = host.X - cx, dy = host.Y - cy, r = Math.Sqrt(dx * dx + dy * dy), a = Math.Atan2(dy, dx);
            double step = radial * dt / 1000.0;
            if (r < radius - 0.01) r = Math.Min(radius, r + step);
            else if (r > radius + 0.01) r = Math.Max(radius, r - step);
            a += degPerSec * Math.PI / 180 * dt / 1000.0;
            host.Move((float) (cx + Math.Cos(a) * r), (float) (cy + Math.Sin(a) * r));
            host.UpdateCount++;
        }

        public static void Sound(Entity host, int id)
        {
            host.Owner?.BroadcastPacket(new PlaySoundPacket { OwnerId = host.Id, SoundId = (byte) id }, null);
        }

        public static void SetHpShare(Entity host, double share)
        {
            var e = host as Enemy;
            if (e == null) return;
            e.HP = Math.Max(1, (int) (e.MaxHP * share));
            e.UpdateCount++;
        }
    }

    internal sealed class Every
    {
        public int Next, Period, N, Last = int.MaxValue;
        public Action<int> Act;

        public Every(int firstMs, int periodMs, Action<int> act, int lastMs = int.MaxValue)
        {
            Next = firstMs; Period = periodMs; Act = act; Last = lastMs;
        }

        public static void Run(List<Every> clocks, int ms)
        {
            int count = clocks.Count;
            for (int i = 0; i < clocks.Count && clocks.Count == count; i++)
            {
                var c = clocks[i];
                while (c.Next <= ms && c.Next <= c.Last)
                {
                    c.Act(c.N++);
                    if (clocks.Count != count || i >= clocks.Count || clocks[i] != c) return;
                    if (c.Period <= 0) { c.Next = int.MaxValue; break; }
                    c.Next += c.Period;
                }
            }
        }
    }

    internal class MarbleDefenderFight : Behavior
    {
        public const double WakeRange = 6;
        private enum Phase { Asleep, Waking, One, Two, Three }

        private static readonly int[][] Lines =
        {
            new[] { 2, 4, 6, 8, 10, 12, 14 }, new[] { 0, 1, 2, 3 }, new[] { 13, 14, 15, 16 }, new[] { 2, 3, 4, 12, 13, 14 }, new[] { 7, 8, 9 }
        };

        private sealed class Fight
        {
            public Phase Phase = Phase.Asleep;
            public int Ms;
            public double Fx = -1, Fy;
            public double Rx, Ry;
            public readonly List<Every> Clocks = new List<Every>();
            public int GapPos, GapStep = 1;
            public readonly List<Entity> Corners = new List<Entity>();
            public Random Random => wServer.logic.Behavior.Random;
            public RealmTime Time;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            Marble.On(host, ConditionEffectIndex.Invulnerable, true);
            state = new Fight();
        }

        private static void Face(Entity host, Fight f)
        {
            var statues = Marble.Near(host, Marble.Statue, 20);
            var far = statues.Where(s => s.Dist(host) > 12).ToList();
            double fx = -1, fy = 0;
            if (far.Count > 0)
            {
                double mx = far.Average(s => s.X) - host.X, my = far.Average(s => s.Y) - host.Y;
                if (Math.Abs(mx) >= Math.Abs(my)) { fx = Math.Sign(mx); fy = 0; } else { fx = 0; fy = Math.Sign(my); }
            }
            f.Fx = fx; f.Fy = fy;
            f.Rx = -fy; f.Ry = fx;
            f.Corners.Clear();
            f.Corners.AddRange(far.OrderBy(s => s.Dist(host)).Take(2));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            var e = host as Enemy;
            if (f == null || e == null || host.Owner == null) return;
            f.Time = time;
            int dt = time.thisTickTimes;
            f.Ms += dt;
            double hp = e.HP / (double) e.MaxHP;
            switch (f.Phase)
            {
                case Phase.Asleep:
                    if (host.GetNearestEntity(WakeRange, null) == null) { f.Ms = 0; return; }
                    Face(host, f);
                    Marble.Say(host, "You know not what awaits behind this wall. Please, turn back before you regret your actions.");
                    f.Phase = Phase.Waking; f.Ms = 0;
                    return;
                case Phase.Waking:
                    if (f.Ms < 5010) return;
                    Marble.Say(host, "I wish only to protect you. Forgive me, but I have no other choice.");
                    Start(host, f, Phase.One, time);
                    return;
                case Phase.One:
                    if (hp <= 2.0 / 3) { Marble.Say(host, "Your confidence is gravely misplaced, heroes."); Start(host, f, Phase.Two, time); }
                    break;
                case Phase.Two:
                    if (hp <= 1.0 / 3) { Marble.Say(host, "Do not allow this evil to escape!"); Start(host, f, Phase.Three, time); }
                    break;
            }
            Every.Run(f.Clocks, f.Ms);
        }

        private void Start(Entity host, Fight f, Phase p, RealmTime time)
        {
            f.Phase = p;
            f.Ms = 0;
            f.Clocks.Clear();
            if (p == Phase.One)
            {
                f.Clocks.Add(new Every(2230, 0, n => Marble.On(host, ConditionEffectIndex.Invulnerable, false)));
                f.GapPos = 0; f.GapStep = 1;
                f.Clocks.Add(new Every(830, 401, n => Wave(host, f, f.Time, Sweep(f))));
                return;
            }
            f.Clocks.Add(new Every(200, 0, n => Marble.On(host, ConditionEffectIndex.Invulnerable, true)));
            f.Clocks.Add(new Every(2200, 0, n => Marble.On(host, ConditionEffectIndex.Invulnerable, false)));
            f.Clocks.Add(new Every(p == Phase.Two ? 1410 : 1400, p == Phase.Two ? 1005 : 1810,
                n => Wave(host, f, f.Time, Lines[f.Random.Next(Lines.Length)])));
            if (p == Phase.Three) f.Clocks.Add(new Every(0, 3020, n => Corners(host, f, f.Time)));
        }

        private static int[] Sweep(Fight f)
        {
            int p = f.GapPos;
            f.GapPos += f.GapStep;
            if (f.GapPos > 17) { f.GapPos = 16; f.GapStep = -1; }
            else if (f.GapPos < 0) { f.GapPos = 1; f.GapStep = 1; }
            return new[] { p - 1, p }.Where(r => r >= 0 && r <= 16).ToArray();
        }

        private static void Wave(Entity host, Fight f, RealmTime time, int[] open)
        {
            double angle = Math.Atan2(f.Fy, f.Fx) * 180 / Math.PI;
            for (int row = 0; row <= 16; row++)
            {
                if (open.Contains(row)) continue;
                int k = 8 - row;
                Marble.FireFrom(host, time, 0, host.X + f.Rx * k, host.Y + f.Ry * k, angle, 1, 0);
            }
        }

        private static void Corners(Entity host, Fight f, RealmTime time)
        {
            double back = Math.Atan2(-f.Fy, -f.Fx) * 180 / Math.PI;
            foreach (var c in f.Corners)
            {
                if (c.Owner == null) continue;
                double side = (c.X - host.X) * f.Rx + (c.Y - host.Y) * f.Ry;
                double other = Math.Atan2(-f.Ry * Math.Sign(side), -f.Rx * Math.Sign(side)) * 180 / Math.PI;
                double d = ((other - back) % 360 + 360) % 360;
                double first = d < 180 ? back : other;
                Marble.FireFrom(host, time, 1, c.X, c.Y, first, 6, 15);
            }
        }
    }

    internal class MarbleDefenderDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                Entity host = e.Host;
                World w = host.Owner;
                if (w == null) return;
                Marble.Say(host, "I can protect your world no longer. You are now responsible for the fate of the realm.");
                var statues = Marble.Near(host, Marble.Statue, 24);
                w.Timers.Add(new WorldTimer(200, (world, t) =>
                {
                    foreach (var s in statues) if (s.Owner == world) world.LeaveWorld(s);
                }));
                var halls = w as LostHalls;
                if (halls != null) halls.OpenBossDoor();
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class MarbleColossusFight : Behavior
    {
        public const double WakeRange = 10;

        private enum P
        {
            Asleep, Waking, Bulwark, Fatuus, CastOff, Begone, Insolentia, Brace, Core1, Call, Sanguis, Pestis, Pillars, Core2, Sunlight,
            Core3, Duty, Magia, Fear, Dying, Core4, Cannot, Regain, Rage, End
        }

        public static string PhaseName(int phase) { return ((P) phase).ToString(); }

        private static readonly string[] Lines =
        {
            null, null, "Look upon my mighty bulwark.", "You doubt my strength? FATUUS! I will destroy you!", "I cast you off!",
            "Your fervent attacks are no match for my strength! BEGONE!", "INSOLENTIA! Darkness will consume you!", "Brace for your demise!",
            "Futility!", "Call of voice, for naught. Plea of mercy, for naught. None may enter this chamber and live!",
            "SANGUIS! OSSE! CARO! Feel it rend from your body!", "PESTIS! The darkness consumes!", "Enough! Pillars, serve your purpose!",
            "Perish, blights upon this realm!", "You have seen your last glimpse of sunlight!", "PATI! The prohibited arts allow untold power!",
            "It is my duty to protect these catacombs! You dare threaten my purpose?",
            "Magia saps from my body... My immense physical strength STILL REMAINS!", "Fear the halls!", "I... I am... Dying...",
            "You... YOU WILL COME WITH ME!", "No, I cannot...", "...!", "I CANNOT FAIL MY PURPOSE!",
            "I feel myself... slipping... into the void... it is so... dark..."
        };

        private static readonly Dictionary<P, double> Ends = new Dictionary<P, double>
        {
            { P.Bulwark, 0.94 }, { P.Fatuus, 0.88 }, { P.CastOff, 0.82 }, { P.Begone, 0.76 }, { P.Insolentia, 0.70 }, { P.Brace, 0.64 },
            { P.Call, 0.58 }, { P.Sanguis, 0.52 }, { P.Pestis, 0.46 }, { P.Pillars, 0.40 }, { P.Sunlight, 0.34 }, { P.Duty, 0.28 },
            { P.Magia, 0.22 }, { P.Fear, 0.16 }, { P.Dying, 0.10 }
        };

        private static readonly Dictionary<P, double> SetTo = new Dictionary<P, double>
        {
            { P.Fatuus, 0.94 }, { P.CastOff, 0.88 }, { P.Begone, 0.82 }, { P.Insolentia, 0.76 }, { P.Brace, 0.70 }, { P.Call, 0.64 },
            { P.Sanguis, 0.58 }, { P.Pestis, 0.52 }, { P.Pillars, 0.46 }, { P.Sunlight, 0.40 }, { P.Duty, 0.34 }, { P.Magia, 0.28 },
            { P.Fear, 0.22 }, { P.Dying, 0.16 }, { P.Cannot, 0.10 }
        };

        private static readonly HashSet<P> Armoured = new HashSet<P> { P.Bulwark, P.CastOff, P.Begone, P.Brace, P.Sunlight, P.Duty, P.Magia, P.Fear, P.Dying };
        private static readonly HashSet<P> CorePhases = new HashSet<P> { P.Core1, P.Core2, P.Core3, P.Core4 };

        private enum Move { Stay, Centre, Chase, Circle, Wander, Dash }
        private enum RageAttack { Streams, Lunge, Wander, Chase }

        private sealed class Fight
        {
            public P Phase = P.Asleep;
            public int Ms, WakeMs;
            public ColossusRoom Room;
            public readonly List<Every> Clocks = new List<Every>();
            public Move Move = Move.Stay;
            public double MoveSpeed, CircleAngle, WanderX, WanderY;
            public int NextPillars;
            public Entity LaserA, LaserB;
            public readonly List<Entity> Cores = new List<Entity>();
            public readonly List<Entity> Coloured = new List<Entity>();
            public double RageMark = 0.8;
            public int Voided;
            public RageAttack Attack;
            public int AttackMs;
            public bool Started;
            public RealmTime Time;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            Marble.On(host, ConditionEffectIndex.Invulnerable, true);
            var room = new ColossusRoom { Boss = host, Cx = host.X, Cy = host.Y };
            Marble.SetRoom(host.Owner, room);
            state = new Fight { Room = room };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            var e = host as Enemy;
            if (f == null || e == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            f.Time = time;
            f.Ms += dt;
            f.Room.Clock = f.WakeMs += dt;
            double hp = e.HP / (double) e.MaxHP;

            if (f.Phase == P.Asleep)
            {
                f.WakeMs = 0;
                if (host.GetNearestEntity(WakeRange, null) == null) { f.Ms = 0; return; }
                Wake(host, f, time);
                return;
            }
            Pillars(host, f, time);
            if (f.Phase != P.End)
            {
                double end;
                if (f.Phase == P.Rage && f.Ms > 0)
                {
                    if (hp <= 0.10) Go(host, f, P.End, time);
                    else if (hp <= f.RageMark) RageMark(host, f, time);
                }
                else if (Ends.TryGetValue(f.Phase, out end) && hp <= end) Go(host, f, f.Phase + 1, time);
                else if (CorePhases.Contains(f.Phase) && f.Ms > 400 && f.Cores.All(c => c.Owner == null)) Go(host, f, f.Phase + 1, f.Time);
            }
            Every.Run(f.Clocks, f.Ms);
            if (f.Phase == P.Rage) RunRage(host, f, time, dt);
            Step(host, f, dt);
        }

        private void Wake(Entity host, Fight f, RealmTime time)
        {
            f.Phase = P.Waking; f.Ms = 0;
            host.SetPresentationStyle("SetAlt1", time);
            f.LaserA = Marble.Spawn(host, Marble.LaserA, host.X, host.Y);
            f.LaserB = Marble.Spawn(host, Marble.LaserB, host.X, host.Y);
            f.Clocks.Clear();
            f.Clocks.Add(new Every(1610, 1610, n => host.SetPresentationStyle(n < 3 ? "SetAlt" + (n + 2) : "", f.Time), 1610 * 4));
            f.Clocks.Add(new Every(6230, 3610, n => Marble.Flash(host, 0.6f, 20, 0xFFFFFF), 9840));
            f.Clocks.Add(new Every(10060, 3000, n => { Marble.Seal(host.Owner, n + 1); f.Room.Sealed = n + 1; }, 16060));
            f.Clocks.Add(new Every(16060, 0, n => Go(host, f, P.Bulwark, f.Time)));
        }

        private void Go(Entity host, Fight f, P p, RealmTime time)
        {
            P from = f.Phase;
            f.Phase = p;
            f.Room.Phase = (int) p;
            f.Ms = 0;
            f.Clocks.Clear();
            f.Move = Move.Stay;
            if (Lines[(int) p] != null && p != P.End) Marble.Say(host, Lines[(int) p]);
            if (CorePhases.Contains(p)) Marble.Flash(host, p == P.Core4 ? 0.6f : 0.8f, p == P.Core1 ? 10000 : 1000, 0x0000FF);
            else if (CorePhases.Contains(from)) Marble.Flash(host, 0, 0, 0x0000FF);
            if (p == P.Bulwark) Marble.Flash(host, 0, 0, 0xFFFFFF);

            bool armoured = Armoured.Contains(p);
            if (p == P.End) { End(host, f, time); return; }
            if (CorePhases.Contains(p) || p == P.Cannot || p == P.Regain)
            {
                Later(f, 200, () =>
                {
                    Marble.On(host, ConditionEffectIndex.Invulnerable, true);
                    Marble.On(host, ConditionEffectIndex.Armored, false);
                    if (p == P.Cannot) Marble.SetHpShare(host, 0.10);
                });
            }
            else
            {
                double share;
                bool hasShare = SetTo.TryGetValue(p, out share);
                Later(f, 200, () =>
                {
                    Marble.On(host, ConditionEffectIndex.Invulnerable, true);
                    Marble.On(host, ConditionEffectIndex.Armored, armoured);
                    if (hasShare) Marble.SetHpShare(host, share);
                });
                Later(f, p == P.Bulwark ? 1600 : 2200, () => Marble.On(host, ConditionEffectIndex.Invulnerable, false));
            }
            Attacks(host, f, p, time);
        }

        private static void Later(Fight f, int ms, Action a) { f.Clocks.Add(new Every(ms, 0, n => a())); }

        private void Attacks(Entity host, Fight f, P p, RealmTime time)
        {
            var c = f.Clocks;
            var room = f.Room;
            switch (p)
            {
                case P.Bulwark:
                    f.NextPillars = 0;
                    Pillars(host, f, f.Time);
                    c.Add(new Every(800, 1606, n => Marble.Fire(host, f.Time, 0, n % 2 == 0 ? 180 : 195, 12, 30)));
                    break;
                case P.Fatuus:
                    f.Move = Move.Chase; f.MoveSpeed = 6;
                    c.Add(new Every(1200, 1610, n => { for (int k = 0; k < 4; k++) Marble.Aimed(host, f.Time, 1, 5, 6, k * 90); }));
                    c.Add(new Every(1200, 3220, n => Marble.Fire(host, f.Time, 2, 180, 8, 45)));
                    break;
                case P.CastOff:
                    f.Move = Move.Centre;
                    c.Add(new Every(2000, 5020, n => PopRocks(host, f, 3)));
                    c.Add(new Every(2000, 1410, n => Marble.Fire(host, f.Time, 1, 324 + 90 * n, 12, 6)));
                    break;
                case P.Begone:
                    c.Add(new Every(0, 200, n => Lasers(f, f.Time, 300 + 2.5 * n)));
                    c.Add(new Every(1410, 2410, n => Marble.Fire(host, f.Time, 4, 180, 16, 22.5)));
                    c.Add(new Every(1410, 2810, n => Marble.Aimed(host, f.Time, 5, 3, 30)));
                    break;
                case P.Insolentia:
                    f.Move = Move.Circle; f.MoveSpeed = 7; f.CircleAngle = -90;
                    c.Add(new Every(1400, 400, n => Marble.Fire(host, f.Time, 7, 180 + 10 * n, 2, 180)));
                    c.Add(new Every(1400, 1610, n => Marble.Fire(host, f.Time, 6, 90, 1, 0)));
                    c.Add(new Every(1400, 1000, n => Bomb(host, 5)));
                    break;
                case P.Brace:
                    f.Move = Move.Centre;
                    c.Add(new Every(1400, 5020, n => PopRocks(host, f, 4)));
                    c.Add(new Every(1400, 400, n => Marble.Fire(host, f.Time, 8, 180 + 5 * n, 4, 90)));
                    break;
                case P.Core1:
                    f.Move = Move.Centre;
                    Cores(host, f, new[] { new CoreOrder(false, 9, -32) });
                    c.Add(new Every(1820, 2620, n => Marble.Fire(host, f.Time, 9, 180, 36, 10)));
                    c.Add(new Every(1820, 2010, n => Marble.Fire(host, f.Time, 10, n % 2 == 0 ? 180 : 185, 36, 10)));
                    c.Add(new Every(0, 2410, n => PopRocks(host, f, 2)));
                    break;
                case P.Call:
                    f.Move = Move.Chase; f.MoveSpeed = 3;
                    c.Add(new Every(1200, 4020, n => Marble.Fire(host, f.Time, 11, 180, 16, 22.5)));
                    f.Coloured.Add(Marble.Spawn(host, "LH Colossus Rock 10", host.X, host.Y,
                        new ColourOrder(2, 180, 20, 9, 180, 5420) { Cx = room.Cx, Cy = room.Cy, Radius = 6, Speed = -38 }));
                    break;
                case P.Sanguis:
                    f.Move = Move.Chase; f.MoveSpeed = 3;
                    c.Add(new Every(1210, 4020, n => Marble.Fire(host, f.Time, 11, 180, 16, 22.5)));
                    c.Add(new Every(1210, 1610, n => Marble.Fire(host, f.Time, 6, 72, 4, 9)));
                    break;
                case P.Pestis:
                    f.Move = Move.Chase; f.MoveSpeed = 3;
                    c.Add(new Every(1220, 4020, n => Marble.Fire(host, f.Time, 11, 180, 16, 22.5)));
                    c.Add(new Every(1220, 1610, n => Marble.Fire(host, f.Time, 6, 72, 4, 9)));
                    c.Add(new Every(1220, 2010, n => Marble.Aimed(host, f.Time, 5, 3, 30)));
                    foreach (var r in f.Coloured) { var o = Marble.OrderOf<ColourOrder>(r); if (o != null) { o.Radius = 10; o.Speed = -35; } }
                    break;
                case P.Pillars:
                    room.Mode = PillarMode.Turning; room.ModeChangedAt = room.Clock;
                    BurstColoured(f);
                    f.Move = Move.Wander; f.MoveSpeed = 7;
                    Later(f, 1410, () => f.Coloured.Add(Marble.Spawn(host, "LH Colossus Rock 11", room.Cx, room.Cy,
                        new ColourOrder(3, 120, 12, 10, 240, 6030) { Cx = room.Cx, Cy = room.Cy, Radius = 0, Speed = 0 })));
                    c.Add(new Every(2220, 2420, n => Marble.Aimed(host, f.Time, 13, 4, 20)));
                    c.Add(new Every(3430, 2420, n => Marble.Aimed(host, f.Time, 12, 5, 25)));
                    c.Add(new Every(1410, 2020, n => Bomb(host, 7)));
                    break;
                case P.Core2:
                    f.Move = Move.Centre;
                    Cores(host, f, new[] { new CoreOrder(false, 12, -24), new CoreOrder(false, 12, 24) });
                    foreach (var r in f.Coloured) { var o = Marble.OrderOf<ColourOrder>(r); if (o != null) { o.Radius = 10; o.Speed = -23; } }
                    f.Coloured.Add(Marble.Spawn(host, "LH Colossus Rock 12", room.Cx + 3.64, room.Cy - 10.38,
                        new ColourOrder(3, 120, 12, 10, 240, 6030) { Cx = room.Cx, Cy = room.Cy, Radius = 11, Speed = 21 }));
                    c.Add(new Every(1210, 3020, n => Marble.Aimed(host, f.Time, 5, 3, 30)));
                    c.Add(new Every(1210, 1610, n => Marble.Fire(host, f.Time, 10, n % 2 == 0 ? 180 : 185, 36, 10)));
                    break;
                case P.Sunlight:
                    f.Move = Move.Centre;
                    foreach (var r in f.Coloured) { var o = Marble.OrderOf<ColourOrder>(r); if (o != null) { o.OnBoss = true; o.Radius = 1; o.Speed = -520; } }
                    c.Add(new Every(1210, 200, n => Marble.Fire(host, f.Time, 3, 240 + 2.5 * n, 3, 120)));
                    break;
                case P.Core3:
                    BurstColoured(f);
                    Cores(host, f, new[] { new CoreOrder(true, 2, 200), new CoreOrder(false, 12, 34) });
                    Dashes(host, f, 14, 4620);
                    break;
                case P.Duty:
                    f.Move = Move.Centre;
                    c.Add(new Every(2030, 800, n => Streams(host, f.Time, 15, n)));
                    c.Add(new Every(2030, 1610, n => Marble.Fire(host, f.Time, 6, 72, 4, 9)));
                    break;
                case P.Magia:
                    room.Mode = PillarMode.Strong; room.ModeChangedAt = room.Clock;
                    c.Add(new Every(810, 5020, n => PopRocks(host, f, 3)));
                    c.Add(new Every(0, 5020, n => Marble.Aimed(host, f.Time, 5, 3, 30)));
                    break;
                case P.Fear:
                    c.Add(new Every(810, 5020, n => PopRocks(host, f, 4)));
                    c.Add(new Every(810, 5020, n => Marble.Aimed(host, f.Time, 5, 3, 30)));
                    c.Add(new Every(810, 6020, n => Marble.Fire(host, f.Time, 10, 180, 36, 10)));
                    break;
                case P.Dying:
                    f.Coloured.Add(Marble.Spawn(host, "LH Colossus Rock 13", host.X, host.Y,
                        new ColourOrder(4, 90, 10, 9, 180, 5410) { OnBoss = true, Radius = 1, Speed = -402 }));
                    c.Add(new Every(790, 5020, n => PopRocks(host, f, 2)));
                    c.Add(new Every(800, 5020, n => Marble.Aimed(host, f.Time, 5, 3, 30)));
                    c.Add(new Every(800, 6020, n => Marble.Fire(host, f.Time, 10, 180, 36, 10)));
                    break;
                case P.Core4:
                    Cores(host, f, new[] { new CoreOrder(false, 13, 22), new CoreOrder(false, 10, -23), new CoreOrder(false, 7, -25) });
                    f.Coloured.Add(Marble.Spawn(host, "LH Colossus Rock 14", host.X, host.Y,
                        new ColourOrder(4, 90, 10, 9, 180, 5410) { OnBoss = true, Radius = 1.4, Speed = -402 }));
                    double laser = 300;
                    c.Add(new Every(200, 200, n =>
                    {
                        int dir = n < 49 ? 1 : ((n - 49) / 24) % 2 == 0 ? -1 : 1;
                        if (n > 0) laser += 2.5 * dir;
                        Lasers(f, f.Time, laser);
                    }));
                    c.Add(new Every(810, 3010, n => PopRocks(host, f, n % 3 == 0 ? 3 : n % 3 == 1 ? 4 : 2)));
                    c.Add(new Every(810, 5010, n => Marble.Aimed(host, f.Time, 5, 3, 30)));
                    c.Add(new Every(810, 6020, n => Marble.Fire(host, f.Time, 10, 180, 36, 10)));
                    break;
                case P.Cannot:
                    BurstColoured(f);
                    c.Add(new Every(3020, 600, n => Marble.Fire(host, f.Time, 14, n % 2 == 0 ? 180 : 191.25, 16, 22.5), 3020 + 600 * 8));
                    c.Add(new Every(8820, 1000, n => Marble.Fire(host, f.Time, 1, 324 + 90 * n, 12, 6), 8820 + 1000 * 5));
                    c.Add(new Every(14640, 400, n => Marble.Fire(host, f.Time, 8, 180 + 5 * n, 4, 90), 14640 + 400 * 12));
                    Later(f, 3210, () => host.SetPresentationStyle("SetAlt4", f.Time));
                    Later(f, 8220, () => host.SetPresentationStyle("SetAlt3", f.Time));
                    Later(f, 14040, () => host.SetPresentationStyle("SetAlt2", f.Time));
                    Later(f, 19850, () => host.SetPresentationStyle("SetAlt1", f.Time));
                    Later(f, 25050, () => Go(host, f, P.Regain, f.Time));
                    break;
                case P.Regain:
                    Later(f, 200, () => { host.SetPresentationStyle("", f.Time); host.SetPresentationStyle("SetAlt1", f.Time); Marble.SetHpShare(host, 1.0); });
                    Later(f, 1810, () => host.SetPresentationStyle("SetAlt2", f.Time));
                    Later(f, 3410, () => host.SetPresentationStyle("SetAlt3", f.Time));
                    Later(f, 5010, () => host.SetPresentationStyle("SetAlt4", f.Time));
                    Later(f, 6410, () => Go(host, f, P.Rage, f.Time));
                    break;
                case P.Rage:
                    room.Mode = PillarMode.Gold; room.ModeChangedAt = -1;
                    Later(f, 200, () => { host.SetPresentationStyle("", f.Time); Marble.On(host, ConditionEffectIndex.Armored, true); });
                    Later(f, 2200, () => Marble.On(host, ConditionEffectIndex.Invulnerable, false));
                    f.Started = false;
                    Later(f, 1210, () => NewAttack(host, f, RageAttack.Streams));
                    break;
            }
        }

        private static readonly RageAttack[] AllAttacks = { RageAttack.Streams, RageAttack.Lunge, RageAttack.Wander, RageAttack.Chase };

        private void RageMark(Entity host, Fight f, RealmTime time)
        {
            f.Voided++;
            f.RageMark -= 0.2;
            host.SetPresentationStyle("SetAlt" + (4 + f.Voided), time);
            Marble.On(host, ConditionEffectIndex.Invulnerable, true);
            if (f.Voided == 2) { f.Room.Mode = PillarMode.Void; f.Room.ModeChangedAt = f.Room.Clock; }
            f.Clocks.RemoveAll(c => c.Period > 0);
            f.Started = false;
            Later(f, f.Ms + 2000, () => Marble.On(host, ConditionEffectIndex.Invulnerable, false));
            Later(f, f.Ms + 1000, () => NewAttack(host, f, AllAttacks[f.Room.Random.Next(4)]));
        }

        private void NewAttack(Entity host, Fight f, RageAttack a)
        {
            f.Clocks.RemoveAll(c => c.Period > 0);
            f.Attack = a;
            f.AttackMs = 0;
            f.Started = true;
            Marble.On(host, ConditionEffectIndex.Armored, a == RageAttack.Streams);
            var c = f.Clocks;
            int now = f.Ms;
            switch (a)
            {
                case RageAttack.Streams:
                    f.Move = Move.Centre;
                    c.Add(new Every(now, 400, n => Streams(host, f.Time, f.Voided >= 1 ? 22 : 19, n)));
                    break;
                case RageAttack.Chase:
                    f.Move = Move.Chase; f.MoveSpeed = 4;
                    c.Add(new Every(now + 600, 1610, n => { for (int k = 0; k < 4; k++) Marble.Aimed(host, f.Time, f.Voided >= 3 ? 23 : 4, 8, 6, k * 90); }));
                    break;
                case RageAttack.Wander:
                    f.Move = Move.Wander; f.MoveSpeed = 7;
                    c.Add(new Every(now + 610, 2030, n => Marble.Fire(host, f.Time, f.Voided >= 2 ? 21 : 11, 180, 16, 22.5)));
                    break;
                case RageAttack.Lunge:
                    Dashes(host, f, -1, now + 2610);
                    break;
            }
        }

        private void RunRage(Entity host, Fight f, RealmTime time, int dt)
        {
            if (!f.Started) return;
            f.AttackMs += dt;
            if (f.AttackMs >= 9000) NewAttack(host, f, AllAttacks[f.Room.Random.Next(4)]);
        }

        private void Dashes(Entity host, Fight f, int ringId, int firstRingMs)
        {
            var c = f.Clocks;
            c.Add(new Every(firstRingMs - 1000, 6820, n => { f.Move = Move.Dash; f.MoveSpeed = 11; }));
            c.Add(new Every(firstRingMs - 600, 6820, n => f.Move = Move.Stay));
            c.Add(new Every(firstRingMs, 6820, n =>
            {
                f.Move = Move.Stay;
                int id = ringId >= 0 ? ringId : f.Voided >= 4 ? 24 : 20;
                for (int k = 0; k < 3; k++)
                {
                    int kk = k;
                    host.Owner?.Timers.Add(new WorldTimer(400 * k, (w, t) =>
                    {
                        if (host.Owner != null && !f.Room.Dead) Marble.Fire(host, t, id, kk % 2 == 0 ? 180 : 191.25, 16, 22.5);
                    }));
                }
                foreach (int ms in new[] { 1000, 2200, 3200 })
                    host.Owner?.Timers.Add(new WorldTimer(ms, (w, t) => { if (host.Owner != null && !f.Room.Dead) Marble.Aimed(host, t, 5, 3, 30); }));
            }));
        }

        private static void Streams(Entity host, RealmTime time, int id, int n)
        {
            int k = n % 8;
            Marble.Fire(host, time, id, 5 * k, 9, 40);
            if (k != 0 && k != 4) Marble.Fire(host, time, id, 160 - 5 * k, 9, 40);
        }

        private static void Lasers(Fight f, RealmTime time, double a)
        {
            if (f.LaserA != null && f.LaserA.Owner != null) Marble.Fire(f.LaserA, time, 0, a, 3, 60);
            if (f.LaserB != null && f.LaserB.Owner != null) Marble.Fire(f.LaserB, time, 0, a - 180, 3, 60);
        }

        private static void Bomb(Entity host, float radius)
        {
            Entity p = host.GetNearestEntity(Marble.Range, null);
            if (p == null) return;
            MwLob.Throw(host, new Position { X = p.X, Y = p.Y }, 1610, radius, 120, 0xFF0000);
        }

        private void PopRocks(Entity host, Fight f, int count)
        {
            if (f.Room.Dead) return;
            if (count == 2)
            {
                Entity p = host.GetNearestEntity(Marble.Range, null);
                double a = p != null ? Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI : 0;
                Marble.Spawn(host, "LH Colossus Rock 8", host.X, host.Y, new PopOrder(a - 15, 8, 600, 5));
                Marble.Spawn(host, "LH Colossus Rock 9", host.X, host.Y, new PopOrder(a + 15, 8, 600, 5));
                return;
            }
            int first = count == 3 ? 1 : 4;
            for (int i = 0; i < count; i++)
                Marble.Spawn(host, "LH Colossus Rock " + (first + i), host.X, host.Y, new PopOrder(360.0 / count * i, 6, 800, 3));
        }

        private void Cores(Entity host, Fight f, CoreOrder[] list)
        {
            f.Cores.Clear();
            for (int i = 0; i < list.Length; i++)
            {
                string name = "LH Marble Core " + (f.Phase == P.Core1 ? 1 : f.Phase == P.Core2 ? 2 + i : f.Phase == P.Core3 ? 4 + i : 6 + i);
                list[i].Boss = host;
                list[i].Cx = f.Room.Cx; list[i].Cy = f.Room.Cy;
                f.Cores.Add(Marble.Spawn(host, name, host.X, host.Y, list[i]));
            }
        }

        private static void BurstColoured(Fight f)
        {
            foreach (var r in f.Coloured) { var o = Marble.OrderOf<ColourOrder>(r); if (o != null) o.Burst = true; }
            f.Coloured.Clear();
        }

        private void Pillars(Entity host, Fight f, RealmTime time)
        {
            if (f.Phase < P.Bulwark || f.Phase == P.End || f.Room.Dead) return;
            if (f.NextPillars > 0) { f.NextPillars -= time.thisTickTimes; return; }
            f.NextPillars += 35000;
            var room = f.Room;
            foreach (int sx in new[] { 1, -1 })
            {
                int delay = sx > 0 ? 0 : 200;
                foreach (int sy in new[] { -1, 1 })
                {
                    int x = sx, y = sy;
                    host.Owner.Timers.Add(new WorldTimer(delay, (w, t) =>
                    {
                        if (host.Owner == null || room.Dead) return;
                        int colour = room.Mode == PillarMode.Gold ? 8 : room.Mode == PillarMode.Void ? 9 : Marble.Colours[room.Random.Next(Marble.Colours.Length)];
                        Marble.Spawn(host, Marble.Pillar, room.Cx + 8 * x, room.Cy + 8 * y, new PillarOrder { Colour = colour, Room = room });
                    }));
                }
            }
        }

        private void Step(Entity host, Fight f, int dt)
        {
            var room = f.Room;
            switch (f.Move)
            {
                case Move.Centre:
                    Marble.MoveTo(host, room.Cx, room.Cy, 7, dt);
                    break;
                case Move.Chase:
                case Move.Dash:
                    Entity p = host.GetNearestEntity(Marble.Range, null);
                    if (p != null && p.Dist(host) > 1) Marble.MoveTo(host, p.X, p.Y, f.MoveSpeed, dt);
                    break;
                case Move.Circle:
                    double r = Math.Sqrt((host.X - room.Cx) * (host.X - room.Cx) + (host.Y - room.Cy) * (host.Y - room.Cy));
                    if (r < 5.9) Marble.MoveTo(host, room.Cx + 6 * Math.Cos(f.CircleAngle * Math.PI / 180), room.Cy + 6 * Math.Sin(f.CircleAngle * Math.PI / 180), f.MoveSpeed, dt);
                    else
                    {
                        f.CircleAngle = Math.Atan2(host.Y - room.Cy, host.X - room.Cx) * 180 / Math.PI;
                        Marble.Orbit(host, room.Cx, room.Cy, 6, -f.MoveSpeed / 6 * 180 / Math.PI, 7, dt);
                    }
                    break;
                case Move.Wander:
                    if (Marble.MoveTo(host, f.WanderX, f.WanderY, f.MoveSpeed, dt) || f.WanderX == 0)
                    {
                        double a = room.Random.NextDouble() * Math.PI * 2, d = 3 + room.Random.NextDouble() * 6;
                        f.WanderX = room.Cx + Math.Cos(a) * d; f.WanderY = room.Cy + Math.Sin(a) * d;
                    }
                    break;
            }
        }

        private void End(Entity host, Fight f, RealmTime time)
        {
            Marble.SetHpShare(host, 0.10);
            f.Move = Move.Centre;
            Marble.Flash(host, 0.6f, 1000, 0x450D99);
            Later(f, 200, () => { Marble.On(host, ConditionEffectIndex.Invulnerable, true); Marble.On(host, ConditionEffectIndex.Armored, false); });
            Later(f, 2010, () => Marble.Say(host, Lines[(int) P.End]));
            Later(f, 2210, () => Rift(host, f, 0));
            Later(f, 5210, () => Rift(host, f, 1));
            Later(f, 7820, () => { Marble.Fire(host, f.Time, 17, 274, 45, 8); Marble.Fire(host, f.Time, 18, 189, 30, 12); });
            Later(f, 8020, () => Marble.Fire(host, f.Time, 16, 0, 45, 8));
            Later(f, 8220, () => Rift(host, f, 2));
            Later(f, 8220, () => Die(host, f, f.Time));
        }

        private static readonly int[][][] RiftSteps =
        {
            new[] { new[] { 0x10, -1, 0 }, new[] { 0x11, 0, 0 }, new[] { 0x12, 1, 0 }, new[] { 0x15, -1, 1 }, new[] { 0x16, 0, 1 } },
            new[]
            {
                new[] { 0x13, -3, 1 }, new[] { 0x14, -2, 1 }, new[] { 0x1B, 0, 2 }, new[] { 0x8, -3, -1 }, new[] { 0x9, -2, -1 },
                new[] { 0xA, -1, -1 }, new[] { 0xB, 0, -1 }, new[] { 0xC, 1, -1 }, new[] { 0xD, 2, -1 }, new[] { 0xE, -3, 0 },
                new[] { 0xF, -2, 0 }
            },
            new[]
            {
                new[] { 0x0, -4, -3 }, new[] { 0x1, -4, -2 }, new[] { 0x2, -3, -2 }, new[] { 0x3, -2, -2 }, new[] { 0x4, 0, -2 },
                new[] { 0x5, 1, -2 }, new[] { 0x6, 2, -2 }, new[] { 0x7, 3, -2 }, new[] { 0x17, 1, 1 }, new[] { 0x18, -4, 2 },
                new[] { 0x19, -3, 2 }, new[] { 0x1A, -2, 2 }, new[] { 0x1C, 1, 2 }, new[] { 0x1D, 2, 2 }, new[] { 0x1E, -4, 3 },
                new[] { 0x1F, -2, 3 }, new[] { 0x20, 0, 3 }, new[] { 0x21, 1, 3 }, new[] { 0x22, 2, 3 }, new[] { 0x23, 3, 3 }
            }
        };

        private static void Rift(Entity host, Fight f, int step)
        {
            if (host.Owner == null) return;
            foreach (var r in RiftSteps[step])
                Marble.Spawn(host, "LH Rift " + r[0].ToString("X"), f.Room.Cx + r[1], f.Room.Cy + r[2]);
        }

        private void Die(Entity host, Fight f, RealmTime time)
        {
            var w = host.Owner;
            if (w == null) return;
            f.Room.Dead = true;
            Marble.Spawn(host, "LH Vial Effect", f.Room.Cx, f.Room.Cy);
            foreach (var e in w.Enemies.Values.ToList())
            {
                if (e == host || e.ObjectDesc == null) continue;
                string id = e.ObjectDesc.ObjectId;
                if (id == Marble.Pillar || id == Marble.LaserA || id == Marble.LaserB || id.StartsWith("LH Colossus Rock") || id.StartsWith("LH Marble Core"))
                    w.LeaveWorld(e);
            }
            (host as Enemy)?.Death(time);
        }
    }

    internal class MarbleColossusDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var room = Marble.RoomOf(e.Host.Owner);
                if (room == null || room.Dead || e.Host.Owner == null) return;
                room.Dead = true;
                Marble.Spawn(e.Host, "LH Vial Effect", room.Cx, room.Cy);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal sealed class PillarOrder
    {
        public int Colour;
        public ColossusRoom Room;
    }

    internal class ColossusPillar : Behavior
    {
        private enum Block { Ring8, Ring12, Spiral }

        private sealed class S
        {
            public int Ms, Colour, Wait, N, BlockMs, Paused = -1, Seen = -1;
            public PillarMode Mode;
            public Block Block = Block.Ring8;
            public bool Armoured;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var o = Marble.OrderOf<PillarOrder>(host);
            var s = new S { Colour = o != null ? o.Colour : 0, Mode = o != null && o.Room != null ? o.Room.Mode : PillarMode.Fixed };
            if (o != null && o.Room != null) s.Seen = o.Room.ModeChangedAt;
            host.SetPresentationStyle(Marble.StyleOf(s.Colour), time);
            Marble.On(host, ConditionEffectIndex.Invulnerable, true);
            s.Armoured = s.Mode >= PillarMode.Strong;
            s.Wait = s.Armoured ? 1400 : 1000;
            s.Block = Block.Ring8;
            state = s;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            var room = Marble.OrderOf<PillarOrder>(host)?.Room;
            int dt = time.thisTickTimes;
            s.Ms += dt;
            if (room != null && room.Dead) { host.Owner.LeaveWorld(host); return; }
            if (s.Ms >= 30000) { host.Owner.LeaveWorld(host); return; }
            if (s.Armoured && s.Ms - dt < 1200 && s.Ms >= 1200) Marble.On(host, ConditionEffectIndex.Armored, true);
            if (s.Ms - dt < 3200 && s.Ms >= 3200) Marble.On(host, ConditionEffectIndex.Invulnerable, false);

            if (room != null && room.ModeChangedAt != s.Seen && room.ModeChangedAt >= 0)
            {
                s.Seen = room.ModeChangedAt;
                var next = room.Mode;
                if (next == PillarMode.Void) { s.Colour = 9; host.SetPresentationStyle("SetAlt9", time); s.Mode = next; s.Wait = 1200; s.N = 0; s.BlockMs = 0; }
                else
                {
                    Marble.Flash(host, 1.0f, 3, 0xFFFFFF);
                    s.Paused = next == PillarMode.Strong ? 3420 : 3030;
                    s.Mode = next;
                }
            }
            if (s.Paused >= 0)
            {
                if ((s.Paused -= dt) > 0) return;
                s.Paused = -1;
                if (s.Mode == PillarMode.Strong && !s.Armoured) { s.Armoured = true; Marble.On(host, ConditionEffectIndex.Armored, true); }
                s.Wait = 0; s.N = 0; s.BlockMs = 0; s.Block = Block.Ring8;
            }
            s.Wait -= dt;
            if (s.Mode >= PillarMode.Strong) s.BlockMs += dt;
            if (s.Mode >= PillarMode.Strong && s.BlockMs >= 6430)
            {
                s.BlockMs -= 6430;
                var others = new List<Block> { Block.Ring8, Block.Ring12, Block.Spiral };
                others.Remove(s.Block);
                s.Block = others[room != null ? room.Random.Next(2) : 0];
                s.N = 0; s.Wait = 0;
            }
            if (s.Wait > 0) return;
            int c = Math.Min(s.Colour, 7);
            switch (s.Mode)
            {
                case PillarMode.Fixed:
                    Marble.Fire(host, time, 2 * c, 180, 8, 45);
                    s.Wait += 2010;
                    break;
                case PillarMode.Turning:
                    Marble.Fire(host, time, 2 * c, 180 + 9 * (s.N % 5), 8, 45);
                    s.Wait += 1810;
                    break;
                default:
                    int r8, r12, sp, p8, p12, psp;
                    if (s.Mode == PillarMode.Strong) { r8 = r12 = sp = 2 * c + 1; p8 = p12 = 1810; psp = 400; }
                    else if (s.Mode == PillarMode.Gold) { r8 = 17; r12 = 16; sp = 18; p8 = 1200; p12 = 1800; psp = 200; }
                    else { r8 = 20; r12 = 19; sp = 21; p8 = 1200; p12 = 1800; psp = 200; }
                    if (s.Block == Block.Ring8) { Marble.Fire(host, time, r8, 180 + 9 * (s.N % 5), 8, 45); s.Wait += p8; }
                    else if (s.Block == Block.Ring12) { Marble.Fire(host, time, r12, 180, 12, 30); s.Wait += p12; }
                    else { Marble.Fire(host, time, sp, 180 + 20 * (s.N % 9), 2, 180); s.Wait += psp; }
                    break;
            }
            s.N++;
        }
    }

    internal sealed class PopOrder
    {
        public readonly double Angle, OutSpeed, ChaseSpeed;
        public readonly int OutMs;
        public PopOrder(double angle, double outSpeed, int outMs, double chaseSpeed) { Angle = angle; OutSpeed = outSpeed; OutMs = outMs; ChaseSpeed = chaseSpeed; }
    }

    internal class PopRock : Behavior
    {
        private sealed class S { public int Ms, Crack = -1; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new S(); }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            var o = Marble.OrderOf<PopOrder>(host);
            if (s == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            s.Ms += dt;
            if (s.Crack >= 0)
            {
                int c = s.Crack;
                s.Crack += dt;
                if (c < 200 && s.Crack >= 200) host.SetPresentationStyle("SetAlt1", time);
                if (c < 800 && s.Crack >= 800) Marble.Fire(host, time, 0, 0, 8, 45);
                if (s.Crack >= 1000) host.Owner.LeaveWorld(host);
                return;
            }
            if (o == null) o = new PopOrder(0, 6, 800, 3);
            if (s.Ms <= 200) return;
            if (s.Ms <= 200 + o.OutMs)
            {
                double step = o.OutSpeed * dt / 1000.0, a = o.Angle * Math.PI / 180;
                host.Move((float) (host.X + Math.Cos(a) * step), (float) (host.Y + Math.Sin(a) * step));
                host.UpdateCount++;
                return;
            }
            Entity p = host.GetNearestEntity(Marble.Range, null);
            if (s.Ms >= 3800 || p != null && p.Dist(host) <= 1.5)
            {
                s.Crack = 0;
                Marble.Sound(host, 0);
                Marble.Flash(host, 0.2f, 3, 0xFF0000);
                return;
            }
            if (p != null) Marble.MoveTo(host, p.X, p.Y, o.ChaseSpeed, dt);
        }
    }

    internal sealed class ColourOrder
    {
        public readonly int Count, Steps, BlockMs;
        public readonly double Gap, Step, Start;
        public double Cx, Cy, Radius, Speed;
        public bool OnBoss, Burst;
        public ColourOrder(int count, double gap, double step, int steps, double start, int blockMs)
        {
            Count = count; Gap = gap; Step = step; Steps = steps; Start = start; BlockMs = blockMs;
        }
    }

    internal class ColouredRock : Behavior
    {
        private sealed class S { public int Ms, Wait = 200, N, BlockMs, Colour, Burst = -1; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var o = Marble.OrderOf<ColourOrder>(host);
            var room = Marble.RoomOf(host.Owner);
            var s = new S { Colour = Marble.Colours[(room != null ? room.Random : wServer.logic.Behavior.Random).Next(Marble.Colours.Length)] };
            host.SetPresentationStyle(Marble.StyleOf(s.Colour), time);
            state = s;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            var o = Marble.OrderOf<ColourOrder>(host);
            var room = Marble.RoomOf(host.Owner);
            if (s == null || o == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            s.Ms += dt;
            if (room != null && room.Dead) { host.Owner.LeaveWorld(host); return; }
            if (s.Burst >= 0)
            {
                s.Burst += dt;
                if (s.Burst >= 600) { Marble.Fire(host, time, s.Colour, 0, 8, 45); host.Owner.LeaveWorld(host); }
                return;
            }
            if (o.Burst) { s.Burst = 0; Marble.Flash(host, 0.2f, 3, 0xFF0000); return; }
            if (o.OnBoss && room != null && room.Boss != null) Marble.Orbit(host, room.Boss.X, room.Boss.Y, o.Radius, o.Speed, 4, dt);
            else if (o.Radius > 0) Marble.Orbit(host, o.Cx, o.Cy, o.Radius, o.Speed, 4, dt);
            else Marble.MoveTo(host, o.Cx, o.Cy, 4, dt);
            s.BlockMs += dt;
            if ((s.Wait -= dt) > 0) return;
            s.Wait += 200;
            if (s.BlockMs >= o.BlockMs)
            {
                s.BlockMs -= o.BlockMs;
                s.Colour = Marble.Colours[(room != null ? room.Random : wServer.logic.Behavior.Random).Next(Marble.Colours.Length)];
                host.SetPresentationStyle(Marble.StyleOf(s.Colour), time);
                s.N = 0;
            }
            Marble.Fire(host, time, s.Colour, o.Start + o.Step * (s.N % o.Steps), o.Count, o.Gap);
            s.N++;
        }
    }

    internal sealed class CoreOrder
    {
        public readonly bool OnBoss;
        public readonly double Radius, Speed;
        public double Cx, Cy;
        public Entity Boss;
        public CoreOrder(bool onBoss, double radius, double speed) { OnBoss = onBoss; Radius = radius; Speed = speed; }
    }

    internal class MarbleCore : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var o = Marble.OrderOf<CoreOrder>(host);
            if (o == null || host.Owner == null) return;
            var room = Marble.RoomOf(host.Owner);
            if (room != null && room.Dead) { host.Owner.LeaveWorld(host); return; }
            if (o.OnBoss && o.Boss != null && o.Boss.Owner != null) Marble.Orbit(host, o.Boss.X, o.Boss.Y, o.Radius, o.Speed, 4.5, time.thisTickTimes);
            else Marble.Orbit(host, o.Cx, o.Cy, o.Radius, o.Speed, 4.5, time.thisTickTimes);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
