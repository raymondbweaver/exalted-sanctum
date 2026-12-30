using System;
using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private const int StateEveryMs = 1000;
        private SeasonCalendar.State passSeen;
        private PassProgress passProgress;
        private long bxpBeforeLoad;
        private int passSeason;
        private PassDef pass;
        private bool passDirty, passClaimBusy, passWanted;
        private long passSentAt = long.MinValue;

        public int Bxp { get { return passProgress == null ? 0 : BxpRules.Whole(passProgress.Thousandths); } }

        public void LoadBattlePass()
        {
            passWanted = true;
            FollowSeason();
        }

        private void TickBattlePass(RealmTime time)
        {
            if (!passWanted) return;
            if (SeasonCalendar.Now != passSeen || SeasonCalendar.Now.Open != pass) FollowSeason();
            if (!passDirty || passSentAt != long.MinValue && time.tickTimes - passSentAt < StateEveryMs) return;
            passSentAt = time.tickTimes;
            SendSeasonState();
        }

        private void FollowSeason()
        {
            var now = SeasonCalendar.Now;
            passSeen = now;
            int season = now.Id;
            var open = now.Open;
            if (open != null && pass == open && passSeason == season) { SendSeasonState(); return; }
            if (passProgress != null)
            {
                int savedAcc = AccountId, savedSeason = passSeason;
                string savedPass = pass.Id;
                long saved = passProgress.Thousandths;
                client.QueueDatabaseOperation(db => db.SaveBxp(savedAcc, savedSeason, savedPass, saved));
            }
            pass = open;
            passSeason = season;
            passProgress = null;
            bxpBeforeLoad = 0;
            SendAccelerators();
            RefreshMissions();
            if (open == null) { SendSeasonState(); return; }
            int accId = AccountId;
            DatabaseStep(db => db.ReadPass(accId, season, open.Id), (read, error) =>
            {
                if (pass != open || passSeason != season) return;
                if (error != null) { log.Warn("The battle pass of " + client.Describe() + " could not be read", error); return; }
                passProgress = read;
                long early = bxpBeforeLoad;
                bxpBeforeLoad = 0;
                SendSeasonState();
                if (early > 0) AddBxp(early);
            });
        }

        private void SendSeasonState()
        {
            passDirty = false;
            var now = SeasonCalendar.Now;
            var utc = DateTime.UtcNow;
            client.SendPacket(new SeasonStatePacket
            {
                Season = now.Name,
                SeasonSeconds = Seconds(now.End - utc),
                Pass = pass == null ? "" : pass.Id,
                PassName = pass == null ? "" : pass.Name,
                PassSeconds = pass == null ? 0 : Seconds(now.PassEnd - utc),
                Bxp = Bxp,
                Claimed = passProgress == null ? "" : string.Join(",", passProgress.Claimed.OrderBy(n => n))
            });
        }

        private static int Seconds(TimeSpan left) { return (int)Math.Max(0, Math.Min(int.MaxValue, left.TotalSeconds)); }

        private float BxpBonus { get { return (Seasonal ? BxpRules.SeasonalBonus : 0) + AcceleratorRules.BxpMult(accelerators, AcceleratorRules.Now()) - 1; } }

        private void EarnKillBxp(Enemy enemy)
        {
            if (pass == null || enemy.ObjectDesc == null || enemy.ObjectDesc.Bxp == null) return;
            AddBxp(BxpRules.ForKill(enemy.ObjectDesc.Bxp.Value, BxpBonus));
        }

        public void GainBxp(int bxp) { if (pass != null && bxp > 0) AddBxp((long)bxp * BxpRules.Unit); }

        private void AddBxp(long thousandths)
        {
            if (thousandths <= 0 || SeasonCalendar.Now.Open != pass) return;
            if (passProgress == null) { bxpBeforeLoad += thousandths; return; }
            int before = Bxp;
            passProgress.Thousandths += thousandths;
            int accId = AccountId, season = passSeason;
            string id = pass.Id;
            long total = passProgress.Thousandths;
            client.Owe("bxp", db => db.SaveBxp(accId, season, id, total));
            if (Bxp == before) return;
            passDirty = true;
            if (pass.Reached(Bxp) > pass.Reached(before)) SendInfo("New Battlepass milestone reached!");
        }

        public void ClaimBattlePass(string passId, byte wire)
        {
            if (pass == null || passProgress == null || passId != pass.Id || SeasonCalendar.Now.Open != pass) { PassRefused("This Battle Pass is not running."); return; }
            if (passClaimBusy) { PassRefused("Your last claim is still being handled."); return; }
            var open = pass;
            var progress = passProgress;
            var want = open.Milestones.Where(m => (wire == ClaimPassPacketAll || m.Wire == wire) && open.Claimable(m, Bxp, progress.Claimed)).ToList();
            if (want.Count == 0) { PassRefused("Something went wrong when claiming milestone."); return; }
            int season = passSeason, credits = 0;
            long total = progress.Thousandths;
            var storage = Storage;
            var ids = Manager.GameData.IdToObjectType;
            string data = new ItemData { Soulbound = true }.GetJson();
            passClaimBusy = true;
            DatabaseStep(db => db.ClaimPass(storage, season, open.Id, total, want, ids, data, out credits), (done, error) =>
            {
                passClaimBusy = false;
                if (error != null)
                {
                    log.Warn("The battle pass claim of " + client.Describe() + " failed", error);
                    PassRefused("Something went wrong when claiming milestone.");
                    return;
                }
                foreach (int n in done) progress.Claimed.Add(n);
                if (done.Count == 0) { PassRefused("Something went wrong when claiming milestone."); SendSeasonState(); return; }
                Credits = client.Account.Credits = credits;
                UpdateCount++;
                client.SendPacket(new ClaimPassResultPacket { Success = true });
                SendSeasonState();
            });
        }

        private const byte ClaimPassPacketAll = 255;

        private void PassRefused(string text)
        {
            SendError(text);
            client.SendPacket(new ClaimPassResultPacket { Success = false });
        }

        internal Item FitClass(Item item, Random rand)
        {
            if (item == null || item.Tier < 0 || accelerators.Count == 0 || !AcceleratorRules.ClassLoot(accelerators, AcceleratorRules.Now())) return item;
            var mine = Manager.GameData.ObjectDescs.ContainsKey(ObjectType) ? SlotTypes : null;
            if (mine == null || mine.Length < 4 || mine.Take(4).Contains(item.SlotType)) return item;
            int kind = wServer.logic.loot.TierLoot.WeaponT.Contains(item.SlotType) ? 0 : wServer.logic.loot.TierLoot.AbilityT.Contains(item.SlotType) ? 1
                : wServer.logic.loot.TierLoot.ArmorT.Contains(item.SlotType) ? 2 : -1;
            if (kind < 0) return item;
            var fits = Manager.GameData.Items.Values.Where(i => i.Tier == item.Tier && i.SlotType == mine[kind] && wServer.logic.loot.TierLoot.Drops(i)).ToArray();
            return fits.Length == 0 ? item : fits[rand.Next(fits.Length)];
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
