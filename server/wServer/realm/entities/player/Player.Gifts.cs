using System;
using System.Collections.Generic;
using db;
using wServer.networking;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private int giftsWaiting;

        private void LoadGiftCount(PlayerPreload pre)
        {
            if (pre.Gifts >= 0) giftsWaiting = pre.Gifts;
            else log.WarnFormat("Gifts of {0} could not be counted", Name);
        }

        public void GiftReceived() { giftsWaiting++; UpdateCount++; }

        public void GiftClaimed() { giftsWaiting = Math.Max(0, giftsWaiting - 1); UpdateCount++; }

        private void ExportGiftStats(IDictionary<StatsType, object> stats) { stats[StatsType.GiftsWaiting] = StatBox.Int(giftsWaiting); }

        internal static void WatchGifts(RealmManager manager)
        {
            Database.GiftAdded += storage => manager.Logic.AddPendingAction(_ =>
            {
                Client client;
                if (manager.Clients.TryGetValue(storage.AccountId, out client) && client.Account?.CharacterSeason == storage.Season) client.Player?.GiftReceived();
            });
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
