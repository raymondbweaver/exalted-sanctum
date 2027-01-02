using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using db;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.realm
{
    internal static class SeasonEnd
    {
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(SeasonEnd));
        private const int WatchMs = 5000;

        private static readonly ConcurrentDictionary<int, bool> endedByAdmin = new ConcurrentDictionary<int, bool>();
        private static Timer watch;
        private static int watching;

        internal static int RunningId(Database db, int accId)
        {
            if (endedByAdmin.ContainsKey(accId)) return 0;
            return SeasonClock.Current(db)?.Id ?? 0;
        }

        internal static SeasonEndResult Settle(Database db, RealmManager manager, Account acc)
        {
            var data = manager.GameData;
            var result = db.EndSeasonOf(acc.AccountId, RunningId(db, acc.AccountId), data.SeasonEndSwaps, data.Enchant.Settings, Vault.VaultStorage.MaxChests);
            bool gone;
            endedByAdmin.TryRemove(acc.AccountId, out gone);
            if (result != null) log.InfoFormat("Season end of account {0} ({1}): {2}", acc.AccountId, acc.Name, result);
            return result;
        }

        internal static void EndFor(RealmManager manager, int accId)
        {
            endedByAdmin[accId] = true;
            Client client;
            if (manager.Clients.TryGetValue(accId, out client)) SendOff(client);
        }

        internal static void NothingLeft(int accId) { endedByAdmin.TryRemove(accId, out _); }

        internal static void Watch(RealmManager manager)
        {
            using (var db = new Database(Program.Settings.GetValue<string>("conn")))
            {
                SeasonCalendar.Open(db, manager.GameData.Seasons);
                MissionSwitches.Read(db, manager.GameData.Missions);
            }
            watch = new Timer(_ => Look(manager), null, WatchMs, WatchMs);
        }

        internal static void StopWatch() { watch?.Dispose(); }

        private static void Look(RealmManager manager)
        {
            if (Interlocked.Exchange(ref watching, 1) != 0) return;
            try
            {
                var seasonal = manager.Clients.Values.Where(c => c.Account != null && c.Account.CharacterSeason != 0 && c.Player != null).ToList();
                using (var db = new Database(Program.Settings.GetValue<string>("conn")))
                {
                    SeasonCalendar.Read(db, manager.GameData.Seasons);
                    seasonal.RemoveAll(c => c.Account == null || RunningId(db, c.Account.AccountId) == c.Account.CharacterSeason);
                    foreach (var client in seasonal) SendOff(client);
                    MissionSwitches.Read(db, manager.GameData.Missions);
                }
            }
            catch (Exception e) { log.WarnFormat("the season could not be read: {0}: {1}", e.GetType().Name, e.Message); }
            finally { Interlocked.Exchange(ref watching, 0); }
        }

        private static void SendOff(Client client)
        {
            client.Manager.Logic.AddPendingAction(_ =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null || !player.Seasonal || client.SeasonSentOff) return;
                client.SeasonSentOff = true;
                client.Reconnect(new ReconnectPacket { Host = "", Port = Program.Port, GameId = World.NEXUS_ID, Name = "Nexus", Key = Empty<byte>.Array });
            });
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
