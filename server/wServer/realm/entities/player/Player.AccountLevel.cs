using System;
using System.Collections.Generic;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private const long TutorialXp = 50;

        public int AccountLevel { get; private set; }
        public long AccountXp { get; private set; }
        private bool accountClaimBusy;

        private void LoadAccountXp(long alxp)
        {
            AccountXp = alxp >= 0 ? alxp : Manager.GameData.AccountLevels.Threshold(AccountLevel);
            NoteAccountXp();
        }

        private readonly List<KeyValuePair<DateTime, long>> accountXpSeen = new List<KeyValuePair<DateTime, long>>();
        private static readonly TimeSpan AccountXpBeforeAge = TimeSpan.FromSeconds(5);

        private void NoteAccountXp()
        {
            var now = DateTime.UtcNow;
            accountXpSeen.Add(new KeyValuePair<DateTime, long>(now, AccountXp));
            int old = accountXpSeen.FindLastIndex(p => p.Key <= now - AccountXpBeforeAge);
            if (old > 0) accountXpSeen.RemoveRange(0, old);
        }

        public long AccountXpBefore()
        {
            if (accountXpSeen.Count == 0) return AccountXp;
            var cut = DateTime.UtcNow - AccountXpBeforeAge;
            long before = accountXpSeen[0].Value;
            foreach (var p in accountXpSeen) if (p.Key <= cut) before = p.Value;
            return before;
        }

        public int EarnedAccountLevel { get { return Manager.GameData.AccountLevels.LevelFor(AccountXp); } }

        public void SetAccountLevel(int level)
        {
            AccountLevel = level;
            AccountXp = Manager.GameData.AccountLevels.Threshold(level);
            NoteAccountXp();
            UpdateCount++;
            long alxp = AccountXp;
            Client.QueueDatabaseOperation(db => { db.SetAccountLevel(AccountId, level); db.SetAccountXp(AccountId, alxp); });
        }

        public void GainAccountXp(long amount)
        {
            if (amount <= 0) return;
            AccountXp += amount;
            NoteAccountXp();
            UpdateCount++;
            long alxp = AccountXp;
            Client.QueueDatabaseOperation(db => db.SetAccountXp(AccountId, alxp));
        }

        private void AccountXpKilled(Enemy enemy)
        {
            if (Owner is Tutorial && enemy.ObjectDesc.ObjectId == "Evil Chicken God" && AccountXp < TutorialXp)
                GainAccountXp(TutorialXp - AccountXp);
            GainAccountXp(BossAccountXp(enemy));
        }

        private static long BossAccountXp(Enemy enemy) { return 0; }

        public void ClaimAccountLevel(int level)
        {
            var list = Manager.GameData.AccountLevels;
            if (accountClaimBusy) { AccountClaimRefused(level, "Your last claim is still being handled."); return; }
            if (level <= AccountLevel) { AccountClaimRefused(level, "You have already claimed this reward."); return; }
            if (level > AccountLevel + 1) { AccountClaimRefused(level, "Claim the rewards of Account Level " + (AccountLevel + 1) + " first."); return; }
            var tier = list.Get(level);
            if (tier == null || level > EarnedAccountLevel) { AccountClaimRefused(level, "Reach Account Level " + level + " to claim this reward."); return; }
            var acc = Client.Account;
            int accId = AccountId;
            string data = new ItemData { Soulbound = true }.GetJson();
            var ids = Manager.GameData.IdToObjectType;
            accountClaimBusy = true;
            Client.DatabaseThen(db =>
            {
                if (!db.ClaimAccountLevel(accId, level)) return Tuple.Create(false, -1, 0);
                var gifts = new List<int>();
                int fame = -1;
                try
                {
                    foreach (var r in tier.Rewards)
                    {
                        ushort type;
                        int amount;
                        if (r.StartsWith("item:") && ids.TryGetValue(r.Substring(5), out type)) gifts.Add(db.AddGift(accId, type, data));
                        else if (r.StartsWith("fame:") && int.TryParse(r.Substring(5), out amount)) fame = db.UpdateFame(acc, amount);
                    }
                }
                catch
                {
                    foreach (var g in gifts) db.DeleteGift(accId, g);
                    db.SetAccountLevel(accId, level - 1);
                    throw;
                }
                return Tuple.Create(true, fame, gifts.Count);
            }, (done, err) =>
            {
                accountClaimBusy = false;
                if (Client?.Player != this) return;
                if (err != null || done == null) { AccountClaimRefused(level, "Your reward could not be sent. Try again."); return; }
                if (!done.Item1) { AccountClaimRefused(level, "You have already claimed this reward."); return; }
                AccountLevel = level;
                if (done.Item2 >= 0) CurrentFame = acc.Stats.Fame = done.Item2;
                UpdateCount++;
                if (done.Item3 > 0) SendInfo(done.Item3 > 1 ? "New Gifts in Vault" : "New Gift in Vault");
                Client.SendPacket(new AccountLevelRewardResultPacket { Success = true, Level = (byte)level, Rewards = tier.RewardText });
            });
        }

        private void AccountClaimRefused(int level, string text)
        {
            SendError(text);
            Client.SendPacket(new AccountLevelRewardResultPacket { Success = false, Level = (byte)Math.Max(0, Math.Min(255, level)), Rewards = "" });
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
