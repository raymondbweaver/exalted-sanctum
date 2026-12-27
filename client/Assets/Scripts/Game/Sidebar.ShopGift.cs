using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public partial class Sidebar
    {
        private ShopOffer shopGift;
        private string shopGiftName = "", shopGiftRepeat = "";
        private readonly Queue<KeyValuePair<int, string>> shopReceived = new Queue<KeyValuePair<int, string>>();

        internal bool ShopGiftWaiting { get { return shopReceived.Count > 0; } }

        private static Rect ShopGiftButtonRect(Rect cell) { return new Rect(cell.xMax - 15.7f - 10.33f, cell.y + 18.8f - 12f, 20.66f, 24f); }
        private static Rect ShopGiftRect { get { return new Rect(MenuUi.W / 2f - 200f, MenuUi.H / 2f - 140.88f, 400f, 281.76f); } }
        private static Rect ShopGiftYes { get { var b = ShopGiftRect; return new Rect(b.center.x - 75f - 70f, b.yMax - 35f - 16f, 140f, 32f); } }
        private static Rect ShopGiftNo { get { var b = ShopGiftRect; return new Rect(b.center.x + 75f - 70f, b.yMax - 35f - 16f, 140f, 32f); } }
        private static Rect ShopGiftNames { get { var b = ShopGiftRect; return new Rect(b.center.x + 22f - 165.2f, b.yMax - 116.6f - 45.3f, 330.45f, 90.63f); } }
        private static Rect ShopGiftField(int i) { var c = ShopGiftNames; return new Rect(c.center.x - 25.3f - 107f, c.y + (i == 0 ? 20f : 65.64f) - 20f, 213.96f, 40f); }
        private static Rect ShopReceivedRect { get { return new Rect(MenuUi.W / 2f - 200f, MenuUi.H / 2f - 132f, 400f, 264f); } }
        private static Rect ShopReceivedOk { get { var b = ShopReceivedRect; return new Rect(b.center.x - 72f, b.yMax - 16f - 32f, 144f, 32f); } }

        private void ShopGiftButton(ShopOffer o, Rect cell)
        {
            var r = ShopGiftButtonRect(cell);
            bool pressed = MenuUi.Button(r, "", "button_secondary");
            ForgeImage(new Rect(r.center.x - 7f, r.center.y - 7f - 1.2f, 14f, 14f), "miniMapTile_Gifts");
            if (!pressed || shopAway) return;
            shopGift = o;
            shopGiftName = shopGiftRepeat = "";
            shopSending = false;
        }

        private void DrawShopGift(WorldObject me, Event e)
        {
            var box = ShopGiftRect;
            MenuUi.Fill(new Rect(0f, 0f, MenuUi.W, MenuUi.H), new Color(0f, 0f, 0f, 0.5f));
            MenuUi.Popup(box, ShopRules.ConfirmTitle, false);
            MenuUi.Text(new Rect(box.center.x - 180f, box.y + 44f, 360f, 64f), ShopRules.GiftText, 18f, ShopDesc, TextAnchor.MiddleCenter, true);
            shopGiftName = MenuUi.Field(ShopGiftField(0), shopGiftName, ShopRules.GiftName, "shopGiftName", false, 16, 16f);
            shopGiftRepeat = MenuUi.Field(ShopGiftField(1), shopGiftRepeat, ShopRules.GiftRepeat, "shopGiftRepeat", false, 16, 16f);
            if (shopGiftName != shopGiftRepeat && shopGiftRepeat != "")
            {
                var c = ShopGiftNames;
                MenuUi.Text(new Rect(c.xMax - 76.3f, c.center.y + 20.4f - 19.9f, 75.55f, 39.77f), ShopRules.GiftNoMatch, 18f, new Color32(0xDE, 0x2D, 0x41, 255), TextAnchor.MiddleCenter, true);
            }
            bool ready = !shopSending && ShopRules.GiftNameOk(shopGiftName, shopGiftRepeat) && Stat(me, StatsType.Credits) >= shopGift.Gold;
            if (MenuUi.Button(ShopGiftYes, "Yes", "button_primary", 18f, ready) && ready)
            {
                shopSending = true;
                host.Send(new ShopRequestPacket { Kind = ShopRules.Gift, Offer = shopGift.Id, Recipient = shopGiftName });
            }
            if (MenuUi.Button(ShopGiftNo, "No", "button_secondary", 18f, !shopSending) && !shopSending) { shopGift = null; return; }
            if (shopSending) PurchaseSendingFrame(box);
            if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) e.Use();
        }

        private void OnShopGift(ShopResultPacket p)
        {
            if (p.Kind == ShopRules.Received)
            {
                if (p.Items == null || p.Items.Length == 0) return;
                if (Account != null) Account.OwnedSkins.Add(p.Items[0]);
                shopReceived.Enqueue(new KeyValuePair<int, string>(p.Items[0], p.Message));
                return;
            }
            bool waited = shopSending;
            shopSending = false;
            shopGift = null;
            if (!p.Success) AudioManager.Play("error");
            if (!waited && !shopOpen) return;
            shopDoneTitle = p.Success ? ShopRules.Success : ShopRules.GiftError;
            shopDoneText = p.Message;
        }

        private void DrawShopReceived(WorldObject me)
        {
            var e = Event.current;
            KeyboardMouseInput.Dragging = true;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            var gift = shopReceived.Peek();
            var box = ShopReceivedRect;
            MenuUi.Fill(new Rect(0f, 0f, MenuUi.W, MenuUi.H), new Color(0f, 0f, 0f, 0.5f));
            MenuUi.Popup(box, ShopRules.GiftReceivedTitle, false);
            var pic = new Rect(box.center.x - 49f, box.y + 54f, 98f, 98f);
            ForgeSliced(pic, "character_characterBack");
            ShopSkinPicture(me, gift.Key, new Rect(pic.x + 16f, pic.y + 16f, 66f, 66f));
            ObjectInfo s;
            string skin = data.Objects.TryGetValue(gift.Key, out s) ? s.Id : "";
            MenuUi.Text(new Rect(box.center.x - 180f, pic.yMax + 6f, 360f, 48f), string.Format(ShopRules.GiftReceivedText, skin, gift.Value), 18f, ShopDesc, TextAnchor.MiddleCenter, true, true);
            bool done = MenuUi.Button(ShopReceivedOk, "Confirm", "button_secondary", 18f);
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { done = true; e.Use(); }
            if (done) shopReceived.Dequeue();
            if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel || e.type == EventType.MouseUp) e.Use();
            GUI.matrix = saved;
        }

    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
