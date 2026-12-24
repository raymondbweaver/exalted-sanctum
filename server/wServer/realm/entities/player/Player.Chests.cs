using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    partial class Player
    {
        private sealed class ChestDef
        {
            public string Kind;
            public readonly List<Item> Items = new List<Item>();
            public readonly List<int> Weights = new List<int>();
            public bool Complete = true;
            public int MinRarity;
            public readonly Dictionary<ushort, int> ItemMin = new Dictionary<ushort, int>();
        }

        private static Dictionary<string, ChestDef> chestDefs;
        private static readonly object chestLock = new object();
        private static Random ChestRoll => wServer.logic.Behavior.Random;

        private Dictionary<string, ChestDef> ChestDefs
        {
            get
            {
                lock (chestLock)
                {
                    if (chestDefs != null) return chestDefs;
                    var defs = new Dictionary<string, ChestDef>();
                    var root = Manager.GameData.ChestContents;
                    if (root != null)
                        foreach (var c in root.Elements("Chest"))
                        {
                            var def = new ChestDef { Kind = (string)c.Attribute("kind") ?? "random", MinRarity = (int?)c.Attribute("minRarity") ?? 0 };
                            foreach (var e in c.Elements())
                            {
                                ushort type;
                                if (e.Name.LocalName == "Item" && Manager.GameData.IdToObjectType.TryGetValue(e.Value.Trim(), out type) && Manager.GameData.Items.ContainsKey(type))
                                {
                                    def.Items.Add(Manager.GameData.Items[type]);
                                    def.Weights.Add(Math.Max(1, (int?)e.Attribute("weight") ?? 1));
                                    if (e.Attribute("minRarity") != null) def.ItemMin[type] = (int)e.Attribute("minRarity");
                                }
                                else
                                    def.Complete = false;
                            }
                            defs[(string)c.Attribute("id")] = def;
                        }
                    return chestDefs = defs;
                }
            }
        }

        private bool UseChest(Item item, int slot)
        {
            ChestDef def;
            if (!ChestDefs.TryGetValue(item.ObjectId, out def) || !def.Complete || def.Items.Count == 0)
            {
                SendError("This item cannot be used here yet.");
                return false;
            }
            if (Previewed(item, def))
            {
                if (chestUseContainer != this)
                {
                    SendError("You must move it to your inventory first.");
                    return false;
                }
                ReturnHeldChest();
                heldChest = item; heldChestData = Inventory.Data[slot]; heldChestSlot = slot;
                Inventory[slot] = null;
                Inventory.Data[slot] = null;
                UpdateCount++;
                Client.SendPacket(Contents(item, def));
                return false;
            }
            if (def.Kind == "all") return GiveItems(item, def.Items);
            return GiveItems(item, new List<Item> { Roll(def) });
        }

        private static bool Previewed(Item item, ChestDef def)
        {
            return def.Kind == "choose" || item.ActivateEffects.Any(e => e.Effect == ActivateEffects.OpenChest);
        }

        private static ChestContentsPacket Contents(Item item, ChestDef def)
        {
            return new ChestContentsPacket
            {
                ObjectType = item.ObjectType,
                Kind = def.Kind == "choose" ? ChestContentsPacket.Selection : def.Kind == "all" ? ChestContentsPacket.Normal : ChestContentsPacket.Random,
                Items = def.Items.Select(i => (int)i.ObjectType).ToArray()
            };
        }

        private static Item Roll(ChestDef def)
        {
            int roll;
            lock (ChestRoll) roll = ChestRoll.Next(def.Weights.Sum());
            for (int i = 0; i < def.Items.Count; i++)
            {
                roll -= def.Weights[i];
                if (roll < 0) return def.Items[i];
            }
            return def.Items[def.Items.Count - 1];
        }

        internal void SendChestContents(int objectType)
        {
            Item item;
            ChestDef def;
            if (objectType < 0 || objectType > ushort.MaxValue || !Manager.GameData.Items.TryGetValue((ushort)objectType, out item) ||
                !ChestDefs.TryGetValue(item.ObjectId, out def) || !def.Complete || def.Items.Count == 0 || !Previewed(item, def))
                return;
            Client.SendPacket(Contents(item, def));
        }

        private IContainer chestUseContainer;

        private Item heldChest;
        private ItemData heldChestData;
        private int heldChestSlot = -1;

        private void ReturnHeldChest()
        {
            if (heldChest == null) return;
            var item = heldChest;
            heldChest = null;
            GiveOrGift(item, heldChestData, heldChestSlot, client.Character == null ? 0 : client.Character.CharacterId);
        }

        private void SaveHeldChest(db.Char chr)
        {
            chr.HeldChest = "";
            if (heldChest == null) return;
            var equip = chr.Equipment;
            int at = heldChestSlot >= 0 && heldChestSlot < equip.Length && equip[heldChestSlot] == 0xffff ? heldChestSlot : -1;
            for (int i = 4; at < 0 && i < equip.Length; i++)
                if (equip[i] == 0xffff) at = i;
            if (at < 0)
            {
                chr.HeldChest = heldChest.ObjectType + "," + (heldChestData == null ? "" : heldChestData.GetJson());
                return;
            }
            equip[at] = heldChest.ObjectType;
            chr.Equipment = equip;
            var data = (ItemData[])chr.EquipData.Clone();
            data[at] = heldChestData;
            chr.EquipData = data;
        }

        internal void ConfirmChest(bool confirm, int objectId, int slot, int objectType, int choice)
        {
            if (!confirm) { ReturnHeldChest(); return; }
            if (heldChest == null || objectId != Id || slot != heldChestSlot) { ChestRefused("slot"); return; }
            var item = heldChest;
            ChestDef def;
            if (item.ObjectType != objectType || !ChestDefs.TryGetValue(item.ObjectId, out def) || !def.Complete ||
                def.Items.Count == 0 || !Previewed(item, def) ||
                !item.ActivateEffects.Any(e => e.Effect == ActivateEffects.OpenChest || e.Effect == ActivateEffects.MysteryDyes))
            {
                ChestRefused("chest");
                return;
            }
            List<Item> gives;
            if (def.Kind == "choose")
            {
                if (choice < 0 || choice >= def.Items.Count) { ChestRefused("choice " + choice); return; }
                gives = new List<Item> { def.Items[choice] };
            }
            else if (def.Kind == "all") gives = def.Items.ToList();
            else gives = new List<Item> { Roll(def) };
            var free = new List<int>();
            if (Inventory[slot] == null) free.Add(slot);
            for (int i = 4; i < Inventory.Length && free.Count < gives.Count; i++)
                if (i != slot && Inventory[i] == null) free.Add(i);
            if (free.Count < gives.Count)
            {
                SendError("Your inventory is full.");
                ChestRefused("full");
                return;
            }
            heldChest = null;
            for (int i = 0; i < gives.Count; i++)
            {
                Inventory[free[i]] = gives[i];
                Inventory.Data[free[i]] = BoundAs(item, heldChestData, ChestRarity(gives[i], def));
            }
            UpdateCount++;
            Client.SendPacket(new ChestResultPacket { Items = gives.Select(g => (int)g.ObjectType).ToArray() });
        }

        private ItemData ChestRarity(Item item, ChestDef def)
        {
            EnchantSlotsDef slots;
            int min;
            if (!def.ItemMin.TryGetValue(item.ObjectType, out min)) min = def.MinRarity;
            if (min <= 0 || !Manager.GameData.Enchant.Slots.TryGetValue(item.ObjectType, out slots)) return null;
            return Enchanted(Manager.GameData, item, null, EnchantRules.RollRarity(slots, 1f, enchantRandom.NextDouble, min));
        }

        private void ChestRefused(string why)
        {
            log.InfoFormat("ChestConfirm from {0} refused: {1}", Name, why);
            ReturnHeldChest();
            ResendSlots(this);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
