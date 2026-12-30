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
            Bring.By(host, target, host.X, host.Y);
            host.Owner.LeaveWorld(host);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
