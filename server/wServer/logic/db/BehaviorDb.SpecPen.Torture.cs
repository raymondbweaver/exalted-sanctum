using System;
using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static State SpTorture(double wake, IStateChildren movement, params IStateChildren[] attacks)
        {
            var fight = new IStateChildren[attacks.Length + 2];
            fight[0] = movement;
            attacks.CopyTo(fight, 1);
            fight[fight.Length - 1] = new NoPlayerWithinTransition(wake + 6, "rest");
            return new State(
                new State("rest", new PlayerWithinTransition(wake, "fight")),
                new State("fight", fight));
        }

        private static State SpTortureShoved(double wake, IStateChildren movement, params IStateChildren[] attacks)
        {
            var more = new IStateChildren[attacks.Length + 1];
            attacks.CopyTo(more, 0);
            more[attacks.Length] = new DoorSwitchNear(wake, "shoved");
            return new State(SpTorture(wake, movement, more).States.Concat(new[] { CourtShoved("fight") }).ToArray<IStateChildren>());
        }

        private _ SpecPenTortureBranch = () =>
        {
            var b = Behav()
                .Init("SpecPen Detest Subject", SpTortureShoved(10, new Prioritize(new Follow(EncoreSpeed(3.5), 10, 1), new Wander(EncoreSpeed(1))),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 800),
                    new Shoot(10, 1, projectileIndex: 1, coolDown: 200)))
                .Init("SpecPen Putrid Goop", new State(new SpawnOnDeath("SpecPen Putrid Goop Death Effect", 1),
                    SpTortureShoved(10, new Wander(EncoreSpeed(0.4)),
                        new Shoot(10, 1, projectileIndex: 0, coolDown: 400))))
                .Init("SpecPen Putrid Goop Death Effect", new State(new SpecPenBurstOnce(0, 5, 72), new Decay(1600)))
                .Init("SpecPen Decrepit Alchemist", SpTortureShoved(10, new Prioritize(new Follow(EncoreSpeed(1.0), 10, 6), new Wander(EncoreSpeed(0.5))),
                    new Shoot(10, 2, 0, projectileIndex: 0, coolDown: 1200)))
                .Init("SpecPen Noxious Walker", SpTorture(7, new Wander(EncoreSpeed(0.7)), new SpecPenNoxiousWalker()))
                .Init("SpecPen Doomed Consumer", SpTorture(7, new Prioritize(new Follow(EncoreSpeed(2.0), 10, 3), new Wander(EncoreSpeed(0.5))),
                    new SpecPenDoomedConsumer()))
                .Init("SpecPen TortureBranch RNG 2", new State(new SpecPenRng2()))
                .Init("SpecPen TortureBranch Tutorial Object 1", new State(new SpecPenDispenser("Red", false)))
                .Init("SpecPen TortureBranch Tutorial Object 2", new State(new SpecPenPylon("Red", true)))
                .Init("SpecPen Alchemy Cauldron", new State(new SpecPenDispenser(null, true)));
            foreach (var c in SpecPenTorture.Colours)
            {
                b = b.Init("SpecPen " + c + " Potion Slime", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                        new Follow(EncoreSpeed(6.5), 20, 0.5), new Decay(SpecPenTorture.SlimeLifeMs)))
                    .Init("SpecPen TortureBranch Slime Dispenser " + c, new State(new SpecPenDispenser(c, false)))
                    .Init("SpecPen TortureBranch Pylon " + c, new State(new SpecPenPylon(c, false)))
                    .Init("SpecPen TortureBranch Floor Switch " + c, new State(new SpecPenFloorSwitch(c)));
            }
            return b;
        };
    }
}

namespace wServer.logic.behaviors
{
    internal static class SpecPenTorture
    {
        internal static readonly string[] Colours = { "Red", "Orange", "Yellow", "Green", "Blue", "Purple", "Pink", "Brown" };
        private static readonly string[] Short = { "R", "O", "Y", "G", "Bl", "Pu", "Pi", "Br" };
        private static readonly uint[] Argb = { 0xffff0000, 0xffff4f00, 0xffffff00, 0xff00ff00, 0xff0000ff, 0xff9d37e6, 0xffdb7093, 0xff804d11 };

