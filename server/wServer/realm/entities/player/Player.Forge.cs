using System;
using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public const float ForgeRange = 2f;
        public const string ForgeObject = "Blacksmith";

        private ForgeState forge;
        private bool forgeReading;
        private int forgeReadAt;
        private const int ForgeRetryMs = 2000;
        private const string ForgeUnknown = "Your forge is still being read. Try again in a moment.";

        private ForgeSettings ForgeSettings { get { return Manager.GameData.ForgeSettings; } }

        private ForgeState ForgeOf()
        {
            if (forge == null) { ReadForgeAgain(); return null; }
            forge.Recharge(ForgeSettings);
            return forge;
        }

        private void LoadForge(PlayerPreload pre)
        {
            forge = pre.Forge;
            if (forge == null) log.WarnFormat("Forge of {0} could not be read with the character ({1}): unknown until it is read again", Client.Describe(), pre.ForgeError);
        }

        private void ReadForgeAgain()
        {
            if (forgeReading || (forgeReadAt != 0 && unchecked(Environment.TickCount - forgeReadAt) < ForgeRetryMs)) return;
            forgeReading = true;
            forgeReadAt = Environment.TickCount;
            int accId = AccountId;
            var settings = ForgeSettings;
            DatabaseStep(db => db.ReadForge(accId, settings), (read, error) =>
            {
                forgeReading = false;
                if (error != null || read == null) return;
                forge = read;
                if (Owner != null) SendForge();
            });
        }

        private void SaveForge()
        {
            if (forge == null) return;
            int accId = AccountId;
            var f = forge.Copy();
            Client.QueueDatabaseOperation(db => db.SaveForge(accId, f));
        }

        private void SendForge()
        {
            var f = ForgeOf();
            if (f == null) { SendError(ForgeUnknown); return; }
            Client.SendPacket(new ForgeStatePacket
            {
                Forgefire = f.Forgefire, ForgefireMax = ForgeSettings.ForgefireMax,
                Materials = (int[])f.Materials.Clone(), Caps = f.Caps(ForgeSettings)
            });
            Client.SendPacket(new ForgeUnlockedBlueprintsPacket { Types = f.Blueprints.OrderBy(t => t).ToArray() });
        }

        private bool NearForge()
        {
            var map = Owner.Map;
            int r = (int)Math.Ceiling(ForgeRange);
            for (int x = (int)X - r; x <= (int)X + r; x++)
                for (int y = (int)Y - r; y <= (int)Y + r; y++)
                {
                    if (x < 0 || y < 0 || x >= map.Width || y >= map.Height) continue;
                    var tile = map[x, y];
                    ObjectDesc desc;
                    if (tile.ObjType == 0 || !Manager.GameData.ObjectDescs.TryGetValue(tile.ObjType, out desc) || desc.ObjectId != ForgeObject) continue;
                    float dx = x + 0.5f - X, dy = y + 0.5f - Y;
                    if (dx * dx + dy * dy <= ForgeRange * ForgeRange) return true;
                }
            return Owner.StaticObjects.Values.Any(o => o.ObjectDesc != null && o.ObjectDesc.ObjectId == ForgeObject && this.Dist(o) <= ForgeRange);
        }

        private void ForgeRefused(string text)
        {
            Client.SendPacket(new ForgeResultPacket { Success = false, Message = text, Results = new ObjectSlot[0] });
            SendError(text);
        }

        public void Forge(byte mode, int target, ObjectSlot[] offers)
        {
            if (AccountLevel < AccountLevels.Forge) { ForgeRefused(AccountLevels.ForgeLocked); return; }
            if (!(Owner is Vault)) { ForgeRefused("The Forge is at the Blacksmith in your Vault"); return; }
            if (!NearForge()) { ForgeRefused("Stand at the Blacksmith to use the Forge"); return; }
            var f = ForgeOf();
            if (f == null) { ForgeRefused(ForgeUnknown); return; }
            if (mode == 0) { SendForge(); return; }
            if (mode != 1 && mode != 2) return;

            var vault = ((Vault)Owner).Storage;
            var slots = new List<KeyValuePair<IContainer, int>>();
            foreach (var o in offers)
            {
                IContainer con = o.ObjectId == Id ? this : vault != null && o.ObjectId == vault.Id ? (IContainer)vault : null;
                if (con == null || o.SlotId < (con == this ? 4 : 0) || o.SlotId >= con.Inventory.Length || slots.Any(s => s.Key == con && s.Value == o.SlotId) ||
                    con.Inventory[o.SlotId] == null || con.Inventory[o.SlotId].ObjectType != (ushort)o.ObjectType)
                {
                    ForgeRefused("Those items are no longer in your inventory or Vault.");
                    return;
                }
                slots.Add(new KeyValuePair<IContainer, int>(con, o.SlotId));
            }
            var data = Manager.GameData;
            var types = slots.Select(s => (int)s.Key.Inventory[s.Value].ObjectType).ToList();
            var recipes = types.Select(t => { ForgeRecipe r; return data.Forge.TryGetValue((ushort)t, out r) ? r : null; }).ToList();
            var caps = f.Caps(ForgeSettings);

            ForgeRecipe made = null;
            Item madeItem = null;
            ForgeOutcome outcome;
            if (mode == 1) outcome = ForgeRules.Dismantle(recipes, f.Materials, caps, f.Forgefire, ForgeSettings.DismantleFirePercent);
            else
            {
                data.Forge.TryGetValue((ushort)Math.Max(0, Math.Min(ushort.MaxValue, target)), out made);
                if (made != null) data.Items.TryGetValue((ushort)made.Type, out madeItem);
                outcome = ForgeRules.Craft(madeItem == null ? null : made, made != null && f.Blueprints.Contains(made.Type), recipes, types,
                    t => { Item i; return data.Items.TryGetValue((ushort)t, out i) ? i.Labels : new string[0]; }, f.Materials, caps, f.Forgefire);
            }
            if (!outcome.Ok) { ForgeRefused(outcome.Error); return; }

            int to = -1;
            IContainer toCon = this;
            if (madeItem != null)
            {
                to = slots.Where(s => s.Key == this).Select(s => s.Value).DefaultIfEmpty(-1).Min();
                for (int s = 4; to < 0 && s < Inventory.Length; s++)
                    if (Inventory[s] == null) to = s;
                if (to < 0 && vault != null)
                {
                    toCon = vault;
                    to = slots.Where(s => s.Key == vault).Select(s => s.Value).DefaultIfEmpty(-1).Min();
                    for (int s = 0; to < 0 && s < vault.Inventory.Length; s++)
                        if (vault.Inventory[s] == null) to = s;
                }
                if (to < 0)
                {
                    ForgeRefused("Forging Failed: no items or resources were consumed. Check if you have free slots in inventory or Vault.");
                    return;
                }
            }

            int minRarity = Player.ForgeMinRarity(data, slots.Select(s => new KeyValuePair<Item, ItemData>(s.Key.Inventory[s.Value], s.Key.Inventory.Data[s.Value])));
            foreach (var s in slots)
            {
                s.Key.Inventory[s.Value] = null;
                s.Key.Inventory.Data[s.Value] = null;
            }
            f.Materials = outcome.Materials;
            f.Forgefire -= outcome.Forgefire;
            var results = new List<ObjectSlot>();
            string message;
            if (madeItem != null)
            {
                toCon.Inventory[to] = madeItem;
                var madeData = RollForged(data, madeItem, minRarity) ?? new ItemData();
                madeData.Soulbound = true;
                toCon.Inventory.Data[to] = madeData;
                results.Add(new ObjectSlot { ObjectId = ((Entity)toCon).Id, SlotId = (byte)to, ObjectType = (short)madeItem.ObjectType });
                message = toCon == this ? "Item sent to your Inventory." : "Item sent to your Vault.";
            }
            else
            {
                var got = Enumerable.Range(0, ForgeRules.Materials).Where(m => recipes.Sum(r => r.Gives[m]) > 0)
                    .Select(m => recipes.Sum(r => r.Gives[m]) + " " + ForgeRules.Names[m]).ToList();
                message = got.Count == 0 ? "Dismantled: no materials." : "Dismantled: " + string.Join(", ", got) + " Material.";
                var lost = Enumerable.Range(0, ForgeRules.Materials).Where(m => outcome.Lost[m] > 0).Select(m => outcome.Lost[m] + " " + ForgeRules.Names[m]).ToList();
                if (lost.Count > 0) message += " Lost to the storage cap: " + string.Join(", ", lost) + ".";
            }
            UpdateCount++;
            if (vault != null && (toCon == vault || slots.Any(s => s.Key == vault))) vault.UpdateCount++;
            SaveForge();
            Client.SendPacket(new ForgeResultPacket { Success = true, Message = message, Results = results.ToArray() });
            SendForge();
            SendInfo(message);
        }

        private bool LearnBlueprint(ActivateEffect eff)
        {
            var data = Manager.GameData;
            var f = ForgeOf();
            if (f == null) { SendError(ForgeUnknown); return false; }
            var learned = new List<string>();
            foreach (var id in (eff.Id ?? "").Split(','))
            {
                ushort type;
                if (!data.IdToObjectType.TryGetValue(id.Trim(), out type) || !data.Forge.ContainsKey(type) || f.Blueprints.Contains(type)) continue;
                f.Blueprints.Add(type);
                learned.Add(data.Items.ContainsKey(type) ? (data.Items[type].DisplayId ?? id.Trim()) : id.Trim());
            }
            if (learned.Count == 0)
            {
                SendError("It seems you cannot learn anything new from this Blueprint. You can still dismantle it as Forgefire fuel when forging.");
                return false;
            }
            SaveForge();
            SendInfo("You have learned to forge " + string.Join(", ", learned));
            SendForge();
            return true;
        }

        private bool BoostForgefire(ActivateEffect eff)
        {
            var f = ForgeOf();
            if (f == null) { SendError(ForgeUnknown); return false; }
            if (f.Forgefire >= ForgeSettings.ForgefireMax)
            {
                SendError("It seems you are at maximum forgefire. You can use this item to recharge it whenever you are missing any.");
                return false;
            }
            f.Forgefire = Math.Min(ForgeSettings.ForgefireMax, f.Forgefire + (int)eff.Amount);
            SaveForge();
            SendForge();
            return true;
        }

        private bool UnlockStorage(Item item, ItemData data, int slot, ActivateEffect eff)
        {
            if (eff.StorageSlot == "vault") return UnlockVaultChest(item, data, slot);
            if (eff.StorageSlot == "char") { UnlockCharSlot(); return true; }
            if (eff.StorageSlot != "material") { SendError("This item cannot be used."); return false; }
            var s = ForgeSettings;
            var vault = Owner as Vault;
            if (vault != null && vault.HasForgeChest)
            {
                if (!vault.UnlockForgeChest()) { ForgeChestFull(); return false; }
                SendInfo("New material chest unlocked successfully!");
                return true;
            }
            int accId = AccountId;
            DatabaseStep(db =>
            {
                int[] types; ItemData[] datas;
                db.ReadForgeChest(accId, s.ChestSlots, out types, out datas);
                if (types.Length >= s.ChestSlotsMax) return false;
                int n = Math.Min(s.ChestSlotsMax, types.Length + s.ChestUpgradeSlots);
                db.SaveForgeChest(accId, Enumerable.Range(0, n).Select(i => i < types.Length ? types[i] : -1).ToArray(),
                    Enumerable.Range(0, n).Select(i => i < datas.Length ? datas[i] : null).ToArray());
                return true;
            }, (grown, error) =>
            {
                if (error != null || !grown)
                {
                    GiveOrGift(item, data, slot);
                    if (error != null) SendError("The chest could not be unlocked, try again.");
                    else ForgeChestFull();
                    return;
                }
                SendInfo("New material chest unlocked successfully!");
            });
            return true;
        }

        private void ForgeChestFull()
        {
            SendError("The maximum cap for the Forge Vault is " + ForgeSettings.ChestSlotsMax + " slots.");
        }

        private bool UnlockVaultChest(Item item, ItemData data, int slot)
        {
            var vault = Owner as Vault;
            if (vault != null && vault.Storage != null && vault.Storage.Chests.Count >= Vault.VaultStorage.MaxChests)
            {
                SendError("Your Vault is as big as it gets.");
                return false;
            }
            Account acc = Client.Account;
            DatabaseStep(db => db.CountChests(acc.AccountId) >= Vault.VaultStorage.MaxChests ? null : db.CreateChest(acc), (chest, error) =>
            {
                if (error != null || chest == null)
                {
                    GiveOrGift(item, data, slot);
                    SendError(error != null ? "The chest could not be unlocked, try again." : "Your Vault is as big as it gets.");
                    return;
                }
                var here = Owner as Vault;
                if (here != null && here.Storage != null) here.Storage.Add(chest);
                SendInfo("New vault chest unlocked successfully!");
            });
            return true;
        }

        private bool RaiseMaterialCap(ActivateEffect eff)
        {
            int m = Array.FindIndex(ForgeRules.Names, n => string.Equals(n, eff.MaterialType, StringComparison.OrdinalIgnoreCase));
            if (m < 0) { SendError("Unknown material."); return false; }
            var f = ForgeOf();
            if (f == null) { SendError(ForgeUnknown); return false; }
            f.CapBonus[m] += (int)eff.Amount;
            SaveForge();
            SendForge();
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
