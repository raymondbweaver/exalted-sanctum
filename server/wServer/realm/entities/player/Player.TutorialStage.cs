namespace wServer.realm.entities
{
    public partial class Player
    {
        public const int StageTutorial = 1, StageKitchen = 2;

        public int TutorialStage { get; private set; }

        public void ReachTutorialStage(int stage)
        {
            if (stage <= TutorialStage) return;
            TutorialStage = stage;
            int accId = AccountId;
            Client.QueueDatabaseOperation(db => db.RaiseTutorialStage(accId, stage));
        }

    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
