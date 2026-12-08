using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.realm.commands
{
    internal class WinterNexusCommand : Command
    {
        public WinterNexusCommand() : base("winternexus", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var world = player.Manager.AddWorld(new WinterNexus());
            player.Client.Reconnect(new ReconnectPacket { Host = "", Port = Program.Port, GameId = world.Id, Name = world.Name, Key = Empty<byte>.Array });
            return true;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
