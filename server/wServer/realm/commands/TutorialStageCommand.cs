using wServer.realm.entities;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class TutorialStageCommand : Command
    {
        public TutorialStageCommand() : base("tutorialstage", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int stage = -1;
            if (!string.IsNullOrWhiteSpace(args) && (!int.TryParse(args.Trim(), out stage) || stage < 0 || stage > Player.StageKitchen))
            {
                player.SendHelp("Usage: /tutorialstage [0-" + Player.StageKitchen + "]");
                return false;
            }
            int accId = player.AccountId;
            if (stage >= 0) player.SetTutorialStage(stage);
            player.Client.DatabaseThen(db =>
            {
                if (stage >= 0) db.SetTutorialStage(accId, stage);
                return db.GetTutorialStage(accId);
            }, (text, err) =>
            {
                if (player.Client == null || player.Client.Player != player) return;
                player.SendInfo(err != null || text == null ? "The tutorial stage could not be read." : text);
            });
            return true;
        }
    }

    internal class TutorialRequiredCommand : Command
    {
        public TutorialRequiredCommand() : base("tutorialrequired", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string word = (args ?? "").Trim().ToLowerInvariant();
            if (word.Length > 0)
            {
                if (word != "on" && word != "off")
                {
                    player.SendHelp("Usage: /tutorialrequired [on|off]");
                    return false;
                }
                Program.Settings.SetValue("tutorialRequired", word == "on" ? "true" : "false");
            }
            player.SendInfo("Tutorial required: " + (worlds.Tutorial.Required ? "on" : "off"));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 2:02 AM EST December 21st, 2026
