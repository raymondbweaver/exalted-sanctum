using System.Linq;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.realm.commands
{
    internal class OpenRealmCommand : Command
    {
        public OpenRealmCommand() : base("openrealm", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var realm = GameWorld.AutoName(1, true);
            player.Manager.Monitor.Open(realm);
            player.SendInfo("Opening the realm " + realm.Name + "; its portal comes to the Nexus when its map has loaded.");
            return true;
        }
    }

    internal class RealmsCommand : Command
    {
        public RealmsCommand() : base("realms", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var monitor = player.Manager.Monitor;
            string[] names;
            names = monitor.OpenRealms().Select(w => w.Name + " (" + w.Id + ", " + w.Players.Count + " players)").ToArray();
            player.SendInfo(string.Format("{0} realms open, {1} kept open: {2}", names.Length, monitor.Wanted, string.Join(", ", names)));
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
