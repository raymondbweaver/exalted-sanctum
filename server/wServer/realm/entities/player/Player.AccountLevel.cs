using ExaltedSanctum.Protocol;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public int AccountLevel { get; private set; }

        public void SetAccountLevel(int level)
        {
            AccountLevel = level;
            UpdateCount++;
            Client.QueueDatabaseOperation(db => db.SetAccountLevel(AccountId, level));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
