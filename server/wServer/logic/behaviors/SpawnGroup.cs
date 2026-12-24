using System.Linq;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal class SpawnGroup : Behavior
    {
        private readonly ushort[] children;
        private readonly int initialSpawn;
        private readonly int maxChildren;
        private Cooldown coolDown;

        public SpawnGroup(string group, int maxChildren = 5, double initialSpawn = 0.5,
            Cooldown coolDown = new Cooldown())
        {
            children = BehaviorDb.InitGameData.ObjectDescs.Values
                .Where(x => x.Group == group)
                .Select(x => x.ObjectType).ToArray();
            this.maxChildren = maxChildren;
            this.initialSpawn = (int) (maxChildren*initialSpawn);
            this.coolDown = coolDown.Normalize(0);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new SpawnState
            {
                CurrentNumber = initialSpawn,
                RemainingTime = Cooldown.OnEntry(coolDown.Next(Random), time)
            };
            for (int i = 0; i < initialSpawn; i++)
            {
                Entity entity = Entity.Resolve(host.Manager, children[Random.Next(children.Length)]);

                entity.Move(
                    host.X + (float) (Random.NextDouble()*0.5),
                    host.Y + (float) (Random.NextDouble()*0.5));
                (entity as Enemy).Terrain = (host as Enemy).Terrain;
                host.Owner.EnterWorld(entity);
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var spawn = (SpawnState) state;

            if (spawn.CurrentNumber < maxChildren && Cooldown.Elapse(ref spawn.RemainingTime, time))
            {
                Entity entity = Entity.Resolve(host.Manager, children[Random.Next(children.Length)]);

                entity.Move(host.X, host.Y);
                (entity as Enemy).Terrain = (host as Enemy).Terrain;
                host.Owner.EnterWorld(entity);
                spawn.RemainingTime = Cooldown.Rearm(spawn.RemainingTime, coolDown.Next(Random), time);
                spawn.CurrentNumber++;
            }
        }

        private sealed class SpawnState
        {
            public int CurrentNumber;
            public int RemainingTime;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
