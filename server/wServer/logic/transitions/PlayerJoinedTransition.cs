using wServer.realm;

namespace wServer.logic.transitions
{
    internal class PlayerJoinedTransition : Transition
    {

        private readonly int ms;

        public PlayerJoinedTransition(int ms, string targetState)
            : base(targetState)
        {
            this.ms = ms;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return false;
            int now = LogicTicker.ServerMs;
            foreach (var p in host.Owner.Players.Values)
                if (p.Client != null && p.Client.MapInfoMs != 0 && now - p.Client.MapInfoMs >= ms) return true;
            return false;
        }
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
