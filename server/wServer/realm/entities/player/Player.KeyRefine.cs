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
        private static readonly Random keyRandom = new Random();
        private bool refiningKey;

        internal string KeyDungeon(Item item)
        {
            if (item == null || item.ActivateEffects == null) return null;
            foreach (var eff in item.ActivateEffects)
            {
                ushort type;
                if (eff.Effect == ActivateEffects.Create && !eff.ReadOnlyMods && eff.Id != null && Manager.GameData.IdToObjectType.TryGetValue(eff.Id, out type)
                    && Manager.GameData.Portals.ContainsKey(type))
                    return Manager.GameData.Portals[type].DungeonName;
            }
            return null;
        }

        public void RefineKey(int objectId, int slot, int itemType, byte action, IList<byte> locked)
        {
            if (objectId != Id || slot < 0 || slot >= Math.Min(Inventory.Length, Inventory.Data.Length) || Inventory[slot] == null
                || Inventory[slot].ObjectType != itemType)
            {
                KeyRefused(objectId, slot, itemType, "That key is no longer in your inventory.");
                return;
            }
            if (action != KeyRefine.Upgrade && action != KeyRefine.Reroll) { KeyRefused(objectId, slot, itemType, "Unknown action."); return; }
            if (refiningKey) { KeyRefused(objectId, slot, itemType, "Wait a moment before refining again."); return; }
            if (tradeTarget != null) { KeyRefused(objectId, slot, itemType, "You cannot refine a key while trading."); return; }
            var item = Inventory[slot];
            var rolls = Manager.GameData.ModRolls;
            string dungeon = KeyDungeon(item);
            if (dungeon == null || !rolls.CanRefine(dungeon)) { KeyRefused(objectId, slot, itemType, "This key cannot be refined."); return; }

            string grade;
            List<string> ids;
            var data = Inventory.Data[slot];
            KeyRefine.Parse(data == null ? null : data.DungeonMods, out grade, out ids);
            var locks = (locked ?? new byte[0]).Distinct().ToList();
            if (locks.Any(l => l >= ids.Count)) { KeyRefused(objectId, slot, itemType, "That mod is no longer on the key."); return; }
            string target = grade;
            if (action == KeyRefine.Upgrade)
            {
                target = KeyRefine.NextGrade(grade);
                if (target == null) { KeyRefused(objectId, slot, itemType, "This key is at the highest grade."); return; }
            }
            else
            {
                if (string.IsNullOrEmpty(grade)) { KeyRefused(objectId, slot, itemType, "Upgrade the key before rerolling its mods."); return; }
                if (locks.Count >= ids.Count) { KeyRefused(objectId, slot, itemType, "All mods are locked, no reroll will happen."); return; }
            }
            int price = KeyRefine.Price(action, locks.Count);
            var keep = locks.OrderBy(l => l).Select(l => rolls.Find(ids[l])).Where(m => m != null).ToList();

            refiningKey = true;
            Account acc = Client.Account;
            DatabaseStep(db => db.TrySpend(acc, false, price), (left, error) =>
            {
                refiningKey = false;
                if (error != null) { KeyRefused(objectId, slot, itemType, "The purchase failed."); return; }
                if (left < 0) { KeyRefused(objectId, slot, itemType, "You do not have enough Gold."); return; }
                Credits = acc.Credits = left;
                UpdateCount++;
                if (Owner == null || Inventory[slot] == null || Inventory[slot].ObjectType != itemType || Inventory.Data[slot] != data || tradeTarget != null)
                {
                    DatabaseStep(db => db.TrySpend(acc, false, -price), (back, e2) =>
                    {
                        if (e2 == null && back >= 0) { Credits = acc.Credits = back; UpdateCount++; }
                        else log.ErrorFormat("Key refine refund of {0} gold to account {1} failed: {2}", price, acc.AccountId, e2 != null ? e2.Message : "no balance");
                    });
                    KeyRefused(objectId, slot, itemType, "That key is no longer in your inventory.");
                    return;
                }
                var mods = rolls.Refine(dungeon, target, keep, keyRandom.NextDouble) ?? new List<DungeonModRolls.Mod>();
                var d = data != null ? data.Snapshot() : new ItemData();
                Inventory.Data[slot] = d;
                d.DungeonMods = KeyRefine.Text(target, mods.Select(m => m.Id));
                UpdateCount++;
                Client.SendPacket(new KeyRefineResultPacket
                {
                    Success = true, ObjectId = objectId, SlotId = slot, ItemType = itemType,
                    Data = KeyRefine.Encode(target, mods.Select(m => m.Type).ToList())
                });
            });
        }

        private void KeyRefused(int objectId, int slot, int itemType, string why)
        {
            Client.SendPacket(new KeyRefineResultPacket { Success = false, ObjectId = objectId, SlotId = slot, ItemType = itemType, Data = why });
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
