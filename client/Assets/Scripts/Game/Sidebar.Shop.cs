using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly Color ShopOrange = new Color32(0xFF, 0x8F, 0x00, 255), ShopCellBack = new Color32(0x26, 0x26, 0x26, 255),
            ShopCellOver = new Color32(0x3A, 0x3A, 0x3A, 255), ShopDesc = new Color32(0xCC, 0xCC, 0xCC, 255),
            ShopTagPurple = new Color32(0x8A, 0x2B, 0xE2, 255), ShopTagRed = new Color32(0xD8, 0x1E, 0x2B, 255), ShopTagBlue = new Color32(0x1E, 0x8F, 0xE8, 255),
            ShopCountYellow = new Color32(0xF2, 0xD3, 0x4B, 255);
        private static readonly string[] ShopOrders = { "Default", "Price: low to high", "Price: high to low", "Name" };
        private static readonly string[] ShopKinds = { "Weapons", "Abilities", "Armors", "Rings" };
        private static readonly string[] ShopGrades = { "Basic", "Greater", "Superior", "Paramount", "Exalted" };

        private bool shopOpen;
        private string shopTab = "Deals";
        private float shopScroll, shopDetailScroll;
        private string shopSearch = "", shopVoucher = "";
        private int shopCurrency;
        private int shopOrder;
        private bool shopOrderOpen;
        private string shopFilter = "";
        private readonly Dictionary<string, int> shopQty = new Dictionary<string, int>(StringComparer.Ordinal);
        private Dictionary<string, int> shopBought = new Dictionary<string, int>(StringComparer.Ordinal);
        private Dictionary<string, int> shopSince = new Dictionary<string, int>(StringComparer.Ordinal);
        private ShopOffer shopDetails;
        private ShopOffer shopConfirm;
        private int shopConfirmQty = 1;
        private bool shopToGift = true, shopSending;
        private string shopDoneTitle, shopDoneText;
        private ShopOffer shopOpening;
        private int shopOpeningQty = 1;
        private int[] shopWon = new int[0];
        private float shopOpeningAt;
        private bool shopVoucherBad, shopVoucherSending;
        private ShopOffer shopHover;
        private int shopHoverItem;
        private bool shopAway;

        public Action OpenGold;

        internal bool ShopOpen { get { return shopOpen; } }
        internal bool ShopTyping { get { return shopOpen || ShopGiftWaiting; } }

        public void OpenShop(string tab = "Deals")
        {
            shopOpen = true;
            shopTab = tab;
            shopScroll = 0f;
            shopDetails = shopConfirm = shopOpening = shopGift = null;
            shopDoneTitle = null;
            shopSending = shopOrderOpen = false;
            host.Send(new ShopRequestPacket { Kind = ShopRules.Open });
        }

        private void CloseShop() { shopOpen = false; shopDetails = shopConfirm = shopOpening = shopGift = null; shopDoneTitle = null; shopSending = false; }

        public void OnShopResult(ShopResultPacket p)
        {
            if (p.Bought != null && (p.Kind == ShopRules.Open || p.Bought.Count > 0)) shopBought = new Dictionary<string, int>(p.Bought, StringComparer.Ordinal);
            if (p.SinceLegendary != null && (p.Kind == ShopRules.Open || p.SinceLegendary.Count > 0)) shopSince = new Dictionary<string, int>(p.SinceLegendary, StringComparer.Ordinal);
            if (p.Kind == ShopRules.Voucher)
            {
                shopVoucherSending = false;
                shopVoucherBad = !p.Success;
                if (!p.Success) AudioManager.Play("error");
                return;
            }
            if (p.Kind == ShopRules.Gift || p.Kind == ShopRules.Received) { OnShopGift(p); return; }
            if (p.Kind != ShopRules.Buy) return;
            var offer = data.Shop.Find(p.Offer);
            bool waited = shopSending;
            shopSending = false;
            if (!p.Success)
            {
                AudioManager.Play("error");
                if (!waited && !shopOpen) return;
                shopConfirm = null;
                shopDoneTitle = ShopRules.Failed;
                shopDoneText = p.Message;
                return;
            }
            int qty = shopConfirmQty;
            shopConfirm = null;
            if (offer != null && offer.Kind == ShopKind.Box) { shopOpening = offer; shopOpeningQty = qty; shopWon = p.Items ?? new int[0]; shopOpeningAt = Time.unscaledTime; return; }
            shopDoneTitle = offer != null && offer.Kind == ShopKind.Skin ? ShopRules.SkinBought : ShopRules.Success;
            shopDoneText = p.Message;
        }

        public void DrawShop(WorldObject me)
        {
            if (me != null && ShopGiftWaiting)
            {
                var over = Event.current;
                if (over.type == EventType.Repaint && shopOpen) DrawShopWindows(me);
                DrawShopReceived(me);
                return;
            }
            DrawShopWindows(me);
        }

        private void DrawShopWindows(WorldObject me)
        {
            if (!shopOpen) return;
            if (me == null) { CloseShop(); return; }
            var e = Event.current;
            KeyboardMouseInput.Dragging = true;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                if (shopOpening != null) shopOpening = null;
                else if (shopDoneTitle != null) shopDoneTitle = null;
                else if (shopConfirm != null) { if (!shopSending) shopConfirm = null; }
                else if (shopGift != null) { if (!shopSending) shopGift = null; }
                else if (shopDetails != null) shopDetails = null;
                else if (shopOrderOpen) shopOrderOpen = false;
                else CloseShop();
                e.Use();
                GUI.matrix = saved;
                return;
            }
            bool popup = shopOpening != null || shopDoneTitle != null || shopConfirm != null || shopGift != null || shopDetails != null;
            EventType held = EventType.Ignore;
            if (popup && (e.isMouse || e.type == EventType.ScrollWheel)) { held = e.type; e.type = EventType.Ignore; }
            shopHover = null;
            shopHoverItem = 0;
            DrawShopWindow(me, e);
            if (held != EventType.Ignore) e.type = held;
            if (shopOpening != null) DrawShopOpening(me, e);
            else
            {
                if (shopDetails != null)
                {
                    var under = (shopConfirm != null || shopDoneTitle != null) && (e.isMouse || e.type == EventType.ScrollWheel) ? e.type : EventType.Ignore;
                    if (under != EventType.Ignore) e.type = EventType.Ignore;
                    DrawShopDetails(e);
                    if (under != EventType.Ignore) e.type = under;
                }
                if (shopConfirm != null) DrawShopConfirm(me, e);
                if (shopGift != null) DrawShopGift(me, e);
                if (shopDoneTitle != null) DrawShopDone();
                if (!popup && e.type == EventType.Repaint)
                {
                    if (shopHoverItem > 0) DrawScreenItemTooltip(shopHoverItem);
                    else if (shopHover != null) ShopTip(shopHover);
                }
            }
            if (shopOpen && (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel || e.type == EventType.MouseUp)) e.Use();
            GUI.matrix = saved;
        }

        private void DrawShopWindow(WorldObject me, Event e)
        {
            float W = MenuUi.W, H = MenuUi.H;
            FullScreenPanel.Menu(new Rect(0, 0, W, H));
            ForgeSliced(new Rect(24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco");
            ForgeSliced(new Rect(W - 24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco", null, true);
            MenuUi.Text(new Rect(40f, 41f - 17f, 300f, 34f), ShopRules.Title, 40f, Color.white);
            if (MenuUi.Button(ShopCloseRect, "X", "button_red")) { CloseShop(); return; }
            float right = W - 122.5f;
            var plus = new Rect(right - 26f, 41f - 13f, 26f, 26f);
            if (MenuUi.Button(plus, "", "button_green")) { if (OpenGold != null) OpenGold(); }
            ForgeImage(new Rect(plus.center.x - 8f, plus.center.y - 8f, 16f, 16f), "button_add_icon");
            string gold = Stat(me, StatsType.Credits).ToString(), fame = Stat(me, StatsType.CurrentFame).ToString();
            float x = plus.x - 12f - 24f;
            ForgeImage(new Rect(x, 41f - 12f, 24f, 24f), "gold_icon");
            float gw = MenuUi.TextWidth(gold, 26f);
            MenuUi.Text(new Rect(x - gw - 2f, 41f - 13f, gw + 2f, 26f), gold, 26f, Color.white);
            x -= gw + 18f + 24f;
            ForgeImage(new Rect(x, 41f - 12f, 24f, 24f), "fame_icon");
            float fw = MenuUi.TextWidth(fame, 26f);
            MenuUi.Text(new Rect(x - fw - 2f, 41f - 13f, fw + 2f, 26f), fame, 26f, Color.white);

            if (MenuUi.Tab(ShopSearchTabRect, shopTab == ShopRules.Search, "")) ShopTabTo(ShopRules.Search);
            ForgeImage(new Rect(ShopSearchTabRect.center.x - 10f, ShopSearchTabRect.center.y - 10f, 20f, 20f), "icon_search", shopTab == ShopRules.Search ? Color.white : MenuUi.Grey);
            for (int i = 0; i < ShopRules.Tabs.Length; i++)
                if (MenuUi.Tab(ShopTabRect(i), shopTab == ShopRules.Tabs[i], ShopRules.Tabs[i])) ShopTabTo(ShopRules.Tabs[i]);

            if (shopTab == "Vouchers") { DrawShopVouchers(e); return; }
            if (shopTab != "Deals") DrawShopFilters(me, e);
            DrawShopContent(me, e);
            if (shopOrderOpen) DrawShopOrderList(e);
        }

        private void ShopTabTo(string tab) { shopTab = tab; shopScroll = 0f; shopFilter = ""; shopOrderOpen = false; shopVoucherBad = false; }

        private static Rect ShopCloseRect { get { return new Rect(MenuUi.W - 57f - 17f, 41f - 17f, 34f, 34f); } }
        private static Rect ShopSearchTabRect { get { return new Rect(17f, 78f, 62f, 32f); } }
        private static Rect ShopTabRect(int i)
        {
            float x0 = 85f, x1 = MenuUi.W - 23.5f, gap = 4f, w = (x1 - x0 - gap * (ShopRules.Tabs.Length - 1)) / ShopRules.Tabs.Length;
            return new Rect(x0 + i * (w + gap), 78f, w, 32f);
        }
        private static Rect ShopView { get { return new Rect(87f, 118f, MenuUi.W - 47f - 87f, 456f); } }

        private void DrawShopFilters(WorldObject me, Event e)
        {
            float x = 20f, y = 118f;
            if (MenuUi.Button(new Rect(x, y, 59f, 24f), "All", shopCurrency == 0 && shopFilter == "" ? "button_secondary" : "button_muted", 16f)) { shopCurrency = 0; shopFilter = ""; shopScroll = 0f; }
            y += 29f;
            for (int c = 1; c <= 2; c++)
            {
                var r = new Rect(x + (c - 1) * 31f, y, 28f, 28f);
                if (MenuUi.Button(r, "", shopCurrency == c ? "button_secondary" : "button_muted")) { shopCurrency = shopCurrency == c ? 0 : c; shopScroll = 0f; }
                ForgeImage(new Rect(r.center.x - 10f, r.center.y - 10f, 20f, 20f), c == 1 ? "gold_icon" : "fame_icon");
            }
            y += 33f;
            if (MenuUi.Button(new Rect(x, y, 59f, 20f), "Order", "button_muted", 14f)) shopOrderOpen = !shopOrderOpen;
            y += 30f;
            var own = ShopOwnFilters(me);
            for (int i = 0; i < own.Count; i++)
            {
                var r = new Rect(x + (i % 2) * 31f, y + (i / 2) * 31f, 28f, 28f);
                if (r.yMax > 574f) break;
                bool on = shopFilter == own[i].Key;
                if (MenuUi.Button(r, own[i].Picture == 0 && own[i].Draw == null ? own[i].Key : "", on ? "button_secondary" : "button_muted", 14f)) { shopFilter = on ? "" : own[i].Key; shopScroll = 0f; }
                if (own[i].Picture > 0) Icon(MenuUi.Px(new Rect(r.x + 2f, r.y + 2f, 24f, 24f)), own[i].Picture);
                if (own[i].Draw != null) own[i].Draw(new Rect(r.x + 3f, r.y + 3f, 22f, 22f));
                if (MenuUi.Over(r) && own[i].Tip != null && e.type == EventType.Repaint)
                    MenuUi.Text(new Rect(r.xMax + 4f, r.y + 4f, 120f, 20f), own[i].Tip, 14f, Color.white);
            }
        }

        private sealed class ShopFilterButton { public string Key, Tip; public int Picture; public Action<Rect> Draw; }

        private List<ShopFilterButton> ShopOwnFilters(WorldObject me)
        {
            var list = new List<ShopFilterButton>();
            if (shopTab == "Skins")
                foreach (var cls in data.Objects.Values.Where(o => o.Class == "Player").OrderBy(o => o.Type))
                {
                    var c = cls;
                    list.Add(new ShopFilterButton { Key = "class:" + c.Type, Tip = c.Id, Draw = r => { var pic = CharAnim.PortraitFor(sheets, data, c, 0, 0, 0); if (pic != null) WardPicture(r, pic, 3f); } });
                }
            else if (shopTab == "Equipment")
                foreach (var kind in ShopKinds)
                {
                    var first = data.Shop.Offers.Where(o => o.Kind == ShopKind.Item && o.InTab("Equipment")).Select(o => ShopInfo(o.Picture)).FirstOrDefault(i => i != null && ShopKindOf(i) == kind);
                    list.Add(new ShopFilterButton { Key = kind, Tip = kind, Picture = first != null ? first.Type : 0 });
                }
            else if (shopTab == "Keys")
                for (int d = 1; d <= 10; d++) list.Add(new ShopFilterButton { Key = d.ToString(), Tip = "Dungeon Difficulty " + d });
            else if (shopTab == "Forge")
                foreach (var g in ShopGrades) list.Add(new ShopFilterButton { Key = g, Tip = g, Picture = ShopType(g + " Sulphur") });
            return list;
        }

        private static string ShopKindOf(ObjectInfo i)
        {
            switch (i.SlotType)
            {
                case 1: case 2: case 3: case 8: case 17: case 24: return "Weapons";
                case 6: case 7: case 14: return "Armors";
                case 9: return "Rings";
                default: return "Abilities";
            }
        }

        private void DrawShopOrderList(Event e)
        {
            var at = new Rect(20f, 118f + 29f + 33f + 22f, 150f, 22f * ShopOrders.Length);
            MenuUi.Fill(at, new Color32(0x22, 0x22, 0x24, 255));
            for (int i = 0; i < ShopOrders.Length; i++)
            {
                var r = new Rect(at.x, at.y + i * 22f, at.width, 22f);
                if (MenuUi.Over(r)) MenuUi.Fill(r, ShopCellOver);
                MenuUi.Text(new Rect(r.x + 6f, r.y, r.width - 6f, r.height), ShopOrders[i], 14f, i == shopOrder ? Color.white : ShopDesc);
                if (MenuUi.Clicked(r)) { shopOrder = i; shopOrderOpen = false; shopScroll = 0f; }
            }
        }

        private sealed class ShopSlot { public ShopOffer Offer; public Rect Local; public int Kind; }

        private List<ShopSlot> ShopLayout(WorldObject me, out float height)
        {
            var view = ShopView;
            var now = DateTime.UtcNow;
            var slots = new List<ShopSlot>();
            float y = 0f;
            bool search = shopTab == ShopRules.Search;
            if (search) y = 34f;
            IEnumerable<ShopOffer> all = data.Shop.Offers.Where(o => !o.Expired(now));
            if (search) all = shopSearch.Trim() == "" ? Enumerable.Empty<ShopOffer>() : all.Where(o => o.Name.IndexOf(shopSearch.Trim(), StringComparison.OrdinalIgnoreCase) >= 0);
            else all = all.Where(o => o.InTab(shopTab));
            if (shopCurrency == 1) all = all.Where(o => o.Gold > 0);
            if (shopCurrency == 2) all = all.Where(o => o.Fame > 0);
            if (shopFilter != "") all = all.Where(o => ShopFiltered(o));
            var list = all.ToList();
            if (shopOrder == 1) list = list.OrderBy(o => o.Gold + o.Fame).ToList();
            else if (shopOrder == 2) list = list.OrderByDescending(o => o.Gold + o.Fame).ToList();
            else if (shopOrder == 3) list = list.OrderBy(o => o.Name, StringComparer.OrdinalIgnoreCase).ToList();
            var cards = search ? new List<ShopOffer>() : list.Where(o => o.IsCard).ToList();
            float cw = (view.width - 5f) / 2f;
            for (int i = 0; i < cards.Count; i++)
                slots.Add(new ShopSlot { Offer = cards[i], Kind = 0, Local = new Rect((i % 2) * (cw + 5f), y + (i / 2) * 202f, cw, 197f) });
            if (cards.Count > 0) y += ((cards.Count + 1) / 2) * 202f;
            var skins = search ? new List<ShopOffer>() : list.Where(o => o.Kind == ShopKind.Skin).ToList();
            float sw = (view.width - 15f) / 4f;
            for (int i = 0; i < skins.Count; i++)
                slots.Add(new ShopSlot { Offer = skins[i], Kind = 2, Local = new Rect((i % 4) * (sw + 5f), y + (i / 4) * 102f, sw, 97f) });
            if (skins.Count > 0) y += ((skins.Count + 3) / 4) * 102f;
            var cells = list.Where(o => search || o.Kind == ShopKind.Item).ToList();
            float pitch = view.width / 8f;
            for (int i = 0; i < cells.Count; i++)
                slots.Add(new ShopSlot { Offer = cells[i], Kind = cells[i].Kind == ShopKind.Skin ? 3 : 1, Local = new Rect((i % 8) * pitch, y + (i / 8) * 124f, pitch - 7f, 115f) });
            if (cells.Count > 0) y += ((cells.Count + 7) / 8) * 124f;
            height = y;
            return slots;
        }

        private bool ShopFiltered(ShopOffer o)
        {
            if (shopFilter.StartsWith("class:"))
            {
                ObjectInfo s;
                return o.Kind == ShopKind.Skin && data.Objects.TryGetValue(o.Skin, out s) && "class:" + s.PlayerClass == shopFilter;
            }
            var info = ShopInfo(o.Picture);
            if (shopTab == "Equipment") return info != null && ShopKindOf(info) == shopFilter;
            if (shopTab == "Keys") { int d; return info != null && int.TryParse(shopFilter, out d) && info.KeyDifficulty >= d && info.KeyDifficulty < d + 1; }
            if (shopTab == "Forge") return o.Name.StartsWith(shopFilter + " ", StringComparison.Ordinal);
            return true;
        }

        private ObjectInfo ShopInfo(string id) { ObjectInfo i; return id != null && data.ObjectsById.TryGetValue(id, out i) ? i : null; }
        private int ShopType(string id) { var i = ShopInfo(id); return i != null ? i.Type : 0; }

        private void DrawShopContent(WorldObject me, Event e)
        {
            var view = ShopView;
            if (shopTab == ShopRules.Search)
            {
                var field = new Rect(view.x + 2f, view.y, view.width - 4f, 28f);
                ForgeImage(new Rect(field.x + 6f, field.center.y - 8f, 16f, 16f), "icon_search");
                shopSearch = MenuUi.Field(new Rect(field.x + 26f, field.y, field.width - 52f, field.height), shopSearch, "Type to search", "shopSearch", false, 40, 16f);
                if (shopSearch != "" && MenuUi.Button(new Rect(field.xMax - 24f, field.y + 4f, 20f, 20f), "x", "button_muted", 14f)) shopSearch = "";
            }
            float height;
            var slots = ShopLayout(me, out height);
            float most = Mathf.Max(0f, height - view.height);
            if (e.type == EventType.ScrollWheel && view.Contains(MenuUi.Mouse)) shopScroll += e.delta.y * 30f;
            shopScroll = Mathf.Clamp(shopScroll, 0f, most);
            int gold = Stat(me, StatsType.Credits), fame = Stat(me, StatsType.CurrentFame);
            bool inView = view.Contains(MenuUi.Mouse);
            foreach (var s in slots)
            {
                var r = new Rect(view.x + s.Local.x, view.y + s.Local.y - shopScroll, s.Local.width, s.Local.height);
                if (r.yMax <= view.y || r.y >= view.yMax) continue;
                bool cut = r.y < view.y - 0.5f || r.yMax > view.yMax + 0.5f, clip = cut && e.type == EventType.Repaint;
                EventType held = EventType.Ignore;
                if (cut)
                {
                    shopAway = !inView;
                    if (shopAway && e.isMouse) { held = e.type; e.type = EventType.Ignore; }
                    if (clip) BeginViewport(view);
                }
                if (s.Kind == 0) DrawShopCard(me, s.Offer, r, e);
                else if (s.Kind == 2) DrawShopSkin(me, s.Offer, r, e);
                else DrawShopCell(me, s.Offer, r, e);
                if (cut)
                {
                    if (clip) GUI.EndClip();
                    if (held != EventType.Ignore) e.type = held;
                    shopAway = false;
                }
            }
            if (slots.Count == 0)
                MenuUi.Text(new Rect(view.x, view.y + 60f, view.width, 30f), shopTab == ShopRules.Search && shopSearch.Trim() == "" ? "" : "Nothing found", 18f, MenuUi.Grey, TextAnchor.MiddleCenter);
            if (most > 0f)
            {
                var track = new Rect(MenuUi.W - 41f, view.y, 12f, view.height);
                MenuUi.Fill(track, new Color32(0x14, 0x14, 0x14, 255));
                float hh = Mathf.Max(30f, track.height * view.height / height);
                shopScroll = ScrollDrag.Update("shop", track, ScrollDrag.Handle(track, hh, shopScroll, most, true), shopScroll, most, view.height, true, MenuUi.Mouse);
                var handle = ScrollDrag.Handle(track, hh, shopScroll, most, true);
                MenuUi.Fill(new Rect(handle.x + 2f, handle.y, handle.width - 4f, hh), new Color32(0x5A, 0x5A, 0x5A, 255));
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
