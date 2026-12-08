using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly Rect MarketWindow = new Rect(-604f, 38f, 600f, Height - 40f);
        private static readonly Rect MarketList = new Rect(MarketWindow.x + 51f, MarketWindow.y + 80f, MarketWindow.width - 59f, MarketWindow.height - 134f);
        private static readonly Rect MarketCreateArea = new Rect(MarketWindow.x + 8f, MarketWindow.y + 80f, MarketWindow.width - 16f, MarketWindow.height - 134f);
        private static readonly Rect MarketTitle = new Rect(MarketWindow.x + (MarketWindow.width - 240f) / 2f, MarketWindow.y + 7f, 240f, 36f);
        private static readonly Rect MarketInfoButton = new Rect(MarketTitle.xMax + 6f, MarketTitle.center.y - 2.6f - 15.4f, 30.8f, 30.8f);
        private static readonly Rect MarketClose = new Rect(MarketWindow.xMax - 14f - 27.33f, MarketWindow.y + 10f, 27.33f, 30f);
        private static readonly Rect MarketTabBar = new Rect(MarketWindow.x + 8f, MarketWindow.y + 48f, 316f, 28f);
        private static readonly Rect MarketSortBar = new Rect(MarketWindow.xMax - 8f - 244f, MarketWindow.y + 48f, 244f, 28f);
        private const float MarketSlot = 40f, MarketCell = 43f, MarketSearchRow = 38f, PickSlot = 44f, PickCell = 47f;
        private static readonly string[] MarketTabs = { "All Offers", "My Offers", "Search" };
        private static readonly string[] MarketFilters = { "all", "mine", "searched" };
        private static readonly string[] MarketSorts = { "Newest", "Oldest", "A-Z" };
        private const string MarketInfo = "Trade items with other players. An offer puts up to 8 items from your backpack in the marketplace and names up to 8 items wanted; whoever gives those items takes yours. Collect what you get, or close an offer to take your items back.";
        private const string MarketWhere = "Stand on the red rug in the Cloth Bazaar to trade. A Cloth Bazaar Portal in the Nexus leads there.";
        private static readonly Color MarketGrey = new Color32(0xB4, 0xB4, 0xB4, 255), MarketGreen = new Color32(0x80, 0xFF, 0x00, 255),
            MarketOrange = new Color32(0xFC, 0x86, 0x42, 255), MarketHeld = new Color(0.55f, 1f, 0.45f);

        private bool marketOpen, marketCreating;
        private int marketTab, marketSort, marketPage, marketPageCount = 1;
        private readonly bool[] marketFilter = new bool[9] { true, false, false, false, false, false, false, false, false };
        private string marketSearch = "", marketSearchSent;
        private bool marketSearchWanted;
        private float marketSearchAt;
        private List<MarketOffer> marketOffers = new List<MarketOffer>();
        private string marketStatus = "";
        private int marketSerial;
        private float marketFetchedAt = -100f;
        private bool marketCanned;
        private int marketPending = -1;
        private string marketTip;
        private string marketDone = "";
        private float marketDoneAt = -100f;
        private string marketRefused;
        private readonly List<int> marketGive = new List<int>();
        private readonly List<int> marketWant = new List<int>();
        private string marketFind = "", marketFoundFor;
        private int marketFindScroll;
        private List<ObjectInfo> marketItems;
        private readonly List<ObjectInfo> marketFound = new List<ObjectInfo>();
        private readonly List<KeyValuePair<int, Rect>> marketRowButtons = new List<KeyValuePair<int, Rect>>();
        private readonly Dictionary<int, Rect> marketPickRects = new Dictionary<int, Rect>();
        private readonly List<KeyValuePair<int, Rect>> marketFoundRects = new List<KeyValuePair<int, Rect>>();
        private Rect marketPostRect;

        public bool MarketOpen { get { return marketOpen; } }
        private bool MarketTyping { get { return marketOpen && (marketCreating || marketTab == 2); } }

        public void OpenMarket()
        {
            if (marketOpen) return;
            marketOpen = true; marketCreating = false; marketPage = 0; marketFetchedAt = -100f;
            attrWindow = exaltWindow = petOverview = false;
        }

        public void ToggleMarket() { if (marketOpen) marketOpen = false; else OpenMarket(); }

        private bool CloseMarketStep()
        {
            if (!marketOpen) return false;
            if (marketCreating && marketFind.Length > 0) marketFind = "";
            else if (marketCreating) marketCreating = false;
            else if (marketTab == 2 && marketSearch.Length > 0) { marketSearch = ""; marketSearchAt = Time.unscaledTime; }
            else marketOpen = false;
            return true;
        }

        public void OnMarketResult(MarketTradeResultPacket p)
        {
            if (p.Success)
            {
                Notices.Add(p.Message, Notices.Kind.Good);
                marketDone = p.Message; marketDoneAt = Time.unscaledTime;
                AudioManager.Play("inventory_move_item");
                if (marketPending == 1) { marketCreating = false; marketGive.Clear(); marketWant.Clear(); marketTab = 1; marketPage = 0; }
            }
            else
            {
                string said = string.IsNullOrEmpty(p.Message) ? "The marketplace refused." : p.Message;
                if (marketOpen) marketRefused = said;
                else ShowDialog("Marketplace", said);
            }
            marketPending = -1;
            if (marketOpen) FetchMarket();
        }

        private void MarketSend(ClientPacket p, int pending)
        {
            marketPending = pending;
            host.Send(p);
        }

        private static string ShownName(ObjectInfo o) { return !string.IsNullOrEmpty(o.DisplayId) ? o.DisplayId : o.Id; }

        private List<ObjectInfo> MarketItems()
        {
            if (marketItems != null) return marketItems;
            marketItems = data.Objects.Values.Where(o => o.IsItem && !o.AdminOnly && !o.Soulbound && !Market.Refused(o.Type) && o.Texture.IsValid)
                .OrderBy(o => ShownName(o), StringComparer.OrdinalIgnoreCase).ToList();
            return marketItems;
        }

        private void FetchMarket()
        {
            marketFetchedAt = Time.unscaledTime;
            if (marketCanned) return;
            int serial = ++marketSerial;
            string filter = MarketFilters[marketTab];
            List<int> types = null;
            if (marketTab == 2)
            {
                marketSearchSent = marketSearch.Trim();
                string find = marketSearchSent;
                types = find.Length == 0 ? new List<int>() : MarketItems().Where(o => ShownName(o).IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0).Select(o => o.Type).Take(400).ToList();
                if (types.Count == 0) { marketOffers = new List<MarketOffer>(); marketStatus = ""; return; }
            }
            if (CallApi == null) { marketStatus = "The offers cannot be loaded here."; return; }
            marketStatus = "Loading...";
            bool wanted = marketSearchWanted;
            CallApi((api, guid, pw) => api.ListMarket(guid, pw, filter, types != null && !wanted ? types : null, types != null && wanted ? types : null), (result, error) =>
            {
                if (serial != marketSerial) return;
                if (error != null) { marketStatus = "Could not load the offers: " + error; return; }
                marketOffers = (List<MarketOffer>)result ?? new List<MarketOffer>();
                marketStatus = "";
            });
        }

        private bool MarketShows(MarketOffer o)
        {
            if (marketFilter[0]) return true;
            foreach (int t in o.OfferItems)
            {
                ObjectInfo info;
                if (!data.Objects.TryGetValue(t, out info)) continue;
                int kind = VaultKind(info);
                for (int k = 1; k <= 5; k++) if (marketFilter[k] && kind == k - 1) return true;
                if ((marketFilter[6] && kind == 5) || (marketFilter[7] && IsPetItem(info)) || (marketFilter[8] && info.IsShiny)) return true;
            }
            return false;
        }

        private void ClickMarketFilter(int k)
        {
            if (k == 0) { for (int i = 1; i < marketFilter.Length; i++) marketFilter[i] = false; marketFilter[0] = true; }
            else
            {
                marketFilter[k] = !marketFilter[k];
                bool any = false;
                for (int i = 1; i < marketFilter.Length; i++) any |= marketFilter[i];
                marketFilter[0] = !any;
            }
            marketPage = 0;
        }

        private string FirstName(MarketOffer o) { return o.OfferItems.Length == 0 ? "" : ItemName(o.OfferItems[0]); }

        private List<MarketOffer> MarketShown()
        {
            int filters = 0;
            for (int i = 0; i < marketFilter.Length; i++) if (marketFilter[i]) filters |= 1 << i;
            if (shownCache != null && ReferenceEquals(shownFrom, marketOffers) && shownSort == marketSort && shownFilters == filters) return shownCache;
            var shown = marketOffers.Where(MarketShows).ToList();
            if (marketSort == 1) shown.Sort((a, b) => a.Id.CompareTo(b.Id));
            else if (marketSort == 2) shown.Sort((a, b) => { int c = string.Compare(FirstName(a), FirstName(b), StringComparison.OrdinalIgnoreCase); return c != 0 ? c : b.Id.CompareTo(a.Id); });
            else shown.Sort((a, b) => b.Id.CompareTo(a.Id));
            shownFrom = marketOffers; shownSort = marketSort; shownFilters = filters; shownPages = null;
            return shownCache = shown;
        }
        private List<MarketOffer> shownCache, shownFrom;
        private int shownSort, shownFilters;
        private List<int> shownPages;
        private float shownRoom;

        private static int MarketLines(MarketOffer o) { return Mathf.Max(1, (Mathf.Min(o.OfferItems.Length, Market.MaxItems) + 3) / 4, (Mathf.Min(o.RequestItems.Length, Market.MaxItems) + 3) / 4); }
        private static float MarketRowHeight(MarketOffer o) { return 10f + MarketLines(o) * MarketCell; }

        private static List<int> MarketPages(List<MarketOffer> shown, float room)
        {
            var starts = new List<int> { 0 };
            float used = 0f;
            for (int i = 0; i < shown.Count; i++)
            {
                float h = MarketRowHeight(shown[i]) + 4f;
                if (used > 0f && used + h > room) { starts.Add(i); used = 0f; }
                used += h;
            }
            return starts;
        }

        private static int CarriedSlots(WorldObject me) { return 12 + BackpackSize(me); }

        private bool MarketSoulbound(WorldObject me, int slot)
        {
            ObjectInfo info;
            if (data.Objects.TryGetValue(SlotItem(me, slot), out info) && info.Soulbound) return true;
            return me.ItemData != null && slot < me.ItemData.Length && me.ItemData[slot] != null && me.ItemData[slot].Soulbound;
        }

        private List<int> MarketPayment(WorldObject me, int[] wanted, bool[] held)
        {
            var used = new List<int>();
            bool all = true;
            int slots = CarriedSlots(me);
            for (int i = 0; i < wanted.Length; i++)
            {
                int found = -1;
                for (int s = Market.FirstBackpackSlot; s < slots && found < 0; s++)
                    if (!used.Contains(s) && SlotItem(me, s) == wanted[i] && !MarketSoulbound(me, s)) found = s;
                if (found >= 0) used.Add(found); else all = false;
                if (held != null && i < held.Length) held[i] = found >= 0;
            }
            return all ? used : null;
        }

        private static int MarketFree(WorldObject me)
        {
            int free = 0;
            for (int s = Market.FirstBackpackSlot; s < CarriedSlots(me); s++) if (Empty(SlotItem(me, s))) free++;
            return free;
        }

        private string MarketNames(int[] items)
        {
            if (items.Length == 1) return ItemName(items[0]);
            if (items.Length == 2 && items[0] == items[1]) return "2 " + ItemName(items[0]);
            return items.Length + " items";
        }

        private string MarketCounted(int[] items)
        {
            return string.Join(", ", items.GroupBy(t => t).Select(g => (g.Count() > 1 ? g.Count() + " " : "") + ItemName(g.Key)).ToArray());
        }

        private static string MarketWrap(string text, float size, float width = 290f)
        {
            var lines = new List<string>();
            foreach (var part in text.Split('\n'))
            {
                string line = "";
                foreach (var word in part.Split(' '))
                {
                    string next = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && HudArt.Width(next, size) > width) { lines.Add(line); line = word; }
                    else line = next;
                }
                lines.Add(line);
            }
            return string.Join("\n", lines.ToArray());
        }

        private void MarketDialog(string text) { ShowDialog("Marketplace", MarketWrap(text, 16f, 270f)); }

        private string MarketWhy(WorldObject me, MarketOffer o, out string label, out string sprite)
        {
            if (o.Mine && o.Status == MarketOffer.Open) { label = "Close"; sprite = "button_red"; return AtMarketplace ? null : MarketWhere; }
            if (o.Mine)
            {
                label = "Collect"; sprite = "button_buy";
                int need = o.Status == MarketOffer.Closed ? o.OfferItems.Length : o.RequestItems.Length;
                if (!AtMarketplace) return MarketWhere;
                return MarketFree(me) < need ? "Not enough room in your inventory: " + need + " free slots needed." : null;
            }
            label = "Trade"; sprite = "button_primary";
            if (!AtMarketplace) return MarketWhere;
            var pay = MarketPayment(me, o.RequestItems, null);
            if (pay == null) return "You need " + MarketCounted(o.RequestItems) + " in your inventory.";
            int free = MarketFree(me) + pay.Count;
            return free < o.OfferItems.Length ? "Not enough room in your inventory: " + o.OfferItems.Length + " free slots needed." : null;
        }

        private void MarketRowClicked(MarketOffer o)
        {
            if (o.Mine && o.Status == MarketOffer.Open)
                Confirm(MarketWrap("Close this offer? Its items wait here for you to collect.", 18f), "Close Offer", () => MarketSend(new MarketTradePacket { TradeId = o.Id }, 2));
            else if (o.Mine) MarketSend(new MarketTradePacket { TradeId = o.Id }, 3);
            else
            {
                string seller = string.IsNullOrEmpty(o.Seller) ? "" : "Trade with " + o.Seller + ": ";
                Confirm(MarketWrap(seller + "give " + MarketNames(o.RequestItems) + " for " + MarketNames(o.OfferItems) + "?", 18f), "Trade", () => MarketSend(new MarketTradePacket { TradeId = o.Id }, 0));
            }
        }

        private static bool MarketButton(Rect r, string label, string sprite, bool usable, Vector2 mouse, Event e)
        {
            if (usable) return ExaltButton(r, label, sprite, mouse, e);
            ExaltSliced(r, "button_secondary", new Color(1f, 1f, 1f, 0.55f));
            HudArt.Text(new Rect(r.x, r.y - 1f, r.width, r.height), label, 18f, new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
            if (Clicked(r, mouse, e)) { e.Use(); return true; }
            return false;
        }

        private static void MarketTabStrip(Rect bar, string[] labels, int chosen, Vector2 mouse)
        {
            HudArt.Sliced(bar, "options_field_02", new Color32(0xBF, 0xBF, 0xBF, 255));
            for (int i = 0; i < labels.Length; i++)
            {
                var t = MarketTabRect(bar, labels.Length, i);
                HudArt.Sliced(t, i == 0 ? "options_field_02_left" : i == labels.Length - 1 ? "options_field_02_right" : "options_field_02_center", new Color32(0x66, 0x66, 0x66, 255));
                var inner = new Rect(t.x + 1.5f, t.y + 2f, t.width - 3f, t.height - 4f);
                if (i == chosen) HudArt.Sliced(inner, "options_field_02");
                else if (t.Contains(mouse)) HudArt.Sliced(inner, "options_field_02", new Color(1f, 1f, 1f, 0.4f));
                HudArt.Text(t, labels[i], 16f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
            }
        }

        private static Rect MarketTabRect(Rect bar, int count, int i) { float tw = (bar.width - 4f) / count; return new Rect(bar.x + 2f + i * tw, bar.y + 2f, tw, 24f); }

        private void DrawMarketWindow(WorldObject me, Vector2 mouse, Event e)
        {
            var w = MarketWindow;
            marketTip = null;
            if (marketRefused != null) { MarketDialog(marketRefused); marketRefused = null; }
            if (!marketCreating && Time.unscaledTime - marketFetchedAt > 20f) FetchMarket();
            if (!marketCreating && marketTab == 2 && marketSearch.Trim() != (marketSearchSent ?? "") && Time.unscaledTime - marketSearchAt > 0.5f) FetchMarket();
            if (w.Contains(mouse)) KeyboardMouseInput.Dragging = true;

            Fill(new Rect(w.x + 4f, w.y + 4f, w.width - 8f, w.height - 8f), new Color32(0x33, 0x33, 0x33, 255));
            HudArt.Sliced(w, "side_back");
            HudArt.Text(MarketTitle, "Marketplace", 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            HudArt.Draw(MarketInfoButton, "icon_info");
            HudArt.Sliced(MarketClose, "button_red", MarketClose.Contains(mouse) ? new Color(0.85f, 0.85f, 0.85f) : Color.white);
            HudArt.Text(MarketClose, "X", 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            if (Clicked(MarketClose, mouse, e)) { marketOpen = false; AudioManager.Play("button_click"); e.Use(); return; }

            MarketTabStrip(MarketTabBar, MarketTabs, marketCreating ? -1 : marketTab, mouse);
            MarketTabStrip(MarketSortBar, MarketSorts, marketSort, mouse);
            for (int i = 0; i < MarketTabs.Length; i++)
                if (Clicked(MarketTabRect(MarketTabBar, MarketTabs.Length, i), mouse, e))
                {
                    marketTab = i; marketCreating = false; marketPage = 0; marketOffers = new List<MarketOffer>(); FetchMarket();
                    e.Use();
                }
            for (int i = 0; i < MarketSorts.Length; i++)
                if (Clicked(MarketTabRect(MarketSortBar, MarketSorts.Length, i), mouse, e)) { marketSort = i; marketPage = 0; e.Use(); }

            if (marketCreating) DrawMarketCreate(me, mouse, e);
            else { DrawMarketFilters(mouse, e); DrawMarketList(me, mouse, e); }
            DrawMarketBottom(me, mouse, e);

            if (MarketInfoButton.Contains(mouse)) DrawVaultTip(MarketInfo, mouse, 300f);
            else if (marketTip != null && !ModalOpen) DrawVaultTip(marketTip, mouse, 280f);
            if (w.Contains(mouse) && (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel)) e.Use();
        }

        private void DrawMarketFilters(Vector2 mouse, Event e)
        {
            var w = MarketWindow;
            HudArt.Sliced(new Rect(w.x + 8f, w.y + 80f, 38f, 288.73f), "side_sidebar", new Color32(0x24, 0x22, 0x22, 255));
            for (int k = 0; k < VaultFilterIcons.Length; k++)
            {
                var r = k == 0 ? new Rect(w.x + 14f, w.y + 84.5f, 26f, 18f) : new Rect(w.x + 13f, w.y + 108f + (k - 1) * 31.7f, 28f, 28f);
                bool on = marketFilter[k];
                HudArt.Sliced(r, "options_field_02", on ? Color.white : r.Contains(mouse) ? new Color(0.75f, 0.75f, 0.75f) : new Color(0.55f, 0.55f, 0.55f));
                Color ink = on ? Color.white : MarketGrey;
                if (k == 0) HudArt.Text(r, "All", 16f, ink, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
                else
                {
                    float size = k == 8 ? 15f : 20f;
                    HudArt.Draw(new Rect(r.center.x - size / 2f, r.center.y - size / 2f, size, size), VaultFilterIcons[k], ink);
                }
                if (Clicked(r, mouse, e)) { ClickMarketFilter(k); e.Use(); }
            }
        }

        private void DrawMarketList(WorldObject me, Vector2 mouse, Event e)
        {
            var list = MarketList;
            HudArt.Sliced(list, "gui_container");
            float top = list.y + 6f;
            if (marketTab == 2) { DrawMarketSearchRow(new Rect(list.x + 8f, top, list.width - 16f, 30f), mouse, e); top += MarketSearchRow; }
            var shown = MarketShown();
            float room = list.yMax - 6f - top;
            if (shownPages == null || shownRoom != room) { shownPages = MarketPages(shown, room); shownRoom = room; }
            var pages = shownPages;
            if (list.Contains(mouse) && e.type == EventType.ScrollWheel) { marketPage += e.delta.y > 0 ? 1 : -1; e.Use(); }
            marketPageCount = pages.Count;
            marketPage = Mathf.Clamp(marketPage, 0, pages.Count - 1);
            marketRowButtons.Clear();
            if (shown.Count == 0)
            {
                string find = marketSearch.Trim();
                string note = marketStatus.Length > 0 ? marketStatus
                    : marketOffers.Count > 0 ? "No offers of this kind"
                    : marketTab == 1 ? "You have no offers. Create Offer puts items up."
                    : marketTab == 0 ? "No offers yet. Create Offer puts items up."
                    : find.Length == 0 ? "Type an item's name to find offers " + (marketSearchWanted ? "asking for it" : "of it")
                    : "No offers " + (marketSearchWanted ? "asking for" : "of") + " \"" + find + "\"";
                HudArt.Text(new Rect(list.x + 12f, top + 14f, list.width - 24f, 50f), note, 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
                return;
            }
            int end = marketPage + 1 < pages.Count ? pages[marketPage + 1] : shown.Count;
            float y = top;
            for (int i = pages[marketPage]; i < end; i++)
            {
                float h = MarketRowHeight(shown[i]);
                DrawMarketRow(me, shown[i], new Rect(list.x + 5f, y, list.width - 10f, h), mouse, e);
                y += h + 4f;
            }
        }

        private void DrawMarketSearchRow(Rect r, Vector2 mouse, Event e)
        {
            var field = new Rect(r.x, r.y, r.width - 176f, r.height);
            HudArt.Sliced(field, "attributes_stats_list");
            bool none = marketSearch.Length == 0;
            HudArt.Draw(new Rect(field.x + 8f, field.center.y - 10f, 20f, 20f), "icon_search");
            HudArt.Text(new Rect(field.x + 34f, field.y, field.width - 64f, field.height), none ? "Search Item" : WithCaret(marketSearch), 16f,
                none ? new Color32(0x9D, 0x9D, 0x9D, 255) : Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            var cancel = new Rect(field.xMax - 25f, field.center.y - 10f, 20f, 20f);
            if (!none)
            {
                HudArt.Draw(cancel, "icon_decline");
                if (Clicked(cancel, mouse, e)) { marketSearch = ""; marketSearchAt = Time.unscaledTime; e.Use(); }
            }
            var sides = new Rect(field.xMax + 8f, r.y + 1f, 168f, 28f);
            MarketTabStrip(sides, new[] { "Offered", "Wanted" }, marketSearchWanted ? 1 : 0, mouse);
            for (int i = 0; i < 2; i++)
                if (Clicked(MarketTabRect(sides, 2, i), mouse, e)) { marketSearchWanted = i == 1; marketSearchSent = null; marketPage = 0; e.Use(); }
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)) { marketSearchAt = -100f; marketSearchSent = null; e.Use(); return; }
            string was = marketSearch;
            TypeInto(e, ref marketSearch, 30, null, false);
            if (marketSearch != was) { marketSearchAt = Time.unscaledTime; marketPage = 0; }
        }

        private void DrawMarketRow(WorldObject me, MarketOffer o, Rect r, Vector2 mouse, Event e)
        {
            HudArt.Sliced(r, "attributes_stats_list");
            float x = r.x + 6f, y = r.y + 5f;
            DrawMarketItems(o.OfferItems, o.OfferData, x, y, mouse, null);
            float ax = x + 4f * MarketCell + 1f;
            MarketArrow(new Rect(ax - 3f, r.y + 5f + (MarketSlot - 30f) / 2f, 30f, 30f));
            var held = new bool[o.RequestItems.Length];
            if (!o.Mine) MarketPayment(me, o.RequestItems, held);
            DrawMarketItems(o.RequestItems, null, ax + 28f, y, mouse, held);
            float cx = ax + 28f + 4f * MarketCell + 2f, cw = r.xMax - 6f - cx;
            string who; Color ink = Color.white;
            if (!o.Mine) who = string.IsNullOrEmpty(o.Seller) ? "A player" : o.Seller;
            else if (o.Status == MarketOffer.Sold) { who = "Traded!"; ink = MarketGreen; }
            else if (o.Status == MarketOffer.Closed) { who = "Closed"; ink = MarketGrey; }
            else { who = "Your offer"; ink = MarketGrey; }
            HudArt.Text(new Rect(cx, r.y + 2f, cw, 20f), who, 16f, ink, TextAnchor.MiddleCenter, HudArt.Look.Plain, 11f);
            string label, sprite;
            string why = MarketWhy(me, o, out label, out sprite);
            var b = new Rect(cx + (cw - 110f) / 2f, r.y + 23f, 110f, 26f);
            marketRowButtons.Add(new KeyValuePair<int, Rect>(o.Id, b));
            if (b.Contains(mouse) && why != null) marketTip = why;
            if (MarketButton(b, label, sprite, why == null, mouse, e))
            {
                if (why != null) MarketDialog(why);
                else MarketRowClicked(o);
            }
        }

        private void DrawMarketItems(int[] items, string[] datas, float x, float y, Vector2 mouse, bool[] held)
        {
            for (int i = 0; i < items.Length && i < Market.MaxItems; i++)
            {
                var slot = new Rect(x + (i % 4) * MarketCell, y + (i / 4) * MarketCell, MarketSlot, MarketSlot);
                HudArt.Sliced(slot, "slot_rarity_1", held != null && i < held.Length && held[i] ? MarketHeld : Color.white);
                var custom = datas != null && i < datas.Length ? ItemDataInfo.Parse(datas[i]) : null;
                DrawSlotItem(slot, items[i], custom, -1, false);
                if (slot.Contains(mouse)) hoverItem = items[i];
            }
        }

        private void DrawMarketBottom(WorldObject me, Vector2 mouse, Event e)
        {
            var w = MarketWindow;
            float y = w.yMax - 46f;
            if (marketCreating)
            {
                if (ExaltButton(new Rect(w.x + 12f, y, 110f, 32f), "Back", "button_secondary", mouse, e)) marketCreating = false;
                string summary = marketGive.Count + " of " + Market.MaxItems + " offered, " + marketWant.Count + " of " + Market.MaxItems + " wanted";
                HudArt.Text(new Rect(w.x + 128f, y, w.width - 300f, 32f), summary, 16f, MarketGrey, TextAnchor.MiddleCenter, HudArt.Look.Plain, 11f);
                string why = MarketPostWhy(me);
                marketPostRect = new Rect(w.xMax - 12f - 150f, y, 150f, 32f);
                if (marketPostRect.Contains(mouse) && why != null) marketTip = why;
                if (MarketButton(marketPostRect, "Post Offer", "button_primary", why == null, mouse, e))
                {
                    if (why != null) MarketDialog(why);
                    else ConfirmPost(me);
                }
                return;
            }
            var prev = new Rect(w.x + 51f, y, 34f, 32f);
            var next = new Rect(w.x + 51f + 140f, y, 34f, 32f);
            if (MarketButton(prev, "<", "button_secondary", marketPage > 0, mouse, e) && marketPage > 0) marketPage--;
            HudArt.Text(new Rect(prev.xMax, y, next.x - prev.xMax, 32f), "Page " + (marketPage + 1) + " of " + marketPageCount, 16f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 11f);
            if (MarketButton(next, ">", "button_secondary", marketPage + 1 < marketPageCount, mouse, e) && marketPage + 1 < marketPageCount) marketPage++;
            var middle = new Rect(next.xMax + 8f, y - 4f, w.xMax - 170f - next.xMax - 8f, 40f);
            if (Time.unscaledTime - marketDoneAt < 5f)
                HudArt.Text(middle, marketDone, 14f, MarketGreen, TextAnchor.MiddleCenter, HudArt.Look.Plain, 10f);
            else if (!AtMarketplace)
                HudArt.Text(middle, "Trade on the Cloth Bazaar's red rug", 14f, MarketOrange, TextAnchor.MiddleCenter, HudArt.Look.Plain, 10f);
            if (ExaltButton(new Rect(w.xMax - 12f - 150f, y, 150f, 32f), "Create Offer", "button_primary", mouse, e))
            {
                marketCreating = true; marketGive.Clear(); marketWant.Clear(); marketFind = ""; marketFindScroll = 0;
            }
        }

        private string MarketPostWhy(WorldObject me)
        {
            if (marketGive.Count == 0) return "Pick the items to offer from your inventory.";
            if (marketWant.Count == 0) return "Find the items you want and click them.";
            return AtMarketplace ? null : MarketWhere;
        }

        private void ConfirmPost(WorldObject me)
        {
            var give = marketGive.OrderBy(s => s).ToArray();
            var want = marketWant.ToArray();
            var items = give.Select(s => SlotItem(me, s)).ToArray();
            Confirm(MarketWrap("Offer " + MarketNames(items) + " for " + MarketNames(want) + "? Your items wait here until someone trades or you close the offer.", 18f), "Post Offer",
                () => MarketSend(new MarketCreatePacket { Slots = give, RequestItems = want }, 1));
        }

        private static void MarketArrow(Rect r)
        {
            var m = GUI.matrix;
            var pivot = m.MultiplyPoint3x4(new Vector3(r.center.x, r.center.y, 0f));
            GUI.matrix = Matrix4x4.TRS(pivot, Quaternion.Euler(0f, 0f, 90f), Vector3.one) * Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one) * m;
            HudArt.Draw(r, "icon_arrow");
            GUI.matrix = m;
        }

        private static void MarketHeader(Rect r, string label)
        {
            HudArt.Sliced(new Rect(r.x, r.y, r.width, 16f), "divider");
            HudArt.Text(new Rect(r.x, r.y - 1f, r.width, 16f), label, 14f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
        }

        private void DrawMarketCreate(WorldObject me, Vector2 mouse, Event e)
        {
            var a = MarketCreateArea;
            HudArt.Sliced(a, "gui_container");
            float lx = a.x + 10f, ty = a.y + 8f;
            int slots = CarriedSlots(me);
            marketGive.RemoveAll(s => s >= slots || Empty(SlotItem(me, s)));
            MarketHeader(new Rect(lx, ty, 4f * PickCell - 3f, 16f), "Your Items");
            marketPickRects.Clear();
            for (int s = Market.FirstBackpackSlot; s < slots; s++)
            {
                int n = s - Market.FirstBackpackSlot;
                var slot = new Rect(lx + (n % 4) * PickCell, ty + 22f + (n / 4) * PickCell + (n >= 8 ? 8f : 0f), PickSlot, PickSlot);
                marketPickRects[s] = slot;
                int item = SlotItem(me, s);
                bool soulbound = !Empty(item) && MarketSoulbound(me, s), potion = Market.Refused(item);
                bool can = !Empty(item) && !soulbound && !potion, on = marketGive.Contains(s);
                HudArt.Sliced(slot, "slot_rarity_1", on ? MarketHeld : Color.white);
                if (Empty(item)) continue;
                DrawSlotItem(slot, item, me.ItemData != null && s < me.ItemData.Length ? me.ItemData[s] : null, -1, false);
                if (!can) Fill(new Rect(slot.x + 2f, slot.y + 2f, slot.width - 4f, slot.height - 4f), new Color(0f, 0f, 0f, 0.55f));
                if (slot.Contains(mouse))
                {
                    hoverItem = item;
                    if (soulbound) { hoverItem = -1; marketTip = "Soulbound items cannot be traded"; }
                    else if (potion) { hoverItem = -1; marketTip = "Health and Magic Potions cannot be traded"; }
                }
                if (Clicked(slot, mouse, e) && can)
                {
                    if (on) marketGive.Remove(s);
                    else if (marketGive.Count < Market.MaxItems) marketGive.Add(s);
                    e.Use();
                }
            }

            float arrowX = lx + 4f * PickCell + 6f;
            MarketArrow(new Rect(arrowX - 2f, ty + 22f + PickCell - 18f, 36f, 36f));

            float rx = arrowX + 40f, rw = a.xMax - 10f - rx;
            MarketHeader(new Rect(rx, ty, 4f * PickCell - 3f, 16f), "You Want");
            for (int i = 0; i < Market.MaxItems; i++)
            {
                var slot = new Rect(rx + (i % 4) * PickCell, ty + 22f + (i / 4) * PickCell, PickSlot, PickSlot);
                HudArt.Sliced(slot, "slot_rarity_1");
                if (i >= marketWant.Count) continue;
                DrawSlotItem(slot, marketWant[i], null, -1, false);
                if (slot.Contains(mouse)) hoverItem = marketWant[i];
                if (Clicked(slot, mouse, e)) { marketWant.RemoveAt(i); e.Use(); break; }
            }
            string[] hint = { "Click an item below", "to ask for it.", "Click it here", "to take it off." };
            for (int i = 0; i < hint.Length; i++)
                HudArt.Text(new Rect(rx + 4f * PickCell + 8f, ty + 26f + i * 21f, rw - 4f * PickCell - 8f, 20f), hint[i], 14f, MarketGrey, TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f);

            float fy = ty + 22f + 2f * PickCell + 10f;
            var field = new Rect(rx, fy, rw, 28f);
            HudArt.Sliced(field, "attributes_stats_list");
            HudArt.Draw(new Rect(field.x + 8f, field.center.y - 10f, 20f, 20f), "icon_search");
            bool none = marketFind.Length == 0;
            HudArt.Text(new Rect(field.x + 34f, field.y, field.width - 40f, field.height), none ? "Search Item" : WithCaret(marketFind), 16f,
                none ? new Color32(0x9D, 0x9D, 0x9D, 255) : Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            string was = marketFind;
            TypeInto(e, ref marketFind, 30, null, false);
            if (marketFind != was) marketFindScroll = 0;
            if (marketFoundFor != marketFind)
            {
                marketFoundFor = marketFind;
                string find = marketFind.Trim();
                marketFound.Clear();
                var hits = MarketItems().Where(o => ShownName(o).IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
                marketFound.AddRange(hits.Where(o => ShownName(o).StartsWith(find, StringComparison.OrdinalIgnoreCase)));
                marketFound.AddRange(hits.Where(o => !ShownName(o).StartsWith(find, StringComparison.OrdinalIgnoreCase)));
            }
            var grid = new Rect(rx, fy + 34f, rw, a.yMax - 8f - (fy + 34f));
            int cols = Mathf.Max(1, (int)((grid.width + 3f) / PickCell)), rows = Mathf.Max(1, (int)((grid.height + 3f) / PickCell));
            int maxScroll = Mathf.Max(0, (marketFound.Count + cols - 1) / cols - rows);
            if (grid.Contains(mouse) && e.type == EventType.ScrollWheel) { marketFindScroll += e.delta.y > 0 ? 1 : -1; e.Use(); }
            marketFindScroll = Mathf.Clamp(marketFindScroll, 0, maxScroll);
            marketFoundRects.Clear();
            if (marketFound.Count == 0)
                HudArt.Text(new Rect(grid.x, grid.y + 10f, grid.width, 30f), "No items called \"" + marketFind.Trim() + "\"", 16f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 11f);
            for (int k = 0; k < rows * cols; k++)
            {
                int n = marketFindScroll * cols + k;
                if (n >= marketFound.Count) break;
                var slot = new Rect(grid.x + (k % cols) * PickCell, grid.y + (k / cols) * PickCell, PickSlot, PickSlot);
                marketFoundRects.Add(new KeyValuePair<int, Rect>(marketFound[n].Type, slot));
                HudArt.Sliced(slot, "slot_rarity_1");
                DrawSlotItem(slot, marketFound[n].Type, null, -1, false);
                if (slot.Contains(mouse)) hoverItem = marketFound[n].Type;
                if (Clicked(slot, mouse, e))
                {
                    if (marketWant.Count < Market.MaxItems) marketWant.Add(marketFound[n].Type);
                    e.Use();
                }
            }
            if (maxScroll > 0)
            {
                float track = grid.height, handle = track * rows / (rows + maxScroll);
                Fill(new Rect(grid.xMax - 4f, grid.y + (track - handle) * marketFindScroll / maxScroll, 4f, handle), new Color32(0x7B, 0x7B, 0x7B, 255));
            }
        }

    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
