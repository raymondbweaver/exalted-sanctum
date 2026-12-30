using System;
using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.logic.behaviors;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.plugins;

namespace wServer.logic.plugins
{

    internal abstract class SavedBehavior : Behavior
    {
        protected class Clock { public int Left; public bool Over; }

        private readonly int coolDown, offset;
        protected SavedBehavior(int coolDown, int offset) { this.coolDown = coolDown; this.offset = offset; }

        protected virtual Clock Start() { return new Clock(); }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var clock = Start();
            clock.Left = Cooldown.OnEntry(offset, time);
            state = clock;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var clock = state as Clock;
            if (clock == null || clock.Over || host.Owner == null || !Cooldown.Elapse(ref clock.Left, time) || !Act(host, time, clock)) return;
            clock.Over = coolDown == 0;
            clock.Left = Cooldown.Rearm(clock.Left, coolDown, time);
        }

        protected abstract bool Act(Entity host, RealmTime time, Clock clock);

        protected static bool Stunned(Entity host) { return host.HasConditionEffect(ConditionEffects.Stunned); }
    }

    internal sealed class CaptureAims : SavedBehavior
    {
        private readonly string name, at;
        private readonly double range, apart;
        private readonly int most;
        private readonly bool bearings, frame;

        public CaptureAims(string name, string at, double range, int most, double apart, bool bearings, bool frame, int coolDown, int offset) : base(coolDown, offset)
        {
            this.name = name;
            this.at = at;
            this.range = range;
            this.most = most;
            this.apart = apart;
            this.bearings = bearings;
            this.frame = frame;
        }

        protected override bool Act(Entity host, RealmTime time, Clock clock)
        {
            var spots = Spots(host).ToList();
            if (spots.Count == 0) return false;
            new SavedAims(spots, most, apart, host, bearings, frame ? Fx.Spot(host.X, host.Y) : (Position?)null).Keep(host, name);
            return true;
        }

        private IEnumerable<Position> Spots(Entity host)
        {
            var spawn = at == "spawn" ? (host as Enemy)?.SpawnPoint : null;
            if (at == "self" || at == "spawn") return new[] { spawn == null ? Fx.Spot(host.X, host.Y) : Fx.Spot(spawn.Value.X, spawn.Value.Y) };
            var players = host.Owner.Players.Values.Where(p => p.IsVisibleToEnemy() && host.Dist(p) <= range);
            players = at == "nearestPlayer" ? players.OrderBy(p => host.Dist(p)) : players.ToList().OrderBy(p => Random.Next());
            return (at == "everyPlayer" ? players : players.Take(1)).Select(p => Fx.Spot(p.X, p.Y));
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            SavedAims.Drop(host, name);
            state = null;
        }
    }

    internal sealed class WarnSaved : SavedBehavior
    {
        private sealed class Warnings : Clock
        {
            public readonly List<WorldTimer> Blasts = new List<WorldTimer>();
            public readonly List<int> Circles = new List<int>();
        }

        private readonly string saved, name;
        private readonly double distance, forward, side;
        private readonly float radius;
        private readonly int ms, damage, effectMs, colour;
        private readonly ConditionEffectIndex effect;
        private readonly bool pierce;

        public WarnSaved(string saved, double distance, double radius, int ms, int damage, ConditionEffectIndex effect, int effectMs, bool pierce, uint colour, int coolDown, int offset,
            double forward, double side, string name) : base(coolDown, offset)
        {
            this.forward = forward;
            this.side = side;
            this.name = name;
            this.saved = saved;
            this.distance = distance;
            this.radius = (float)radius;
            this.ms = ms;
            this.damage = damage;
            this.effect = effect;
            this.effectMs = effectMs;
            this.pierce = pierce;
            this.colour = (int)(colour & 0xffffff);
        }

        protected override Clock Start() { return new Warnings(); }

        protected override bool Act(Entity host, RealmTime time, Clock clock)
        {
            var aims = SavedAims.Of(host, saved);
            if (aims == null || Stunned(host)) return false;
            var mine = (Warnings)clock;
            var world = host.Owner;
            var circle = new PluginEffect(PluginEffectRules.Find(PluginEffectRules.Circle)) { Ms = ms };
            circle["radius"] = radius;
            var shown = new List<Position>();
            int running = 0;
            foreach (var at in aims.Spots(host, -1, 0, distance, forward, side))
            {
                int id = world.PluginEffects.Show(circle, EffectPlace.At(at.X, at.Y), owner: host, room: 0);
                if (id == 0) continue;
                WorldTimer timer = null;
                timer = new WorldTimer(ms, (w, t) =>
                {
                    mine.Blasts.Remove(timer);
                    mine.Circles.Remove(id);
                    running--;
                    if (host.Owner != world || ((host as Enemy)?.isDead ?? false)) return;
                    Fx.Blast(host, at, radius, damage, effect, effectMs, colour, pierce);
                    shown.Add(at);
                    if (running == 0 && name != null) (world as PluginWorld)?.Warned(host, name, shown);
                }) { By = host as Enemy };
                running++;
                mine.Circles.Add(id);
                mine.Blasts.Add(timer);
                world.Timers.Add(timer);
            }
            return true;
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            var mine = state as Warnings;
            state = null;
            if (mine == null) return;
            foreach (var t in mine.Blasts) t.Cancel();
            if (host.Owner != null) foreach (int id in mine.Circles) host.Owner.PluginEffects.Cancel(id);
        }
    }

    internal sealed class ShootSaved : SavedBehavior
    {
        private readonly string saved;
        private readonly bool fromSaved;
        private readonly double distance, gap, offsetAngle, forward, side;
        private readonly int count, projectile;

        public ShootSaved(string saved, bool fromSaved, double distance, int count, double? shootAngle, int projectile, double angleOffset, int coolDown, int offset,
            double forward, double side) : base(coolDown, offset)
        {
            this.forward = forward;
            this.side = side;
            this.saved = saved;
            this.fromSaved = fromSaved;
            this.distance = distance;
            this.count = count;
            this.projectile = projectile;
            gap = shootAngle ?? 360.0 / count;
            offsetAngle = angleOffset;
        }

        protected override bool Act(Entity host, RealmTime time, Clock clock)
        {
            var aims = SavedAims.Of(host, saved);
            if (aims == null) return false;
            var self = Fx.Spot(host.X, host.Y);
            bool flew = false;
            if (fromSaved) foreach (var at in aims.Spots(host, -1, 0, distance, forward, side)) flew |= PluginShots.At(host, time, projectile, at.X, at.Y, offsetAngle, count, gap);
            else foreach (double angle in aims.Angles(self, -1)) flew |= PluginShots.At(host, time, projectile, self.X, self.Y, angle + offsetAngle, count, gap);
            return flew;
        }
    }

    internal sealed class DashSaved : CycleBehavior
    {
        private sealed class Way { public int Wait; public WallDash Dash; public bool Over; public readonly List<int> Trail = new List<int>(); }

        private readonly string saved;
        private readonly double speed, past, forward, side;
        private readonly PluginEffect trail;
        private readonly int offset;

        public DashSaved(string saved, double tilesPerSecond, double past, PluginEffect trail, int offset, double forward, double side)
        {
            this.forward = forward;
            this.side = side;
            this.saved = saved;
            speed = tilesPerSecond;
            this.past = past;
            this.trail = trail;
            this.offset = offset;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new Way { Wait = Cooldown.OnEntry(offset, time) }; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;
            var way = state as Way;
            if (way == null || way.Over || host.Owner == null || !Cooldown.Elapse(ref way.Wait, time)) return;
            if (way.Dash == null)
            {
                var to = SavedAims.Of(host, saved)?.First(host, forward, side);
                if (to == null) return;
                way.Dash = new WallDash(host, to.Value, past);
            }
            Status = CycleStatus.InProgress;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            way.Over = way.Dash.Go(host, speed * time.thisTickTimes / 1000.0, at =>
            {
                int id = trail == null ? 0 : host.Owner.PluginEffects.Show(trail, EffectPlace.At(at.X, at.Y), owner: host, room: 0);
                if (id != 0) way.Trail.Add(id);
            });
            if (way.Over) Status = CycleStatus.Completed;
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            var way = state as Way;
            state = null;
            if (way != null && host.Owner != null) foreach (int id in way.Trail) host.Owner.PluginEffects.Cancel(id);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
