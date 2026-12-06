using wServer.realm;

namespace wServer.logic.behaviors
{
    internal class Transform : Behavior
    {

        private readonly ushort target;

        public Transform(string target)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Entity entity = Entity.Resolve(host.Manager, target);

            entity.Move(host.X, host.Y);
            host.Owner.EnterWorld(entity);
            host.Owner.LeaveWorld(host);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
