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
}
#endif
// Last modified by raymond at 3:31 PM EST December 19th, 2026
