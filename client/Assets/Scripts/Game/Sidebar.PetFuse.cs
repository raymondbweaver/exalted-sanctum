using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private void DrawFuseTab(WorldObject me, WorldObject pet, List<WorldObject> pets, Rect act, Event e)
        {
            int rarity = PetRarityOf(pet);
            bool top = rarity >= PetRarities.Length - 1;
            var mates = pets.Where(o => PetId(o) != PetId(pet) && PetRarityOf(o) == rarity && PetFamilyOf(o) == PetFamilyOf(pet)).ToList();
            if (!mates.Any(o => PetId(o) == fusePick)) fusePick = 0;
            if (fusePick != 0 && !top)
            {
                int s = FuseStrength(pet, mates.First(o => PetId(o) == fusePick));
                MenuUi.Text(new Rect(act.x + 6f, act.y + 8f, 110f, 48f), PetRules.FusionStrengths[s] + " Fusion", 16f, FusionColors[s], TextAnchor.UpperCenter, true);
            }
            else MenuUi.Text(new Rect(act.x + 6f, act.y + 8f, 110f, 48f), top ? "This pet is at its highest Rarity" : "Select a Pet to Fuse", 16f, Color.white, TextAnchor.UpperCenter, true);
            int fame = top ? 0 : PetRules.FuseCost(rarity, true), gold = top ? 0 : PetRules.FuseCost(rarity, false);
            bool can = !top && fusePick != 0;
            if (can)
            {
                if (PetPriceButton(PriceButtonRect(act, 0), gold, false, Stat(me, StatsType.Credits) >= gold)) { fuseConfirm = PetRules.PayGold; AudioManager.Play("button_click"); }
                if (PetPriceButton(PriceButtonRect(act, 1), fame, true, Stat(me, StatsType.CurrentFame) >= fame)) { fuseConfirm = PetRules.PayFame; AudioManager.Play("button_click"); }
            }

            var list = new Rect(act.x + 123.38f, act.y + 9.95f, act.width - 135.74f, 118.71f);
            MenuUi.Sliced(list, "side_list_back");
            if (top || mates.Count == 0) return;
            int cols = (mates.Count + 1) / 2;
            float total = 16f + cols * FoodStep - 4f + 8f, most = Mathf.Max(0f, total - list.width);
            if (e.type == EventType.ScrollWheel && list.Contains(MenuUi.Mouse)) fuseScroll += e.delta.y * 20f;
            var track = new Rect(list.x + 5f, list.yMax - 10f, list.width - 10f, 5f);
            float hw = most > 0f ? Mathf.Max(20f, track.width * list.width / total) : 0f;
            fuseScroll = Mathf.Clamp(fuseScroll, 0f, most);
            fuseScroll = ScrollDrag.Update("petyard.fuse", track, ScrollDrag.Handle(track, hw, fuseScroll, most, false), fuseScroll, most, list.width, false, MenuUi.Mouse);
            var view = new Rect(list.x, list.y, list.width, list.height - 2f);
            for (int i = 0; i < mates.Count; i++)
            {
                var r = new Rect(list.x + 16f + (i / 2) * FoodStep - fuseScroll, list.y + 8f + (i % 2) * FoodStep, 44f, 44f);
                if (r.xMax <= view.x || r.x >= view.xMax) continue;
                bool cut = r.x < view.x || r.xMax > view.xMax, off = cut && !view.Contains(MenuUi.Mouse);
                if (cut && e.type == EventType.Repaint) BeginViewport(view);
                int id = PetId(mates[i]);
                PetSlot(r, mates[i], id == fusePick);
                if (cut && e.type == EventType.Repaint) GUI.EndClip();
                if (off) continue;
                if (MenuUi.Clicked(r)) fusePick = fusePick == id ? 0 : id;
                if (MenuUi.Over(r)) MenuUi.Text(new Rect(list.x, list.yMax + 2f, list.width, 16f), PetName(mates[i]), 14f, Color.white, TextAnchor.MiddleCenter);
            }
            ForgeImage(new Rect(view.x, view.y + 1f, 16f, view.height - 2f), "scrollView_gradient_left");
            ForgeImage(new Rect(view.xMax - 16f, view.y + 1f, 16f, view.height - 2f), "scrollView_gradient_right");
            if (most > 0f) MenuUi.Fill(ScrollDrag.Handle(track, hw, fuseScroll, most, false), new Color32(0x66, 0x66, 0x66, 255));
        }

        private static readonly Color[] FusionColors = { new Color32(0xE8, 0x1D, 0x1D, 255), new Color32(0xFF, 0x95, 0x00, 255), new Color32(0xF2, 0xD4, 0x2A, 255),
            new Color32(0xB4, 0xE0, 0x3C, 255), new Color32(0x6E, 0xE0, 0x3C, 255), new Color32(0x5C, 0xB8, 0x4A, 255) };

        private static int FuseStrength(WorldObject a, WorldObject b)
        {
            Func<WorldObject, int[]> levels = o => new[] { Stat(o, StatsType.PetAbilityLevel1), Stat(o, StatsType.PetAbilityLevel2), Stat(o, StatsType.PetAbilityLevel3) };
            return PetRules.FusionStrength(PetRarityOf(a), levels(a), levels(b));
        }

        private string fuseWarning;
        private byte fuseWarnPay;

        private void AskFuse(WorldObject me, WorldObject pet, byte payment)
        {
            var other = PetById(me, fusePick);
            var lines = new List<string>();
            if (other != null && FuseStrength(pet, other) < PetRules.FusionStrengths.Length - 1) lines.Add("Merging unmaxed pets will result in limited abilities.");
            if (Stat(pet, StatsType.ArcaneStyle) > 0 || (other != null && Stat(other, StatsType.ArcaneStyle) > 0))
                lines.Add("Fusing pets will remove all Arcane Styles applied to both pets. You will need to re-apply Arcane Styles once the fusion is completed.");
            if (PetInvSlots(pet) > 0 || (other != null && PetInvSlots(other) > 0))
                lines.Add("Evolved Pet will keep the higher number of inventory slots of the two fused pets. Sacrificed Pet's items will be moved to your Gift Chest together with an inventory expander equal to inventory slots lost.");
            if (lines.Count == 0) { SendFuse(me, pet, payment); return; }
            lines.Add("Do you wish to proceed?");
            fuseWarning = string.Join("\n\n", lines);
            fuseWarnPay = payment;
            AudioManager.Play("button_click");
        }

        private void DrawFuseWarning(WorldObject me)
        {
            var pet = PetById(me, petSelected);
            if (pet == null || fusePick == 0) { fuseWarning = null; return; }
            float th = MenuUi.TextHeight(fuseWarning, 18f, 360f);
            float h = Mathf.Max(270f, 43f + th + 35f + 16f + 20f);
            var r = new Rect(MenuUi.W / 2f - 200f, MenuUi.H / 2f - h / 2f, 400f, h);
            MenuUi.Popup(r, "Warning");
            MenuUi.Text(new Rect(r.x + 20f, r.y + 43f, 360f, Mathf.Max(162.89f, th)), fuseWarning, 18f, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.MiddleCenter, true);
            if (MenuUi.Button(new Rect(r.center.x - 75f - 70f, r.yMax - 35f - 16f, 140f, 32f), "Reject", "button_red")) fuseWarning = null;
            else if (MenuUi.Button(new Rect(r.center.x + 75f - 70f, r.yMax - 35f - 16f, 140f, 32f), "Accept", "button_primary")) { fuseWarning = null; SendFuse(me, pet, fuseWarnPay); }
        }

        private int fuseConfirm = -1;

        private void DrawFuseConfirm(WorldObject me)
        {
            var pet = PetById(me, petSelected);
            if (pet == null || fusePick == 0 || !petsOpen || petTab != 1) { fuseConfirm = -1; return; }
            var r = new Rect(MenuUi.W / 2f - 175f, MenuUi.H / 2f - 92.17f, 350f, 184.33f);
            MenuUi.Popup(r, "Confirm Fuse");
            if (MenuUi.Button(new Rect(r.xMax - 22f - 13.7f, r.y + 22f - 15f, 27.33f, 30f), "X", "button_red", 18f)) { fuseConfirm = -1; return; }
            MenuUi.Text(new Rect(r.center.x - 149.74f, r.y + 43f + 13f, 299.48f, 64.66f), "The Pet selected for fusing will be destroyed during Fusion. Are you sure?",
                18f, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.MiddleCenter, true);
            bool fame = fuseConfirm == PetRules.PayFame;
            int price = PetRules.FuseCost(PetRarityOf(pet), fame);
            bool afford = Stat(me, fame ? StatsType.CurrentFame : StatsType.Credits) >= price;
            if (PetPriceButton(new Rect(r.center.x - 75f, r.yMax - 36f - 16f, 150f, 32f), price, fame, afford))
            {
                byte pay = (byte)fuseConfirm;
                fuseConfirm = -1;
                AskFuse(me, pet, pay);
            }
        }

        private void SendFuse(WorldObject me, WorldObject pet, byte payment)
        {
            host.Send(new PetUpgradeRequestPacket
            {
                PetTransType = PetRules.Fuse, PidOne = PetId(pet), PidTwo = fusePick, ObjectId = caretakerId, PaymentTransType = payment
            });
            AudioManager.Play("button_click");
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
