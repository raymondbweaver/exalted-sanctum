using System.Collections.Generic;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class CubeBrood : Behavior
    {
        private readonly ushort[] kinds;
        private readonly int max, initial, refill;

        public CubeBrood(string[] kinds, int max, int initial, int refill)
        {
            this.kinds = new ushort[kinds.Length];
            for (int i = 0; i < kinds.Length; i++) this.kinds[i] = BehaviorDb.InitGameData.IdToObjectType[kinds[i]];
            this.max = max;
            this.initial = initial;
            this.refill = refill;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var s = new BroodState { Left = Cooldown.OnEntry(refill, time), Alive = new List<Entity>() };
            for (int i = 0; i < initial; i++) s.Alive.Add(Make(host));
            state = s;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (BroodState) state;
            if (!Cooldown.Elapse(ref s.Left, time)) return;
            s.Left = Cooldown.Rearm(s.Left, refill, time);
            s.Alive.RemoveAll(e => e.Owner == null || !host.Owner.Enemies.TryGetValue(e.Id, out Enemy live) || live != e);
            if (s.Alive.Count < max) s.Alive.Add(Make(host));
        }

        private Entity Make(Entity host)
        {
            Entity child = Entity.Resolve(host.Manager, kinds[Random.Next(kinds.Length)]);
            child.Move(host.X, host.Y);
            var maker = host as Enemy;
            if (child is Enemy e && maker != null)
            {
                e.Terrain = maker.Terrain;
                if (maker.Terrain != wServer.realm.terrain.WmapTerrain.None) { e.Home = maker.SpawnPoint; e.Maker = maker; }
            }
            host.Owner.EnterWorld(child);
            return child;
        }

        private sealed class BroodState
        {
            public int Left;
            public List<Entity> Alive;
        }
    }

    internal class CubeDrift : Behavior
    {
        private readonly float speed;

        public CubeDrift(double speed)
        {
            this.speed = (float) speed;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Random.NextDouble() * 2 * System.Math.PI;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            double a = (double) state;
            float step = host.GetSpeed(speed) * time.thisTickTimes / 1000f;
            if (host.ValidateAndMove(host.X + (float) System.Math.Cos(a) * step, host.Y + (float) System.Math.Sin(a) * step))
                host.UpdateCount++;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
