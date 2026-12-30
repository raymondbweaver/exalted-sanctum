using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {

        private static Rect ShopDetailsRect(ShopOffer o)
        {
            if (o.Kind == ShopKind.Box) return new Rect(MenuUi.W / 2f - 210.5f, 12f, 421f, 576f);
            return new Rect(MenuUi.W / 2f - 294f, MenuUi.H / 2f - 190f, 588f, 380f);
        }

        private void DrawShopDetails(Event e)
        {
            var o = shopDetails;
            var box = ShopDetailsRect(o);
            MenuUi.Fill(new Rect(0f, 0f, MenuUi.W, MenuUi.H), new Color(0f, 0f, 0f, 0.5f));
            MenuUi.Popup(box, o.Name, false);
            if (MenuUi.Button(new Rect(box.xMax - 22f - 13.7f, box.y + 22f - 15f, 27.33f, 30f), "X", "button_red")) { shopDetails = null; return; }
            int hover = 0;
            if (o.Kind == ShopKind.Package)
            {
                MenuUi.Text(new Rect(box.x + 20f, box.y + 50f, box.width - 40f, 18f), ShopRules.PackageText, 14f, Color.white, TextAnchor.MiddleCenter);
                float rw = (box.width - 60f - 8f) / 2f;
                for (int i = 0; i < o.Items.Count; i++)
                {
                    var row = new Rect(box.x + 30f + (i % 2) * (rw + 8f), box.y + 80f + (i / 2) * 38f, rw, 32f);
                    if (row.yMax > box.yMax - 20f) break;
                    MenuUi.Fill(row, new Color32(0x1F, 0x1F, 0x1F, 255));
                    int t = ShopType(o.Items[i].Name);
                    var pic = new Rect(row.x + 4f, row.y + 2f, 28f, 28f);
                    MenuUi.Fill(pic, new Color32(0x3A, 0x3A, 0x3A, 255));
                    if (t > 0) Icon(MenuUi.Px(pic), t);
                    MenuUi.Text(new Rect(row.x + 38f, row.y, row.width - 42f, row.height), o.Items[i].Count + "x " + ShopItemName(o.Items[i].Name), 14f, Color.white);
                    if (MenuUi.Over(row)) hover = t;
                }
            }
            else
            {
                MenuUi.Text(new Rect(box.x + 20f, box.y + 46f, box.width - 40f, 36f), o.Picks >= 2 ? ShopRules.BoxTwo : ShopRules.BoxOne, 16f, Color.white, TextAnchor.MiddleCenter, true);
                var view = new Rect(box.x + 30f, box.y + 88f, box.width - 60f, box.height - 88f - 26f);
                if (e.type == EventType.ScrollWheel && view.Contains(MenuUi.Mouse)) shopDetailScroll += e.delta.y * 30f;
                float y = 0f;
                var places = new List<KeyValuePair<Rect, ShopReward>>();
                foreach (var tier in ShopRules.Tiers)
                    foreach (var rw in o.Rewards.Where(r => r.Tier == tier)) { places.Add(new KeyValuePair<Rect, ShopReward>(new Rect(0f, y, view.width, 90f), rw)); y += 96f; }
                int pools = Math.Max(1, o.Picks);
                float colW = (view.width - (pools - 1) * 8f) / pools, top = y;
                var heads = new List<Rect>();
                for (int p = 0; p < pools; p++)
                {
                    float py = top;
                    var rows = o.Rewards.Where(r => r.Tier == "" && r.Pool == p).ToList();
                    if (rows.Count == 0) continue;
                    heads.Add(new Rect(p * (colW + 8f), py, colW, 30f));
                    py += 34f;
                    foreach (var rw in rows) { places.Add(new KeyValuePair<Rect, ShopReward>(new Rect(p * (colW + 8f), py, colW, 52f), rw)); py += 58f; }
                    y = Mathf.Max(y, py);
                }
                shopDetailScroll = Mathf.Clamp(shopDetailScroll, 0f, Mathf.Max(0f, y - view.height));
                float detailMax = Mathf.Max(0f, y - view.height);
                if (detailMax > 0f)
                {
                    var track = new Rect(view.xMax + 6f, view.y, 4f, view.height - 17f);
                    float hl = Mathf.Max(10f, track.height * view.height / y);
                    shopDetailScroll = ScrollDrag.Update("shop.box", track, ScrollDrag.Handle(track, hl, shopDetailScroll, detailMax, true), shopDetailScroll, detailMax, view.height, true, MenuUi.Mouse);
                    var grip = ScrollDrag.Handle(track, hl, shopDetailScroll, detailMax, true);
                    MenuUi.Fill(grip, ScrollDrag.Tint("shop.box", grip, true, MenuUi.Mouse));
                }
                bool inView = view.Contains(MenuUi.Mouse);
                foreach (var h in heads)
                {
                    var r = new Rect(view.x + h.x, view.y + h.y - shopDetailScroll, h.width, h.height);
                    if (r.yMax <= view.y || r.y >= view.yMax) continue;
                    bool cut = r.y < view.y - 0.5f || r.yMax > view.yMax + 0.5f, clip = cut && e.type == EventType.Repaint;
                    if (clip) BeginViewport(view);
                    MenuUi.Fill(r, new Color32(0x1E, 0x1E, 0x1E, 255));
                    MenuUi.Text(r, "Box", 22f, Color.white, TextAnchor.MiddleCenter);
                    if (clip) GUI.EndClip();
                }
                foreach (var kv in places)
                {
                    var r = new Rect(view.x + kv.Key.x, view.y + kv.Key.y - shopDetailScroll, kv.Key.width, kv.Key.height);
                    if (r.yMax <= view.y || r.y >= view.yMax) continue;
                    bool cut = r.y < view.y - 0.5f || r.yMax > view.yMax + 0.5f, clip = cut && e.type == EventType.Repaint;
                    if (clip) BeginViewport(view);
                    int t = ShopRewardBox(r, kv.Value);
                    if (clip) GUI.EndClip();
                    if (t > 0 && (!cut || inView)) hover = t;
                }
            }
            if (hover > 0 && e.type == EventType.Repaint) DrawScreenItemTooltip(hover);
            if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) e.Use();
        }

        private string ShopItemName(string id) { var i = ShopInfo(id); return i != null && i.DisplayId != "" ? i.DisplayId : id; }

        private int ShopRewardBox(Rect r, ShopReward rw)
        {
            int hover = 0;
            bool tier = rw.Tier != "";
            MenuUi.Sliced(r, tier ? "shop_rewardBox_" + rw.Tier.ToLowerInvariant() : "shop_rewardBox_item");
            float rate = (float)rw.Rate;
            string drop = "Drop rate: " + rate.ToString("0.##", CultureInfo.InvariantCulture) + "%";
            MenuUi.Text(new Rect(r.x + 8f, r.yMax - 18f, r.width - 16f, 14f), drop, 12f, ShopDesc, TextAnchor.MiddleRight);
            if (tier)
            {
                MenuUi.Text(new Rect(r.x, r.y + 4f, r.width, 24f), rw.Tier + " Loot", 22f, Color.white, TextAnchor.MiddleCenter);
                int n = rw.Items.Count;
                float step = Mathf.Min(44f, (r.width - 20f) / Mathf.Max(1, n)), x = r.center.x - n * step / 2f;
                foreach (var it in rw.Items)
                {
                    int t = ShopType(it.Name);
                    var pic = new Rect(x + step / 2f - 14f, r.y + 32f, 28f, 28f);
                    if (t > 0) Icon(MenuUi.Px(pic), t);
                    MenuUi.Text(new Rect(x, r.y + 60f, step, 16f), it.Count + "x", 16f, Color.white, TextAnchor.MiddleCenter);
                    if (MenuUi.Over(pic)) hover = t;
                    x += step;
                }
            }
            else
            {
                float x = r.center.x - rw.Items.Count * 40f / 2f;
                foreach (var it in rw.Items)
                {
                    int t = ShopType(it.Name);
                    string count = it.Count + "x";
                    float cw = MenuUi.TextWidth(count, 20f);
                    MenuUi.Text(new Rect(x + 20f - cw - 2f, r.y + 6f, cw + 2f, 30f), count, 20f, ShopCountYellow);
                    var pic = new Rect(x + 22f, r.y + 7f, 28f, 28f);
                    if (t > 0) Icon(MenuUi.Px(pic), t);
                    if (MenuUi.Over(pic)) hover = t;
                    x += 56f;
                }
            }
            return hover;
        }

        private static Rect ShopConfirmRect { get { return new Rect(MenuUi.W / 2f - 175f, MenuUi.H / 2f - 153.2f, 350f, 306.35f); } }
        private static Rect ShopConfirmCounter { get { var b = ShopConfirmRect; return new Rect(b.center.x - 90f, b.yMax - 16.5f - 40f, 180f, 40f); } }
        private static Rect ShopConfirmPrice { get { var b = ShopConfirmRect; return new Rect(b.center.x + 26f - 50f, b.yMax - 36.5f - 16f, 100f, 32f); } }
        private static Rect ShopConfirmToggle { get { var b = ShopConfirmRect; return new Rect(b.center.x + 20.8f - 128.2f, b.yMax - 76.4f - 19.9f, 256.33f, 39.77f); } }
        private static Rect ShopConfirmClose { get { var b = ShopConfirmRect; return new Rect(b.xMax - 22f - 13.7f, b.y + 22f - 15f, 27.33f, 30f); } }

        private void DrawShopConfirm(WorldObject me, Event e)
        {
            var o = shopConfirm;
            var box = ShopConfirmRect;
            MenuUi.Fill(new Rect(0f, 0f, MenuUi.W, MenuUi.H), new Color(0f, 0f, 0f, 0.5f));
            MenuUi.Popup(box, ShopRules.ConfirmTitle, false);
            if (!shopSending && MenuUi.Button(ShopConfirmClose, "X", "button_red")) { shopConfirm = null; return; }
            MenuUi.Text(new Rect(box.x + 25f, box.y + 70f - 12f, box.width - 50f, 24f), ShopRules.ConfirmText, 18f, ShopDesc, TextAnchor.MiddleCenter);
            var pic = new Rect(box.center.x - 30f, box.y + 132f - 30f, 60f, 60f);
            MenuUi.Fill(pic, StylePickedEdge);
            MenuUi.Fill(new Rect(pic.x + 2f, pic.y + 2f, 56f, 56f), new Color32(0x3E, 0x3E, 0x3E, 255));
            if (o.Kind == ShopKind.Skin) ShopSkinPicture(me, o.Skin, new Rect(pic.x + 6f, pic.y + 6f, 48f, 48f));
            else { int t = ShopType(o.Picture); if (t > 0) Icon(MenuUi.Px(new Rect(pic.x + 6f, pic.y + 6f, 48f, 48f)), t); }
            MenuUi.Text(new Rect(box.center.x - 150f, box.y + 188f - 9f, 300f, 18f), o.Kind == ShopKind.Item ? ShopItemName(o.Picture) : o.Name, 18f, Color.white, TextAnchor.MiddleCenter);
            if (o.Kind != ShopKind.Skin) shopToGift = MenuUi.Toggle(ShopConfirmToggle, shopToGift, ShopRules.ToGiftChest, 18f);
            if (o.Kind != ShopKind.Skin) shopConfirmQty = ShopCounter(ShopConfirmCounter, shopConfirmQty);
            bool afford = Stat(me, StatsType.Credits) >= o.Gold * shopConfirmQty && Stat(me, StatsType.CurrentFame) >= o.Fame * shopConfirmQty;
            var price = o.Kind == ShopKind.Skin ? new Rect(box.center.x - 50f, ShopConfirmPrice.y, 100f, 32f) : ShopConfirmPrice;
            if (ShopPriceButton(price, o.Gold * shopConfirmQty, o.Fame * shopConfirmQty, !shopSending && afford) && !shopSending)
            {
                shopSending = true;
                host.Send(new ShopRequestPacket { Kind = ShopRules.Buy, Offer = o.Id, Quantity = shopConfirmQty, ToGiftChest = shopToGift });
            }
            if (shopSending) PurchaseSendingFrame(box);
            if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) e.Use();
        }

        private static Rect ShopDoneRect { get { return new Rect(MenuUi.W / 2f - 201f, MenuUi.H / 2f - 110.5f, 402f, 221f); } }
        private static Rect ShopDoneOk { get { var b = ShopDoneRect; return new Rect(b.center.x - 90.5f, b.y + 185f - 14.5f, 181f, 29f); } }

        private void DrawShopDone()
        {
            var box = ShopDoneRect;
            MenuUi.Fill(new Rect(0f, 0f, MenuUi.W, MenuUi.H), new Color(0f, 0f, 0f, 0.5f));
            MenuUi.Popup(box, shopDoneTitle, false);
            MenuUi.Text(new Rect(box.x + 30f, box.y + 103f - 24f, box.width - 60f, 48f), shopDoneText ?? "", 16f, MenuUi.Light, TextAnchor.MiddleCenter, true);
            if (MenuUi.Button(ShopDoneOk, "OK", "button_secondary", 18f)) shopDoneTitle = null;
            var e = Event.current;
            if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) e.Use();
        }

        private const float ShopShakeEnd = 0.8f, ShopOpenEnd = 1.25f, ShopFlyEnd = 1.9f;
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
