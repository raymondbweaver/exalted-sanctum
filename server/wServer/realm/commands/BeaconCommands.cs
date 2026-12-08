using System.Linq;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class BeaconsCommand : Command
    {
        public BeaconsCommand() : base("beacons", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (args.Trim() == "clear")
            {
                player.ClearBeacons();
                player.SendInfo("Beacons: this account's unlocked beacons are forgotten");
                return true;
            }
            var lines = RealmBeacons.Describe(player.Owner, player).ToList();
            if (lines.Count == 0)
            {
                player.SendInfo("Beacons: this world has none");
                return true;
            }
            player.SendInfo("Beacons: " + lines.Count + ", unlocked by you: " + player.UnlockedBeacons.Count());
            foreach (var line in lines) player.SendInfo("Beacon " + line);
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
