using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal class SpawnOnDeath : Behavior
    {
        public string name;
        public double prob;
        public int amount;

        public SpawnOnDeath(string obj, double probability, int amount=1)
        {
            this.name = obj;
            this.prob = probability;
            this.amount = amount;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                double p = this.prob;
                if (Random.NextDouble() < p)
                {
                    for (int i = 0; i < this.amount; i++)
                    {
                        Entity entity = Entity.Resolve(e.Host.Manager, this.name);
                        entity.Move(e.Host.X, e.Host.Y);
                        var portal = entity as Portal;
                        if (portal != null && !Portal.IsExit(portal.ObjectType))
                            portal.Open(portal.Descriptor.TimeoutTime * 1000);
                        e.Host.Owner.EnterWorld(entity);
                    }
                }
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
