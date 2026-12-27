using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using db;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal static class MurcianRoom
    {
        public const double Reach = 40;

        public static Position Centre(Entity host)
        {
            var anchor = host.GetNearestEntity(Reach, (ushort?)host.Manager.GameData.IdToObjectType["SpecPen Murcian Anchor"]);
            if (anchor != null) return new Position { X = anchor.X, Y = anchor.Y };
            var e = host as Enemy;
            return e != null ? e.SpawnPoint : new Position { X = host.X, Y = host.Y };
        }
    }

    internal class MurcianPlace : Behavior
    {
        private readonly string child, childState;
        private readonly float[] spots;
        private readonly int atMs, periodMs, times, throwMs;
        private readonly float random;

        private sealed class Due { public int Left, Done; }

        public MurcianPlace(string child, string childState, float[] spots, int atMs = 0, int periodMs = 0, int times = 1, int throwMs = 0,
            float random = 0)
        {
            this.child = child;
            this.childState = childState;
            this.spots = spots ?? new[] { 0f, 0f };
            this.atMs = atMs;
            this.periodMs = periodMs;
            this.times = times;
            this.throwMs = throwMs;
            this.random = random;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Due { Left = atMs };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var due = state as Due;
            if (due == null || due.Done >= times) return;
            due.Left -= time.thisTickTimes;
            if (due.Left > 0) return;
            due.Done++;
            due.Left += periodMs;
            var c = MurcianRoom.Centre(host);
            if (random > 0)
            {
                double a = Random.NextDouble() * 2 * Math.PI, r = Math.Sqrt(Random.NextDouble()) * random;
                Put(host, c.X + (float)(r * Math.Cos(a)), c.Y + (float)(r * Math.Sin(a)));
                return;
            }
            if (random < 0)
            {
                int k = Random.Next(spots.Length / 2) * 2;
                Put(host, c.X + spots[k], c.Y + spots[k + 1]);
                return;
            }
            for (int i = 0; i + 1 < spots.Length; i += 2)
                Put(host, c.X + spots[i], c.Y + spots[i + 1]);
        }

        private void Put(Entity host, float x, float y)
        {
            var world = host.Owner;
            if (world == null) return;
            if (throwMs <= 0) { Enter(host, world, x, y); return; }
            world.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall, Color = new ARGB(host.Manager.GameData.IdToObjectType[child]), TargetId = host.Id,
                PosA = new Position { X = x, Y = y }, PosB = new Position { X = host.X, Y = host.Y }, Duration = throwMs / 1000f
            }, null);
            world.Timers.Add(new WorldTimer(throwMs, (w, t) => { if (host.Owner == w) Enter(host, w, x, y); }));
        }

        private void Enter(Entity host, World world, float x, float y)
        {
            Entity e = Entity.Resolve(world.Manager, child);
            e.Move(x, y);
            var en = e as Enemy;
            if (en != null) { en.Home = new Position { X = x, Y = y }; en.Maker = host as Enemy; }
            world.EnterWorld(e);
            if (childState == null) return;
            var st = world.Manager.Behaviors.Definitions[e.ObjectType].Item1.Find(childState);
            if (st != null) e.SwitchTo(st);
        }
    }

    internal class MurcianClear : Behavior
    {
        private readonly string[] names;
        private ushort[] types;

        public MurcianClear(params string[] names)
        {
            this.names = names;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var world = host.Owner;
            if (world == null) return;
            if (types == null) types = names.Select(n => host.Manager.GameData.IdToObjectType[n]).ToArray();
            foreach (var t in types)
                foreach (var e in host.GetNearestEntities(MurcianRoom.Reach, (ushort?)t).ToList())
                    if (e != host) world.LeaveWorld(e);
            foreach (var s in world.StaticObjects.Values.Where(s => types.Contains(s.ObjectType) && s.Dist(host) < MurcianRoom.Reach).ToList())
                world.LeaveWorld(s);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class MurcianCircle : Behavior
    {
        private readonly double degPerSec, radiusPerSec, maxRadius;

        public MurcianCircle(double degPerSec, double radiusPerSec = 0, double maxRadius = 99)
        {
            this.degPerSec = degPerSec;
            this.radiusPerSec = radiusPerSec;
            this.maxRadius = maxRadius;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = MurcianRoom.Centre(host);
            double dx = host.X - c.X, dy = host.Y - c.Y, dt = time.thisTickTimes / 1000.0;
            double r = Math.Sqrt(dx * dx + dy * dy);
            if (r < 0.01) return;
            double a = Math.Atan2(dy, dx) + degPerSec * Math.PI / 180 * dt;
            r = Math.Min(maxRadius, r + radiusPerSec * dt);
            host.Move(c.X + (float)(r * Math.Cos(a)), c.Y + (float)(r * Math.Sin(a)));
            host.UpdateCount++;
        }
    }

    internal class MurcianSlide : Behavior
    {
        private readonly double speed, angle;

        public MurcianSlide(double speed, double angle)
        {
            this.speed = speed;
            this.angle = angle * Math.PI / 180;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            double d = speed * time.thisTickTimes / 1000.0;
            host.Move(host.X + (float)(d * Math.Cos(angle)), host.Y + (float)(d * Math.Sin(angle)));
            host.UpdateCount++;
        }
    }

    internal class MurcianAoe : Behavior
    {
        private readonly float radius;
        private readonly int damage, effectMs, periodMs, offsetMs;
        private readonly ConditionEffectIndex effect;
        private readonly uint color;

        public MurcianAoe(float radius, int damage, ConditionEffectIndex effect = ConditionEffectIndex.Nothing, int effectMs = 0,
            uint color = 0xffffff, int periodMs = 0, int offsetMs = 0)
        {
            this.radius = radius;
            this.damage = damage;
            this.effect = effect;
            this.effectMs = effectMs;
            this.color = color;
            this.periodMs = periodMs;
            this.offsetMs = offsetMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = offsetMs;
            if (periodMs == 0 && offsetMs == 0) Blast(host);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (periodMs == 0 || !(state is int)) return;
            int left = (int)state - time.thisTickTimes;
            if (left <= 0) { Blast(host); left += periodMs; }
            state = left;
        }

        private void Blast(Entity host)
        {
            var w = host.Owner;
            if (w == null) return;
            var at = new Position { X = host.X, Y = host.Y };
            w.BroadcastPacket(new AOEPacket
            {
                Position = at, Radius = radius, Damage = (ushort)damage, Effects = effect, EffectDuration = effectMs / 1000f,
                OriginType = host.ObjectType, Color = (int)color
            }, null);
            w.FoesAOE(at, radius, p =>
            {
                if (damage > 0) p.Damage(damage, host as Character, false);
                if (effect != ConditionEffectIndex.Nothing)
                    (p as Entity)?.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = effectMs });
            });
        }
    }

    internal class MurcianSay : Behavior
    {
        private readonly int atMs;
        private readonly string text;
        private readonly string party, hard;

        public MurcianSay(int atMs, string text, string party = null, string hard = null)
        {
            this.atMs = atMs;
            this.text = text;
            this.party = party;
            this.hard = hard;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = atMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!(state is int)) return;
            int left = (int)state - time.thisTickTimes;
            if (left > 0) { state = left; return; }
            state = null;
            string line = hard != null && SpecPenHard.Is(host) ? hard : party != null && host.Owner.Players.Count > 1 ? party : text;
            var packet = new TextPacket
            {
                Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.ObjectId), ObjectId = host.Id, Stars = -1, BubbleTime = 5,
                Recipient = "", Text = line, CleanText = ""
            };
            foreach (Player p in host.Owner.PlayersCollision.HitTest(host.X, host.Y, MurcianRoom.Reach).OfType<Player>())
                if (host.Dist(p) < MurcianRoom.Reach)
                    p.Client.SendPacket(packet);
        }
    }

    internal class MurcianChain : Behavior
    {
        internal const string Line = "SpecPen Murcian Chain Line";
        private const double Out = 13;
        private readonly int firstMs, minMs, maxMs;
        private readonly string[] states;

        public MurcianChain(int firstMs, int minMs, int maxMs, params string[] states)
        {
            this.firstMs = firstMs;
            this.minMs = minMs;
            this.maxMs = maxMs;
            this.states = states;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = firstMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var world = host.Owner;
            if (world == null || !(state is int)) return;
            int left = (int)state - time.thisTickTimes;
            if (left <= 0)
            {
                left += minMs + (maxMs > minMs ? Random.Next(maxMs - minMs + 1) : 0);
                var c = MurcianRoom.Centre(host);
                double a = Math.Atan2(host.Y - c.Y, host.X - c.X);
                var e = Entity.Resolve(world.Manager, Line);
                e.Move(c.X + (float)(Out * Math.Cos(a)), c.Y + (float)(Out * Math.Sin(a)));
                world.EnterWorld(e);
                var st = world.Manager.Behaviors.Definitions[e.ObjectType].Item1.Find(states[Random.Next(states.Length)]);
                if (st != null) e.SwitchTo(st);
            }
            state = left;
        }
    }

    internal class MurcianChainShots : Behavior
    {
        private const int EveryMs = 200;
        private readonly int cuff, chain, chains, companion;
        private readonly bool companionWithCuff;

        private sealed class Fired { public int Ms, Volleys; }

        public MurcianChainShots(int cuff, int chain, int chains, int companion, bool companionWithCuff)
        {
            this.cuff = cuff;
            this.chain = chain;
            this.chains = chains;
            this.companion = companion;
            this.companionWithCuff = companionWithCuff;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Fired();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fired;
            if (f == null || host.Owner == null) return;
            f.Ms += time.thisTickTimes;
            if (f.Volleys > chains) { host.Owner.LeaveWorld(host); return; }
            if (f.Volleys * EveryMs > f.Ms - time.thisTickTimes) return;
            var c = MurcianRoom.Centre(host);
            double angle = Math.Atan2(c.Y - host.Y, c.X - host.X) * 180 / Math.PI;
            if (f.Volleys > 0 || companionWithCuff) TdFire.First(host, time, companion, angle, 1, 0);
            TdFire.First(host, time, f.Volleys == 0 ? cuff : chain, angle, 1, 0);
            f.Volleys++;
        }
    }

    internal class MurcianDecoys : Behavior
    {
        internal const string Line = "You'll suffer the same fate as your pathetic decoys when I get to you!";
        private const int SayAgainMs = 5000;

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner;
            if (w == null) return;
            int quiet = state is int ? Math.Max(0, (int)state - time.thisTickTimes) : 0;
            var decoys = w.StaticObjects.Values.Where(o => (o is Decoy || (o as Creep)?.Decoy == true) && host.Dist(o) < MurcianRoom.Reach).ToList();
            foreach (var d in decoys)
            {
                var creep = d as Creep;
                if (creep != null) creep.Decoy = false;
                else w.LeaveWorld(d);
            }
            if (decoys.Count > 0 && quiet == 0)
            {
                quiet = SayAgainMs;
                Vault.Say(host, Line);
            }
            state = quiet;
        }
    }

    internal static class MurcianFloorTiles
    {
        public const double Radius = 14.2;

        public static List<Tuple<int, int, double>> Of(World w, Position c)
        {
            var list = new List<Tuple<int, int, double>>();
            var tiles = w.Manager.GameData.Tiles;
            int r = (int)Math.Ceiling(Radius) + 1;
            for (int x = (int)c.X - r; x <= (int)c.X + r; x++)
                for (int y = (int)c.Y - r; y <= (int)c.Y + r; y++)
                {
                    if (x < 0 || y < 0 || x >= w.Map.Width || y >= w.Map.Height) continue;
                    double d = Math.Sqrt((x + 0.5 - c.X) * (x + 0.5 - c.X) + (y + 0.5 - c.Y) * (y + 0.5 - c.Y));
                    TileDesc desc;
                    ushort id = w.Map[x, y].TileId;
                    if (d > Radius || id == 0xff || !tiles.TryGetValue(id, out desc) || desc.NoWalk) continue;
                    list.Add(Tuple.Create(x, y, d));
                }
            return list;
        }
    }

    internal class MurcianFloor : Behavior
    {
        private static readonly ConditionalWeakTable<World, Dictionary<int, ushort>> Covered = new ConditionalWeakTable<World, Dictionary<int, ushort>>();
        private readonly string ground;
        private readonly int atMs;

        public MurcianFloor(string ground, int atMs)
        {
            this.ground = ground;
            this.atMs = atMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = atMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!(state is int)) return;
            int left = (int)state - time.thisTickTimes;
            if (left > 0) { state = left; return; }
            state = null;
            var w = host.Owner;
            if (w?.Map == null) return;
            var c = MurcianRoom.Centre(host);
            var covered = Covered.GetOrCreateValue(w);
            ushort type = 0;
            if (ground != null)
            {
                type = w.Manager.GameData.IdToTileType[ground];
                w.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Overlay, Color = new ARGB(30u << 24), Duration = 3.2f }, null);
            }
            foreach (var t in MurcianFloorTiles.Of(w, c))
            {
                int x = t.Item1, y = t.Item2, key = (x << 16) | y;
                ushort to;
                if (ground != null)
                {
                    if (covered.ContainsKey(key) || w.Map[x, y].TileId == type) continue;
                    covered[key] = w.Map[x, y].TileId;
                    to = type;
                }
                else if (!covered.TryGetValue(key, out to)) continue;
                else covered.Remove(key);
                int delay = 1 + (int)(t.Item3 * 110) + Random.Next(700);
                ushort ground2 = to;
                w.Timers.Add(new WorldTimer(delay, (world, _) =>
                {
                    if (world.Map == null) return;
                    var tile = world.Map[x, y].Clone();
                    tile.TileId = ground2;
                    world.Map[x, y] = tile;
                }));
            }
        }
    }

    internal class MurcianConveyor : Behavior
    {
        private readonly string ground;
        private readonly int atMs;
        private readonly double band;

        public MurcianConveyor(string ground, int atMs, double band)
        {
            this.ground = ground;
            this.atMs = atMs;
            this.band = band;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = atMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!(state is int)) return;
            int left = (int)state - time.thisTickTimes;
            if (left > 0) { state = left; return; }
            var w = host.Owner;
            if (w?.Map == null) { state = null; return; }
            var c = MurcianRoom.Centre(host);
            ushort type = w.Manager.GameData.IdToTileType[ground];
            var was = new Dictionary<int, ushort>();
            foreach (var t in MurcianFloorTiles.Of(w, c))
            {
                int x = t.Item1, y = t.Item2;
                if (Math.Abs(y + 0.5 - c.Y) > band || w.Map[x, y].TileId == type) continue;
                was[(x << 16) | y] = w.Map[x, y].TileId;
                Set(w, x, y, type);
            }
            state = was;
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            var was = state as Dictionary<int, ushort>;
            state = null;
            var w = host.Owner;
            if (was == null || w?.Map == null) return;
            foreach (var kv in was) Set(w, kv.Key >> 16, kv.Key & 0xffff, kv.Value);
        }

        private static void Set(World w, int x, int y, ushort id)
        {
            var tile = w.Map[x, y].Clone();
            tile.TileId = id;
            w.Map[x, y] = tile;
        }

        internal static int Count(Entity host, string ground)
        {
            var w = host.Owner;
            ushort type;
            if (w?.Map == null || !w.Manager.GameData.IdToTileType.TryGetValue(ground, out type)) return 0;
            return MurcianFloorTiles.Of(w, MurcianRoom.Centre(host)).Count(t => w.Map[t.Item1, t.Item2].TileId == type);
        }
    }

    internal class MurcianHop : Behavior
    {
        private const double Speed = 13.5;
        private const int HopMs = 300;
        private readonly int[] atMs;

        private sealed class Jump { public int Clock, Next, Left; public double Dx, Dy; }

        public MurcianHop(params int[] atMs)
        {
            this.atMs = atMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Jump();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var j = state as Jump;
            if (j == null) return;
            j.Clock += time.thisTickTimes;
            if (j.Left <= 0 && j.Next < atMs.Length && j.Clock >= atMs[j.Next])
            {
                j.Next++;
                var p = host.GetNearestEntity(20, null);
                if (p != null)
                {
                    double dx = p.X - host.X, dy = p.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
                    double a = d > 0.1 ? Math.Atan2(dy, dx) : Random.NextDouble() * 2 * Math.PI;
                    j.Dx = Math.Cos(a);
                    j.Dy = Math.Sin(a);
                    j.Left = HopMs;
                }
            }
            if (j.Left <= 0) return;
            int step = Math.Min(j.Left, time.thisTickTimes);
            j.Left -= step;
            double s = Speed * step / 1000;
            host.ValidateAndMove(host.X + (float)(j.Dx * s), host.Y + (float)(j.Dy * s));
            host.UpdateCount++;
        }
    }

    internal class MurcianMarks : Behavior
    {
        private readonly int atMs, forMs;
        private readonly Func<double, double, bool> where;
        private readonly bool column;

        private sealed class Shown { public int Clock; public bool Done; public readonly List<Entity> Marks = new List<Entity>(); }

        public MurcianMarks(int atMs, int forMs, Func<double, double, bool> where)
        {
            this.atMs = atMs;
            this.forMs = forMs;
            this.where = where;
        }

        public MurcianMarks()
        {
            forMs = int.MaxValue;
            where = (x, y) => Math.Abs(x) < 0.5 && Math.Abs(y) < 8.5;
            column = true;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Shown();
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            var s = state as Shown;
            if (s != null) Clear(s);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Shown;
            if (s == null || host.Owner == null) return;
            s.Clock += time.thisTickTimes;
            if (!s.Done && s.Clock >= atMs)
            {
                s.Done = true;
                var w = host.Owner;
                var c = MurcianRoom.Centre(host);
                foreach (var tile in MurcianFloorTiles.Of(w, c))
                {
                    float x = tile.Item1 + 0.5f, y = tile.Item2 + 0.5f;
                    if (!where(x - (column ? host.X : c.X), y - (column ? host.Y : c.Y))) continue;
                    var m = Entity.Resolve(w.Manager, MurcianWheel.Mark);
                    m.Move(x, y);
                    w.EnterWorld(m);
                    s.Marks.Add(m);
                }
            }
            else if (s.Marks.Count > 0 && s.Clock - atMs >= forMs) Clear(s);
        }

        private static void Clear(Shown s)
        {
            foreach (var m in s.Marks)
                if (m.Owner != null) m.Owner.LeaveWorld(m);
            s.Marks.Clear();
        }
    }

    internal class MurcianWheel : Behavior
    {
        public const string Mark = "SpecPen Tile Overlay Indicator";
        private static readonly int[] Steps = { 0, 420, 840, 1260, 1680, 2100, 2520, 2940, 3360, 3990, 4620, 5250 };
        private const int StopMs = 5880, FireMs = 7880, VolleyMs = 410, Volleys = 5, TurnMs = 9980;
        private readonly int projectile, count, firstMs;
        private readonly double gap;

        internal sealed class Turn
        {
            public int Clock, Index, Next, Safe;
            public readonly List<Entity> Marks = new List<Entity>();
            public List<Tuple<int, int, double>> Tiles;
        }

        public MurcianWheel(int projectile, int count, double gap, int firstMs)
        {
            this.projectile = projectile;
            this.count = count;
            this.gap = gap;
            this.firstMs = firstMs;
        }

        public static int SectorOf(double dx, double dy)
        {
            double deg = Math.Atan2(dy, dx) * 180 / Math.PI;
            if (deg < 0) deg += 360;
            return Math.Min(5, (int)(deg / 60));
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Turn();
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            var t = state as Turn;
            if (t != null) Show(host, t, s => false, false);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var t = state as Turn;
            if (t == null || host.Owner == null) return;
            t.Clock += time.thisTickTimes;
            while (true)
            {
                int start = firstMs + t.Index * TurnMs;
                int at = t.Next < Steps.Length ? Steps[t.Next] : t.Next == Steps.Length ? StopMs
                    : t.Next <= Steps.Length + Volleys ? FireMs + VolleyMs * (t.Next - Steps.Length - 1) : TurnMs;
                if (t.Clock < start + at) return;
                if (t.Next == 0) t.Safe = Random.Next(3);
                if (t.Next < Steps.Length)
                {
                    int a = ((t.Safe - (Steps.Length - 1 - t.Next)) % 3 + 3) % 3;
                    Show(host, t, s => s % 3 == a, false);
                }
                else if (t.Next == Steps.Length)
                    Show(host, t, s => s % 3 != t.Safe, true);
                else if (t.Next <= Steps.Length + Volleys)
                    Fire(host, time, t.Safe);
                else
                {
                    t.Index++;
                    t.Next = 0;
                    continue;
                }
                t.Next++;
            }
        }

        private void Fire(Entity host, RealmTime time, int safe)
        {
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(projectile);
            if (desc == null) return;
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
            for (int s = 0; s < 6; s++)
                if (s % 3 != safe)
                    DazedVolley.Send(host, desc, dmg, time, new Position { X = host.X, Y = host.Y }, s * Math.PI / 3, gap * Math.PI / 180, count);
        }

        internal static void Show(Entity host, Turn t, Func<int, bool> red, bool centre)
        {
            var w = host.Owner;
            if (w == null) return;
            foreach (var m in t.Marks)
                if (m.Owner != null) m.Owner.LeaveWorld(m);
            t.Marks.Clear();
            var c = MurcianRoom.Centre(host);
            if (t.Tiles == null) t.Tiles = MurcianFloorTiles.Of(w, c);
            foreach (var tile in t.Tiles)
            {
                if (tile.Item3 < 1 ? !centre : !red(SectorOf(tile.Item1 + 0.5 - c.X, tile.Item2 + 0.5 - c.Y))) continue;
                var m = Entity.Resolve(w.Manager, Mark);
                m.Move(tile.Item1 + 0.5f, tile.Item2 + 0.5f);
                w.EnterWorld(m);
                t.Marks.Add(m);
            }
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
