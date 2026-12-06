using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private HashSet<string> unlockedBeacons;

        public bool HasBeacon(string key)
        {
            return RealmBeacons.StartsUnlocked(key) || unlockedBeacons != null && unlockedBeacons.Contains(key);
        }

        private void LoadBeacons()
        {
            if (!(Owner is GameWorld)) return;
            int accId = AccountId;
            Client.DatabaseThen(db => db.ReadUnlockedBeacons(accId), (list, err) =>
            {
                unlockedBeacons = list ?? new HashSet<string>();
                foreach (var b in Owner?.Beacons.Values ?? new TeleportBeacon[0]) b.UpdateCount++;
            });
        }

        public void UnlockBeacon(TeleportBeacon beacon)
        {
            if (unlockedBeacons == null || !unlockedBeacons.Add(beacon.Key)) return;
            beacon.UpdateCount++;
            string key = beacon.Key;
            int accId = AccountId;
            Client.QueueDatabaseOperation(db => db.AddUnlockedBeacon(accId, key));
        }

        public void ClearBeacons()
        {
            unlockedBeacons = new HashSet<string>();
            foreach (var b in Owner?.Beacons.Values ?? new TeleportBeacon[0]) b.UpdateCount++;
            int accId = AccountId;
            Client.QueueDatabaseOperation(db => db.ClearUnlockedBeacons(accId));
        }

        public IEnumerable<string> UnlockedBeacons { get { return RealmBeacons.OpenToAll.Union(unlockedBeacons ?? new HashSet<string>()); } }

        private bool SeesFromAfar(Entity e)
        {
            var beacon = e as TeleportBeacon;
            return beacon != null && HasBeacon(beacon.Key);
        }

        private bool BeaconTeleportRefused(TeleportBeacon beacon)
        {
            if (Owner is GameWorld && HasBeacon(beacon.Key)) return false;
            SendNotice(NoticeType.TeleportationError, "Beacon not enabled right now");
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
