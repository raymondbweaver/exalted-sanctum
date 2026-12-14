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

    internal static class Vault
    {
        public static Position Centre(Entity host)
        {
            if (host.Owner is OryxSanctuary) return new Position { X = OryxSanctuary.GemsbokX, Y = OryxSanctuary.GemsbokY };
            var e = host as Enemy;
            return e != null ? e.SpawnPoint : new Position { X = host.X, Y = host.Y };
        }

        public static readonly Dictionary<char, Position> Spots = new Dictionary<char, Position>
        {
            { 'N', new Position { X = 0, Y = -10 } }, { 'E', new Position { X = 10, Y = 0 } }, { 'S', new Position { X = 0, Y = 10 } },
            { 'W', new Position { X = -10, Y = 0 } }, { 'C', new Position { X = 0, Y = 0 } }
        };

        public static readonly Position[] ArtifactSpots =
        {
            new Position { X = 0, Y = -4 }, new Position { X = -4, Y = 3 }, new Position { X = 4, Y = 3 }
        };

        public static readonly string[] Artifacts = { "Treasure Artifact 1", "Treasure Artifact 2", "Treasure Artifact 3" };
        public static readonly string[] Shuffles = { "Treasure Shuffle 1", "Treasure Shuffle 2", "Treasure Shuffle 3" };

        public static readonly string[] InnerStates = { "Spin", "Home", "Home3", "Orbit", "OrbitSpikes" };

        public static Position At(Entity host, Position offset)
        {
            var c = Centre(host);
            return new Position { X = c.X + offset.X, Y = c.Y + offset.Y };
        }

        public static int Kind(Entity e)
        {
            string id = e.ObjectDesc != null ? e.ObjectDesc.ObjectId : "";
            return id.EndsWith("2") ? 2 : id.EndsWith("3") ? 3 : 1;
        }

        public static void Fire(Entity host, RealmTime time, int id, double angleDeg, float x, float y)
        {
            LeucoryxShots.Fire(host, time, id, angleDeg * Math.PI / 180, x, y);
        }

        public static double AimAt(Entity host, double range = 25)
        {
            var p = host.GetNearestEntity(range, null);
            return p == null ? 90 : Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
        }

        public static double AngleFromCentre(Entity host)
        {
            var c = Centre(host);
            return Math.Atan2(host.Y - c.Y, host.X - c.X) * 180 / Math.PI;
        }

        public static void Say(Entity host, string text)
        {
            if (host.Owner == null) return;
            host.Owner.BroadcastPacket(new TextPacket
            {
                Name = "#Treasurer Gemsbok", ObjectId = host.Id, Stars = -1, BubbleTime = 5, Recipient = "", Text = text, CleanText = ""
            }, null);
        }

        public static Entity Place(World w, string id, float x, float y, int lifeMs, Action<World, Entity> onPlaced = null)
        {
            ushort type;
            if (w == null || !w.Manager.GameData.IdToObjectType.TryGetValue(id, out type)) return null;
            var e = Entity.Resolve(w.Manager, type);
            e.Move(x, y);
            w.EnterWorld(e);
            if (onPlaced != null) w.Timers.Add(new WorldTimer(100, (w2, t) => { if (w2.Players != null && e.Owner == w2) onPlaced(w2, e); }));
            w.Timers.Add(new WorldTimer(lifeMs, (w2, t) => { if (w2.Players != null && e.Owner == w2) w2.LeaveWorld(e); }));
            return e;
        }

        public static void Puff(World w, float x, float y)
        {
            Place(w, "Treasurer Anchor Effect", x, y, 1000, (w2, e) => w2.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Smoke, TargetId = e.Id, PosA = new Position { X = 0.5f, Y = 2.5f }, Color = new ARGB(0xFFFFFFFF)
            }, null));
        }

        public static void Toss(Entity host, Position at, string objectId, int flightMs)
        {
            ushort type;
            if (host.Owner == null || !host.Manager.GameData.IdToObjectType.TryGetValue(objectId, out type)) return;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall, TargetId = host.Id, PosA = at, PosB = new Position { X = host.X, Y = host.Y },
                Color = new ARGB(type), Duration = flightMs / 1000f
            }, null);
        }

        public static void Gem(Entity host, Position at, char colour, double radius, int flightMs)
        {
            string gem;
            ConditionEffectIndex effect;
            int look;
            switch (colour)
            {
                case 'R': gem = "Treasurer Ruby"; effect = ConditionEffectIndex.ArmorBroken; look = 0xFF665E; break;
                case 'B': gem = "Treasurer Sapphire"; effect = ConditionEffectIndex.Silenced; look = 0x6EB1D3; break;
                case 'G': gem = "Treasurer Emerald"; effect = ConditionEffectIndex.Sick; look = 0x6AE25F; break;
                default: gem = "Treasurer Topaz"; effect = ConditionEffectIndex.Dazed; look = 0xFFCE54; break;
            }
            Toss(host, at, gem, flightMs);
            ushort type = host.ObjectType;
            host.Owner.Timers.Add(new WorldTimer(flightMs, (w, t) =>
            {
                if (w.Players != null) SanctuaryBlast.Burst(w, at, (float)radius, 140, effect, 2000, null, type, Tuple.Create(look, false));
            }));
        }

        public static IEnumerable<Entity> AliveOf(Entity host, string id)
        {
            ushort type;
            if (host.Owner == null || !host.Manager.GameData.IdToObjectType.TryGetValue(id, out type)) return Enumerable.Empty<Entity>();
            return host.Owner.Enemies.Values.Where(e => e.ObjectType == type && e.Owner != null);
        }

        public static bool InState(Entity e, params string[] names)
        {
            for (var s = e.CurrentState; s != null; s = s.Parent)
                if (Array.IndexOf(names, s.Name) >= 0) return true;
            return false;
        }

        public static State FindState(Entity e, string name)
        {
            Tuple<State, wServer.logic.loot.Loot> def;
            if (!e.Manager.Behaviors.Definitions.TryGetValue(e.ObjectType, out def)) return null;
            return Find(def.Item1, name);
        }

        private static State Find(State s, string name)
        {
            if (s.Name == name) return s;
            foreach (var i in s.States)
            {
                var r = Find(i, name);
                if (r != null) return r;
            }
            return null;
        }

        public static void Switch(Entity e, string name, RealmTime time)
        {
            var s = FindState(e, name);
            if (s == null) return;
            e.ExitState(time);
            e.SwitchTo(s);
        }
    }

    internal class VaultJump : Behavior
    {
        private readonly char spot;
        private readonly int moveMs;

        public VaultJump(char spot, int moveMs = 200)
        {
            this.spot = spot;
            this.moveMs = moveMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = moveMs;
            if (host.Owner == null) return;
            Vault.Puff(host.Owner, host.X, host.Y);
            if (moveMs <= 0) { Move(host); state = -1; }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int left = (int)state;
            if (left < 0) return;
            left -= time.thisTickTimes;
            state = left;
            if (left > 0) return;
            state = -1;
            Move(host);
        }

        private void Move(Entity host)
        {
            var to = Vault.At(host, Vault.Spots[spot]);
            if (Math.Abs(to.X - host.X) + Math.Abs(to.Y - host.Y) < 0.1) return;
            host.Move(to.X, to.Y);
            host.UpdateCount++;
            if (host.Owner != null) Vault.Puff(host.Owner, to.X, to.Y);
        }
    }

    internal class GemChain : Behavior, IShootsProjectiles
    {
        private readonly int[] ids;
        private readonly int count, firstMs, stepMs, periodMs, rounds;
        private readonly double gap, startAngle, turn;
        private readonly double[] centres;
        private readonly bool twoWay;

        private class S { public int Ms; public List<Tuple<int, int, int>> Due = new List<Tuple<int, int, int>>(); public int Next; }

        public GemChain(int[] ids, int count, double gap, int firstMs, int stepMs = 200, int periodMs = 0, int rounds = 1,
            bool twoWay = false, double startAngle = double.NaN, double turn = 0, double[] centres = null)
        {
            this.ids = ids;
            this.count = count;
            this.gap = gap;
            this.firstMs = firstMs;
            this.stepMs = stepMs;
            this.periodMs = periodMs;
            this.rounds = rounds;
            this.twoWay = twoWay;
            this.startAngle = startAngle;
            this.turn = turn;
            this.centres = centres ?? new double[] { 0 };
        }

        public IEnumerable<int> ProjectileIds { get { return ids; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (S)state;
            while (s.Next < rounds && firstMs + s.Next * periodMs <= s.Ms)
            {
                int at = firstMs + s.Next * periodMs;
                for (int c = 0; c < ids.Length; c++) s.Due.Add(Tuple.Create(at + c * stepMs, ids[c], s.Next));
                s.Next++;
                if (periodMs <= 0) { s.Next = rounds; break; }
            }
            foreach (var d in s.Due.Where(d => d.Item1 <= s.Ms).ToList())
            {
                double baseAngle = double.IsNaN(startAngle) ? Vault.AimAt(host) : startAngle + turn * d.Item3;
                foreach (double centre in centres)
                    for (int way = 0; way < (twoWay ? 2 : 1); way++)
                        for (int i = 0; i < count; i++)
                            Vault.Fire(host, time, d.Item2, baseAngle + centre + way * 180 + gap * (i - (count - 1) / 2.0), host.X, host.Y);
            }
            s.Due.RemoveAll(d => d.Item1 <= s.Ms);
            s.Ms += time.thisTickTimes;
        }
    }

    internal class GemToss : Behavior
    {
        private readonly string colours;
        private readonly int firstMs, periodMs, count, flightMs;
        private readonly double radius;

        private class S { public int Ms, Done; }

        public GemToss(string colours, int firstMs, int periodMs, int count, double radius = 3, int flightMs = 1600)
        {
            this.colours = colours;
            this.firstMs = firstMs;
            this.periodMs = periodMs;
            this.count = count;
            this.radius = radius;
            this.flightMs = flightMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
            TickCore(host, time, ref state);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (S)state;
            if (s.Done < count && s.Ms >= firstMs + s.Done * periodMs && host.Owner != null)
            {
                var p = host.GetNearestEntity(25, null);
                if (p != null) Vault.Gem(host, new Position { X = p.X, Y = p.Y }, colours[s.Done % colours.Length], radius, flightMs);
                s.Done++;
            }
            s.Ms += time.thisTickTimes;
        }
    }

    internal class GemPattern : Behavior
    {
        private readonly Tuple<char, double, double>[] gems;
        private readonly double radius;

        public GemPattern(double radius, params Tuple<char, double, double>[] gems)
        {
            this.gems = gems;
            this.radius = radius;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            var c = Vault.Centre(host);
            double toCentre = Math.Atan2(c.Y - host.Y, c.X - host.X) * 180 / Math.PI;
            foreach (var g in gems)
            {
                double a = (toCentre + g.Item2) * Math.PI / 180;
                Vault.Gem(host, new Position { X = host.X + (float)(g.Item3 * Math.Cos(a)), Y = host.Y + (float)(g.Item3 * Math.Sin(a)) }, g.Item1, radius, 1600);
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class GemCross : Behavior
    {
        private const string Colours = "RBGY";
        private static readonly double[] Out = { 2, 5, 8, 11 };
        private static readonly int[] Flight = { 1200, 1400, 1600, 1800 };
        private readonly int periodMs;

        private class S { public int Ms, Volleys; }

        public GemCross(int periodMs = 2000) { this.periodMs = periodMs; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (S)state;
            if (s.Ms >= s.Volleys * periodMs && host.Owner != null)
            {
                for (int arm = 0; arm < 4; arm++)
                {
                    double a = (arm * 90 + 45 * (s.Volleys % 2)) * Math.PI / 180;
                    for (int k = 0; k < 4; k++)
                        Vault.Gem(host, new Position { X = host.X + (float)(Out[k] * Math.Cos(a)), Y = host.Y + (float)(Out[k] * Math.Sin(a)) }, Colours[k], 2.5, Flight[k]);
                }
                s.Volleys++;
            }
            s.Ms += time.thisTickTimes;
        }
    }

    internal class CoinToss : Behavior
    {
        private readonly string[] kinds;
        private readonly int flightMs, max, delayMs;
        private readonly string state, retire;
        private readonly bool onlyEmpty;

        public CoinToss(string[] kinds, string state, int flightMs = 1600, int max = 3, bool onlyEmpty = true, string retire = null, int delayMs = 0)
        {
            this.kinds = kinds;
            this.state = state;
            this.flightMs = flightMs;
            this.max = max;
            this.onlyEmpty = onlyEmpty;
            this.retire = retire;
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object st)
        {
            st = delayMs;
            if (delayMs <= 0) { Toss(host); st = -1; }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object st)
        {
            int left = (int)st;
            if (left < 0) return;
            left -= time.thisTickTimes;
            st = left;
            if (left > 0) return;
            st = -1;
            Toss(host);
        }

        private void Toss(Entity host)
        {
            var w = host.Owner;
            if (w == null) return;
            var near = Vault.Artifacts.SelectMany(a => Vault.AliveOf(host, a)).Where(e => Vault.InState(e, Vault.InnerStates)).ToList();
            int tossed = 0;
            for (int k = 0; k < 3 && tossed < max; k++)
            {
                if (onlyEmpty && near.Any(e => Vault.Kind(e) == k + 1)) continue;
                tossed++;
                var at = Vault.At(host, Vault.ArtifactSpots[k]);
                Vault.Toss(host, at, "Treasurer Coin Toss Big", flightMs);
                string kind = kinds[k];
                Entity boss = host;
                w.Timers.Add(new WorldTimer(flightMs, (w2, t) =>
                {
                    if (w2.Players == null || boss.Owner != w2) return;
                    var e = Entity.Resolve(w2.Manager, kind);
                    if (e == null) return;
                    e.Move(at.X, at.Y);
                    w2.EnterWorld(e);
                    Vault.Switch(e, state, t);
                }));
            }
            if (retire != null && near.Count > 0)
                w.Timers.Add(new WorldTimer(flightMs + 200, (w2, t) =>
                {
                    if (w2.Players == null) return;
                    foreach (var e in near) if (e.Owner == w2) Vault.Switch(e, retire, t);
                }));
        }

    }

    internal class ClearDecoys : Behavior
    {
        private readonly string line;

        public ClearDecoys(string line) { this.line = line; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner;
            if (w == null) return;
            var c = Vault.Centre(host);
            Func<Entity, bool> inRoom = e => Math.Abs(e.X - c.X) < 16 && Math.Abs(e.Y - c.Y) < 16;
            var decoys = w.StaticObjects.Values.Where(o => (o is Decoy || (o is Creep && ((Creep)o).Decoy)) && inRoom(o)).ToList();
            if (decoys.Count == 0) return;
            Vault.Say(host, line);
            w.Timers.Add(new WorldTimer(200, (w2, t) =>
            {
                if (w2.Players == null) return;
                foreach (var d in decoys)
                {
                    var creep = d as Creep;
                    if (creep != null) creep.Decoy = false;
                    else if (d.Owner == w2) w2.LeaveWorld(d);
                }
            }));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class SayLine : Behavior
    {
        private readonly string line;

        public SayLine(string line) { this.line = line; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { Vault.Say(host, line); }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class Scepter : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var c = Vault.Centre(host);
            Vault.Place(host.Owner, "Treasurer Scepter Animation", c.X, c.Y, 10200);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class OrderInner : Behavior
    {
        private readonly string state;

        public OrderInner(string state) { this.state = state; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object st)
        {
            foreach (var e in Vault.Artifacts.SelectMany(a => Vault.AliveOf(host, a)).Where(e => Vault.InState(e, Vault.InnerStates)).ToList())
                Vault.Switch(e, state, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object st) { }
    }

    internal class SendCharges : Behavior
    {
        private class S { public int Ms, Next, LastThrow = int.MinValue / 2; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (S)state;
            if (s.Ms >= s.Next)
            {
                var near = Vault.Artifacts.SelectMany(a => Vault.AliveOf(host, a)).Where(e => Vault.InState(e, Vault.InnerStates))
                    .OrderBy(Vault.Kind).FirstOrDefault();
                if (near != null)
                {
                    Vault.Switch(near, "ChargeAim", time);
                    s.Next = s.Ms + 1600;
                    s.LastThrow = s.Ms;
                }
                else if (s.Ms - s.LastThrow >= 2000 && host.Owner != null)
                {
                    s.LastThrow = s.Ms;
                    var at = Vault.At(host, Vault.ArtifactSpots[0]);
                    Vault.Toss(host, at, "Treasurer Coin Toss Big", 1000);
                    Entity boss = host;
                    host.Owner.Timers.Add(new WorldTimer(1000, (w, t) =>
                    {
                        if (w.Players == null || boss.Owner != w) return;
                        var e = Entity.Resolve(w.Manager, Vault.Artifacts[0]);
                        e.Move(at.X, at.Y);
                        w.EnterWorld(e);
                        Vault.Switch(e, "ChargeAim", t);
                    }));
                }
            }
            s.Ms += time.thisTickTimes;
        }
    }

    internal class CoinShower : Behavior
    {
        private static readonly double[,] Coins =
        {
            { 0, 2, 1.0 }, { 0, -3, 1.2 }, { -3.464, 2, 1.6 }, { -3.031, -1.75, 1.4 },
            { 2.165, 1.25, 2.0 }, { 3.897, -2.25, 1.8 }, { 2.462, -0.434, 1.6 }, { -1.5, 2.598, 2.0 }
        };

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner;
            if (w == null) return;
            var c = Vault.Centre(host);
            Vault.Place(w, "Treasurer Coin Tosser", c.X, c.Y, 300, (w2, tosser) =>
            {
                for (int i = 0; i < Coins.GetLength(0); i++)
                    Vault.Toss(tosser, new Position { X = c.X + (float)Coins[i, 0], Y = c.Y + (float)Coins[i, 1] }, "Treasurer Coin Toss Small", (int)(Coins[i, 2] * 1000));
            });
        }
    }

    internal class ArtifactOrbit : Behavior, IShootsProjectiles
    {
        private readonly double radius, degPerSec, approach, gemRel;
        private readonly int gemId, gemMs, gemFirstMs, spikeId, spikeMs, spikeFirstMs;
        private readonly bool spikeBoth, spikeBurst;

        private class S { public double Angle, R; public int Ms, Gem, Spikes; }

        public ArtifactOrbit(double radius, double degPerSec, double approach, int gemId = -1, int gemFirstMs = 200, int gemMs = 200,
            double gemRel = 0, int spikeId = -1, int spikeMs = 0, int spikeFirstMs = 0, bool spikeBoth = false, bool spikeBurst = false)
        {
            this.gemFirstMs = gemFirstMs;
            this.radius = radius;
            this.degPerSec = degPerSec;
            this.approach = approach;
            this.gemId = gemId;
            this.gemMs = gemMs;
            this.gemRel = gemRel;
            this.spikeId = spikeId;
            this.spikeMs = spikeMs;
            this.spikeFirstMs = spikeFirstMs;
            this.spikeBoth = spikeBoth;
            this.spikeBurst = spikeBurst;
        }

        public IEnumerable<int> ProjectileIds { get { if (gemId >= 0) yield return gemId; if (spikeId >= 0) yield return spikeId; } }

        private static readonly int[] Burst = { 800, 1000, 1200, 1400, 2400, 2600, 2800, 3000 };

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var c = Vault.Centre(host);
            double r = Math.Sqrt((host.X - c.X) * (host.X - c.X) + (host.Y - c.Y) * (host.Y - c.Y));
            state = new S { Angle = r < 0.3 ? Vault.Kind(host) * 120 : Vault.AngleFromCentre(host), R = r, Gem = gemFirstMs };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (S)state;
            var c = Vault.Centre(host);
            int dt = time.thisTickTimes;
            s.Ms += dt;
            s.Angle += degPerSec * dt / 1000.0;
            double step = approach * dt / 1000.0;
            s.R = s.R < radius ? Math.Min(radius, s.R + step) : Math.Max(radius, s.R - step);
            double a = s.Angle * Math.PI / 180;
            host.Move(c.X + (float)(s.R * Math.Cos(a)), c.Y + (float)(s.R * Math.Sin(a)));
            host.UpdateCount++;
            if (gemId >= 0 && (s.Gem -= dt) <= 0)
            {
                s.Gem += gemMs;
                Vault.Fire(host, time, gemId, s.Angle + gemRel, host.X, host.Y);
            }
            if (spikeId < 0) return;
            bool spike = spikeBurst
                ? s.Spikes < Burst.Length && s.Ms >= Burst[s.Spikes]
                : s.Ms >= spikeFirstMs + s.Spikes * spikeMs;
            if (!spike) return;
            s.Spikes++;
            Vault.Fire(host, time, spikeId, s.Angle, host.X, host.Y);
            if (spikeBoth) Vault.Fire(host, time, spikeId, s.Angle + 180, host.X, host.Y);
        }
    }

    internal class ArtifactHome : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var to = Vault.At(host, Vault.ArtifactSpots[Vault.Kind(host) - 1]);
            double dx = to.X - host.X, dy = to.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy), step = 10.0 * time.thisTickTimes / 1000.0;
            if (d < 0.01) return;
            double f = Math.Min(1, step / d);
            host.Move(host.X + (float)(dx * f), host.Y + (float)(dy * f));
            host.UpdateCount++;
        }
    }

    internal class ArtifactCharge : Behavior, IShootsProjectiles
    {
        private readonly bool move;

        private class S { public double Angle; public int Shot, Shots; }

        public ArtifactCharge(bool move = true) { this.move = move; }

        public IEnumerable<int> ProjectileIds { get { yield return 2; yield return 3; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var c = Vault.Centre(host);
            double r = Math.Abs(host.X - c.X) + Math.Abs(host.Y - c.Y);
            state = new S { Angle = r < 0.3 ? Random.Next(360) : Vault.AngleFromCentre(host) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (S)state;
            var w = host.Owner;
            if (w == null) return;
            int dt = time.thisTickTimes;
            if ((s.Shot -= dt) <= 0)
            {
                s.Shot += 400;
                int id = s.Shots++ % 2 == 0 ? 2 : 3;
                double aim = Vault.AimAt(host, 30);
                Vault.Fire(host, time, id, aim, host.X, host.Y);
                Vault.Fire(host, time, id, aim + 180, host.X, host.Y);
            }
            if (!move) return;
            double a = s.Angle * Math.PI / 180, d = 3.9 * dt / 1000.0;
            float x = host.X + (float)(d * Math.Cos(a)), y = host.Y + (float)(d * Math.Sin(a));
            if (!SlideMark.Open(w, x, y))
            {
                var e = host as Enemy;
                if (e != null) e.Death(time);
                return;
            }
            host.Move(x, y);
            host.UpdateCount++;
        }
    }

    internal class ShuffleChests : Behavior
    {
        private static readonly int[] Swaps = { 2400, 3000, 3600, 4200, 4800, 5400, 5800, 6200, 6600, 7000, 7400, 7600, 7800, 8000, 8200 };
        private const int FlashMs = 8240, OpenMs = 8440;

        private class S
        {
            public int Ms = -1, Right, Next;
            public bool Flashed, Opened;
            public int[] Slot = { 0, 1, 2 }, From = { 0, 1, 2 };
            public int GlideStart, GlideMs = 1;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Right = Random.Next(3) };
        }

        private static Entity[] Chests(Entity host)
        {
            var all = new Entity[3];
            for (int k = 0; k < 3; k++) all[k] = Vault.AliveOf(host, Vault.Shuffles[k]).FirstOrDefault();
            return all;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (S)state;
            var chests = Chests(host);
            if (s.Ms < 0)
            {
                if (chests.Any(e => e == null)) return;
                s.Ms = 0;
                Pulse(host, chests[s.Right], 0.4f, 0x00000000);
            }
            if (s.Next < Swaps.Length && s.Ms >= Swaps[s.Next])
            {
                Array.Copy(s.Slot, s.From, 3);
                int[] perm;
                do perm = new[] { 0, 1, 2 }.OrderBy(i => Random.Next()).ToArray(); while (perm[0] == 0 && perm[1] == 1);
                for (int k = 0; k < 3; k++) s.Slot[k] = perm[s.From[k]];
                s.GlideStart = s.Ms;
                s.GlideMs = Math.Min(400, (s.Next + 1 < Swaps.Length ? Swaps[s.Next + 1] : FlashMs) - Swaps[s.Next]);
                s.Next++;
            }
            double f = Math.Min(1, (s.Ms - s.GlideStart) / (double)s.GlideMs);
            for (int k = 0; k < 3; k++)
            {
                var e = chests[k];
                if (e == null) continue;
                var a = Vault.At(host, Vault.ArtifactSpots[s.From[k]]);
                var b = Vault.At(host, Vault.ArtifactSpots[s.Slot[k]]);
                float x = a.X + (float)((b.X - a.X) * f), y = a.Y + (float)((b.Y - a.Y) * f);
                if (Math.Abs(x - e.X) + Math.Abs(y - e.Y) > 0.001) { e.Move(x, y); e.UpdateCount++; }
            }
            if (!s.Flashed && s.Ms >= FlashMs)
            {
                s.Flashed = true;
                foreach (var e in chests) if (e != null) Pulse(host, e, 1.0f, 0x000000FF);
            }
            if (!s.Opened && s.Ms >= OpenMs)
            {
                s.Opened = true;
                for (int k = 0; k < 3; k++) if (chests[k] != null) Vault.Switch(chests[k], k == s.Right ? "RightOpen" : "WrongOpen", time);
            }
            s.Ms += time.thisTickTimes;
        }

        private static void Pulse(Entity host, Entity on, float period, uint argb)
        {
            if (host.Owner == null || on == null) return;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, TargetId = on.Id, PosA = new Position { X = period, Y = 5 }, Color = new ARGB(argb)
            }, null);
        }
    }

    internal class ShootAtGemsbok : Behavior, IShootsProjectiles
    {
        public IEnumerable<int> ProjectileIds { get { yield return 0; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var boss = Vault.AliveOf(host, "Treasurer Gemsbok").FirstOrDefault();
            if (boss == null) return;
            Vault.Fire(host, time, 0, Math.Atan2(boss.Y - host.Y, boss.X - host.X) * 180 / Math.PI, host.X, host.Y);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}

namespace wServer.logic.behaviors
{
    internal class SendTo : Behavior
    {
        private readonly string[] kinds;
        private readonly string state;

        public SendTo(string state, params string[] kinds)
        {
            this.state = state;
            this.kinds = kinds;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object st)
        {
            foreach (var e in kinds.SelectMany(k => Vault.AliveOf(host, k)).ToList())
                if (!Vault.InState(e, state)) Vault.Switch(e, state, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object st) { }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
