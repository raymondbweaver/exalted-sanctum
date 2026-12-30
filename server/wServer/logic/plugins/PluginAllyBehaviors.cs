using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using db;
using ExaltedSanctum.Protocol;
using wServer.logic.behaviors;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.plugins;

namespace wServer.logic.plugins
{

    internal sealed class HurtOnKill : Behavior
    {
        private readonly ushort target;
        private readonly double share, floor, most, range;
        private readonly double? absorbed;

        public HurtOnKill(string target, double share, double floor, double most, double range, double? absorbed)
        {
            this.absorbed = absorbed;
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.share = share;
            this.floor = floor;
            this.most = most;
            this.range = range;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var host = e.Host as Enemy;
                if (host?.Owner == null || !PluginLink.Killed(host)) return;
                PluginLink.Hurt(host, host.GetNearestEntity(range, target) as Enemy, share, floor, most, absorbed);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal sealed class HealAlly : Behavior
    {
        private sealed class Cast { public int Wait, Left, Beam, Health; public Enemy Ally; }

        private readonly HashSet<ushort> targets;
        private readonly double range, below, share, most, breakAt;
        private readonly int castMs;
        private readonly float colour;
        private readonly Cooldown coolDown;
        private readonly int offset;
        private readonly object givenKey = new object();

        public HealAlly(string[] targets, double range, double below, double share, double most, int castMs, double breakAt, uint colour, Cooldown coolDown, int offset)
        {
            this.targets = new HashSet<ushort>(targets.Select(t => BehaviorDb.InitGameData.IdToObjectType[t]));
            this.range = range;
            this.below = below;
            this.share = share;
            this.most = most;
            this.castMs = castMs;
            this.breakAt = breakAt;
            this.colour = colour & 0xffffff;
            this.coolDown = coolDown;
            this.offset = offset;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new Cast { Wait = Cooldown.OnEntry(offset, time) }; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var cast = state as Cast;
            var me = host as Enemy;
            if (cast == null || me == null || me.Owner == null) return;
            if (cast.Ally == null)
            {
                if (Cooldown.Elapse(ref cast.Wait, time) && !me.HasConditionEffect(ConditionEffects.Stunned)) Begin(me, cast);
                return;
            }
            if (Broken(me, cast)) { Stop(me, cast); cast.Wait = coolDown.Next(Random); return; }
            cast.Left -= time.thisTickTimes;
            if (cast.Left > 0) return;
            Heal(me, cast.Ally);
            Stop(me, cast);
            cast.Wait = Cooldown.Rearm(cast.Left, coolDown.Next(Random), time);
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            var cast = state as Cast;
            if (cast != null) Stop(host, cast);
            state = null;
        }

        private bool Reaches(Enemy me, Enemy ally)
        {
            return !ally.isDead && ally.Owner == me.Owner && me.Dist(ally) <= range && Foe.Share(ally) < 1 && (ally.Fight == null || ally.Fight.Running);
        }

        private bool Broken(Enemy me, Cast cast)
        {
            return me.HasConditionEffect(ConditionEffects.Stunned) || !Reaches(me, cast.Ally) || breakAt > 0 && cast.Health - me.HP >= breakAt * me.MaxHP;
        }

        private Dictionary<int, double> Given(Enemy me)
        {
            var given = Foe.Held<Dictionary<int, double>>(me, givenKey);
            if (given == null) me.StateStorage[givenKey] = given = new Dictionary<int, double>();
            return given;
        }

        private double LeftFor(Enemy me, Enemy ally)
        {
            double had;
            Given(me).TryGetValue(ally.Id, out had);
            return most - had;
        }

        private void Begin(Enemy me, Cast cast)
        {
            var ally = me.Owner.Enemies.Values.Where(e => e != me && targets.Contains(e.ObjectType) && Foe.Share(e) < below && Reaches(me, e) && LeftFor(me, e) > 1e-6)
                .OrderBy(e => Foe.Share(e)).FirstOrDefault();
            if (ally == null) return;
            var beam = new PluginEffect(PluginEffectRules.Find("beam")) { Ms = castMs };
            beam["color"] = colour;
            int id = me.Owner.PluginEffects.Show(beam, EffectPlace.Of(me, true), EffectPlace.Of(ally, true), me, room: 0);
            if (id == 0) return;
            cast.Ally = ally;
            cast.Beam = id;
            cast.Left = castMs;
            cast.Health = me.HP;
        }

        private static void Stop(Entity me, Cast cast)
        {
            if (cast.Beam != 0) me.Owner?.PluginEffects.Cancel(cast.Beam);
            cast.Beam = 0;
            cast.Ally = null;
        }

        private void Heal(Enemy me, Enemy ally)
        {
            double part = Math.Min(share, LeftFor(me, ally));
            int health = Math.Min((int)Math.Round(part * ally.MaxHP), ally.MaxHP - ally.HP);
            if (health <= 0) return;
            Given(me)[ally.Id] = most - LeftFor(me, ally) + (double)health / ally.MaxHP;
            ally.HP += health;
            ally.UpdateCount++;
            ally.Owner.BroadcastPacket(new NotificationPacket
            {
                ObjectId = ally.Id, Text = "{\"key\":\"blank\",\"tokens\":{\"data\":\"+" + health + "\"}}", Color = new ARGB(0xff00ff00)
            }, null);
        }
    }

    internal sealed class Formation : CycleBehavior
    {
        private sealed class Place { public Entity Leader; public int Slot; }

        private readonly ushort leader;
        private readonly double speed, distance, angle, acquireRange;
        private readonly int slots;
        private readonly ConditionalWeakTable<Entity, Entity[]> taken = new ConditionalWeakTable<Entity, Entity[]>();

        public Formation(double speed, string leader, double distance, double angle, int slots, double acquireRange)
        {
            this.leader = BehaviorDb.InitGameData.IdToObjectType[leader];
            this.speed = speed;
            this.distance = distance;
            this.angle = angle;
            this.slots = slots;
            this.acquireRange = acquireRange;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;
            var place = state as Place;
            if (place != null && place.Leader.Owner != host.Owner) state = place = null;
            if (place == null) state = place = Join(host);
            if (place == null) return;
            Status = CycleStatus.InProgress;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            double turn = angle + 360.0 / slots * place.Slot;
            double x = place.Leader.X + distance * Shots.Cos(turn), y = place.Leader.Y + distance * Shots.Sin(turn);
            double dx = x - host.X, dy = y - host.Y, far = Math.Sqrt(dx * dx + dy * dy);
            if (far < 0.05) return;
            double step = Math.Min(far, host.GetSpeed((float)speed) * time.thisTickTimes / 1000.0);
            host.ValidateAndMove((float)(host.X + dx / far * step), (float)(host.Y + dy / far * step));
            host.UpdateCount++;
        }

        private Place Join(Entity host)
        {
            var found = host.GetNearestEntity(acquireRange, leader);
            if (found == null || found == host) return null;
            var places = taken.GetValue(found, l => new Entity[slots]);
            int slot = Array.FindIndex(places, p => p == null || p == host || p.Owner != found.Owner);
            if (slot < 0) return null;
            places[slot] = host;
            return new Place { Leader = found, Slot = slot };
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            var place = state as Place;
            Entity[] places;
            if (place != null && taken.TryGetValue(place.Leader, out places) && places[place.Slot] == host) places[place.Slot] = null;
            state = null;
        }
    }

    internal sealed class EntityKilledTransition : Transition
    {
        private readonly ushort target;
        private readonly double dist;

        public EntityKilledTransition(string target, double dist, string to) : base(to)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.dist = dist;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var held = state as Enemy;
            if (held != null && held.Owner == host.Owner && !held.isDead) return false;
            state = host.GetNearestEntity(dist, target) as Enemy;
            return PluginLink.Killed(held);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
