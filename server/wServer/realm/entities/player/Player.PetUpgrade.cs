using System;
using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public const float CaretakerRange = 2f;

        private const string AbilitiesMaxed = "Your pet's abilities have already been Maxed, you cannot feed anymore without fusing your pet";
        private const string RarityMaxed = "Your pet is already at the top level";
        private const string YardMaxed = "Your pet yard is already at the highest level!";
        private const string NoPetToFuse = "You don't have the pet to fuse!";
        private const string UpgradeYardFirst = "Upgrade your pet yard first!";
        private const string FeedDone = "Purchase Successful";

        public void PetUpgrade(PetUpgradeRequestPacket req)
        {
            var yard = Owner as PetYard;
            byte kind = req.PetTransType;
            if (AccountLevel < AccountLevels.PetYard) { PetRefused(kind, req.PidOne, AccountLevels.PetYardLocked); return; }
            if (yard == null) { PetRefused(kind, req.PidOne, "You have to be in the pet yard to do that."); return; }
            if (req.ObjectId != 0 && (yard.Caretaker == null || req.ObjectId != yard.Caretaker.Id || this.Dist(yard.Caretaker) > CaretakerRange))
            {
                PetRefused(kind, req.PidOne, "Stand at the Yard Caretaker to do that.");
                return;
            }
            if (req.PaymentTransType != PetRules.PayFame && req.PaymentTransType != PetRules.PayGold) { PetRefused(kind, req.PidOne, "Unknown payment."); return; }
            bool fame = req.PaymentTransType == PetRules.PayFame;
            switch (kind)
            {
                case PetRules.UpgradeYard: UpgradeYard(yard, fame); break;
                case PetRules.Feed: FeedPet(yard, req.PidOne, req.Items ?? new ObjectSlot[0], fame); break;
                case PetRules.Fuse: FusePets(yard, req.PidOne, req.PidTwo, fame); break;
                case PetRules.AddInvSlot: BuyPetInvSlot(yard, req.PidOne, fame); break;
                case PetRules.SetStyle: SetPetStyle(yard, req.PidOne, req.PidTwo); break;
                default: PetRefused(kind, req.PidOne, "Unknown pet upgrade."); break;
            }
        }

        private void PetRefused(byte kind, int petId, string text)
        {
            Client.SendPacket(new PetUpgradeResultPacket { PetTransType = kind, Success = false, PetId = petId, Message = text });
            SendError(text);
        }

        private void PetDone(byte kind, int petId, string text, bool chat = true)
        {
            Client.SendPacket(new PetUpgradeResultPacket { PetTransType = kind, Success = true, PetId = petId, Message = text });
            if (chat) SendInfo(text);
        }

        private Pet YardPet(PetYard yard, int petId)
        {
            if (ActivePet != null && ActivePet.Record.Id == petId) return ActivePet;
            return yard.Wandering(petId);
        }

        private void PayForPet(bool fame, int price, Action<bool> paid)
        {
            if (price <= 0) { paid(true); return; }
            Account acc = Client.Account;
            DatabaseStep(db => db.TrySpend(acc, fame, price), (left, error) =>
            {
                if (error != null || left < 0) { paid(false); return; }
                if (fame) CurrentFame = acc.Stats.Fame = left;
                else Credits = acc.Credits = left;
                UpdateCount++;
                paid(true);
            });
        }

        private static string NotEnough(bool fame) { return fame ? "You do not have enough Fame." : "You do not have enough Gold."; }

        private void UpgradeYard(PetYard yard, bool fame)
        {
            if (yard.Type >= PetRules.MaxYardType) { PetRefused(PetRules.UpgradeYard, 0, YardMaxed); return; }
            int next = yard.Type + 1;
            int price = PetRules.YardUpgradeCost(next, fame);
            System.Xml.Linq.XElement e;
            ushort upgrader;
            if (Manager.GameData.IdToObjectType.TryGetValue("Yard Upgrader " + yard.Type, out upgrader) &&
                Manager.GameData.ObjectTypeToElement.TryGetValue(upgrader, out e))
            {
                int v;
                if (int.TryParse((string)e.Element(fame ? "Fame" : "Price"), out v)) price = v;
            }
            PayForPet(fame, price, paid =>
            {
                if (!paid) { PetRefused(PetRules.UpgradeYard, 0, fame ? "Not enough Fame for purchase." : "Not enough Gold for purchase."); return; }
                int accId = AccountId;
                Client.QueueDatabaseOperation(db => db.SetPetYardType(accId, next));
                yard.Upgraded(next);
                SendPetYard();
                PetDone(PetRules.UpgradeYard, 0, "Your Pet Yard is now " + PetData.Rarities[next - 1] + ".", false);
            });
        }

        private void FeedPet(PetYard yard, int petId, ObjectSlot[] items, bool fame)
        {
            var pet = YardPet(yard, petId);
            if (pet == null) { PetRefused(PetRules.Feed, petId, "Invalid pet instanceId!"); return; }
            var r = pet.Record;
            if (!PetRules.CanFeed(yard.Type, r.Rarity)) { PetRefused(PetRules.Feed, petId, UpgradeYardFirst); return; }
            if (PetRules.Maxed(r.Rarity, r.MaxLevel, r.Levels)) { PetRefused(PetRules.Feed, petId, AbilitiesMaxed); return; }
            if (items.Length == 0 || items.Length > PetRules.MaxFeedItems) { PetRefused(PetRules.Feed, petId, "Choose 1 to 8 items to feed."); return; }

            var slots = new List<int>();
            foreach (var o in items)
            {
                if (o.ObjectId != Id || o.SlotId < 4 || o.SlotId >= Inventory.Length || slots.Contains(o.SlotId) ||
                    Inventory[o.SlotId] == null || Inventory[o.SlotId].ObjectType != (ushort)o.ObjectType)
                {
                    PetRefused(PetRules.Feed, petId, "Those items are no longer in your inventory.");
                    return;
                }
                if (Pets.FeedPower(Inventory[o.SlotId].ObjectType) <= 0)
                {
                    PetRefused(PetRules.Feed, petId, (Inventory[o.SlotId].DisplayId ?? Inventory[o.SlotId].ObjectId) + " cannot be fed to a pet.");
                    return;
                }
                slots.Add(o.SlotId);
            }

            var levels = (int[])r.Levels.Clone();
            var points = (int[])r.Points.Clone();
            var eaten = new List<int>();
            int power = 0;
            foreach (int s in slots)
            {
                if (PetRules.Maxed(r.Rarity, r.MaxLevel, levels)) break;
                int fp = Pets.FeedPower(Inventory[s].ObjectType);
                PetRules.ApplyFeed(r.Rarity, r.MaxLevel, levels, points, fp);
                power += fp;
                eaten.Add(s);
            }
            int price = PetRules.FeedCost(r.Rarity, fame) * eaten.Count;
            PayForPet(fame, price, paid =>
            {
                if (!paid) { PetRefused(PetRules.Feed, petId, NotEnough(fame)); return; }
                if (Client.SavesClosed)
                {
                    Account payer = Client.Account;
                    if (payer != null && price > 0) Client.QueueDatabaseOperation(db => db.TrySpend(payer, fame, -price));
                    return;
                }
                foreach (int s in eaten)
                {
                    Inventory[s] = null;
                    Inventory.Data[s] = null;
                }
                UpdateCount++;
                r.Levels = levels;
                r.Points = points;
                Client.SaveWithPet(r);
                pet.Refresh(r);
                PetDone(PetRules.Feed, petId, FeedDone, false);
            });
        }

        private void FusePets(PetYard yard, int keptId, int otherId, bool fame)
        {
            var kept = YardPet(yard, keptId);
            var other = keptId == otherId ? null : YardPet(yard, otherId);
            if (kept == null) { PetRefused(PetRules.Fuse, keptId, "Invalid pet instanceId!"); return; }
            if (other == null) { PetRefused(PetRules.Fuse, keptId, NoPetToFuse); return; }
            PetRecord a = kept.Record, b = other.Record;
            PetData.Form formA, formB;
            Pets.Forms.TryGetValue((ushort)a.Type, out formA);
            Pets.Forms.TryGetValue((ushort)b.Type, out formB);
            if (formA == null || formB == null || formA.Family != formB.Family || a.Rarity != b.Rarity)
            {
                PetRefused(PetRules.Fuse, keptId, "You can only fuse a pet of the same rarity and family");
                return;
            }
            if (a.Rarity >= PetRules.Divine) { PetRefused(PetRules.Fuse, keptId, RarityMaxed); return; }
            if (!PetRules.CanFuse(yard.Type, a.Rarity)) { PetRefused(PetRules.Fuse, keptId, UpgradeYardFirst); return; }
            PayForPet(fame, PetRules.FuseCost(a.Rarity, fame), paid =>
            {
                if (!paid) { PetRefused(PetRules.Fuse, keptId, NotEnough(fame)); return; }

                string strength = PetRules.FusionStrengths[PetRules.FusionStrength(a.Rarity, a.Levels, b.Levels)];
                int oldRarity = a.Rarity, maxLevel;
                var levels = new int[3];
                var points = new int[3];
                PetRules.FuseLevels(a.Rarity, a.Levels, b.Levels, levels, points, out maxLevel);
                a.Rarity++;
                a.MaxLevel = maxLevel;
                a.Style = 0;
                a.Levels = levels;
                a.Points = points;
                int oldSkin = a.Skin, oldType = a.Type;
                var form = Pets.FusedForm(formA, a.Rarity);
                if (form != null && form.Type != oldType)
                {
                    a.Type = form.Type;
                    a.Skin = form.DefaultSkin;
                }

                a.InvSlots = Math.Max(a.InvSlots, b.InvSlots);
                var lost = SaddlebagItems(b);
                int accId = AccountId, otherRec = b.Id;
                var storage = Storage;
                var saved = a;
                Client.QueueDatabaseOperation(db =>
                {
                    db.SavePet(saved);
                    db.DeletePet(accId, otherRec);
                    if (saved.Skin != oldSkin) db.AddOwnedPetSkin(accId, saved.Skin);
                    foreach (var item in lost) db.AddGift(storage, (ushort)item.Key, item.Value);
                });
                foreach (var item in lost) GiftReceived();
                if (lost.Count > 0) SendInfo("The fused pet's saddlebag items were sent to your Gift Chest.");
                if (other == ActivePet)
                {
                    RemoveActivePet();
                    Client.SendPacket(new ActivePetPacket { InstanceId = -1 });
                }
                else yard.TakePet(otherRec);
                Client.SendPacket(new DeletePetPacket { PetId = otherRec });

                if (a.Type != oldType)
                {
                    RemakePet(yard, kept, a);
                    Client.SendPacket(new EvolvedPetPacket { PetId = a.Id, InitialSkin = oldSkin, FinalSkin = a.Skin });
                }
                else kept.Refresh(a);
                if (a.Skin != oldSkin) { ownedPetSkins.Add(a.Skin); SendPetYard(); }
                for (int i = PetRules.Unlocked(oldRarity); i < PetRules.Unlocked(a.Rarity); i++)
                    Client.SendPacket(new NewAbilityPacket { Type = a.Abilities[i] });
                PetDone(PetRules.Fuse, a.Id, a.Name + " is now " + PetData.Rarities[a.Rarity] + "! (" + strength + " Fusion)");
            });
        }

        private void RemakePet(PetYard yard, Pet pet, PetRecord record)
        {
            if (pet == ActivePet)
            {
                RemoveActivePet();
                FollowWith(record);
            }
            else
            {
                yard.TakePet(record.Id);
                yard.AddPet(record);
            }
        }

        internal void SendPetYard()
        {
            var yard = Owner as PetYard;
            if (yard == null) return;
            int accId = AccountId;
            DatabaseStep(db => db.GetFavoritePet(accId), (favorite, error) =>
                Client.SendPacket(new PetYardUpdatePacket { Type = yard.Type, OwnedSkins = ownedPetSkins.ToArray(), Favorite = error == null ? favorite : 0 }));
        }

        private void FavoritePet(PetYard yard, int petId)
        {
            if (yard == null) { SendError("You have to be in the pet yard to do that."); return; }
            if (YardPet(yard, petId) == null) { SendError("Invalid pet instanceId!"); return; }
            int accId = AccountId;
            Client.QueueDatabaseOperation(db => db.SetFavoritePet(accId, db.GetFavoritePet(accId) == petId ? 0 : petId));
            SendPetYard();
        }

        public void ReskinPet(int petId, int skin, byte pay)
        {
            var yard = Owner as PetYard;
            if (yard == null) { PetRefused(PetRules.Reskin, petId, "You have to be in the pet yard to do that."); return; }
            if (pay != PetRules.PayFame && pay != PetRules.PayGold) { PetRefused(PetRules.Reskin, petId, "Unknown payment."); return; }
            bool fame = pay == PetRules.PayFame;
            var pet = YardPet(yard, petId);
            if (pet == null) { PetRefused(PetRules.Reskin, petId, "Invalid pet instanceId!"); return; }
            var r = pet.Record;
            if (!Pets.SkinNames.ContainsKey((ushort)skin)) { PetRefused(PetRules.Reskin, petId, "Invalid pet skin."); return; }
            if (r.Skin == skin) { PetRefused(PetRules.Reskin, petId, "Your pet already wears this skin."); return; }
            if (!ownedPetSkins.Contains(skin)) { PetRefused(PetRules.Reskin, petId, "This pet skin is not in your Wardrobe."); return; }
            PetData.Form form;
            Pets.Forms.TryGetValue((ushort)r.Type, out form);
            string family = Pets.SkinFamily(skin);
            bool same = family == null || form == null || family == form.Family;
            int price = PetRules.ReskinCost(same, fame);
            PayForPet(fame, price, paid =>
            {
                if (!paid) { PetRefused(PetRules.Reskin, petId, NotEnough(fame)); return; }

                int oldType = r.Type;
                if (!same)
                {
                    var moved = Pets.FormForSkin(family, r.Rarity, skin);
                    if (moved != null) r.Type = moved.Type;
                }
                r.Skin = skin;
                var saved = r;
                Client.QueueDatabaseOperation(db => db.SavePet(saved));
                if (r.Type != oldType) RemakePet(yard, pet, r);
                else pet.Refresh(r);
                PetDone(PetRules.Reskin, petId, r.Name + " now wears " + Pets.SkinNames[(ushort)skin] + ".");
            });
        }

        private void ReleasePet(PetYard yard, int petId)
        {
            if (yard == null) { SendError("Pets can only be released in the Pet Yard."); return; }
            if (ActivePet != null && ActivePet.Record.Id == petId) { SendError("Unfollow your pet before releasing it."); return; }
            if (yard.Wandering(petId) == null) { SendError("Invalid pet instanceId!"); return; }
            int accId = AccountId;
            Client.QueueDatabaseOperation(db => db.DeletePet(accId, petId));
            var rec = yard.TakePet(petId);
            Client.SendPacket(new DeletePetPacket { PetId = petId });
            SendInfo((rec != null ? rec.Name : "Your pet") + " was released.");
        }

        internal bool HealFromPet(Pet pet, int amount, bool mp)
        {
            if (amount <= 0 || (!mp && HasConditionEffect(ConditionEffects.Sick))) return false;
            if (mp && ShurikenStopsPetMana) return false;
            int before = mp ? MP : HP;
            var pkts = new List<Packet>();
            if (mp) EntityHealMp(this, pet, amount, pkts);
            else EntityHealHp(this, pet, amount, pkts);
            if ((mp ? MP : HP) == before) return false;
            pkts.Insert(0, new ShowEffectPacket
            {
                EffectType = EffectType.Trail, TargetId = Id, PosA = new Position { X = pet.X, Y = pet.Y }, Color = new ARGB(0xffffffff)
            });
            BroadcastSync(pkts, p => this.Dist(p) < 25);
            return true;
        }

        internal string AdminPet(string[] words)
        {
            if (words.Length >= 2 && words[0] == "yard")
            {
                int type;
                if (!int.TryParse(words[1], out type) || type < 1 || type > PetRules.MaxYardType) return null;
                int accId = AccountId;
                Client.QueueDatabaseOperation(db => db.SetPetYardType(accId, type));
                var yard = Owner as PetYard;
                if (yard != null)
                {
                    yard.SetTypeByAdmin(type);
                    SendPetYard();
                }
                return "Pet Yard type " + type;
            }
            if (words.Length >= 2 && words[0] == "hurt")
            {
                int by;
                if (!int.TryParse(words[1], out by) || by < 1) return null;
                HP = Math.Max(1, HP - by);
                MP = Math.Max(0, MP - by);
                UpdateCount++;
                return "HP " + HP + ", MP " + MP;
            }
            if (ActivePet == null) return "No pet is following you.";
            var r = ActivePet.Record;
            int n;
            if (words[0] == "values")
                return string.Join("; ", Enumerable.Range(0, PetRules.Unlocked(r.Rarity)).Select(i => Pets.Describe((ushort)r.Abilities[i], Math.Max(1, r.Levels[i]))));
            if (words.Length >= 2 && words[0] == "stasis" && int.TryParse(words[1], out n) && n >= 1)
            {
                if (!ActivePet.PetStasis(n * 1000)) return r.Name + " is Stasis Immune";
                return r.Name + " is in Pet Stasis for " + n + " s";
            }
            if (words.Length >= 2 && words[0] == "level" && int.TryParse(words[1], out n) && n >= 1 && n <= 100)
            {
                for (int i = 0; i < 3; i++)
                {
                    r.Levels[i] = Math.Min(n, r.MaxLevel);
                    r.Points[i] = PetRules.PointsAt(r.Levels[i]);
                }
            }
            else if (words.Length >= 2 && words[0] == "rarity" && int.TryParse(words[1], out n) && n >= 0 && n <= PetRules.Divine)
            {
                r.Rarity = n;
                r.MaxLevel = PetRules.MaxLevels[n];
            }
            else if (words.Length >= 3 && words[0] == "ability" && int.TryParse(words[1], out n) && n >= 1 && n <= 3)
            {
                ushort type;
                if (!Manager.GameData.PetAbilities.TryGetValue(string.Join(" ", words.Skip(2)), out type)) return "Unknown ability: " + string.Join(" ", words.Skip(2));
                r.Abilities[n - 1] = type;
            }
            else return null;
            var saved = r;
            Client.QueueDatabaseOperation(db => db.SavePet(saved));
            ActivePet.Refresh(r);
            return r.Name + ": " + PetData.Rarities[r.Rarity] + ", cap " + r.MaxLevel + ", levels " + string.Join("/", r.Levels) + ", abilities " +
                string.Join("/", r.Abilities.Select(a => Pets.AbilityNames.ContainsKey((ushort)a) ? Pets.AbilityNames[(ushort)a] : a.ToString()));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
