using System;
using System.Collections.Generic;
using db;
using wServer.networking;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public const int BaseSlots = 12;
        public const int MaxBackpackSlots = 16;

        public int BackpackSlots { get { return Inventory.Length - BaseSlots; } }

        private static Item[] SavedInventory(Client client, int slots)
        {
            var saved = client.Character.Equipment;
            var items = new Item[slots];
            for (int i = 0; i < slots && i < saved.Length; i++)
                items[i] = SavedItem(client, saved[i]);
            return items;
        }

        private static ItemData[] SavedData(Client client, int slots)
        {
            var saved = client.Character.EquipData ?? new ItemData[0];
            var data = new ItemData[slots];
            Array.Copy(saved, data, Math.Min(slots, saved.Length));
            return data;
        }

        private static int SavedBackpackSlots(Client client)
        {
            int n = client.Character.BackpackSlots;
            return n >= MaxBackpackSlots ? MaxBackpackSlots : n >= 8 ? 8 : 0;
        }

        private int BackpackGrant(Item item)
        {
            int want = Math.Min(item.BackpackSlots, MaxBackpackSlots);
            bool only = item.ActivateEffects.Length == 0;
            if (want > 8 && BackpackSlots < 8)
            {
                if (only) SendError("The Backpack must be equipped before using this Extender.");
                return only ? -1 : 0;
            }
            if (BackpackSlots >= want)
            {
                if (only) SendError("This Backpack has already been equipped.");
                return only ? -1 : 0;
            }
            return want;
        }

        private void GrowInventory(int length)
        {
            var items = new Item[length];
            var data = new ItemData[length];
            for (int i = 0; i < Inventory.Length; i++) items[i] = Inventory[i];
            Array.Copy(Inventory.Data, data, Math.Min(length, Inventory.Data.Length));
            Inventory.Data = data;
            Inventory.SetItems(items);
            var types = new int[length];
            Array.Copy(SlotTypes, types, SlotTypes.Length);
            for (int i = SlotTypes.Length; i < length; i++) types[i] = 10;
            SlotTypes = types;
            UpdateCount++;
        }

        private readonly db.ItemData.JsonCache[] backpackJson = NewJsonCaches(MaxBackpackSlots);
        private readonly string[] backpackDatas = new string[MaxBackpackSlots];
        private string backpackJoined;

        private void ExportBackpackStats(IDictionary<StatsType, object> stats)
        {
            stats[StatsType.BackpackSlots] = StatBox.Int(BackpackSlots);
            for (int k = 0; k < MaxBackpackSlots; k++)
            {
                int i = BaseSlots + k;
                stats[(StatsType)((int)StatsType.Backpack0 + k)] = StatBox.Int(i < Inventory.Length && Inventory[i] != null ? Inventory[i].ObjectType : -1);
            }
            bool changed = backpackJoined == null;
            for (int k = 0; k < MaxBackpackSlots; k++)
            {
                int i = BaseSlots + k;
                var d = backpackJson[k].Get(i < Inventory.Length && Inventory[i] != null ? Inventory.Data[i] : null);
                if (!ReferenceEquals(d, backpackDatas[k])) { backpackDatas[k] = d; changed = true; }
            }
            if (changed) backpackJoined = string.Join("\u001e", backpackDatas);
            stats[StatsType.BackpackData] = backpackJoined;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