        internal const int SlimeLifeMs = 120000;
        internal const int Required = 7;

        private static readonly string[][] Mixes =
        {
            new[] { "Orange", "Pink", "Red" }, new[] { "Purple", "Pink", "Red" }, new[] { "Purple", "Brown", "Red" }, new[] { "Pink", "Brown", "Red" },
            new[] { "Red", "Brown", "Orange" }, new[] { "Red", "Yellow", "Orange" }, new[] { "Yellow", "Pink", "Orange" },
            new[] { "Orange", "Green", "Yellow" }, new[] { "Orange", "Brown", "Yellow" }, new[] { "Green", "Brown", "Yellow" },
            new[] { "Yellow", "Blue", "Green" }, new[] { "Yellow", "Brown", "Green" },
            new[] { "Green", "Blue", "Blue" }, new[] { "Green", "Purple", "Blue" }, new[] { "Green", "Pink", "Blue" },
            new[] { "Red", "Blue", "Purple" }, new[] { "Red", "Pink", "Purple" }, new[] { "Orange", "Blue", "Purple" }, new[] { "Blue", "Purple", "Purple" },
            new[] { "Blue", "Pink", "Purple" }, new[] { "Blue", "Brown", "Purple" },
            new[] { "Red", "Purple", "Pink" }, new[] { "Orange", "Purple", "Pink" }, new[] { "Yellow", "Purple", "Pink" },
            new[] { "Red", "Orange", "Brown" }, new[] { "Red", "Green", "Brown" }, new[] { "Orange", "Yellow", "Brown" }, new[] { "Yellow", "Green", "Brown" },
        };

        internal static string Mix(string a, string b)
        {
            foreach (var m in Mixes)
                if ((m[0] == a && m[1] == b) || (m[0] == b && m[1] == a)) return m[2];
            return null;
        }

        internal static int Points(string colour) { return colour == "Pink" ? 2 : 1; }

        internal static int Points(World world)
        {
            ushort counter;
            if (world == null || !world.Manager.GameData.IdToObjectType.TryGetValue("SpecPen Torture Counter", out counter)) return 0;
            return world.StaticObjects.Values.Count(o => o.ObjectType == counter);
        }

        internal static string ColourOf(Entity e)
        {
            string id = e.ObjectDesc.ObjectId;
            return Colours.FirstOrDefault(c => id.EndsWith(" " + c) || id.StartsWith("SpecPen " + c + " "));
        }

        internal static string StyleShort(string colour) { return Short[Array.IndexOf(Colours, colour)]; }
        internal static uint ArgbOf(string colour) { int i = Array.IndexOf(Colours, colour); return i < 0 ? 0xffffffff : Argb[i]; }

        internal static long Ticks(Entity host, int ms) { return host.Manager.Logic.TicksFor(ms); }

