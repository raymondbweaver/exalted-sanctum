using wServer.realm.entities;

namespace wServer.realm.commands
{
#if EXALTEDSANCTUM_TEST
    internal class SpawnRuleCommand : Command
    {
        public SpawnRuleCommand() : base("spawnrule", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string a = (args ?? "").Trim().ToLowerInvariant();
            if (a != "normal" && a != "test")
            {
                player.SendHelp("Usage: /spawnrule normal|test");
                return false;
            }
            lock (SpawnCommand.NormalRule)
                if (a == "normal") SpawnCommand.NormalRule.Add(player.AccountId); else SpawnCommand.NormalRule.Remove(player.AccountId);
            player.SendInfo("Spawn rule: " + a + ".");
            return true;
        }
    }
#endif
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
