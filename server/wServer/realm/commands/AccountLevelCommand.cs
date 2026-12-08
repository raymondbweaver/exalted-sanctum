using wServer.realm.entities;
using ExaltedSanctum.Protocol;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class AccountLevelCommand : Command
    {
        public AccountLevelCommand() : base("accountlevel", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int level;
            if (string.IsNullOrWhiteSpace(args)) { player.SendInfo("Account level " + player.AccountLevel + " (Pet Yard " + AccountLevels.PetYard + ", Enchanter " + AccountLevels.Enchanter + ", Forge " + AccountLevels.Forge + ", Crucible " + AccountLevels.Crucible + ")"); return true; }
            if (!int.TryParse(args.Trim(), out level) || level < 0 || level > AccountLevels.Max)
            {
                player.SendHelp("Usage: /accountlevel <0-" + AccountLevels.Max + ">");
                return false;
            }
            player.SetAccountLevel(level);
            player.SendInfo("Account level " + level);
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