        internal static void Hold(Entity e, bool on)
        {
            bool has = e.HasConditionEffect(ConditionEffects.Invulnerable);
            if (has == on) return;
            e.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = on ? -1 : 0 });
        }

        internal static bool PlayerWithin(Entity host, double dist)
        {
            return host.Owner != null && host.Owner.Players.Values.Any(p => p.HP > 0 && (p.X - host.X) * (p.X - host.X) + (p.Y - host.Y) * (p.Y - host.Y) <= dist * dist);
        }

        internal static void Shut(Entity e, bool on)
        {
            if (e.HasConditionEffect(ConditionEffects.Invincible) == on) return;
            e.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invincible, DurationMS = on ? -1 : 0 });
        }

        internal static Entity Spawn(Entity host, string name, float x, float y)
        {
            ushort type;
            if (host.Owner == null || !host.Manager.GameData.IdToObjectType.TryGetValue(name, out type)) return null;
            Entity e = Entity.Resolve(host.Manager, type);
            e.Move(x, y);
            host.Owner.EnterWorld(e);
            return e;
        }

        internal static List<Enemy> Slimes(Entity host, string colour, float x, float y, double dist)
        {
            var found = new List<Enemy>();
            if (host.Owner == null) return found;
            foreach (var c in Colours)
            {
                if (colour != null && c != colour) continue;
                ushort type;
                if (!host.Manager.GameData.IdToObjectType.TryGetValue("SpecPen " + c + " Potion Slime", out type)) continue;
                found.AddRange(host.Owner.Enemies.Values.Where(e => e.ObjectType == type && (e.X - x) * (e.X - x) + (e.Y - y) * (e.Y - y) <= dist * dist));
            }
            return found.OrderBy(e => (e.X - x) * (e.X - x) + (e.Y - y) * (e.Y - y)).ToList();
        }

        internal static void Flash(Entity host, uint argb, float period, float cycles)
        {
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, TargetId = host.Id, PosA = new Position { X = period, Y = cycles }, Color = new ARGB(argb)
            }, null);
        }

        internal static void Burst(Entity host, uint argb, float seconds)
        {
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw, TargetId = host.Id, PosA = new Position { X = host.X, Y = host.Y },
                PosB = new Position { X = host.X, Y = host.Y }, Color = new ARGB(argb), Duration = seconds
            }, null);
        }

        internal static void Trail(Entity from, Entity to, uint argb)
        {
            to.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Trail, TargetId = from.Id, PosA = new Position { X = to.X, Y = to.Y }, Color = new ARGB(argb)
            }, null);
        }

        internal static void Accept(Entity host)
        {
            host.Owner.BroadcastPacket(new PlaySoundPacket { OwnerId = host.Id, SoundId = 0 }, null);
            host.Owner.BroadcastPacket(new TextPacket
            {
                Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.ObjectId), ObjectId = host.Id, Stars = -1, BubbleTime = 1,
                Recipient = "", Text = "INPUT ACCEPTED. DEACTIVATING...", CleanText = ""
            }, null);
        }

        private const double BarsNear = 1.5, BarsAlong = 2.5;

        private static bool IsBar(World w, int x, int y)
        {
            ushort t = w.Map[x, y].ObjType;
            string id;
            return t != 0 && w.Manager.GameData.ObjectTypeToId.TryGetValue(t, out id) && (id == "SpecPen CW Hor Bs" || id == "SpecPen CW Ver Bs");
        }

        internal static List<int[]> BarsBeside(Entity sw)
        {
            var found = new List<int[]>();
            World w = sw.Owner;
            if (w == null) return found;
            for (int ty = (int)(sw.Y - BarsAlong - 1); ty <= (int)(sw.Y + BarsAlong + 1); ty++)
                for (int tx = (int)(sw.X - BarsAlong - 1); tx <= (int)(sw.X + BarsAlong + 1); tx++)
                {
                    if (tx < 0 || ty < 0 || tx >= w.Map.Width || ty >= w.Map.Height || !IsBar(w, tx, ty)) continue;
                    double dx = Math.Abs(tx + 0.5 - sw.X), dy = Math.Abs(ty + 0.5 - sw.Y);
                    if ((dx <= BarsNear && dy <= BarsAlong) || (dy <= BarsNear && dx <= BarsAlong)) found.Add(new[] { tx, ty });
                }
            return found;
        }

        internal static void OpenBars(Entity sw)
        {
            foreach (var t in BarsBeside(sw))
            {
                var open = sw.Owner.Map[t[0], t[1]].Clone();
                open.ObjType = 0;
                open.ObjectDesc = null;
                sw.Owner.Map[t[0], t[1]] = open;
            }
        }

        internal const double LabHalf = 13.5;
        internal const int BringMs = 1840;
        internal const int PylonsGoMs = 11190;

        private static bool InLab(Entity e, double hx, double hy) { return Math.Abs(e.X - hx) <= LabHalf && Math.Abs(e.Y - hy) <= LabHalf; }

        private static bool IsMachine(Entity e, bool pylons)
        {
            string id = e.ObjectDesc?.ObjectId;
            if (id == null) return false;
            if (pylons) return id.StartsWith("SpecPen TortureBranch Pylon ", StringComparison.Ordinal);
            return id.StartsWith("SpecPen TortureBranch Slime Dispenser ", StringComparison.Ordinal) || id == "SpecPen Alchemy Cauldron" ||
                id == "SpecPen Temporary Minimap Icon";
        }

        internal static int ClearLab(Entity boss, double hx, double hy, bool pylons)
        {
            World w = boss.Owner;
            if (w == null) return 0;
            var gone = w.Enemies.Values.Cast<Entity>().Concat(w.StaticObjects.Values)
                .Where(e => e != boss && ((IsMachine(e, pylons) && InLab(e, hx, hy)) || (!pylons && IsSlime(e)))).ToList();
            foreach (var e in gone) w.LeaveWorld(e);
            return gone.Count;
        }

        private static bool IsSlime(Entity e)
        {
            string id = e.ObjectDesc?.ObjectId;
            return id != null && id.StartsWith("SpecPen ", StringComparison.Ordinal) && id.EndsWith(" Potion Slime", StringComparison.Ordinal);
        }

        internal static int BringPlayers(Entity boss, double hx, double hy)
        {
            World w = boss.Owner;
            if (w == null) return 0;
            var inside = w.Players.Values.Where(p => InLab(p, hx, hy)).OrderBy(p => (p.X - hx) * (p.X - hx) + (p.Y - hy) * (p.Y - hy)).FirstOrDefault();
            float x = inside != null ? inside.X : (float)hx, y = inside != null ? inside.Y : (float)hy;
            int moved = 0;
            foreach (var p in w.Players.Values.Where(p => !InLab(p, hx, hy)).ToList())
            {
                p.ServerTeleport(x, y);
                moved++;
            }
            return moved;
        }
    }

    internal static class SpecPenTortureBar
    {
        internal const string Title = "Objective: Disable Pylons!";
        internal const int TutorialSteps = 1, TutorialBarMs = 3130, BranchBarMs = 8000;
        internal const double SightTiles = 15;

        private sealed class Bar
        {
            public long LastTick = -1;
            public bool Seen, BranchDue;
            public int Max, Value;
            public readonly HashSet<int> Told = new HashSet<int>();
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, Bar> bars =
            new System.Runtime.CompilerServices.ConditionalWeakTable<World, Bar>();

        private static Bar Of(World w) { return bars.GetValue(w, _ => new Bar()); }

        internal static int MaxOf(World w) { return w == null ? 0 : Of(w).Max; }
        internal static int ValueOf(World w) { return w == null ? 0 : Of(w).Value; }

        internal static void Tick(Entity host, RealmTime time)
        {
            World w = host.Owner;
            if (w == null) return;
            Bar b = Of(w);
            if (b.LastTick == time.tickCount || b.Max == 0) return;
            b.LastTick = time.tickCount;
            foreach (var p in w.Players.Values)
                if (b.Told.Add(p.Id)) Send(p, b, true);
        }

        internal static void TutorialSeen(Entity host, RealmTime time)
        {
            World w = host.Owner;
            Bar b = Of(w);
            if (b.Seen) return;
            b.Seen = true;
            w.Timers.Add(new WorldTimer(TutorialBarMs, (ww, t) => { if (b.Max == 0) Show(ww, b, TutorialSteps); }));
        }

        internal static void TutorialDone(Entity host, RealmTime time)
        {
            World w = host.Owner;
            Bar b = Of(w);
            b.Seen = true;
            if (b.Max == SpecPenTorture.Required) return;
            if (b.Max != TutorialSteps) Show(w, b, TutorialSteps);
            Step(w, b, TutorialSteps);
            if (b.BranchDue) return;
            b.BranchDue = true;
            w.Timers.Add(new WorldTimer(BranchBarMs, (ww, t) => { if (b.Max != SpecPenTorture.Required) Show(ww, b, SpecPenTorture.Required); }));
        }

        internal static void Points(World w)
        {
            Bar b = Of(w);
            b.Seen = true;
            if (b.Max != SpecPenTorture.Required) Show(w, b, SpecPenTorture.Required);
            Step(w, b, Math.Min(SpecPenTorture.Points(w), SpecPenTorture.Required));
        }

        private static void Show(World w, Bar b, int max)
        {
            b.Max = max;
            b.Value = 0;
            b.Told.Clear();
            foreach (var p in w.Players.Values) { b.Told.Add(p.Id); Send(p, b, true); }
        }

        private static void Step(World w, Bar b, int value)
        {
            while (b.Value < value)
            {
                b.Value++;
                foreach (var p in w.Players.Values) Send(p, b, false);
            }
        }

        private static void Send(Player p, Bar b, bool fresh)
        {
            if (p.Client == null) return;
            p.Client.SendPacket(new TypedNotificationPacket
            {
                Type = NoticeType.ProgressBar, Flag = (byte)(fresh ? 0x2a : 0x28), Text = fresh ? Title : "", A = b.Max, B = b.Value
            });
        }
    }

    internal class SpecPenDispenser : Behavior
    {
        private const int SlimeAfterMs = 350, ResetAfterMs = 1350, MixMs = 1000, FullMs = 600;
        internal const double DispenserNear = 6, CauldronOpen = 2, CauldronClose = 3;
        private readonly string colour;
        private readonly bool cauldron;

        public SpecPenDispenser(string colour, bool cauldron)
        {
            this.colour = colour;
            this.cauldron = cauldron;
        }

        private enum Phase { Closed, Open, Spent }

        private sealed class Run
        {
            public Phase Phase;
            public long SlimeAt, FullAt;
            public string Out;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (colour != null) host.SetPresentationStyle(colour, time);
            SpecPenTorture.Shut(host, true);
            state = new Run { Phase = Phase.Closed };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = state as Run;
            var en = host as Enemy;
            if (r == null || en == null || host.Owner == null) return;
            long now = time.tickCount;
            if (r.Phase != Phase.Spent && en.HP <= 1)
            {
                SpecPenTorture.Shut(host, true);
                r.Phase = Phase.Spent;
                if (cauldron) Absorb(host, r, now, time);
                else
                {
                    SpecPenTorture.Flash(host, SpecPenTorture.ArgbOf(colour), 1.0f, 1);
                    SpecPenTorture.Burst(host, SpecPenTorture.ArgbOf(colour), 0.4f);
                    r.Out = colour;
                    r.SlimeAt = now + SpecPenTorture.Ticks(host, SlimeAfterMs);
                    r.FullAt = now + SpecPenTorture.Ticks(host, ResetAfterMs);
                }
                return;
            }
            switch (r.Phase)
            {
                case Phase.Closed:
                    if (!SpecPenTorture.PlayerWithin(host, cauldron ? CauldronOpen : DispenserNear)) return;
                    SpecPenTorture.Flash(host, 0xffffffff, 0.6f, 1);
                    SpecPenTorture.Shut(host, false);
                    r.Phase = Phase.Open;
                    return;
                case Phase.Open:
                    if (SpecPenTorture.PlayerWithin(host, cauldron ? CauldronClose : DispenserNear)) return;
                    SpecPenTorture.Shut(host, true);
                    r.Phase = Phase.Closed;
                    return;
                default:
                    if (r.Out != null && now >= r.SlimeAt)
                    {
                        if (cauldron) { host.SetPresentationStyle("", time); SpecPenTorture.Burst(host, SpecPenTorture.ArgbOf(r.Out), 0.6f); }
                        SpecPenTorture.Spawn(host, "SpecPen " + r.Out + " Potion Slime", host.X, host.Y);
                        r.Out = null;
                    }
                    if (cauldron && r.Out != null && now >= r.SlimeAt - SpecPenTorture.Ticks(host, FullMs))
                        host.SetPresentationStyle(SpecPenTorture.StyleShort(r.Out) + "F", time);
                    if (r.Out != null || now < r.FullAt) return;
                    SpecPenTorture.Flash(host, 0xff000000, 4.0f, 5);
                    en.HP = en.MaxHP;
                    host.UpdateCount++;
                    r.Phase = Phase.Closed;
                    return;
            }
        }

        private static void Absorb(Entity host, Run r, long now, RealmTime time)
        {
            SpecPenTorture.Flash(host, 0xffffffff, 0.2f, 4);
            var near = SpecPenTorture.Slimes(host, null, host.X, host.Y, 10);
            for (int i = 0; i < near.Count && r.Out == null; i++)
                for (int j = i + 1; j < near.Count && r.Out == null; j++)
                {
                    string mixed = SpecPenTorture.Mix(SpecPenTorture.ColourOf(near[i]), SpecPenTorture.ColourOf(near[j]));
                    if (mixed == null) continue;
                    foreach (var s in new[] { near[i], near[j] })
                    {
                        SpecPenTorture.Trail(s, host, 0xffffffff);
                        host.Owner.LeaveWorld(s);
                    }
                    r.Out = mixed;
                }
            if (r.Out != null) host.SetPresentationStyle(SpecPenTorture.StyleShort(r.Out) + "M", time);
            r.SlimeAt = now + SpecPenTorture.Ticks(host, MixMs + FullMs);
            r.FullAt = r.SlimeAt + SpecPenTorture.Ticks(host, 1000);
        }
    }

    internal class SpecPenPylon : Behavior
    {
        private const double Reach = 1.5;
        private readonly string colour;
        private readonly bool tutorial;

        public SpecPenPylon(string colour, bool tutorial)
        {
            this.colour = colour;
            this.tutorial = tutorial;
        }

        private sealed class Run { public int Step; public long At; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.SetPresentationStyle("Set" + colour, time);
            SpecPenTorture.Hold(host, true);
            state = new Run();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = state as Run;
            if (r == null || host.Owner == null) return;
            long now = time.tickCount;
            SpecPenTortureBar.Tick(host, time);
            if (tutorial && r.Step == 0 && host.GetNearestEntity(SpecPenTortureBar.SightTiles, null) != null) SpecPenTortureBar.TutorialSeen(host, time);
            if (r.Step == 0)
            {
                var slime = SpecPenTorture.Slimes(host, colour, host.X, host.Y, Reach).FirstOrDefault();
                if (slime == null) return;
                uint argb = SpecPenTorture.ArgbOf(colour);
                SpecPenTorture.Trail(slime, host, argb);
                host.Owner.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Potion, TargetId = host.Id, Color = new ARGB(argb) }, null);
                host.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.AreaBlast, TargetId = host.Id, PosA = new Position { X = 1, Y = 0 }, Color = new ARGB(argb)
                }, null);
                host.Owner.BroadcastPacket(new NotificationPacket { ObjectId = slime.Id, Text = "+50", Color = new ARGB(argb) }, null);
                host.Owner.LeaveWorld(slime);
                SpecPenTorture.Accept(host);
                if (tutorial) SpecPenTortureBar.TutorialDone(host, time);
                else
                {
                    for (int i = 0; i < SpecPenTorture.Points(colour); i++) SpecPenTorture.Spawn(host, "SpecPen Torture Counter", host.X, host.Y);
                    SpecPenTortureBar.Points(host.Owner);
                }
                (host.Owner as wServer.realm.worlds.SpectralPenitentiary)?.PylonAccepted(tutorial);
                r.Step = 1;
                r.At = now + SpecPenTorture.Ticks(host, 200);
            }
            else if (r.Step == 1 && now >= r.At)
            {
                host.SetPresentationStyle("End" + colour, time);
                r.Step = 2;
                r.At = now + SpecPenTorture.Ticks(host, 600);
            }
            else if (r.Step == 2 && now >= r.At)
            {
                host.SetPresentationStyle(colour, time);
                r.Step = 3;
            }
        }
    }

    internal class SpecPenFloorSwitch : Behavior
    {
        private readonly string colour;

        public SpecPenFloorSwitch(string colour)
        {
            this.colour = colour;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.SetPresentationStyle(colour, time);
            SpecPenTorture.Hold(host, true);
            state = 0L;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            long at = state is long ? (long)state : 0L;
            if (at < 0 || host.Owner == null) return;
            if (at == 0)
            {
                if (SpecPenTorture.Slimes(host, colour, host.X, host.Y, 1.0).Count == 0) return;
                SpecPenTorture.Accept(host);
                SpecPenTorture.OpenBars(host);
                state = time.tickCount + SpecPenTorture.Ticks(host, 1000);
                return;
            }
            if (time.tickCount < at) return;
            host.SetPresentationStyle("Off", time);
            state = -1L;
        }
    }

    internal class SpecPenRng2 : Behavior
    {
        private static readonly string[] Seen = { "Red", "Yellow", "Blue" };

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state != null || host.Owner == null) return;
            state = true;
            SpecPenTorture.Spawn(host, "SpecPen TortureBranch Slime Dispenser " + Seen[Random.Next(Seen.Length)], host.X, host.Y);
            host.Owner.LeaveWorld(host);
        }
    }

    internal class SpecPenBurstOnce : Behavior
    {
        private readonly int id, count;
        private readonly double gap;

        public SpecPenBurstOnce(int id, int count, double gap)
        {
            this.id = id;
            this.count = count;
            this.gap = gap;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state != null) return;
            state = true;
            LibraryShots.Fire(host, id, host.X, host.Y, Random.Next(360), time, count, gap);
        }
    }

    internal class SpecPenNoxiousWalker : Behavior
    {
        private const int AimedMs = 3200, BurstMs = 1200, Beat = 200;

        private sealed class Run { public long Start, Next; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Run { Start = time.tickCount, Next = time.tickCount };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = state as Run;
            if (r == null || time.tickCount < r.Next) return;
            var p = host.GetNearestEntity(10, null);
            long beat = SpecPenTorture.Ticks(host, Beat), cycle = SpecPenTorture.Ticks(host, AimedMs + BurstMs);
            int step = (int)(((time.tickCount - r.Start) % cycle) / beat);
            r.Next = time.tickCount + beat;
            if (p == null) return;
            double aim = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
            int ms = step * Beat;
            if (ms < AimedMs)
            {
                if (ms % 600 == 0) LibraryShots.Fire(host, 0, host.X, host.Y, aim, time, 2, 20);
                if (ms % 2000 == 0) LibraryShots.Fire(host, 2, host.X, host.Y, aim, time, 8, 45);
                return;
            }
            for (int i = 0; i < 3; i++) LibraryShots.Fire(host, 1, host.X, host.Y, Random.Next(360), time);
        }
    }

    internal class SpecPenDoomedConsumer : Behavior
    {
        private const int VolleyMs = 7000, PauseMs = 3500, WaveMs = 6000, Beat = 200;

        private sealed class Run { public long Start, Next; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Run { Start = time.tickCount, Next = time.tickCount };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = state as Run;
            if (r == null || time.tickCount < r.Next) return;
            var p = host.GetNearestEntity(10, null);
            long beat = SpecPenTorture.Ticks(host, Beat), cycle = SpecPenTorture.Ticks(host, VolleyMs + PauseMs + WaveMs);
            int ms = (int)(((time.tickCount - r.Start) % cycle) / beat) * Beat;
            r.Next = time.tickCount + beat;
            if (p == null) return;
            double aim = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
            if (ms < VolleyMs)
            {
                if (ms % 600 == 0) LibraryShots.Fire(host, 0, host.X, host.Y, aim, time, 3, 5);
                if (ms % 1600 == 800) LibraryShots.Fire(host, 0, host.X, host.Y, aim, time, 8, 45);
                return;
            }
            if (ms < VolleyMs + PauseMs) return;
            int k = (ms - VolleyMs - PauseMs) / Beat;
            LibraryShots.Fire(host, 0, host.X, host.Y, aim, time, 3, 0);
            LibraryShots.Fire(host, 1, host.X, host.Y, aim - 13 + 20 * k + 120, time, 3, 120);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
