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
    internal static class JackFrost
    {
        public const string Generator = "RSM Snowman Body Generator", BodyId = "RSM Snowman Body", BossId = "RSM Snowman Boss";
        public const int Tiers = 5;
        private const int WakeMs = 1500;

        public static readonly string[] Slots = { "Hat", "Nose", "Eyes" };
        private static readonly string[][] Kinds =
        {
            new[] { "Pirate", "Snake", "Abyss", "Locker", "Ocean" },
            new[] { "Jungle", "Sprite", "Manor", "Ice", "Tomb" },
            new[] { "Spider", "Undead", "Cemetery", "Parasite", "Chamber" }
        };

        private sealed class Snowman
        {
            public Entity Body;
            public readonly Entity[] Parts = new Entity[3];
            public readonly int[] Levels = { -1, -1, -1 };
            public Entity Boss;
        }

        private sealed class Build { public int[] Levels; }

        private static readonly ConditionalWeakTable<World, Snowman> snowmen = new ConditionalWeakTable<World, Snowman>();
        private static readonly ConditionalWeakTable<Entity, Build> builds = new ConditionalWeakTable<Entity, Build>();

        public static bool IsPart(string id) { return id != null && (id == "RSM Body" || Slots.Any(s => id.StartsWith("RSM " + s + " ", StringComparison.Ordinal))); }

        public static string Use(Player player, string id)
        {
            World world = player.Owner;
            Enemy spot = world == null ? null : world.Enemies.Values.FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == Generator);
            if (spot == null) return "There is no snowy patch to build a snowman on in this Realm.";
            Snowman man = snowmen.GetOrCreateValue(world);
            if (man.Boss != null && man.Boss.Owner != null) return "Jack Frost is already on the loose!";
            if (id == "RSM Body")
            {
                if (man.Body != null) return "There is a snowman body on the snowy patch already.";
                man.Boss = null;
                man.Body = Stand(world, BodyId, spot.X, spot.Y);
                return null;
            }
            if (man.Body == null) return "The snowman needs a body first.";
            int slot = Array.FindIndex(Slots, s => id.StartsWith("RSM " + s + " ", StringComparison.Ordinal));
            int level = slot < 0 ? -1 : Array.IndexOf(Kinds[slot], id.Substring(("RSM " + Slots[slot] + " ").Length));
            if (level < 0) return "The snowman has no use for that.";
            if (man.Parts[slot] != null) return null;
            Entity part = Entity.Resolve(world.Manager, "RSM " + Slots[slot]);
            JackFrostPart.Place(part, man.Body, slot);
            if (level > 0) part.SetPresentationStyle("SetAlt" + level, new RealmTime());
            world.EnterWorld(part);
            man.Parts[slot] = part;
            man.Levels[slot] = level;
            if (man.Parts.All(p => p != null)) world.Timers.Add(new WorldTimer(WakeMs, (w, t) => Wake(w, man)));
            return null;
        }

        private static Entity Stand(World world, string id, float x, float y)
        {
            Entity e = Entity.Resolve(world.Manager, id);
            e.Move(x, y);
            world.EnterWorld(e);
            return e;
        }

        private static void Wake(World world, Snowman man)
        {
            if (world == null || man.Body == null) return;
            float x = man.Body.X, y = man.Body.Y;
            Entity boss = Entity.Resolve(world.Manager, BossId);
            boss.Move(x, y);
            builds.Add(boss, new Build { Levels = (int[])man.Levels.Clone() });
            foreach (Entity e in man.Parts.Concat(new[] { man.Body }).Where(e => e != null && e.Owner != null)) world.LeaveWorld(e);
            man.Body = null;
            for (int i = 0; i < 3; i++) { man.Parts[i] = null; man.Levels[i] = -1; }
            man.Boss = boss;
            world.EnterWorld(boss);
        }

        public static int TierOf(Entity boss)
        {
            Build b;
            return boss != null && builds.TryGetValue(boss, out b) ? 1 + b.Levels.Sum() / 3 : 3;
        }

        public static void ThrowMarks(Entity host)
        {
            Build b;
            World world = host.Owner;
            if (world == null || !builds.TryGetValue(host, out b)) return;
            const int flightMs = 1000;
            double first = Behavior.Random.NextDouble() * 2 * Math.PI;
            for (int i = 0; i < 3; i++)
            {
                string id = "RSM " + Kinds[i][b.Levels[i]] + " Mark";
                ushort type;
                if (!host.Manager.GameData.IdToObjectType.TryGetValue(id, out type)) continue;
                double a = first + i * 2 * Math.PI / 3;
                var at = new Position { X = host.X + (float)(3 * Math.Cos(a)), Y = host.Y + (float)(3 * Math.Sin(a)) };
                world.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.BeachBall, TargetId = host.Id, PosA = at, PosB = new Position { X = host.X, Y = host.Y },
                    Color = new ARGB(type), Duration = flightMs / 1000f
                }, null);
                world.Timers.Add(new WorldTimer(flightMs, (w, t) => Stand(w, id, at.X, at.Y)));
            }
        }
    }

    internal class JackFrostPart : Behavior
    {
        private sealed class Place_ { public Entity Body; public int Slot; }

        private const double Radius = 1.5;
        private const int TurnMs = 8000;
        private static readonly ConditionalWeakTable<Entity, Place_> places = new ConditionalWeakTable<Entity, Place_>();

        public static void Place(Entity part, Entity body, int slot)
        {
            places.Add(part, new Place_ { Body = body, Slot = slot });
            Position p = At(body, slot, 0);
            part.Move(p.X, p.Y);
        }

        private static Position At(Entity body, int slot, long ms)
        {
            double a = (slot / 3.0 + ms % TurnMs / (double)TurnMs) * 2 * Math.PI;
            return new Position { X = body.X + (float)(Radius * Math.Cos(a)), Y = body.Y + (float)(Radius * Math.Sin(a)) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Place_ place;
            if (!places.TryGetValue(host, out place) || place.Body.Owner == null) return;
            Position p = At(place.Body, place.Slot, time.tickTimes);
            host.Move(p.X, p.Y);
            host.UpdateCount++;
        }
    }

    internal class JackFrostTier : Transition
    {
        private readonly int tier;

        public JackFrostTier(int tier, string targetState) : base(targetState) { this.tier = tier; }

        protected override bool TickCore(Entity host, RealmTime time, ref object state) { return JackFrost.TierOf(host) == tier; }
    }

    internal class JackFrostDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                if (e.Host.Owner == null) return;
                e.Host.Owner.BroadcastPacket(new TextPacket
                {
                    Name = "#" + e.Host.ObjectDesc.DisplayId, ObjectId = e.Host.Id, Stars = -1, BubbleTime = 5,
                    Recipient = "", Text = "Nooo! I'll be back again someday!", CleanText = ""
                }, null);
                JackFrost.ThrowMarks(e.Host);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class JackFrostBombs : Behavior
    {
        private const string Thrown = "Yeti Boulder";
        private const int LongMs = 2000, ShortMs = 1300;
        private readonly int damage;
        private readonly Cooldown coolDown;

        public JackFrostBombs(int damage, Cooldown coolDown)
        {
            this.damage = damage;
            this.coolDown = coolDown.Normalize();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = Cooldown.OnEntry(0, time); }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (Cooldown.Elapse(ref cool, time) && host.Owner != null)
            {
                if (host.HasConditionEffect(ConditionEffects.Stunned) || host.GetNearestEntity(20, null) == null) cool = 200;
                else
                {
                    double far = 3 + Random.NextDouble() * 4;
                    float x = host.X, y = host.Y;
                    for (int i = 0; i < 4; i++) Throw(host, x, y, far, Math.PI / 4 + i * Math.PI / 2, LongMs);
                    host.Owner.Timers.Add(new WorldTimer(LongMs - ShortMs, (w, t) =>
                    {
                        if (host.Owner != w) return;
                        for (int i = 0; i < 4; i++) Throw(host, x, y, far, i * Math.PI / 2, ShortMs);
                    }));
                    cool = Cooldown.Rearm(cool, coolDown.Next(Random), time);
                }
            }
            state = cool;
        }

        private void Throw(Entity host, float x, float y, double far, double a, int flightMs)
        {
            var at = new Position { X = x + (float)(far * Math.Cos(a)), Y = y + (float)(far * Math.Sin(a)) };
            ushort type;
            host.Manager.GameData.IdToObjectType.TryGetValue(Thrown, out type);
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall, TargetId = host.Id, PosA = at, PosB = new Position { X = host.X, Y = host.Y },
                Color = new ARGB(type), Duration = flightMs / 1000f
            }, null);
            host.Owner.Timers.Add(new WorldTimer(flightMs, (w, t) =>
            {
                if (w == null || w.Players == null) return;
                SanctuaryBlast.Burst(w, at, 2, damage, ConditionEffectIndex.Nothing, 0, host, 0, Tuple.Create(0xFFFFFF, false));
            }));
        }
    }

    internal class JackFrostSwing : Behavior, IShootsProjectiles
    {
        private readonly int id, count, swingMs, lineMs;
        private readonly double gap, amp, first;
        private readonly Cooldown coolDown;

        private sealed class S { public int Cool, Ms, Line; public double Middle; }

        public JackFrostSwing(int id, int count, double gap, double amp, int swingMs, Cooldown coolDown, double first = 0, int lineMs = 0)
        {
            this.id = id;
            this.count = count;
            this.gap = gap * Math.PI / 180;
            this.amp = amp * Math.PI / 180;
            this.swingMs = swingMs;
            this.first = first * Math.PI / 180;
            this.lineMs = lineMs;
            this.coolDown = coolDown.Normalize();
        }

        public IEnumerable<int> ProjectileIds { get { yield return id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Cool = Cooldown.OnEntry(0, time), Middle = first };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (S)state;
            s.Ms += time.thisTickTimes;
            if (lineMs > 0 && s.Ms / lineMs != s.Line)
            {
                s.Line = s.Ms / lineMs;
                s.Middle = Random.Next(4) * Math.PI / 2;
            }
            if (!Cooldown.Elapse(ref s.Cool, time)) return;
            if (host.HasConditionEffect(ConditionEffects.Stunned) || host.GetNearestEntity(25, null) == null) { s.Cool = 200; return; }
            double middle = s.Middle + amp * Math.Sin(s.Ms * 2 * Math.PI / swingMs);
            GalleonShots.Ring(host, time, id, count, gap, middle - gap * (count - 1) / 2, true);
            s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
