using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static int PetInvSlots(WorldObject pet) { return Mathf.Clamp(Stat(pet, StatsType.PetInvSlots), 0, PetRules.MaxInvSlots); }
        private static int PetBagItem(WorldObject pet, int k) { return Stat(pet, (StatsType)((int)StatsType.Inventory0 + k)); }

        private bool SaddlebagTakes(int item)
        {
            ObjectInfo info;
            return !Empty(item) && data.Objects.TryGetValue(item, out info) && (info.SlotType <= 0 || info.SlotType == 10);
        }

        private void DrawEquipmentTab(WorldObject me, WorldObject pet, Rect act)
        {
            int have = PetInvSlots(pet);
            const float cell = 32f, size = 30f;
            float x0 = act.center.x - (PetRules.MaxInvSlots * cell - 2f) / 2f;
            for (int k = 0; k < PetRules.MaxInvSlots; k++)
            {
                var r = new Rect(x0 + k * cell, act.y + 20.2f, size, size);
                bool bought = k < have;
                ForgeSliced(r, "slot_off", bought ? (Color?)null : new Color(1f, 1f, 1f, 0.35f));
                int item = bought ? PetBagItem(pet, k) : 0;
                if (!Empty(item)) Icon(MenuUi.Px(new Rect(r.x + 4f, r.y + 4f, 22f, 22f)), item);
            }

            float y = act.yMax - 66f;
            if (have >= PetRules.MaxInvSlots)
            {
                MenuUi.Text(new Rect(act.x, y, act.width, 40f), "Can't add more inventory slots", 18f, MenuUi.Grey, TextAnchor.MiddleCenter);
                return;
            }
            var label = new Rect(act.x + 20f, y, act.width * 0.55f - 20f, 24f);
            MenuUi.Text(label, "Upgrade Inventory Slots", 18f, Color.white, TextAnchor.MiddleCenter);
            string from = have.ToString(), to = (have + 1).ToString();
            float fw = MenuUi.TextWidth(from, 28f), tw = MenuUi.TextWidth(to, 28f), total = fw + 22f + tw;
            float lx = label.center.x - total / 2f;
            MenuUi.Text(new Rect(lx, y + 24f, fw, 34f), from, 28f, Color.white);
            var arrow = new Rect(lx + fw + 3f, y + 33f, 16f, 16f);
            ForgeTurned(arrow, 90f, () => ForgeImage(arrow, "icon_arrow", new Color(0.8f, 0.8f, 0.8f), true));
            MenuUi.Text(new Rect(lx + fw + 22f, y + 24f, tw, 34f), to, 28f, PetBarMax);
            int price = PetRules.InvSlotCost(have);
            if (PetPriceButton(new Rect(act.x + act.width * 0.6f + (act.width * 0.33f - 120f) / 2f, y + 11f, 120f, 32f), price, false, Stat(me, StatsType.Credits) >= price))
                AskPetSlot(PetSprite(pet), PetId(pet), have, price);
        }

        private void AskPetSlot(Sprite sp, int pid, int have, int price)
        {
            string from = have.ToString(), to = (have + 1).ToString();
            AskPurchase(new PurchaseAsk
            {
                New = r => { if (sp != null) WardPicture(r, sp, 7f); }, From = from, To = to, Description = "Upgrade Inventory slots for selected Pet.",
                Gold = price, BoughtTitle = "Pet Inventory Upgrade", What = "pet slot " + from + " to " + to,
                Send = () =>
                {
                    host.Send(new PetUpgradeRequestPacket { PetTransType = PetRules.AddInvSlot, PidOne = pid, ObjectId = caretakerId, PaymentTransType = PetRules.PayGold });
                    AudioManager.Play("button_click");
                }
            });
        }

        private void Deposit(WorldObject me, WorldObject pet, int slot)
        {
            int free = Enumerable.Range(0, PetInvSlots(pet)).Where(k => Empty(PetBagItem(pet, k))).DefaultIfEmpty(-1).First();
            if (free < 0) { AudioManager.Play("error"); return; }
            SendBagSwap(me, new ObjectSlot { ObjectId = me.Id, SlotId = (byte)slot, ObjectType = unchecked((short)SlotItem(me, slot)) },
                new ObjectSlot { ObjectId = pet.Id, SlotId = (byte)free, ObjectType = -1 });
        }

        private void Withdraw(WorldObject me, WorldObject pet, int k)
        {
            int to = Enumerable.Range(4, 8).FirstOrDefault(s => Empty(SlotItem(me, s)));
            if (to < 4) { AudioManager.Play("error"); return; }
            SendBagSwap(me, new ObjectSlot { ObjectId = pet.Id, SlotId = (byte)k, ObjectType = unchecked((short)PetBagItem(pet, k)) },
                new ObjectSlot { ObjectId = me.Id, SlotId = (byte)to, ObjectType = -1 });
        }

        private void SendBagSwap(WorldObject me, ObjectSlot from, ObjectSlot to)
        {
            host.Send(new InvSwapPacket { Time = host.NowMs, Position = new Position(me.Position.x, me.Position.y), From = from, To = to });
            AudioManager.Play("inventory_move_item");
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
