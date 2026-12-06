using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal class SpawnPack : Behavior
    {
        private readonly ushort child;
        private readonly int count;
        private readonly double radius;
        private readonly Cooldown coolDown;

        public SpawnPack(string child, int count, double radius, Cooldown coolDown)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.count = count;
            this.radius = radius;
            this.coolDown = coolDown.Normalize();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(coolDown.Next(Random), time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.CountEntity(radius, child) > 0)
            {
                state = coolDown.Next(Random);
                return;
            }
            int cool = (int) state - time.thisTickTimes;
            if (cool <= 0)
            {
                for (int i = 0; i < count; i++)
                {
                    Entity entity = Entity.Resolve(host.Manager, child);
                    entity.Move(host.X + (float) (Random.NextDouble()*2 - 1), host.Y + (float) (Random.NextDouble()*2 - 1));
                    var maker = host as Enemy;
                    var pup = entity as Enemy;
                    if (maker != null && pup != null) pup.Terrain = maker.Terrain;
                    host.Owner.EnterWorld(entity);
                }
                cool = coolDown.Next(Random);
            }
            state = cool;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
