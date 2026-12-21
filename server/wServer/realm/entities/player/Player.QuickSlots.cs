using System;
using System.Collections.Generic;
using db;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public const int QuickSlotCount = 3;
        public const int BaseQuickSlots = 2;
        private bool quickSlot3;
        public int QuickSlotsOpen { get { return quickSlot3 ? QuickSlotCount : BaseQuickSlots; } }
        public const int QuickSlotBase = 252;

        private readonly Item[] quickItems = new Item[QuickSlotCount];
        private readonly int[] quickCounts = new int[QuickSlotCount];
        private readonly object[] quickBoxes = new object[QuickSlotCount];

        public static bool IsQuickSlot(int slotId) { return slotId >= QuickSlotBase && slotId < QuickSlotBase + QuickSlotCount; }

        public Item QuickItem(int k) { return quickItems[k]; }
        public int QuickCount(int k) { return quickCounts[k]; }

        private void LoadQuickSlots(string saved)
        {
            var parts = (saved ?? "").Split(',');
            quickSlot3 = parts.Length > 3 && parts[3] == "belt";
            for (int k = 0; k < QuickSlotCount && k < parts.Length; k++)
            {
                var pair = parts[k].Split(':');
                int type, count;
                Item item;
                if (pair.Length == 2 && int.TryParse(pair[0], out type) && int.TryParse(pair[1], out count) && count > 0 &&
                    Manager.GameData.Items.TryGetValue((ushort)type, out item) && item.QuickslotMax > 0)
                {
                    quickItems[k] = item;
                    quickCounts[k] = Math.Min(count, item.QuickslotMax);
                    if (k >= BaseQuickSlots) quickSlot3 = true;
                }
            }
        }

        private bool UseQuickslotBelt()
        {
            if (quickSlot3)
            {
                SendError("You already have all your quick slots.");
                return false;
            }
            quickSlot3 = true;
            UpdateCount++;
            return true;
        }

        private string QuickSlotsText()
        {
            var parts = new string[QuickSlotCount];
            for (int k = 0; k < QuickSlotCount; k++)
                parts[k] = (quickItems[k] != null ? quickItems[k].ObjectType : -1) + ":" + quickCounts[k];
            return string.Join(",", parts) + (quickSlot3 ? ",belt" : "");
        }

        protected override void ExportOwnStats(IDictionary<StatsType, object> stats)
        {
            for (int k = 0; k < QuickSlotsOpen; k++)
            {
                var q = new QuickSlotStat(quickItems[k] != null ? quickItems[k].ObjectType : -1, quickCounts[k]);
                var box = quickBoxes[k];
                if (box == null || ((QuickSlotStat) box).ItemType != q.ItemType || ((QuickSlotStat) box).Count != q.Count) quickBoxes[k] = box = q;
                stats[(StatsType)((int)StatsType.QuickSlot0 + k)] = box;
            }
            ExportBackpackStats(stats);
            ExportOwnExaltationStats(stats);
            ExportEnchantStats(stats);
            ExportGiftStats(stats);
            var oryx = (Owner as GameWorld)?.Overseer;
            if (oryx != null)
            {
                stats[StatsType.RealmScore] = StatBox.Int(oryx.Score);
                stats[StatsType.RealmScoreGoal] = StatBox.Int(Oryx.ScoreGoal);
                stats[StatsType.RealmHeroes] = StatBox.Int(oryx.HeroesLeft);
            }
        }

        public void SwapQuickSlot(ObjectSlot from, ObjectSlot to)
        {
            bool ok = false;
            if (IsQuickSlot(to.SlotId) && IsQuickSlot(from.SlotId))
                ok = from.ObjectId == Id && to.ObjectId == Id && SwapQuickStacks(from.SlotId - QuickSlotBase, to.SlotId - QuickSlotBase);
            else if (IsQuickSlot(to.SlotId) && !IsQuickSlot(from.SlotId) && to.ObjectId == Id)
                ok = FillQuickSlot(from, to.SlotId - QuickSlotBase);
            else if (IsQuickSlot(from.SlotId) && !IsQuickSlot(to.SlotId) && from.ObjectId == Id)
                ok = EmptyQuickSlot(from.SlotId - QuickSlotBase, to);
            if (!ok)
            {
                ResendSlots(this);
                if (from.ObjectId != Id) ResendSlots(Owner.GetEntity(from.ObjectId));
            }
            else Client.Save();
            Client.SendPacket(new InvResultPacket { Result = ok ? 0 : -1 });
        }

        private bool FillQuickSlot(ObjectSlot from, int k)
        {
            if (tradeTarget != null || k >= QuickSlotsOpen) return false;
            Entity en = Owner.GetEntity(from.ObjectId);
            var con = en as IContainer;
            if (con == null || !(en == this || en is Container) || en is Vault.GiftStorage || (en != this && this.Dist(en) > 1)) return false;
            var owners = (en as Container)?.BagOwners;
            if (owners?.Length > 0 && Array.IndexOf(owners, AccountId) == -1) return false;
            int slot = from.SlotId;
            if (slot >= con.Inventory.Length) return false;
            Item item = con.Inventory[slot];
            if (item == null || !item.Consumable || item.QuickslotMax <= 0) return false;
            if (item.AdminOnly && !Client.Account.Admin) return false;
            ItemData data = con.Inventory.Data[slot];
            if (data != null && (data.Soulbound || data.MultiUse || data.Doses > 0)) return false;
            if (quickItems[k] != null && (quickItems[k].ObjectType != item.ObjectType || quickCounts[k] >= item.QuickslotMax))
                return false;
            con.Inventory[slot] = null;
            con.Inventory.Data[slot] = null;
            quickItems[k] = item;
            quickCounts[k]++;
            en.UpdateCount++;
            UpdateCount++;
            return true;
        }

        private bool SwapQuickStacks(int a, int b)
        {
            if (tradeTarget != null || a == b || a >= QuickSlotsOpen || b >= QuickSlotsOpen || quickItems[a] == null) return false;
            Item item = quickItems[a];
            int count = quickCounts[a];
            quickItems[a] = quickItems[b];
            quickCounts[a] = quickItems[b] != null ? quickCounts[b] : 0;
            quickItems[b] = item;
            quickCounts[b] = count;
            UpdateCount++;
            return true;
        }

        public Item TakeQuickForDrop(int k)
        {
            if (tradeTarget != null || k < 0 || k >= QuickSlotsOpen || quickItems[k] == null) return null;
            Item item = quickItems[k];
            if (--quickCounts[k] <= 0) { quickItems[k] = null; quickCounts[k] = 0; }
            UpdateCount++;
            return item;
        }

        private bool EmptyQuickSlot(int k, ObjectSlot to)
        {
            if (tradeTarget != null || quickItems[k] == null) return false;
            int slot = to.SlotId;
            if (to.ObjectId != Id || slot < 4 || slot >= Inventory.Length || Inventory[slot] != null) return false;
            Inventory[slot] = quickItems[k];
            Inventory.Data[slot] = null;
            if (--quickCounts[k] <= 0) { quickItems[k] = null; quickCounts[k] = 0; }
            UpdateCount++;
            return true;
        }

        public void UseQuickSlot(RealmTime time, int k, Position pos)
        {
            Item item = quickItems[k];
            int now = LogicTicker.ServerMs;
            bool used = item != null && ConsumableReady(item, now) &&
                        !(item.ForbidUseOnMaxHP && HP >= Stats[0] + Boost[0]) &&
                        !(item.ForbidUseOnMaxMP && MP >= Stats[1] + Boost[1]) &&
                        Activate(time, item, null, QuickSlotBase + k, pos);
            if (!used)
            {
                ResendSlots(this);
                return;
            }
            if (item.XpBoost != null)
                XpBoost = item.XpBoost;
            UseLootBoost(item);
            if (item.Potion)
                fames.DrinkPot();
            ConsumableUsed(item, now);
            if (--quickCounts[k] <= 0) { quickItems[k] = null; quickCounts[k] = 0; }
            UpdateCount++;
        }

        internal void ResendSlots(Entity en)
        {
            if (en == null) return;
            StatRecord prev;
            if (oldStats.TryGetValue(en, out prev))
            {
                for (int i = 0; i < 12; i++) prev.Forget((StatsType)((int)StatsType.Inventory0 + i));
                for (int k = 0; k < QuickSlotCount; k++) prev.Forget((StatsType)((int)StatsType.QuickSlot0 + k));
                for (int k = 0; k < MaxBackpackSlots; k++) prev.Forget((StatsType)((int)StatsType.Backpack0 + k));
            }
            en.UpdateCount++;
        }

        internal void ResendHp(Entity en)
        {
            StatRecord prev;
            if (oldStats.TryGetValue(en, out prev))
            {
                prev.Forget(StatsType.HP);
                prev.SentUpdate = Math.Min(prev.SentUpdate, en.UpdateCount - 1);
            }
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
