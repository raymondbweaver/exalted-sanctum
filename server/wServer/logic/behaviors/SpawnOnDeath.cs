using wServer.realm;
using wServer.realm.entities;
using db;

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
                        {
                            OpenDropped(portal);
                        }
                        e.Host.Owner.EnterWorld(entity);
                    }
                }
            };
        }

        internal static void OpenDropped(Portal portal)
        {
            portal.Open(portal.Descriptor.TimeoutTime * 1000);
            portal.Modifiers = RollModifiers(portal.Manager.GameData, portal.Descriptor.DungeonName);
        }

        internal static db.DungeonModifiers RollModifiers(XmlData data, string dungeon)
        {
            if (!data.ModRolls.Rolls(dungeon)) return db.DungeonModifiers.None;
            return db.DungeonModifiers.Parse(data.ModRolls.Roll(dungeon, Random.NextDouble), data);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
