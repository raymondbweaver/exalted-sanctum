using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private List<int> FeedSlots(WorldObject me)
        {
            var slots = new List<int>();
            for (int s = 4; s < 12 + BackpackSize(me); s++)
                if (ItemFeedPower(SlotItem(me, s)) > 0) slots.Add(s);
            return slots;
        }

        private int ItemFeedPower(int item)
        {
            ItemExtraInfo x;
            return !Empty(item) && data.ItemExtras.TryGetValue(item, out x) ? x.FeedPower : 0;
        }

        private int FeedTotal(WorldObject me) { return feedPicked.Sum(s => ItemFeedPower(SlotItem(me, s))); }

        private int feedHover = -1;

        private int[] FeedPowers(WorldObject me)
        {
            var slots = new List<int>(feedPicked);
            if (feedHover >= 0 && !slots.Contains(feedHover) && slots.Count < PetRules.MaxFeedItems) slots.Add(feedHover);
            return slots.Select(s => ItemFeedPower(SlotItem(me, s))).Where(p => p > 0).ToArray();
        }

        private void DrawFeedTab(WorldObject me, WorldObject pet, Rect act, Event e)
        {
            feedPicked.RemoveAll(s => ItemFeedPower(SlotItem(me, s)) <= 0);
            int rarity = PetRarityOf(pet), cap = Mathf.Max(1, Stat(pet, StatsType.PetMaxLevel));
            bool maxed = Enumerable.Range(0, PetAbilitiesOpen(rarity)).All(k => Stat(pet, (StatsType)((int)StatsType.PetAbilityLevel1 + k)) >= cap);
            string call = maxed ? "Fully Maxed" : feedPicked.Count == 0 ? "Select Items to Feed" : "Feed Power:\n" + FeedTotal(me);
            MenuUi.Text(new Rect(act.x + 6f, act.y + 8f, 110f, 48f), call, 16f, Color.white, TextAnchor.UpperCenter, true);
            feedHover = -1;
            int fame = feedPicked.Count * PetRules.FeedCost(rarity, true), gold = feedPicked.Count * PetRules.FeedCost(rarity, false);
            bool can = !maxed && feedPicked.Count > 0;
            if (can)
            {
                if (PetPriceButton(PriceButtonRect(act, 0), gold, false, Stat(me, StatsType.Credits) >= gold)) { feedConfirm = PetRules.PayGold; AudioManager.Play("button_click"); }
                if (PetPriceButton(PriceButtonRect(act, 1), fame, true, Stat(me, StatsType.CurrentFame) >= fame)) { feedConfirm = PetRules.PayFame; AudioManager.Play("button_click"); }
            }

            DrawFoodList(me, new Rect(act.x + 123.38f, act.y + 9.95f, act.width - 135.74f, 118.71f), e);
        }

        private const float FoodStep = 48f, FoodSize = 41.7f;

        private void DrawFoodList(WorldObject me, Rect food, Event e)
        {
            MenuUi.Sliced(food, "side_list_back");
            var slots = FeedSlots(me);
            int cols = (slots.Count + 1) / 2;
            float total = cols == 0 ? 0f : 16f + cols * FoodStep - 4f + 8f, most = Mathf.Max(0f, total - food.width);
            if (e.type == EventType.ScrollWheel && food.Contains(MenuUi.Mouse)) feedScroll += e.delta.y * 20f;
            var track = new Rect(food.x + 5f, food.yMax - 10f, food.width - 10f, 5f);
            float hw = most > 0f ? Mathf.Max(20f, track.width * food.width / total) : 0f;
            feedScroll = Mathf.Clamp(feedScroll, 0f, most);
            feedScroll = ScrollDrag.Update("petyard.feed", track, ScrollDrag.Handle(track, hw, feedScroll, most, false), feedScroll, most, food.width, false, MenuUi.Mouse);

            var view = new Rect(food.x, food.y, food.width, food.height - 2f);
            FeedGridForCheck = string.Join(" ", slots.Select(s => ItemFeedPower(SlotItem(me, s)).ToString()).ToArray());
            FeedSlotsForCheck = string.Join(",", slots.Select(s => s.ToString()).ToArray());
            for (int i = 0; i < slots.Count; i++)
            {
                var r = new Rect(food.x + 16f + 1.15f + (i / 2) * FoodStep - feedScroll, food.y + 8f + 1.15f + (i % 2) * FoodStep, FoodSize, FoodSize);
                if (r.xMax <= view.x || r.x >= view.xMax) continue;
                bool cut = r.x < view.x || r.xMax > view.xMax, off = cut && !view.Contains(MenuUi.Mouse);
                if (cut && e.type == EventType.Repaint) BeginViewport(view);
                DrawFoodCell(me, slots[i], r, off);
                if (cut && e.type == EventType.Repaint) GUI.EndClip();
            }
            ForgeImage(new Rect(view.x, view.y + 1f, 16f, view.height - 2f), "scrollView_gradient_left");
            ForgeImage(new Rect(view.xMax - 16f, view.y + 1f, 16f, view.height - 2f), "scrollView_gradient_right");
            if (most > 0f) MenuUi.Fill(ScrollDrag.Handle(track, hw, feedScroll, most, false), new Color32(0x66, 0x66, 0x66, 255));
        }

        private void DrawFoodCell(WorldObject me, int s, Rect r, bool off)
        {
            int item = SlotItem(me, s), power = ItemFeedPower(item);
            bool picked = feedPicked.Contains(s);
            ForgeSliced(r, picked ? "slot_rarity_selected" : "slot_off");
            Icon(MenuUi.Px(new Rect(r.x + 5f, r.y + 1f, 32f, 32f)), item);
            MenuUi.Fill(new Rect(r.x + 3f, r.yMax - 13f, r.width - 6f, 11f), new Color(0.15f, 0.15f, 0.15f, 0.85f));
            MenuUi.Text(new Rect(r.x, r.yMax - 14f, r.width, 13f), power.ToString(), 12f, picked ? PetPlus : Color.white, TextAnchor.MiddleCenter);
            if (off) return;
            if (MenuUi.Over(r)) feedHover = s;
            if (MenuUi.Clicked(r))
            {
                if (picked) feedPicked.Remove(s);
                else if (feedPicked.Count < PetRules.MaxFeedItems) feedPicked.Add(s);
            }
        }

        internal string FeedGridForCheck = "", FeedSlotsForCheck = "";

        private static Rect PriceButtonRect(Rect act, int k)
        {
            return new Rect(act.x + 11f, act.yMax - 84f + k * 40f, 100f, 32f);
        }

        internal Rect[] TabRectsForCheck = new Rect[0];

        private int feedConfirm = -1;

        private void DrawFeedConfirm(WorldObject me)
        {
            var pet = PetById(me, petSelected);
            if (pet == null || feedPicked.Count == 0 || !petsOpen || petTab != 0) { feedConfirm = -1; return; }
            var r = new Rect(MenuUi.W / 2f - 175f, MenuUi.H / 2f - 150f, 350f, 300f);
            MenuUi.Popup(r, "Confirm Feed");
            if (MenuUi.Button(new Rect(r.xMax - 22f - 13.7f, r.y + 22f - 15f, 27.33f, 30f), "X", "button_red", 18f)) { feedConfirm = -1; return; }
            var box = new Rect(r.center.x - 137.18f, r.y + 57.5f, 274.35f, 115.8f);
            ForgeSliced(box, "side_list_back");
            for (int i = 0; i < feedPicked.Count; i++)
            {
                var c = new Rect(box.x + 8f + (i / 2) * 48f, box.y + 8f + (i % 2) * 48f, 44f, 44f);
                if (c.xMax > box.xMax - 4f) break;
                ForgeSliced(c, "slot_off");
                Icon(MenuUi.Px(new Rect(c.x + 6f, c.y + 6f, 32f, 32f)), SlotItem(me, feedPicked[i]));
            }
            var grey = new Color32(0xCC, 0xCC, 0xCC, 255);
            MenuUi.Text(new Rect(r.center.x - 149.74f, r.y + 43f + 124.1f, 299.48f, 64.66f), "The selected items will disappear in order to feed the selected Pet.", 18f, grey, TextAnchor.MiddleCenter, true);
            MenuUi.Text(new Rect(r.center.x - 149.74f, r.y + 43f + 155.2f, 299.48f, 64.66f), "Feed Power: " + FeedTotal(me).ToString(CultureInfo.InvariantCulture), 18f, grey, TextAnchor.MiddleCenter);
            bool fame = feedConfirm == PetRules.PayFame;
            int price = feedPicked.Count * PetRules.FeedCost(PetRarityOf(pet), fame);
            bool afford = Stat(me, fame ? StatsType.CurrentFame : StatsType.Credits) >= price;
            if (PetPriceButton(new Rect(r.center.x - 75f, r.yMax - 36f - 16f, 150f, 32f), price, fame, afford))
            {
                byte pay = (byte)feedConfirm;
                feedConfirm = -1;
                SendFeed(me, pet, pay);
            }
        }

        private void SendFeed(WorldObject me, WorldObject pet, byte payment)
        {
            var slots = feedPicked.Select(s => new ObjectSlot { ObjectId = me.Id, SlotId = (byte)s, ObjectType = unchecked((short)SlotItem(me, s)) }).ToArray();
            host.Send(new PetUpgradeRequestPacket
            {
                PetTransType = PetRules.Feed, PidOne = PetId(pet), PidTwo = 0, ObjectId = caretakerId, PaymentTransType = payment, Items = slots
            });
            feedPicked.Clear();
            PetTutorialFed();
            AudioManager.Play("button_click");
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
