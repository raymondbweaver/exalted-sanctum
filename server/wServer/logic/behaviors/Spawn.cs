using System.Collections.Generic;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal class Spawn : Behavior
    {
        private readonly ushort children;
        private readonly int initialSpawn;
        private readonly int maxChildren;
        private readonly int refill;
        private Cooldown coolDown;

        public Spawn(string children, int maxChildren = 5, double initialSpawn = 0.5, Cooldown coolDown = new Cooldown(), int refill = 0)
        {
            this.children = BehaviorDb.InitGameData.IdToObjectType[children];
            this.maxChildren = maxChildren;
            this.initialSpawn = (int) (maxChildren*initialSpawn);
            this.coolDown = coolDown.Normalize(0);
            this.refill = refill;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var spawn = new SpawnState
            {
                CurrentNumber = initialSpawn,
                RemainingTime = Cooldown.OnEntry(refill > 0 ? refill : coolDown.Next(Random), time),
                Alive = refill > 0 ? new List<Entity>() : null
            };
            state = spawn;
            for (int i = 0; i < initialSpawn; i++)
            {
                Entity entity = Entity.Resolve(host.Manager, children);

                entity.Move(
                    host.X + (float) (Random.NextDouble()*0.5),
                    host.Y + (float) (Random.NextDouble()*0.5));
                Adopt(host, entity);
                host.Owner.EnterWorld(entity);
                spawn.Alive?.Add(entity);
            }
        }

        internal static void Adopt(Entity host, Entity entity)
        {
            var maker = host as Enemy;
            var child = entity as Enemy;
            if (maker == null || child == null) return;
            child.Terrain = maker.Terrain;
            child.BroughtBy = maker;
            if (maker.Terrain != wServer.realm.terrain.WmapTerrain.None) { child.Home = maker.SpawnPoint; child.Maker = maker; }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var spawn = (SpawnState) state;

            if (spawn.Alive != null)
            {
                if (!Cooldown.Elapse(ref spawn.RemainingTime, time)) return;
                spawn.RemainingTime = Cooldown.Rearm(spawn.RemainingTime, refill, time);
                spawn.Alive.RemoveAll(e => e.Owner == null || !host.Owner.Enemies.TryGetValue(e.Id, out Enemy live) || live != e);
                if (spawn.Alive.Count >= maxChildren) return;
                Entity child = Entity.Resolve(host.Manager, children);
                child.Move(host.X, host.Y);
                Adopt(host, child);
                host.Owner.EnterWorld(child);
                spawn.Alive.Add(child);
                return;
            }

            if (spawn.CurrentNumber < maxChildren && Cooldown.Elapse(ref spawn.RemainingTime, time))
            {
                Entity entity = Entity.Resolve(host.Manager, children);

                entity.Move(host.X, host.Y);
                Adopt(host, entity);
                host.Owner.EnterWorld(entity);
                spawn.RemainingTime = Cooldown.Rearm(spawn.RemainingTime, coolDown.Next(Random), time);
                spawn.CurrentNumber++;
            }
        }

        private sealed class SpawnState
        {
            public int CurrentNumber;
            public int RemainingTime;
            public List<Entity> Alive;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
