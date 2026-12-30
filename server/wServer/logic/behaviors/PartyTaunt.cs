using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal class PartyTaunt : Behavior
    {
        private readonly string alone, party;

        public PartyTaunt(string alone, string party)
        {
            this.alone = alone;
            this.party = party;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var packet = Fx.Line(host, host.Owner.Players.Count > 1 ? party : alone);
            foreach (Player p in host.Owner.PlayersCollision.HitTest(host.X, host.Y, 15).OfType<Player>())
                if (host.Dist(p) < 15)
                    p.Client.SendPacket(packet);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
