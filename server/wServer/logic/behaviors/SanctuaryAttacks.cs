using System;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class SanctuaryBlast : Behavior
    {
        public enum Where { Players, Ring, Scatter, Nearest }

        private readonly Where where;
        private readonly int count, damage, delayMs, effectMs, coolDownOffset;
        private readonly float radius;
        private readonly double minRange, maxRange;
        private readonly ConditionEffectIndex effect;
        private readonly Cooldown coolDown;
        private readonly Tuple<int, bool> look;
        private readonly double? ringStart;
        private readonly int throwMs, picture;

        public SanctuaryBlast(Where where, int count, double radius, int damage, int delayMs, Cooldown coolDown,
            double minRange = 0, double maxRange = 20, ConditionEffectIndex effect = ConditionEffectIndex.Nothing, int effectMs = 0,
            int coolDownOffset = 0, int color = -1, bool armorPierce = false, double? ringStart = null, int throwMs = 0, int picture = -1)
        {
            this.picture = picture;
            look = color >= 0 ? Tuple.Create(color, armorPierce) : null;
            this.ringStart = ringStart * Math.PI / 180;
            this.throwMs = throwMs;
            this.where = where;
            this.count = count;
            this.radius = (float) radius;
            this.damage = damage;
            this.delayMs = delayMs;
            this.coolDown = coolDown.Normalize();
            this.minRange = minRange;
            this.maxRange = maxRange;
            this.effect = effect;
            this.effectMs = effectMs;
            this.coolDownOffset = coolDownOffset;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = coolDownOffset;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool <= 0)
            {
                if (!host.HasConditionEffect(ConditionEffects.Stunned) && host.Owner != null && host.GetNearestEntity(maxRange + 10, null) != null)
                    foreach (var at in Targets(host))
                        Throw(host, at);
                cool += coolDown.Next(Random);
            }
            state = cool;
        }

        private Position[] Targets(Entity host)
        {
            switch (where)
            {
                case Where.Players:
                    return host.Owner.Players.Values.Where(p => p.Dist(host) <= maxRange && !p.HasConditionEffect(ConditionEffects.Invisible))
                        .Take(count > 0 ? count : int.MaxValue).Select(p => new Position { X = p.X, Y = p.Y }).ToArray();
                case Where.Nearest:
                {
                    var near = host.GetNearestEntity(maxRange, null);
                    return near == null ? new Position[0] : new[] { new Position { X = near.X, Y = near.Y } };
                }
                case Where.Ring:
                {
                    double start = ringStart ?? Random.NextDouble() * Math.PI * 2;
                    return Enumerable.Range(0, count).Select(i => At(host, start + i * Math.PI * 2 / count, maxRange)).ToArray();
                }
                default:
                    return Enumerable.Range(0, count).Select(i => At(host, Random.NextDouble() * Math.PI * 2,
                        minRange + Random.NextDouble() * (maxRange - minRange))).ToArray();
            }
        }

        private static Position At(Entity host, double angle, double dist)
        {
            return new Position { X = host.X + (float) (dist * Math.Cos(angle)), Y = host.Y + (float) (dist * Math.Sin(angle)) };
        }

        private void Throw(Entity host, Position at)
        {
            var world = host.Owner;
            world.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = picture >= 0 ? EffectType.BeachBall : EffectType.Throw,
                Color = new ARGB(picture >= 0 ? (uint) picture : 0xffff0000),
                TargetId = host.Id,
                PosA = at,
                PosB = new Position { X = host.X, Y = host.Y },
                Duration = throwMs / 1000f
            }, null);
            world.Timers.Add(new WorldTimer(delayMs, (w, t) =>
            {
                if (w == null || w.Players == null) return;
                Burst(w, at, radius, damage, effect, effectMs, host, 0, look);
            }));
        }

        private static readonly System.Collections.Generic.Dictionary<string, Tuple<int, bool>> Looks = new System.Collections.Generic.Dictionary<string, Tuple<int, bool>>
        {
            { "Infested O2 Bomb Artifact", Tuple.Create(0xFFFFFF, false) },
            { "Infested O2 Bomb Artifact 2", Tuple.Create(0xFFFFFF, false) },
            { "Infested pD Walker C", Tuple.Create(0xEFB5AA, false) },
            { "Infested pD Walker 2", Tuple.Create(0xEFB5AA, false) },
            { "Infested pD Painling 2", Tuple.Create(0xEFB8AA, false) },
            { "O3 Holy Beam Strike", Tuple.Create(0xFFFF00, true) },
            { "O3B Boss", Tuple.Create(0x555555, true) },
            { "Shipwreck Sunken Treasure", Tuple.Create(0xFF0000, true) }
        };

        public static Tuple<int, bool> LookOf(World w, ushort type)
        {
            string id;
            Tuple<int, bool> look;
            if (w.Manager != null && w.Manager.GameData.ObjectTypeToId.TryGetValue(type, out id) && Looks.TryGetValue(id, out look)) return look;
            return Tuple.Create(0xFF0000, false);
        }

        public static void Burst(World w, Position at, float radius, int damage, ConditionEffectIndex effect, int effectMs, Entity host, ushort origin = 0,
            Tuple<int, bool> look = null, bool drawn = true)
        {
            ushort type = host != null ? host.ObjectType : origin;
            look = look ?? LookOf(w, type);
            if (drawn) w.BroadcastPacket(new AOEPacket
            {
                Position = at,
                Radius = radius,
                Damage = (ushort) damage,
                Effects = effect,
                EffectDuration = effectMs / 1000f,
                OriginType = type,
                Color = look.Item1,
                ArmorPierce = look.Item2
            }, null);
            w.FoesAOE(at, radius, p =>
            {
                p.Damage(damage, host as Character, look.Item2);
                var hit = p as Entity;
                if (hit != null && effect != ConditionEffectIndex.Nothing && effectMs > 0)
                    hit.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = effectMs });
            });
        }
    }

    internal class BannerAura : Behavior
    {
        private readonly float half;

        public BannerAura(double half = 5)
        {
            this.half = (float) half;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var world = host.Owner;
            if (world == null) return;
            foreach (var p in world.Players.Values)
                if (Inside(host, p))
                    p.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Silenced, DurationMS = 500 });
            foreach (var e in world.Enemies.Values)
                if (e != host && Inside(host, e) && e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith("O3B "))
                {
                    if (EliteGhost.IsGhost(e)) EliteGhost.Revive(e);
                    e.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Armored, DurationMS = 500 },
                        new ConditionEffect { Effect = ConditionEffectIndex.Berserk, DurationMS = 500 });
                }
        }

        private bool Inside(Entity host, Entity e)
        {
            return Math.Abs(e.X - host.X) <= half && Math.Abs(e.Y - host.Y) <= half;
        }
    }

    internal class MessengerWard : Behavior
    {
        private static readonly string[] Messengers = { "O3 Protector 1", "O3 Protector 2", "O3 Protector 3" };
        private readonly bool exalted;

        public MessengerWard(bool exalted)
        {
            this.exalted = exalted;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var world = host.Owner;
            if (world == null) return;
            int active = world.Enemies.Values.Count(e => e.ObjectDesc != null && Messengers.Contains(e.ObjectDesc.ObjectId) &&
                                                       !e.HasConditionEffect(ConditionEffects.Invincible));
            var effect = exalted
                ? (active >= 2 ? ConditionEffectIndex.Invulnerable : active == 1 ? ConditionEffectIndex.Armored : ConditionEffectIndex.Nothing)
                : (active >= 3 ? ConditionEffectIndex.Invulnerable : active == 2 ? ConditionEffectIndex.Armored
                    : active == 1 ? ConditionEffectIndex.Nothing : ConditionEffectIndex.ArmorBroken);
            if (effect != ConditionEffectIndex.Nothing)
                host.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = 300 });
            if (effect == ConditionEffectIndex.Invulnerable) O3Pulses.Pulse(host, time, O3Pulses.Every);
        }
    }
}

