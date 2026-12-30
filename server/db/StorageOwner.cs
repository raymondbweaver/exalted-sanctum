using MySqlConnector;

namespace db
{
    public struct StorageOwner
    {
        public readonly int AccountId, Season;

        public StorageOwner(int accountId, int season) { AccountId = accountId; Season = season; }

        public bool Seasonal { get { return Season != 0; } }

        public void AddTo(MySqlCommand cmd)
        {
            cmd.Parameters.AddWithValue("@accId", AccountId);
            cmd.Parameters.AddWithValue("@season", Season);
        }

        public override string ToString() { return Seasonal ? AccountId + " (season " + Season + ")" : AccountId.ToString(); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
