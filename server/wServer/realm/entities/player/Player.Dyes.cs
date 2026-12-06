using System;
using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private sealed class DyeOutcome
        {
            public HashSet<int> Owned;
            public List<DyeRules.Preset> Presets;
            public string Error;
            public int GoldLeft = -1, FameLeft = -1;
        }

        public void Customize(CustomizeRequestPacket req)
        {
            if (req.Mode == DyeRules.List) { SendDyes(DyeRules.Done, ""); return; }
            if (req.Mode == DyeRules.SavePreset) { SavePreset(req); return; }
            Item cloth, accessory;
            string why;
            if (req.Mode != DyeRules.Apply) { SendDyes(DyeRules.Refused, "Unknown request."); return; }
            if (!DyeChoice(req.ClothType, true, out cloth, out why) || !DyeChoice(req.AccessoryType, false, out accessory, out why)
                || !StyleChoice(req.StyleType, out why))
            {
                SendDyes(DyeRules.Refused, why);
                return;
            }
            var style = req.StyleType > 0 ? Manager.GameData.ArcaneStyles.Find(req.StyleType) : null;
            var acc = Client.Account;
            byte buy = req.Buy;
            bool fame = buy == DyeRules.PayFame;
            Func<Item, bool> inFame = i => fame || (buy == DyeRules.PayEach
                && (req.FameSlots & (i == cloth ? DyeRules.FameCloth : DyeRules.FameAccessory)) != 0);
            Client.DatabaseThen(db =>
            {
                var o = new DyeOutcome { Owned = db.ReadOwnedDyes(AccountId), Presets = db.ReadDyePresets(AccountId) };
                var missing = new[] { cloth, accessory }.Where(i => i != null && !o.Owned.Contains(i.ObjectType)).ToList();
                bool styleMissing = style != null && !o.Owned.Contains(style.Id);
                if (missing.Count == 0 && !styleMissing) return o;
                if (buy != DyeRules.PayGold && buy != DyeRules.PayFame && buy != DyeRules.PayEach)
                {
                    o.Error = "You do not own " + (missing.Count > 0 ? missing[0].ObjectId : style.Name) + ".";
                    return o;
                }
                if (missing.Any(i => inFame(i) && DyeRules.FamePrice(DyeTexture(i)) < 0)) { o.Error = "That cloth is sold for Gold only."; return o; }
                if (styleMissing && fame) { o.Error = "Arcane Styles are sold for Gold only."; return o; }
                if (styleMissing && !style.Offered) { o.Error = style.Name + " is not sold in the shop."; return o; }
                int gold = missing.Where(i => !inFame(i)).Sum(i => DyeRules.Price(DyeTexture(i))) + (styleMissing ? style.Price : 0);
                int famePrice = missing.Where(inFame).Sum(i => DyeRules.FamePrice(DyeTexture(i)));
                if (gold > 0 && (o.GoldLeft = db.TrySpend(acc, false, gold)) < 0) { o.Error = "You do not have enough Gold."; return o; }
                if (famePrice > 0 && (o.FameLeft = db.TrySpend(acc, true, famePrice)) < 0)
                {
                    if (gold > 0) o.GoldLeft = db.TrySpend(acc, false, -gold);
                    o.Error = "You do not have enough Fame.";
                    return o;
                }
                string paid = (gold > 0 ? gold + " gold" : "") + (gold > 0 && famePrice > 0 ? " and " : "") + (famePrice > 0 ? famePrice + " fame" : "");
                var bought = missing.Select(i => (int)i.ObjectType).ToList();
                if (styleMissing) bought.Add(style.Id);
                try { o.Owned = db.AddOwnedDyes(AccountId, bought); }
                catch
                {
                    if (gold > 0) db.TrySpend(acc, false, -gold);
                    if (famePrice > 0) db.TrySpend(acc, true, -famePrice);
                    log.WarnFormat("DYES {0}: bought {1} for {2}, the ownership write failed: given back", Name, string.Join(",", bought.Select(t => "0x" + t.ToString("x"))), paid);
                    throw;
                }
                log.InfoFormat("DYES {0} (account {1}): bought {2} for {3}; owns {4}", Name, AccountId, string.Join(",", bought.Select(t => "0x" + t.ToString("x"))), paid, o.Owned.Count);
                return o;
            }, (o, err) =>
            {
                if (Client.Player != this || Owner == null) return;
                if (err != null) { SendDyes(DyeRules.Refused, "The change could not be saved."); return; }
                if (o.FameLeft >= 0) CurrentFame = acc.Stats.Fame = o.FameLeft;
                if (o.GoldLeft >= 0) Credits = acc.Credits = o.GoldLeft;
                if (o.Error != null) { UpdateCount++; SendDyes(DyeRules.Refused, o.Error, o); return; }
                if (req.ClothType != DyeRules.Keep) Texture1 = cloth == null ? 0 : cloth.Texture1;
                if (req.AccessoryType != DyeRules.Keep) Texture2 = accessory == null ? 0 : accessory.Texture2;
                if (req.StyleType != DyeRules.Keep) ArcaneStyle = style == null ? 0 : style.Id;
                UpdateCount++;
                Client.Save();
                SendDyes(DyeRules.Done, "", o);
            });
        }

        private void SavePreset(CustomizeRequestPacket req)
        {
            Item cloth, accessory;
            string why;
            int index = req.PresetIndex;
            if (index < 1 || index > DyeRules.MaxPresets) { SendDyes(DyeRules.Refused, "There are only " + DyeRules.MaxPresets + " sets."); return; }
            if (req.ClothType == DyeRules.Keep || req.AccessoryType == DyeRules.Keep || req.StyleType == DyeRules.Keep)
            {
                SendDyes(DyeRules.Refused, "A set names every slot.");
                return;
            }
            if (!DyeChoice(req.ClothType, true, out cloth, out why) || !DyeChoice(req.AccessoryType, false, out accessory, out why)
                || !StyleChoice(req.StyleType, out why))
            {
                SendDyes(DyeRules.Refused, why);
                return;
            }
            int accId = AccountId;
            var preset = new DyeRules.Preset { Index = index, Cloth = req.ClothType, Accessory = req.AccessoryType, Style = req.StyleType };
            Client.DatabaseThen(db =>
            {
                var o = new DyeOutcome { Owned = db.ReadOwnedDyes(accId), Presets = db.ReadDyePresets(accId) };
                o.Presets.RemoveAll(p => p.Index == index);
                o.Presets.Add(preset);
                o.Presets.Sort((a, b) => a.Index.CompareTo(b.Index));
                db.WriteDyePresets(accId, o.Presets);
                return o;
            }, (o, err) =>
            {
                if (Client.Player != this) return;
                if (err != null) { SendDyes(DyeRules.Refused, "The set could not be saved."); return; }
                SendDyes(DyeRules.Done, "Set " + index + " saved", o);
            });
        }

        private bool DyeChoice(int type, bool cloth, out Item item, out string why)
        {
            item = null;
            why = null;
            if (type == DyeRules.Keep || type == DyeRules.Plain) return true;
            if (type < 0 || type > ushort.MaxValue || !Manager.GameData.Items.TryGetValue((ushort)type, out item)
                || !IsDyeItem(item) || (cloth ? item.Texture1 == 0 : item.Texture2 == 0))
            {
                item = null;
                why = cloth ? "That is not a cloth or clothing dye." : "That is not an accessory dye or cloth.";
                return false;
            }
            return true;
        }

        private bool StyleChoice(int id, out string why)
        {
            why = null;
            if (id == DyeRules.Keep || id == DyeRules.Plain) return true;
            var style = Manager.GameData.ArcaneStyles.Find(id);
            if (style == null) why = "That is not an Arcane Style.";
            else if (!style.Drawable) why = style.Name + " cannot be shown on this server yet.";
            return why == null;
        }

        private static int DyeTexture(Item item) { return item.Texture1 != 0 ? item.Texture1 : item.Texture2; }

        public static bool IsDyeItem(Item item)
        {
            return item != null && item.ActivateEffects != null && item.ActivateEffects.Any(e => e.Effect == ActivateEffects.Dye)
                && DyeRules.Offered(item.Texture1, item.Texture2);
        }

        public void OwnDye(Item item)
        {
            if (!IsDyeItem(item)) return;
            int type = item.ObjectType, accId = AccountId;
            Client.QueueDatabaseOperation(db => db.AddOwnedDyes(accId, new[] { type }));
        }

        private void SendDyes(byte result, string message, DyeOutcome o = null)
        {
            if (o == null)
            {
                int accId = AccountId;
                Client.DatabaseThen(db => new DyeOutcome { Owned = db.ReadOwnedDyes(accId), Presets = db.ReadDyePresets(accId) }, (read, err) =>
                {
                    if (Client.Player != this) return;
                    if (err != null) SendDyes(DyeRules.Refused, "Your dyes could not be read. Try again later.", new DyeOutcome());
                    else SendDyes(result, message, read);
                });
                return;
            }
            Client.SendPacket(new CustomizeResultPacket
            {
                Result = result,
                Message = message,
                Owned = o.Owned == null ? null : o.Owned.OrderBy(t => t).ToArray(),
                Presets = o.Owned == null ? null : o.Presets ?? new List<DyeRules.Preset>()
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