namespace wServer.logic.transitions
{
    using wServer.realm;
    using wServer.realm.entities;

    internal class HpDropTransition : Transition
    {
        private readonly double share;
        private readonly int amount;

        public HpDropTransition(double share, string targetState, int amount = 0)
            : base(targetState)
        {
            this.share = share;
            this.amount = amount;
        }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            state = enemy != null && enemy.MaxHP > 0 ? (double) enemy.HP / enemy.MaxHP : (object) null;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            return Lost(host as Enemy, state, share, amount);
        }

        internal static bool Lost(Enemy enemy, object state, double share, int amount)
        {
            if (enemy == null || !(state is double) || enemy.MaxHP <= 0) return false;
            double lost = (double) state - (double) enemy.HP / enemy.MaxHP;
            return amount > 0 ? lost * enemy.MaxHP >= amount : lost >= share;
        }
    }

    internal class HpLessHeldTransition : Transition
    {
        private readonly double threshold;
        private readonly string[] held;

        public HpLessHeldTransition(double threshold, string targetState, params string[] held)
            : base(targetState)
        {
            this.threshold = threshold;
            this.held = held;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null || enemy.MaxHP <= 0 || (double) enemy.HP / enemy.MaxHP >= threshold) return false;
            for (var s = host.CurrentState; s != null; s = s.Parent)
                if (System.Array.IndexOf(held, s.Name) >= 0) return false;
            return true;
        }
    }

    internal class HpDropAtTransition : Transition
    {
        private readonly double share;
        private readonly int atMs;

        private sealed class At { public object Start; public int Elapsed; public bool Done; }

        public HpDropAtTransition(double share, int atMs, string targetState)
            : base(targetState)
        {
            this.share = share;
            this.atMs = atMs;
        }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            state = new At { Start = enemy != null && enemy.MaxHP > 0 ? (double) enemy.HP / enemy.MaxHP : (object) null };
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var at = state as At;
            if (at == null || at.Done) return false;
            at.Elapsed += time.thisTickTimes;
            if (at.Elapsed < atMs) return false;
            at.Done = true;
            return HpDropTransition.Lost(host as Enemy, at.Start, share, 0);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
