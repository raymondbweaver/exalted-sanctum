using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private List<DailyQuestRow> questRows;
        public const int StorageObjectId = -2;
        private bool questBusy;
        private HashSet<string> questOnce = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public void FetchDailyQuests()
        {
            if (!(Owner is DailyQuestRoom)) { SendError("Talk to the Tinkerer in the Daily Quest Room."); return; }
            var list = Manager.GameData.DailyQuests;
            var day = DailyQuestList.Today;
            int acc = AccountId;
            var storage = Storage;
            var picked = list.Pick(acc, day).Select(q => q.Id).ToList();
            Client.DatabaseThen(db => Tuple.Create(db.DailyQuests(acc, day, picked), StorageTypes(db, storage), db.OnceQuestsDone(acc)), (done, err) =>
            {
                if (err != null || done == null || done.Item1 == null || Client?.Player != this) return;
                questOnce = done.Item3;
                SendDailyQuests(done.Item1, done.Item2);
            });
        }

        private int[] StorageTypes(Database db, StorageOwner storage)
        {
            int[] types; ItemData[] datas;
            db.ReadForgeChest(storage, Manager.GameData.ForgeSettings.ChestSlots, out types, out datas);
            return types;
        }

        private void SendDailyQuests(List<DailyQuestRow> rows, int[] storage)
        {
            questRows = rows;
            var list = Manager.GameData.DailyQuests;
            var quests = new List<QuestFetchResponsePacket.Quest>();
            var now = DateTime.UtcNow;
            foreach (var row in rows)
            {
                var q = list.Get(row.QuestId);
                if (q == null) continue;
                quests.Add(new QuestFetchResponsePacket.Quest
                {
                    Id = q.Id, Name = q.Name, Description = q.Description, Category = q.Category, Weight = q.Weight, Expiration = q.ExpirationAt(now),
                    Requirements = q.Needs.Select(t => (int)t).ToArray(), Rewards = q.RewardsAt(now).Select(t => (int)t).ToArray(),
                    Completed = (row.Completed > 0 || q.OncePerAccount && questOnce.Contains(q.Id)) && !q.Repeatable,
                    Repeatable = q.Repeatable, ItemOfChoice = q.ItemOfChoice
                });
            }
            Client.SendPacket(new QuestFetchResponsePacket { Quests = quests.ToArray(), RefreshPrice = -1, RefreshesLeft = 0, SecondsToReset = DailyQuestList.SecondsToReset, Storage = storage });
        }

        private const string OnceDone = "This is a one per account quest, and you have completed it.";

        private void QuestRefused(string text)
        {
            Client.SendPacket(new QuestRedeemResponsePacket { Ok = false, Message = text });
            SendError(text);
        }

        public void RedeemDailyQuest(string questId, int choice, ObjectSlot[] offered)
        {
            if (!(Owner is DailyQuestRoom)) { QuestRefused("Talk to the Tinkerer in the Daily Quest Room."); return; }
            if (questBusy) { QuestRefused("The Tinkerer is still busy with your last quest."); return; }
            var q = Manager.GameData.DailyQuests.Get(questId);
            var row = questRows?.FirstOrDefault(r => string.Equals(r.QuestId, questId, StringComparison.OrdinalIgnoreCase));
            if (q == null || row == null) { QuestRefused("That quest is not on today's list."); return; }
            if (q.OncePerAccount && questOnce.Contains(q.Id)) { QuestRefused(OnceDone); return; }
            if (row.Completed > 0 && !q.Repeatable) { QuestRefused("You have already completed this quest today. Come back when the quests refresh."); return; }
            var rewards = q.RewardsAt(DateTime.UtcNow);
            if (q.ItemOfChoice)
            {
                if (!rewards.Contains((ushort)choice) || choice <= 0) { QuestRefused("Choose one of the rewards first."); return; }
                rewards = new[] { (ushort)choice };
            }

            var slots = new List<int>();
            var storage = new List<Tuple<int, ushort>>();
            if (!ReadOffered(q, offered, slots, storage)) return;

            var taken = slots.Select(s => Tuple.Create(s, Inventory[s], Inventory.Data[s])).ToList();
            foreach (var s in slots) { Inventory[s] = null; Inventory.Data[s] = null; }
            UpdateCount++;
            Client.Save();
            questBusy = true;
            var day = DailyQuestList.Today;
            int acc = AccountId;
            var owner = Storage;
            string data = new ItemData { Soulbound = true }.GetJson();
            string refusal = null;
            DatabaseStep(db =>
            {
                var took = new List<Tuple<int, int, ItemData>>();
                if (storage.Count > 0)
                {
                    int[] types; ItemData[] datas;
                    db.ReadForgeChest(owner, Manager.GameData.ForgeSettings.ChestSlots, out types, out datas);
                    foreach (var s in storage)
                        if (s.Item1 >= types.Length || types[s.Item1] != s.Item2) { refusal = "Those items are no longer in your Material Storage."; return null; }
                    foreach (var s in storage) { took.Add(Tuple.Create(s.Item1, types[s.Item1], datas[s.Item1])); types[s.Item1] = -1; datas[s.Item1] = null; }
                    db.SaveForgeChest(owner, types, datas);
                }
                Action restore = () => PutBackInStorage(db, owner, took);
                var gifts = new List<Database.Gift>();
                try
                {
                    if (q.OncePerAccount && !db.CompleteOnceQuest(acc, q.Id)) { refusal = OnceDone; restore(); return null; }
                    if (!db.CompleteDailyQuest(acc, day, q.Id, q.Repeatable))
                    {
                        if (q.OncePerAccount) db.UncompleteOnceQuest(acc, q.Id);
                        restore();
                        return null;
                    }
                    try
                    {
                        foreach (var t in rewards) gifts.Add(new Database.Gift { Id = db.AddGift(owner, t, data), Type = t, Data = data });
                    }
                    catch
                    {
                        foreach (var g in gifts) db.DeleteGift(acc, g.Id);
                        db.UncompleteDailyQuest(acc, day, q.Id);
                        if (q.OncePerAccount) db.UncompleteOnceQuest(acc, q.Id);
                        throw;
                    }
                }
                catch
                {
                    restore();
                    throw;
                }
                return Tuple.Create(gifts, db.LoadDailyQuests(acc, day), StorageTypes(db, owner), db.OnceQuestsDone(acc));
            }, (done, err) =>
            {
                questBusy = false;
                if (done == null)
                {
                    GiveBack(taken, owner);
                    if (Client?.Player == this)
                        QuestRefused(refusal ?? (err != null ? "The Tinkerer could not take your items. Try again." : "You have already completed this quest today. Come back when the quests refresh."));
                    return;
                }
                if (Client?.Player != this) return;
                var vault = Owner as Vault;
                if (vault != null) foreach (var g in done.Item1) vault.GiftArrived(g);
                Client.SendPacket(new QuestRedeemResponsePacket { Ok = true, Message = "" });
                SendInfo(done.Item1.Count > 1 ? "New Gifts in Vault" : "New Gift in Vault");
                questOnce = done.Item4;
                SendDailyQuests(done.Item2, done.Item3);
            });
        }

        private bool ReadOffered(db.DailyQuest q, ObjectSlot[] offered, List<int> slots, List<Tuple<int, ushort>> storage)
        {
            foreach (var o in offered)
            {
                if (o.ObjectId == StorageObjectId)
                {
                    if (storage.Any(s => s.Item1 == o.SlotId)) { QuestRefused("Those items are no longer in your Material Storage."); return false; }
                    storage.Add(Tuple.Create((int)o.SlotId, (ushort)o.ObjectType));
                    continue;
                }
                if (o.ObjectId != Id || o.SlotId < 4 || o.SlotId >= Inventory.Length || slots.Contains(o.SlotId) ||
                    Inventory[o.SlotId] == null || Inventory[o.SlotId].ObjectType != (ushort)o.ObjectType)
                {
                    QuestRefused("Those items are no longer in your inventory.");
                    return false;
                }
                slots.Add(o.SlotId);
            }
            var handed = slots.Select(s => Inventory[s].ObjectType).Concat(storage.Select(s => s.Item2)).OrderBy(t => t).ToList();
            if (!handed.SequenceEqual(q.Needs.OrderBy(t => t)))
            {
                QuestRefused("You do not have the items this quest asks for.");
                return false;
            }
            return true;
        }

        private void PutBackInStorage(Database db, StorageOwner owner, List<Tuple<int, int, ItemData>> took)
        {
            if (took.Count == 0) return;
            int[] types; ItemData[] datas;
            db.ReadForgeChest(owner, Manager.GameData.ForgeSettings.ChestSlots, out types, out datas);
            foreach (var t in took)
            {
                int at = t.Item1 < types.Length && types[t.Item1] < 0 ? t.Item1 : Array.FindIndex(types, x => x < 0);
                if (at >= 0) { types[at] = t.Item2; datas[at] = t.Item3; }
                else db.AddGift(owner, (ushort)t.Item2, t.Item3 == null ? "{}" : t.Item3.GetJson());
            }
            db.SaveForgeChest(owner, types, datas);
        }

        private void GiveBack(List<Tuple<int, Item, ItemData>> taken, StorageOwner storage)
        {
            bool here = Client?.Player == this && Owner != null;
            var lost = new List<Tuple<int, Item, ItemData>>();
            foreach (var t in taken)
            {
                if (here && Inventory[t.Item1] == null) { Inventory[t.Item1] = t.Item2; Inventory.Data[t.Item1] = t.Item3; }
                else lost.Add(t);
            }
            if (here) { UpdateCount++; Client.Save(); }
            if (lost.Count == 0) return;
            var queue = Client ?? Manager.Clients.Values.FirstOrDefault();
            queue?.QueueDatabaseOperation(db =>
            {
                foreach (var t in lost) db.AddGift(storage, t.Item2.ObjectType, t.Item3 == null ? "{}" : t.Item3.GetJson());
            });
        }

        public void ResetDailyQuests(bool once = false)
        {
            int acc = AccountId;
            questRows = null;
            if (once) questOnce.Clear();
            Client.DatabaseThen(db => db.ResetDailyQuests(acc, once), (n, err) =>
            {
                if (Client?.Player != this) return;
                if (err != null) { SendError("The quests could not be reset."); return; }
                SendInfo("Your daily quests start over (" + n + " rows).");
                if (Owner is DailyQuestRoom) FetchDailyQuests();
            });
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
