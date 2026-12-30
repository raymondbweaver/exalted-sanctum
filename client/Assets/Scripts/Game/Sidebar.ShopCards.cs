using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private int ShopLeft(ShopOffer o) { int b; return o.Limit <= 0 ? -1 : Math.Max(0, o.Limit - (shopBought.TryGetValue(o.Id, out b) ? b : 0)); }

        private void DrawShopCard(WorldObject me, ShopOffer o, Rect r, Event e)
        {
            var c = (Color)new Color32((byte)(o.Color >> 16), (byte)(o.Color >> 8), (byte)o.Color, 255);
            MenuUi.Fill(r, c);
            for (int i = 0; i < 4; i++) MenuUi.Fill(new Rect(r.x + r.width * (0.12f + 0.08f * i), r.y + r.height * (0.18f + 0.08f * i), r.width * (0.76f - 0.16f * i), r.height * (0.64f - 0.16f * i)), new Color(1f, 1f, 1f, 0.05f));
            MenuUi.Fill(new Rect(r.x, r.y, r.width, 29f), new Color(0f, 0f, 0f, 0.28f));
            if (o.Ends.HasValue) MenuUi.Fill(new Rect(r.x, r.y + 29f, r.width, 20f), new Color(0f, 0f, 0f, 0.14f));
            MenuUi.Sliced(r, "shop_content_box_single_border", Color.Lerp(c, Color.white, 0.55f));
            MenuUi.Text(new Rect(r.x + 8f, r.y + 2f, r.width - 16f, 26f), o.Name, 22f, Color.white, TextAnchor.MiddleCenter);
            if (o.Ends.HasValue) MenuUi.Text(new Rect(r.x, r.y + 29f, r.width, 20f), ShopRules.EndsIn(o.Ends.Value - DateTime.UtcNow), 16f, ShopOrange, TextAnchor.MiddleCenter);
            if (o.Kind == ShopKind.Box)
            {
                var mark = new Rect(r.xMax - 33f, r.y + 2f, 29f, 27f);
                MenuUi.Sliced(mark, "button_buy");
                ForgeImage(new Rect(mark.center.x - 10f, mark.center.y - 9f, 20f, 17f), "mbox_closed");
            }
            float ty = r.y + 52f;
            int left = ShopLeft(o);
            if (o.Sale) { ShopTag(new Rect(r.x, ty - 10f, 0f, 20f), "SALE", ShopTagRed); ty += 22f; }
            if (left >= 0) { ShopTag(new Rect(r.x, ty - 10f, 0f, 20f), left + " LEFT!", ShopTagPurple); ty += 22f; }
            if (o.New) ShopTag(new Rect(r.x, ty - 10f, 0f, 20f), "NEW", ShopTagBlue);
            var pics = o.Kind == ShopKind.Package ? o.Items.Select(i => ShopType(i.Name)).Where(t => t > 0).Take(5).ToList() : new List<int> { ShopType(o.Picture) };
            float px = r.center.x - (pics.Count * 52f - 12f) / 2f;
            foreach (int t in pics) { Icon(MenuUi.Px(new Rect(px - 4f, r.y + 100f - 24f, 48f, 48f)), t); px += 52f; }
            bool pity = o.Kind == ShopKind.Box && o.Guarantee > 0;
            float counterY = r.yMax - 7f - 38f - (pity ? 23f : 0f);
            if (o.Was > 0) ShopOldPrice(new Rect(r.center.x - 88f, counterY - 14f - 18f, 176f, 22f), o);
            int qty = ShopQty(o.Id);
            var counter = new Rect(r.center.x - 88f, counterY, 176f, 38f);
            int was = qty;
            qty = ShopCounter(counter, qty);
            if (qty != was) shopQty[o.Id] = qty;
            bool soldOut = left == 0;
            var price = new Rect(counter.x + 70f, counter.center.y - 16f, 98f, 32f);
            if (soldOut)
            {
                MenuUi.Sliced(price, "button_buy", new Color(0.78f, 0.78f, 0.78f, 0.5f));
                MenuUi.Text(new Rect(price.x, price.y - 1f, price.width, price.height), "Sold out", 16f, Color.white, TextAnchor.MiddleCenter);
            }
            else if (ShopPriceButton(price, o.Gold * qty, o.Fame * qty, true, shopAway)) ShopAsk(o, qty);
            if (pity)
            {
                int since; shopSince.TryGetValue(o.Id, out since);
                int n = Mathf.Max(1, o.Guarantee - since);
                string text = n <= 1 ? "<color=#FFB772>Legendary Loot</color> guaranteed in <color=#FFB772>next</color> box"
                    : "<color=#FFB772>Legendary Loot</color> guaranteed in <color=#FFB772>" + n + "</color> boxes";
                float tw = MenuUi.TextWidth(ShopPityPlain(o), 14.45f) + 16f;
                var pill = new Rect(r.center.x - tw / 2f, r.yMax - 7f - 18f, tw, 18f);
                MenuUi.Fill(pill, new Color(0f, 0f, 0f, 0.35f));
                MenuUi.Text(pill, text, 14.45f, Color.white, TextAnchor.MiddleCenter, false, true);
            }
            if (!shopAway && MenuUi.Over(r) && !MenuUi.Over(counter)) shopHover = o;
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(MenuUi.Mouse) && !counter.Contains(MenuUi.Mouse))
            {
                shopDetails = o; shopDetailScroll = 0f; e.Use(); AudioManager.Click();
            }
        }

        private string ShopPityPlain(ShopOffer o)
        {
            int since; shopSince.TryGetValue(o.Id, out since);
            int n = Mathf.Max(1, o.Guarantee - since);
            return n <= 1 ? ShopRules.PityNext : string.Format(ShopRules.Pity, n);
        }

        private int ShopQty(string id) { int q; return shopQty.TryGetValue(id, out q) ? q : 1; }

        private static int ShopCounter(Rect counter, int qty)
        {
            MenuUi.Fill(counter, new Color32(0x16, 0x16, 0x16, 230));
            var up = new Rect(counter.x + 40f - 9f, counter.center.y - 14f - 6f, 18f, 11f);
            var down = new Rect(counter.x + 40f - 9f, counter.center.y + 14f - 5f, 18f, 11f);
            ShopArrow(up, true, qty < ShopRules.MaxQuantity);
            ShopArrow(down, false, qty > 1);
            MenuUi.Text(new Rect(counter.x + 40f - 20f, counter.center.y - 2f - 9f, 40f, 18f), qty + "x", 22f, Color.white, TextAnchor.MiddleCenter);
            if (MenuUi.Clicked(up) && qty < ShopRules.MaxQuantity) qty++;
            if (MenuUi.Clicked(down) && qty > 1) qty--;
            return qty;
        }

        private static void ShopArrow(Rect r, bool up, bool on)
        {
            var col = on ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            const int steps = 4;
            for (int i = 0; i < steps; i++)
            {
                float w = 12f * (i + 1) / steps, y = up ? r.y + 2f + i * 1.5f : r.yMax - 3.5f - i * 1.5f;
                MenuUi.Fill(new Rect(r.center.x - w / 2f, y, w, 1.6f), col);
            }
        }

        private static void ShopOldPrice(Rect r, ShopOffer o)
        {
            MenuUi.Sliced(r, "shop_reducedPrice_back", ShopTagRed);
            string off = ShopRules.PercentOff(o.Was, o.Gold + o.Fame) + "% OFF", was = o.Was.ToString();
            MenuUi.Text(new Rect(r.x + 8f, r.y, 80f, r.height), off, 18f, new Color32(0xFF, 0xC8, 0x8A, 255));
            float ww = MenuUi.TextWidth(was, 18f);
            var at = new Rect(r.xMax - 8f - 22f - 4f - ww, r.y, ww + 2f, r.height);
            MenuUi.Text(at, was, 18f, Color.white);
            MenuUi.Fill(new Rect(at.x - 2f, r.center.y - 1f, ww + 6f, 2f), Color.white);
            ForgeImage(new Rect(r.xMax - 8f - 22f, r.center.y - 11f, 22f, 22f), o.Fame > 0 ? "fame_icon" : "gold_icon");
        }

        private static void ShopTag(Rect r, string text, Color c)
        {
            float w = MenuUi.TextWidth(text, 16f) + 16f;
            MenuUi.Sliced(new Rect(r.x, r.y, w, r.height), "shop_label", c);
            MenuUi.Text(new Rect(r.x + 4f, r.y - 1f, w - 8f, r.height), text, 16f, Color.white);
        }

        private static bool ShopPriceButton(Rect r, int gold, int fame, bool enabled, bool away = false)
        {
            bool hit = false;
            if (away) MenuUi.Sliced(r, "button_buy", enabled ? Color.white : new Color(0.78f, 0.78f, 0.78f, 0.5f));
            else hit = MenuUi.Button(r, "", "button_buy", 18f, enabled);
            string sum = (gold > 0 ? gold : fame).ToString();
            float w = MenuUi.TextWidth(sum, 18f), x = r.center.x - (w + 22f) / 2f;
            var tint = enabled ? Color.white : new Color(1f, 1f, 1f, 0.5f);
            MenuUi.Text(new Rect(x, r.y - 1f, w + 2f, r.height), sum, 18f, tint);
            ForgeImage(new Rect(x + w + 2f, r.center.y - 10f, 20f, 20f), gold > 0 ? "gold_icon" : "fame_icon", tint);
            return hit;
        }

        private void DrawShopCell(WorldObject me, ShopOffer o, Rect r, Event e)
        {
            bool over = !shopAway && MenuUi.Over(r);
            MenuUi.Fill(r, over ? ShopCellOver : ShopCellBack);
            int type = o.Kind == ShopKind.Skin ? 0 : ShopType(o.Picture);
            if (o.Kind == ShopKind.Skin) ShopSkinPicture(me, o.Skin, new Rect(r.center.x - 28f, r.y + 45f - 28f, 56f, 56f));
            else if (type > 0) Icon(MenuUi.Px(new Rect(r.center.x - 28f, r.y + 45f - 28f, 56f, 56f)), type);
            if (o.IsCard) ForgeImage(new Rect(r.xMax - 22f, r.y + 4f, 18f, 16f), "mbox_closed");
            string sum = (o.Gold > 0 ? o.Gold : o.Fame).ToString();
            float w = MenuUi.TextWidth(sum, 18f), x = r.center.x - (w + 22f) / 2f;
            MenuUi.Text(new Rect(x, r.y + 95f - 11f, w + 2f, 22f), sum, 18f, Color.white);
            ForgeImage(new Rect(x + w + 2f, r.y + 95f - 10f, 20f, 20f), o.Gold > 0 ? "gold_icon" : "fame_icon");
            if (over) { if (o.IsCard) shopHover = o; else if (type > 0) shopHoverItem = type; }
            if (e.type == EventType.MouseDown && e.button == 0 && over)
            {
                e.Use(); AudioManager.Click();
                if (o.IsCard) { shopDetails = o; shopDetailScroll = 0f; } else ShopAsk(o, 1);
            }
        }

        private void DrawShopSkin(WorldObject me, ShopOffer o, Rect r, Event e)
        {
            bool over = !shopAway && MenuUi.Over(r);
            MenuUi.Fill(r, over ? new Color32(0x4A, 0x0E, 0x2A, 255) : new Color32(0x38, 0x08, 0x1E, 255));
            MenuUi.Sliced(r, "shop_content_box_single_border", new Color32(0x6A, 0x1A, 0x3C, 255));
            MenuUi.Text(new Rect(r.x + 4f, r.y + 2f, r.width - 8f, 18f), o.Name, 14f, new Color32(0xC9, 0x3A, 0x6A, 255), TextAnchor.MiddleCenter);
            ShopSkinPicture(me, o.Skin, new Rect(r.center.x - 22f, r.y + 46f - 22f, 44f, 44f));
            ObjectInfo s;
            bool owned = data.Objects.TryGetValue(o.Skin, out s) && GameData.OwnsSkin(Account, s);
            var price = new Rect(r.center.x - 45f, r.yMax - 6f - 22f, 90f, 22f);
            if (owned) MenuUi.Text(price, "Owned", 14f, MenuUi.Grey, TextAnchor.MiddleCenter);
            else if (ShopPriceButton(price, o.Gold, o.Fame, true, shopAway)) ShopAsk(o, 1);
            ShopGiftButton(o, r);
        }

        private void ShopSkinPicture(WorldObject me, int skin, Rect r)
        {
            ObjectInfo s, cls;
            if (!data.Objects.TryGetValue(skin, out s) || !data.Objects.TryGetValue(s.PlayerClass, out cls)) return;
            var pic = CharAnim.PortraitFor(sheets, data, cls, skin, 0, 0);
            if (pic != null) WardPicture(r, pic, 5f);
        }

        private void ShopAsk(ShopOffer o, int qty)
        {
            shopConfirm = o;
            shopConfirmQty = Mathf.Clamp(qty, 1, ShopRules.MaxQuantity);
            shopToGift = true;
            shopSending = false;
        }

        private void ShopTip(ShopOffer o)
        {
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(MenuUi.K, MenuUi.K, 1f));
            var m = MenuUi.Mouse;
            string text = (o.Kind == ShopKind.Box ? ShopRules.BoxTip : ShopRules.PackageTip) + "\n" + ShopRules.DetailsTip;
            var size = Hud.InfoTipSize(o.Name, text, 260f);
            float x = Mathf.Min(m.x + 14f, MenuUi.W - size.x - 8f), y = Mathf.Min(m.y + 14f, MenuUi.H - size.y - 8f);
            Hud.InfoTip(new Vector2(x, y), o.Name, text, 260f);
            GUI.matrix = saved;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
