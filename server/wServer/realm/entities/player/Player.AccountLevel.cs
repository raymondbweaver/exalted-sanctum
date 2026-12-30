using System;
using System.Collections.Generic;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public static class AccountXpRules
    {
        public static long ForKill(float? exp, double dungeonXp) { return Math.Max(1L, (long)((exp ?? 0f) * dungeonXp / 10.0 + 1e-6)); }

        public static long ForDeath(int baseFame) { return Math.Max(0, baseFame) * 100L; }
    }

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
            EarnedAccountLevel = Manager.GameData.AccountLevels.LevelFor(AccountXp);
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

        public int EarnedAccountLevel { get; private set; }

        public void SetAccountLevel(int level)
        {
            AccountLevel = level;
            AccountXp = Manager.GameData.AccountLevels.Threshold(level);
            NoteAccountXp();
            UpdateCount++;
            long alxp = AccountXp;
            Client.QueueDatabaseOperation(db => { db.SetAccountLevel(AccountId, level); db.SetAccountXp(AccountId, alxp); });
            OweAccountXp();
        }

        private void OweAccountXp()
        {
            int accId = AccountId;
            long alxp = AccountXp;
            Client.Owe("alxp", db => db.SetAccountXp(accId, alxp));
        }

        public void GainAccountXp(long amount)
        {
            if (amount <= 0) return;
            AccountXp += amount;
            NoteAccountXp();
            UpdateCount++;
            OweAccountXp();
        }

        public void EarnKillAccountXp(Enemy enemy)
        {
            if (Owner is Tutorial || Owner is Kitchen) return;
            EarnKillBxp(enemy);
            var fx = DungeonEffects;
            GainAccountXp(AccountXpRules.ForKill(enemy.ObjectDesc.Exp, fx == null ? 1.0 : fx.XpMult));
        }

        private Action EarnDeathAccountXp()
        {
            int accId = AccountId;
            long before = AccountXp;
            GainAccountXp(AccountXpRules.ForDeath(Fame));
            long after = AccountXp;
            bool written = false;
            Client.Owe("alxp", db => db.SetAccountXp(accId, written ? after : before));
            return () => written = true;
        }

        private void AccountXpKilled(Enemy enemy)
        {
            if (Owner is Tutorial && enemy.ObjectDesc.ObjectId == "Evil Chicken God" && AccountXp < TutorialXp)
                GainAccountXp(TutorialXp - AccountXp);
        }

        private Tuple<ushort, string, string> RewardItem(ushort type, int rarity)
        {
            var data = new ItemData { Soulbound = true };
            Item item;
            if (rarity <= 0 || !Manager.GameData.Items.TryGetValue(type, out item)) return Tuple.Create(type, data.GetJson(), "");
            var rolled = Enchanted(Manager.GameData, item, data, rarity);
            if (rolled == null || rolled.Enchantments == null) return Tuple.Create(type, data.GetJson(), "");
            var slots = new string[EnchantRules.MaxSlots];
            for (int i = 0; i < slots.Length; i++) slots[i] = i < rolled.Enchantments.Length ? rolled.Enchantments[i].ToString() : "-3";
            return Tuple.Create(type, rolled.GetJson(), ":" + string.Join("_", slots));
        }

        public void ClaimAccountLevel(int level, string indexes)
        {
            var list = Manager.GameData.AccountLevels;
            if (accountClaimBusy) { AccountClaimRefused(level, "Your last claim is still being handled."); return; }
            if (level <= AccountLevel) { AccountClaimRefused(level, "You have already claimed this reward."); return; }
            if (level > AccountLevel + 1) { AccountClaimRefused(level, "Claim the rewards of Account Level " + (AccountLevel + 1) + " first."); return; }
            var tier = list.Get(level);
            if (tier == null || level > EarnedAccountLevel) { AccountClaimRefused(level, "Reach Account Level " + level + " to claim this reward."); return; }
            var rewards = tier.Chosen(indexes);
            if (rewards == null) { AccountClaimRefused(level, "Choose one of the rewards of Account Level " + level + "."); return; }
            var acc = Client.Account;
            int accId = AccountId;
            long alxp = AccountXp;
            var ids = Manager.GameData.IdToObjectType;
            var items = new List<Tuple<ushort, string, string>>();
            var text = new List<string>();
            foreach (var r in rewards)
            {
                ushort type;
                bool isItem = r.StartsWith("item:") && ids.TryGetValue(r.Substring(5), out type);
                if (isItem) items.Add(RewardItem(ids[r.Substring(5)], tier.Rarity));
                text.Add(isItem ? r + items[items.Count - 1].Item3 : r);
            }
            accountClaimBusy = true;
            DatabaseStep(db =>
            {
                if (!db.ClaimAccountLevel(accId, level)) return Tuple.Create(false, -1, 0);
                db.SetAccountXp(accId, alxp);
                var gifts = new List<int>();
                int fame = -1;
                try
                {
                    foreach (var i in items) gifts.Add(db.AddGift(acc.Storage, i.Item1, i.Item2));
                    foreach (var r in rewards)
                    {
                        int amount;
                        if (r.StartsWith("fame:") && int.TryParse(r.Substring(5), out amount)) fame = db.UpdateFame(acc, amount);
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
                Client.SendPacket(new AccountLevelRewardResultPacket { Success = true, Level = (byte)level, Rewards = string.Join(",", text) });
            });
        }

        private void AccountClaimRefused(int level, string text)
        {
            SendError(text);
            Client.SendPacket(new AccountLevelRewardResultPacket { Success = false, Level = (byte)Math.Max(0, Math.Min(255, level)), Rewards = "" });
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
