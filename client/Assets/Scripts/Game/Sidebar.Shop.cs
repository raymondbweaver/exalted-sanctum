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
        private static readonly Color ShopOrange = new Color32(0xFF, 0x8F, 0x00, 255), ShopCellBack = new Color32(0x26, 0x26, 0x26, 255),
            ShopCellOver = new Color32(0x3A, 0x3A, 0x3A, 255), ShopDesc = new Color32(0xCC, 0xCC, 0xCC, 255), ShopPityGold = new Color32(0xFF, 0xB7, 0x72, 255),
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
// Last modified by raymond at 7:45 AM EST December 27th, 2026
