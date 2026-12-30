using db;
using wServer.realm.worlds;

namespace wServer.networking
{
    public partial class Client
    {
        internal Vault.VaultRows SeasonVault;

        internal bool SeasonSentOff;

        internal SeasonEndResult SeasonEnded;

        internal void ReadSeasonVault(Database db)
        {
            var acc = Account;
            if (acc != null && acc.CharacterSeason != 0 && EntryWorld() is Vault) SeasonVault = Vault.ReadSeasonal(db, acc.Storage, Manager);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
