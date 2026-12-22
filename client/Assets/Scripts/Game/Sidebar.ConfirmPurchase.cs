using System;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        internal sealed class PurchaseAsk
        {
            public Action<Rect> Old, New;
            public string Name = "";
            public string From, To;
            public string Description = "";
            public int Gold, Fame;
            public Action Send;
            public string BoughtTitle;
            public string What = "";
            public bool YesNo;
            public Action Equip;
        }

        private PurchaseAsk purchase;
        private bool purchaseSending;
        private string purchaseBought;
        private PurchaseAsk purchaseDone;

        internal bool PurchaseOpen { get { return purchase != null || purchaseBought != null; } }

        private int purchaseFrame;

        private void AskPurchase(PurchaseAsk a) { purchase = a; purchaseSending = false; purchaseBought = null; purchaseFrame = Time.frameCount; }

        private bool PurchaseAnswered(bool ok)
        {
            if (purchase == null || !purchaseSending) return false;
            var a = purchase;
            purchase = null;
            purchaseSending = false;
            if (ok && a.BoughtTitle != null) { purchaseBought = a.BoughtTitle; purchaseDone = a; }
            return true;
        }

        private void ClosePurchase() { if (!purchaseSending) { purchase = null; purchaseBought = null; } }

        private EventType HoldUnderPurchase(Event e)
        {
            if (PurchaseOpen && purchaseFrame < Time.frameCount - 1) { purchase = null; purchaseBought = null; purchaseSending = false; }
            if (!PurchaseOpen) return EventType.Ignore;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { ClosePurchase(); e.Use(); return EventType.Ignore; }
            if (!(e.isMouse || e.isKey || e.type == EventType.ScrollWheel)) return EventType.Ignore;
            var held = e.type;
            e.type = EventType.Ignore;
            return held;
        }

        private void DrawPurchase(WorldObject me, Event e, EventType held)
        {
            if (held != EventType.Ignore) e.type = held;
            if (!PurchaseOpen) return;
            purchaseFrame = Time.frameCount;
            MenuUi.Fill(new Rect(0f, 0f, MenuUi.W, MenuUi.H), new Color(0f, 0f, 0f, 0.5f));
            if (purchaseBought != null)
            {
                if (purchaseDone != null && purchaseDone.Equip != null) { if (SkinPurchasedBox(purchaseDone)) purchaseBought = null; }
                else if (PurchaseSuccessBox(purchaseBought)) purchaseBought = null;
            }
            else
            {
                var a = purchase;
                if (a.YesNo) { DrawPurchaseYesNo(a); if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel || e.type == EventType.KeyDown) e.Use(); return; }
                bool closed;
                var box = ConfirmPurchaseFrame(!purchaseSending, out closed, a.Old != null);
                if (closed) { purchase = null; return; }
                bool afford = Stat(me, StatsType.Credits) >= a.Gold && Stat(me, StatsType.CurrentFame) >= a.Fame;
                bool hit;
                if (a.Old != null)
                {
                    PurchaseQuestion(box);
                    PurchasePictures(box, a.Old, a.New, a.Name);
                    hit = PurchasePriceButton(PurchasePrice(box, a.Gold, a.Fame), a.Gold, a.Fame, !purchaseSending && afford);
                }
                else
                {
                    var pic = new Rect(box.center.x - 36f, box.y + 90.5f - 36f, 72f, 72f);
                    MenuUi.Fill(pic, new Color32(65, 65, 65, 255));
                    if (a.New != null) a.New(new Rect(pic.x + 6f, pic.y + 6f, 60f, 60f));
                    var panel = new Rect(box.center.x - 61.5f, box.y + 155.6f - 19.5f, 123f, 39f);
                    MenuUi.Fill(panel, new Color32(32, 32, 32, 255));
                    PurchaseChange(panel, a.From ?? "", a.To ?? "");
                    MenuUi.Text(new Rect(box.x + 10f, box.y + 204f - 12f, box.width - 20f, 24f), a.Description, 15f, MenuUi.Light, TextAnchor.MiddleCenter);
                    var price = new Rect(box.center.x - 75.5f, box.y + 249f - 14.75f, 151f, 29.5f);
                    hit = PurchasePriceButton(price, a.Gold, a.Fame, !purchaseSending && afford);
                }
                if (hit && !purchaseSending)
                {
                    purchaseSending = true;
                    if (a.Send != null) a.Send();
                }
                if (purchaseSending) PurchaseSendingFrame(box);
            }
            if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel || e.type == EventType.KeyDown) e.Use();
        }

        private void DrawPurchaseYesNo(PurchaseAsk a)
        {
            var box = PurchaseYesNoRect;
            MenuUi.Popup(box, "Confirm Purchase", false);
            MenuUi.Text(new Rect(box.x + 20f, box.y + 44f + 12f, box.width - 40f, 50f), "Are you sure that you want to buy this item?", 18f, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.UpperCenter, true);
            if (MenuUi.Button(PurchaseYesRect, "Yes", "button_primary", 18f, !purchaseSending) && !purchaseSending)
            {
                purchaseSending = true;
                if (a.Send != null) a.Send();
            }
            if (MenuUi.Button(PurchaseNoRect, "No", "button_secondary", 18f, !purchaseSending)) ClosePurchase();
            if (purchaseSending) PurchaseSendingFrame(box);
        }

        private static Rect PurchaseYesNoRect { get { return new Rect(MenuUi.W / 2f - 200f, MenuUi.H / 2f - 100f, 400f, 200f); } }
        private static Rect PurchaseYesRect { get { var b = PurchaseYesNoRect; return new Rect(b.center.x - 75f - 70f, b.yMax - 35f - 16f, 140f, 32f); } }
        private static Rect PurchaseNoRect { get { var b = PurchaseYesNoRect; return new Rect(b.center.x + 75f - 70f, b.yMax - 35f - 16f, 140f, 32f); } }
        private static Rect SkinPurchasedRect { get { return new Rect(MenuUi.W / 2f - 200f, MenuUi.H / 2f - 137.5f, 400f, 275f); } }
        private static Rect SkinEquipRect { get { var b = SkinPurchasedRect; return new Rect(b.center.x - 75f - 70f, b.yMax - 35f - 16f, 140f, 32f); } }
        private static Rect SkinOkRect { get { var b = SkinPurchasedRect; return new Rect(b.center.x + 75f - 70f, b.yMax - 35f - 16f, 140f, 32f); } }

        private bool SkinPurchasedBox(PurchaseAsk a)
        {
            var box = SkinPurchasedRect;
            MenuUi.Popup(box, "Skin Purchased", false);
            var back = new Rect(box.center.x - 48f, box.center.y - 28f - 48f, 96f, 96f);
            MenuUi.Image(back, "character_characterBack");
            if (a.New != null) a.New(new Rect(back.x + 8f, back.y + 8f, 80f, 80f));
            MenuUi.Text(new Rect(box.center.x - 150f, box.center.y + 50f - 9f, 300f, 18f), a.Name, 18f, Color.white, TextAnchor.MiddleCenter);
            if (MenuUi.Button(SkinEquipRect, "Equip", "button_primary", 18f)) { a.Equip(); return true; }
            return MenuUi.Button(SkinOkRect, "OK", "button_secondary", 18f);
        }

        private static Rect ConfirmPurchaseBoxOf(bool pictures)
        {
            return pictures ? new Rect(MenuUi.W / 2f - 175f, MenuUi.H / 2f - 138.79f, 350f, 277.58f)
                : new Rect(MenuUi.W / 2f - 175f, MenuUi.H / 2f - 24.03f - 142.305f, 350f, 284.61f);
        }
        private static Rect PurchaseSuccessRect { get { return new Rect(MenuUi.W / 2f - 201f, MenuUi.H / 2f - 110.5f, 402f, 221f); } }

        private static Rect ConfirmPurchaseFrame(bool closable, out bool closed, bool pictures = true)
        {
            var box = ConfirmPurchaseBoxOf(pictures);
            MenuUi.Popup(box, "Confirm Purchase", false);
            closed = closable && MenuUi.Button(new Rect(box.xMax - 22f - 13.7f, box.y + 22f - 15f, 27.33f, 30f), "X", "button_red", 18f);
            return box;
        }

        private static void PurchaseQuestion(Rect box)
        {
            MenuUi.Text(new Rect(box.center.x - 150f, box.y + 42f, 300f, 64.66f), "Are you sure that you want to buy this item?", 18f, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.MiddleCenter, true);
        }

        private static void PurchasePictures(Rect box, Action<Rect> old, Action<Rect> now, string name)
        {
            float cy = box.y + 132f;
            var was = new Rect(box.center.x - 50f - 30f, cy - 30f, 60f, 60f);
            var next = new Rect(box.center.x + 50f - 30f, cy - 30f, 60f, 60f);
            PurchasePictureBox(was);
            PurchasePictureBox(next);
            if (old != null) old(new Rect(was.x + 6f, was.y + 6f, 48f, 48f));
            if (now != null) now(new Rect(next.x + 6f, next.y + 6f, 48f, 48f));
            PurchaseArrow(new Rect(box.center.x - 2.5f, box.y + 131.1f - 5f, 5f, 10f));
            MenuUi.Text(new Rect(next.center.x - 50f, box.y + 191.79f - 22.5f, 100f, 45f), name, 18f, Color.white, TextAnchor.MiddleCenter, true);
            PurchaseLayoutForCheck = box.width + "x" + box.height + " slots " + was.width + " at " + Mathf.Round(cy - box.y) + " gap " + (next.center.x - was.center.x);
        }

        internal static string PurchaseLayoutForCheck = "";

        private static Rect PurchasePrice(Rect box, int gold, int fame)
        {
            float inner = PurchasePriceInner(gold, fame);
            float w = Mathf.Max(100f, inner + 24f);
            return new Rect(box.center.x - w / 2f, box.yMax - 36.5f - 16f, w, 32f);
        }

        private static float PurchasePriceInner(int gold, int fame)
        {
            float gw = gold > 0 ? MenuUi.TextWidth(gold.ToString("N0"), 18f) + 26f : 0f, fw = fame > 0 ? MenuUi.TextWidth(fame.ToString("N0"), 18f) + 26f : 0f;
            return gw + fw + (gold > 0 && fame > 0 ? 10f : 0f);
        }

        private static bool PurchasePriceButton(Rect price, int gold, int fame, bool enabled)
        {
            string gs = gold > 0 ? gold.ToString("N0") : "", fs = fame > 0 ? fame.ToString("N0") : "";
            float gw = gold > 0 ? MenuUi.TextWidth(gs, 18f) + 26f : 0f, fw = fame > 0 ? MenuUi.TextWidth(fs, 18f) + 26f : 0f;
            bool hit = MenuUi.Button(price, "", "button_buy", 18f, enabled);
            float x = price.center.x - PurchasePriceInner(gold, fame) / 2f;
            var tint = enabled ? (Color?)null : new Color(1f, 1f, 1f, 0.5f);
            if (gold > 0)
            {
                MenuUi.Text(new Rect(x, price.y - 1f, gw - 26f, price.height), gs, 18f, Color.white);
                ForgeImage(new Rect(x + gw - 24f, price.center.y - 10f, 20f, 20f), "gold_icon", tint);
                x += gw + 10f;
            }
            if (fame > 0)
            {
                MenuUi.Text(new Rect(x, price.y - 1f, fw - 26f, price.height), fs, 18f, Color.white);
                ForgeImage(new Rect(x + fw - 24f, price.center.y - 10f, 20f, 20f), "fame_icon", tint);
            }
            return hit;
        }

        private static void PurchaseSendingFrame(Rect box)
        {
            MenuUi.Fill(box, new Color(0f, 0f, 0f, 0.45f));
            MenuUi.Loader(new Rect(box.center.x - 16f, box.center.y - 16f, 32f, 32f));
        }

        private static bool PurchaseSuccessBox(string title)
        {
            var box = PurchaseSuccessRect;
            MenuUi.Popup(box, title, false);
            MenuUi.Text(new Rect(box.x + 10f, box.y + 103f - 12f, box.width - 20f, 24f), "Purchase Successful", 16f, MenuUi.Light, TextAnchor.MiddleCenter);
            return MenuUi.Button(new Rect(box.center.x - 90.5f, box.y + 185f - 14.5f, 181f, 29f), "OK", "button_secondary", 18f);
        }

        private static void PurchasePictureBox(Rect r) { ForgeSliced(r, "slot_rarity_1"); }

        private static void PurchaseArrow(Rect r)
        {
            const int steps = 5;
            for (int i = 0; i < steps; i++)
            {
                float h = r.height * (steps - i) / steps;
                MenuUi.Fill(new Rect(r.x + i * r.width / steps, r.center.y - h / 2f, r.width / steps + 0.2f, h), Color.white);
            }
        }

        private static void PurchaseChange(Rect panel, string from, string to)
        {
            float fw = MenuUi.TextWidth(from, 28f), tw = MenuUi.TextWidth(to, 28f), total = fw + 22f + tw;
            float x = panel.center.x - total / 2f;
            MenuUi.Text(new Rect(x, panel.y, fw + 2f, panel.height), from, 28f, Color.white);
            var arrow = new Rect(x + fw + 3f, panel.center.y - 8f, 16f, 16f);
            ForgeTurned(arrow, 90f, () => ForgeImage(arrow, "icon_arrow", new Color32(144, 144, 144, 255), true));
            MenuUi.Text(new Rect(x + fw + 22f, panel.y, tw + 2f, panel.height), to, 28f, new Color32(144, 255, 127, 255));
        }

    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
