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
            var packet = new TextPacket
            {
                Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.ObjectId), ObjectId = host.Id, Stars = -1, BubbleTime = 5,
                Recipient = "", Text = host.Owner.Players.Count > 1 ? party : alone, CleanText = ""
            };
            foreach (Player p in host.Owner.PlayersCollision.HitTest(host.X, host.Y, 15).OfType<Player>())
                if (host.Dist(p) < 15)
                    p.Client.SendPacket(packet);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
