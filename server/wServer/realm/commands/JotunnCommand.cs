using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class JotunnCommand : Command
    {
        public JotunnCommand() : base("jotunnstate", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var oryx = (player.Owner as GameWorld)?.Overseer;
            if (oryx == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            if ((args ?? "").Trim() == "presents") player.SendInfo("Presents laid: " + oryx.LayPresents());
            foreach (string line in oryx.JotunnLines()) player.SendInfo(line);
            return true;
        }
    }
}
#endif
// Last modified by raymond at 3:31 PM EST December 19th, 2026
