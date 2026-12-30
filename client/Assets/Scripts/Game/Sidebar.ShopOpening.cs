using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private float ShopOpeningTime { get { return Time.unscaledTime - shopOpeningAt; } }
        private bool ShopOpeningDone { get { return ShopOpeningTime >= ShopFlyEnd; } }

        private static Rect ShopOpeningCounter { get { return new Rect(MenuUi.W / 2f - 120f, 520f - 20f, 180f, 40f); } }
        private static Rect ShopOpeningClose { get { return new Rect(MenuUi.W / 2f + 80f, 520f - 16f, 100f, 32f); } }

        private void DrawShopOpening(WorldObject me, Event e)
        {
            var o = shopOpening;
            float W = MenuUi.W, t = ShopOpeningTime;
            MenuUi.Fill(new Rect(0f, 0f, W, MenuUi.H), new Color32(0x0C, 0x0C, 0x0E, 255));
            ForgeSliced(new Rect(24f - 16f, 10f, 32f, MenuUi.H - 20f), "fullscreen_deco");
            ForgeSliced(new Rect(W - 24f - 16f, 10f, 32f, MenuUi.H - 20f), "fullscreen_deco", null, true);
            float titleSize = 40f;
            while (titleSize > 18f && MenuUi.TextWidth(o.Name, titleSize) > 640f) titleSize -= 1f;
            MenuUi.Text(new Rect(0f, 50f, W, 40f), o.Name, titleSize, Color.white, TextAnchor.MiddleCenter);
            if (!ShopOpeningDone) MenuUi.Text(new Rect(0f, 82f, W, 32f), shopOpeningQty + "x", 32f, new Color32(0xFF, 0xC0, 0x00, 255), TextAnchor.MiddleCenter);
            var won = shopWon.GroupBy(x => x).Select(g => new KeyValuePair<int, int>(g.Key, g.Count())).ToList();
            var centre = new Vector2(W / 2f, 300f);
            if (t < ShopOpenEnd)
            {
                string frame = t < ShopShakeEnd ? "mbox_closed" : t < ShopShakeEnd + 0.15f ? "mbox_open_1" : t < ShopShakeEnd + 0.3f ? "mbox_open_2" : "mbox_open_full";
                float shake = t < ShopShakeEnd ? Mathf.Sin(t * 50f) * 4f * (t / ShopShakeEnd) : 0f;
                ForgeImage(new Rect(centre.x - 96f + shake, centre.y - 82f, 192f, 165f), frame);
                if (t >= ShopShakeEnd)
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * Mathf.PI / 5f + t, len = 60f + (t - ShopShakeEnd) * 400f;
                        var p = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * len;
                        MenuUi.Fill(new Rect(p.x - 2f, p.y - 2f, 4f, 4f), Color.white);
                    }
            }
            else
            {
                float k = Mathf.Clamp01((t - ShopOpenEnd) / (ShopFlyEnd - ShopOpenEnd));
                for (int i = 0; i < won.Count; i++)
                {
                    float fx = centre.x + (i - (won.Count - 1) / 2f) * 92f;
                    var at = Vector2.Lerp(centre, new Vector2(fx, centre.y), k);
                    float size = Mathf.Lerp(24f, 56f, k);
                    Icon(MenuUi.Px(new Rect(at.x - size / 2f, at.y - size / 2f, size, size)), won[i].Key);
                    if (k >= 1f)
                    {
                        MenuUi.Text(new Rect(at.x - 30f, at.y + 30f, 60f, 20f), "x" + won[i].Value, 18f, Color.white, TextAnchor.MiddleCenter);
                        if (MenuUi.Over(new Rect(at.x - 28f, at.y - 28f, 56f, 56f)) && e.type == EventType.Repaint) shopHoverItem = won[i].Key;
                    }
                }
            }
            if (!ShopOpeningDone)
            {
                MenuUi.Text(new Rect(0f, 520f - 12f, W, 24f), ShopRules.Skip, 24f, new Color(1f, 1f, 1f, 0.5f), TextAnchor.MiddleCenter);
                if (e.type == EventType.MouseDown && e.button == 0) { shopOpeningAt = Time.unscaledTime - ShopFlyEnd; e.Use(); }
                return;
            }
            shopOpeningQty = ShopCounter(ShopOpeningCounter, shopOpeningQty);
            if (ShopPriceButton(new Rect(ShopOpeningCounter.x + 70f, ShopOpeningCounter.center.y - 16f, 100f, 32f), o.Gold * shopOpeningQty, o.Fame * shopOpeningQty, true))
            { var again = o; int q = shopOpeningQty; shopOpening = null; ShopAsk(again, q); }
            if (MenuUi.Button(ShopOpeningClose, "Close", "button_red")) shopOpening = null;
            if (shopHoverItem > 0 && e.type == EventType.Repaint) DrawScreenItemTooltip(shopHoverItem);
            if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) e.Use();
        }

        private Rect ShopVoucherBox { get { var v = ShopView; return new Rect(v.center.x - 260f, v.y + 18f, 520f, 300f); } }
        private Rect ShopVoucherField { get { var b = ShopVoucherBox; return new Rect(b.x + 26f, b.y + 230f, 300f, 30f); } }
        private Rect ShopVoucherApply { get { var b = ShopVoucherBox; return new Rect(b.x + 26f + 300f + 12f, b.y + 230f, 140f, 30f); } }

        private void DrawShopVouchers(Event e)
        {
            var b = ShopVoucherBox;
            var edge = new Color32(0x44, 0x44, 0x44, 255);
            foreach (var c in new[] { new Vector2(b.x, b.y), new Vector2(b.xMax - 18f, b.y), new Vector2(b.x, b.yMax - 18f), new Vector2(b.xMax - 18f, b.yMax - 18f) })
            {
                MenuUi.Fill(new Rect(c.x, c.y, 18f, 2f), edge); MenuUi.Fill(new Rect(c.x + (c.x > b.x ? 16f : 0f), c.y, 2f, 18f), edge);
                MenuUi.Fill(new Rect(c.x, c.y + (c.y > b.y ? 16f : 0f), 18f, 2f), edge);
            }
            MenuUi.Text(new Rect(b.x, b.y + 52f - 11f, b.width, 22f), ShopRules.VoucherHeader, 22f, Color.white, TextAnchor.MiddleCenter);
            MenuUi.Text(new Rect(b.x + 26f, b.y + 90f, b.width - 52f, 90f), ShopRules.VoucherText, 18f, Color.white, TextAnchor.UpperLeft, true);
            var field = ShopVoucherField;
            string before = shopVoucher;
            shopVoucher = MenuUi.Field(field, shopVoucher, ShopRules.CodeHint, "shopVoucher", false, 40, 16f);
            if (shopVoucher != before) shopVoucherBad = false;
            if (shopVoucherBad) MenuUi.Fill(field, new Color(0.75f, 0.1f, 0.1f, 0.45f));
            if (shopVoucherBad) MenuUi.Text(new Rect(field.x, field.yMax + 4f, 420f, 18f), ShopRules.NoVoucher, 14f, new Color32(0xE0, 0x50, 0x50, 255));
            if (MenuUi.Button(ShopVoucherApply, ShopRules.ApplyCode, "button_primary", 18f, !shopVoucherSending && shopVoucher.Trim() != ""))
            {
                shopVoucherSending = true;
                host.Send(new ShopRequestPacket { Kind = ShopRules.Voucher, Offer = shopVoucher.Trim() });
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
