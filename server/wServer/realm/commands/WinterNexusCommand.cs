using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.realm.commands
{
    internal class WinterNexusCommand : Command
    {
        public WinterNexusCommand() : base("winternexus", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            CastleCommand.Go(player, player.Manager.AddWorld(new WinterNexus()));
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
