using wServer.realm.entities;

namespace wServer.realm.commands
{
    internal class AlienInvasionCommand : Command
    {
        public AlienInvasionCommand() : base("alieninvasion", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var oryx = (player.Owner as worlds.GameWorld)?.Overseer;
            if (oryx == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            player.SendInfo(oryx.InvasionCommand((args ?? "").Trim().ToLowerInvariant()));
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
