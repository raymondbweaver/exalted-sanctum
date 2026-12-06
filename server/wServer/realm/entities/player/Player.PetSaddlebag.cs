using System;
using System.Collections.Generic;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private const string NoEquipmentInSaddlebag = "Weapons, abilities, armors and rings cannot go in the saddlebag.";
        private const string CantWithdrawInCombat = "Can't withdraw items in combat";

        private void BuyPetInvSlot(PetYard yard, int petId, bool fame)
        {
            var pet = YardPet(yard, petId);
            if (pet == null) { PetRefused(PetRules.AddInvSlot, petId, "Invalid pet instanceId!"); return; }
            if (fame) { PetRefused(PetRules.AddInvSlot, petId, "Inventory slots are bought with gold."); return; }
            var r = pet.Record;
            int price = PetRules.InvSlotCost(r.InvSlots);
            if (price < 0) { PetRefused(PetRules.AddInvSlot, petId, "Can't add more inventory slots"); return; }
            PayForPet(false, price, paid =>
            {
                if (!paid) { PetRefused(PetRules.AddInvSlot, petId, NotEnough(false)); return; }
                r.InvSlots++;
                var saved = r;
                Client.QueueDatabaseOperation(db => db.SavePet(saved));
                pet.Refresh(r);
                PetDone(PetRules.AddInvSlot, petId, r.Name + " has " + r.InvSlots + (r.InvSlots == 1 ? " inventory slot." : " inventory slots."));
            });
        }

        private bool UseSaddlebagExtender(Item item)
        {
            var pet = ActivePet;
            if (pet == null) { SendError("You need a pet following you to use this."); return false; }
            var r = pet.Record;
            if (r.InvSlots >= PetRules.MaxInvSlots) { SendError("Can't add more inventory slots"); return false; }
            r.InvSlots = Math.Min(PetRules.MaxInvSlots, r.InvSlots + item.SaddlebagSlots);
            var saved = r;
            Client.QueueDatabaseOperation(db => db.SavePet(saved));
            pet.Refresh(r);
            SendInfo(r.Name + " has " + r.InvSlots + (r.InvSlots == 1 ? " inventory slot." : " inventory slots."));
            return true;
        }

        private static List<KeyValuePair<int, string>> SaddlebagItems(PetRecord r)
        {
            var datas = PetItemDatas(r);
            var ret = new List<KeyValuePair<int, string>>();
            for (int i = 0; i < r.Items.Length; i++)
                if (r.Items[i] > 0 && r.Items[i] != 0xffff)
                    ret.Add(new KeyValuePair<int, string>(r.Items[i], (datas[i] ?? new ItemData()).GetJson()));
            return ret;
        }

        private static ItemData[] PetItemDatas(PetRecord r)
        {
            ItemData[] datas = null;
            try { if (!string.IsNullOrEmpty(r.ItemDatas)) datas = ItemDataList.CreateData(r.ItemDatas); }
            catch (Exception) { datas = null; }
            var ret = new ItemData[r.Items.Length];
            if (datas != null) Array.Copy(datas, ret, Math.Min(datas.Length, ret.Length));
            return ret;
        }

        internal void SwapPetSlot(InvSwapPacket p)
        {
            if (ActivePet != null && p.Obj1.ObjectId == ActivePet.Id && p.Obj2.ObjectId == ActivePet.Id) { SwapWithinSaddlebag(p); return; }
            bool petFirst = ActivePet != null && p.Obj1.ObjectId == ActivePet.Id;
            var petSide = petFirst ? p.Obj1 : p.Obj2;
            var mySide = petFirst ? p.Obj2 : p.Obj1;
            string error = null;
            if (ActivePet == null || petSide.ObjectId != ActivePet.Id || mySide.ObjectId != Id) error = "Only the pet following you opens its saddlebag.";
            else if (petSide.SlotId >= ActivePet.Record.InvSlots) error = "Buy this inventory slot at the Yard Caretaker first.";
            else if (mySide.SlotId < 4 || mySide.SlotId >= Inventory.Length) error = "Only your inventory reaches the saddlebag.";
            var r = ActivePet?.Record;
            Item mine = error == null ? Inventory[mySide.SlotId] : null, theirs = null;
            if (error == null)
            {
                int t = r.Items[petSide.SlotId];
                if (t > 0 && t != 0xffff) Manager.GameData.Items.TryGetValue((ushort)t, out theirs);
                if ((mine == null ? -1 : mine.ObjectType) != (mySide.ObjectType == -1 ? -1 : (ushort)mySide.ObjectType) ||
                    (theirs == null ? -1 : theirs.ObjectType) != (petSide.ObjectType == -1 ? -1 : (ushort)petSide.ObjectType))
                    error = "";
                else if (mine != null && mine.SlotType != 0 && mine.SlotType != 10) error = NoEquipmentInSaddlebag;
                else if (theirs != null && HasConditionEffect(ConditionEffects.InCombat)) error = CantWithdrawInCombat;
                else if (theirs != null && !this.AuditItem(theirs, mySide.SlotId)) error = "";
            }
            if (error != null)
            {
                if (error != "") SendError(error);
                ResendSlots(this);
                if (ActivePet != null) ActivePet.UpdateCount++;
                Client.SendPacket(new InvResultPacket { Result = -1 });
                return;
            }
            var datas = PetItemDatas(r);
            ItemData myData = Inventory.Data[mySide.SlotId], theirData = datas[petSide.SlotId];
            Inventory[mySide.SlotId] = theirs;
            Inventory.Data[mySide.SlotId] = theirs != null ? theirData : null;
            r.Items[petSide.SlotId] = mine != null ? mine.ObjectType : -1;
            datas[petSide.SlotId] = mine != null ? myData : null;
            r.ItemDatas = ItemDataList.GetJson(datas);
            var saved = r;
            Client.QueueDatabaseOperation(db => db.SavePet(saved));
            Client.Save();
            ActivePet.Refresh(r);
            UpdateCount++;
            CalculateBoost();
            Client.SendPacket(new InvResultPacket { Result = 0 });
        }

        private void SwapWithinSaddlebag(InvSwapPacket p)
        {
            var r = ActivePet.Record;
            int a = p.Obj1.SlotId, b = p.Obj2.SlotId;
            if (a == b || a >= r.InvSlots || b >= r.InvSlots ||
                Shown(r.Items[a]) != Shown(p.Obj1.ObjectType) || Shown(r.Items[b]) != Shown(p.Obj2.ObjectType))
            {
                ActivePet.UpdateCount++;
                Client.SendPacket(new InvResultPacket { Result = -1 });
                return;
            }
            var datas = PetItemDatas(r);
            int t = r.Items[a]; r.Items[a] = r.Items[b]; r.Items[b] = t;
            var d = datas[a]; datas[a] = datas[b]; datas[b] = d;
            r.ItemDatas = ItemDataList.GetJson(datas);
            var saved = r;
            Client.QueueDatabaseOperation(db => db.SavePet(saved));
            ActivePet.Refresh(r);
            Client.SendPacket(new InvResultPacket { Result = 0 });
        }

        private static int Shown(int type) { type &= 0xffff; return type == 0 || type == 0xffff ? -1 : type; }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
