using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {

        private const float TradeLockSeconds = 2.999f;

        private sealed class TradeState
        {
            public string Partner;
            public TradeItem[] Mine, Theirs;
            public bool[] MyOffer, TheirOffer;
            public float UnlockAt;
            public bool Accepted, TheyAccepted;
        }

        private TradeState trading;

        public void OnTradeStart(TradeStartPacket p)
        {
            invites.RemoveAll(i => i.Kind == InviteKind.Trade);
            dragSlot = -1;
            trading = new TradeState
            {
                Partner = p.YourName, Mine = p.MyItems, Theirs = p.YourItems,
                MyOffer = new bool[p.MyItems.Length], TheirOffer = new bool[p.YourItems.Length], UnlockAt = Time.time + TradeLockSeconds
            };
        }

        public void OnTradeChanged(TradeChangedPacket p)
        {
            if (trading == null) return;
            trading.TheirOffer = p.Offers;
            RestartTradeLock();
        }

        public void OnTradeAccepted(TradeAcceptedPacket p)
        {
            if (trading == null) return;
            trading.TheyAccepted = SameOffers(p.MyOffers, trading.MyOffer) && SameOffers(p.YourOffers, trading.TheirOffer);
        }

        public void OnTradeDone(TradeDonePacket p)
        {
            trading = null;
            string message = p.Message ?? "";
            if (message.Length > 0) Hud.AddToast(message, message.Contains("successful") ? new Color32(0x62, 0xE0, 0x30, 255) : new Color32(0xE8, 0xB8, 0x20, 255));
        }

        private void RestartTradeLock()
        {
            trading.Accepted = trading.TheyAccepted = false;
            trading.UnlockAt = Time.time + TradeLockSeconds;
        }

        private static bool SameOffers(bool[] a, bool[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private static int Count(bool[] offers)
        {
            int n = 0;
            foreach (var o in offers) if (o) n++;
            return n;
        }

        private static int FreeSlots(TradeItem[] items)
        {
            int n = 0;
            for (int i = 4; i < items.Length; i++) if (items[i].Item <= 0 || items[i].Item == 0xffff) n++;
            return n;
        }

        private const float TradeMineTop = 95.46f, TradeTheirsX = -204f, TradeTheirsTop = 50.3f, TradeTheirsBottom = TradeTheirsTop + Height - 114.79f;
        private static readonly Color TradeSlotNumber = new Color32(0x17, 0x17, 0x17, 255);
        private static readonly string[] TradeTabIcons = { "icon_inventory", "icon_backpack", "icon_extra_backpack" };

        private int TradeGrid(float left, float top, TradeItem[] items, bool[] offers, bool clickable, Vector2 mouse, Event e)
        {
            int hovered = -1;
            for (int box = 0; box < 3; box++)
            {
                int first = 4 + box * 8;
                var r = new Rect(left, top + 132f - 50f + box * 125f, 192f, 100f);
                var tab = new Rect(r.x, r.y - 20f, 192f, 20f);
                HudArt.Sliced(tab, "gui_inventory_tabOn");
                HudArt.Draw(new Rect(tab.center.x - 8f, tab.center.y - 9f, 16f, 16f), TradeTabIcons[box]);
                HudArt.Sliced(r, "gui_container_bottom");
                for (int k = 0; k < 8; k++)
                {
                    int i = first + k;
                    if (box > 0 && i >= items.Length) break;
                    var slot = new Rect(r.x + 3f + (k % 4) * 46f, r.y + 5f + (k / 4) * 46f, 44f, 44f);
                    string corner = k == 0 ? "_tl" : k == 3 ? "_tr" : k == 4 ? "_bl" : k == 7 ? "_br" : "";
                    HudArt.Draw(slot, "gui_inventory" + corner);
                    bool empty = i >= items.Length || items[i].Item <= 0 || items[i].Item == 0xffff;
                    if (empty) HudArt.Text(new Rect(slot.center.x - 16f + 1f, slot.center.y - 20f + 3f, 32f, 40f), (i - 3).ToString(), 34f, TradeSlotNumber, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                    if (i >= items.Length) continue;
                    if (offers[i]) HudArt.Draw(slot, "gui_inventory_selected" + corner);
                    if (!empty) Icon(slot, items[i].Item, ItemDataInfo.Parse(items[i].Data));
                    if (!empty && !items[i].Tradeable) Fill(slot, new Color(0f, 0f, 0f, 0.6f));
                    if (empty || !slot.Contains(mouse)) continue;
                    hovered = i;
                    if (clickable && items[i].Tradeable && e.type == EventType.MouseDown && e.button == 0)
                    {
                        offers[i] = !offers[i];
                        RestartTradeLock();
                        host.Send(new ChangeTradePacket { Offers = (bool[])offers.Clone() });
                        e.Use();
                    }
                }
            }
            return hovered;
        }

        private void TradeHeader(float left, float width, float rowY, string name, WorldObject who, string info, Color infoColor)
        {
            if (who != null) Portrait(new Rect(left + 4f, rowY, 32f, 32f), who);
            HudArt.Text(new Rect(left + 40f, rowY, width - 48f, 32f), name ?? "", 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 11f);
            HudArt.Text(new Rect(left, rowY + 43f - 11f, width, 22f), info, 16f, infoColor, TextAnchor.MiddleCenter, HudArt.Look.Plain, 11f);
        }

        private WorldObject TradePartner(string name)
        {
            foreach (var o in world.Players) if (o.Name == name) return o;
            return null;
        }

        private void DrawTrade(GUIStyle text, Vector2 mouse, Event e)
        {
            var t = trading;
            int mine = Count(t.MyOffer), theirs = Count(t.TheirOffer);
            bool iHaveRoom = theirs - mine - FreeSlots(t.Mine) <= 0, theyHaveRoom = mine - theirs - FreeSlots(t.Theirs) <= 0;
            Color grey = new Color32(0x7B, 0x7C, 0x7D, 255);

            Fill(new Rect(0f, TradeMineTop, Width, Height - TradeMineTop), new Color32(0x33, 0x33, 0x33, 255));
            var decor = new Color(1f, 1f, 1f, 0.5f);
            ExaltImage(new Rect(19f - 16f, Height - 20f - 16f, 32f, 32f), "gui_deco", decor, false);
            ExaltImage(new Rect(Width - 19f - 16f, Height - 20f - 16f, 32f, 32f), "gui_deco", decor, true);
            var me = host.Me;
            string myInfo = !iHaveRoom ? "Not enough space for trade!" : t.Accepted ? "Trade accepted!" : "Click items you want to trade";
            TradeHeader(0f, Width, TradeMineTop + 7f, me != null ? me.Name : "", me, myInfo, !iHaveRoom ? BadRed : t.Accepted ? GoodGreen : grey);
            int hoverMine = TradeGrid(4f, TradeMineTop, t.Mine, t.MyOffer, true, mouse, e);

            var win = new Rect(TradeTheirsX, TradeTheirsTop, 204f, TradeTheirsBottom - TradeTheirsTop);
            Fill(new Rect(win.x + 4f, win.y + 4f, win.width - 8f, win.height - 8f), new Color32(0x33, 0x33, 0x33, 255));
            HudArt.Sliced(win, "side_back");
            HudArt.Text(new Rect(win.x - 18f, win.y + 7f, 240f, 36f), "Trade", 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            string theirInfo = !theyHaveRoom ? "Not enough space for trade!" : t.TheyAccepted ? "Trade accepted!" : "Player is selecting items";
            TradeHeader(win.x, win.width, win.y + 52f, t.Partner, TradePartner(t.Partner), theirInfo, !theyHaveRoom ? BadRed : t.TheyAccepted ? GoodGreen : grey);
            int hoverTheirs = TradeGrid(win.x + 6f, win.y + 45f, t.Theirs, t.TheirOffer, false, mouse, e);
            if (win.Contains(mouse)) KeyboardMouseInput.Dragging = true;

            if (Button(new Rect(Width / 2f - 44f - 40f, Height - 32f - 16f, 80f, 32f), "Cancel", text, mouse, e, true)) { CancelTrade(); return; }

            var button = new Rect(Width / 2f + 44f - 40f, Height - 32f - 16f, 80f, 32f);
            float left = t.UnlockAt - Time.time;
            bool roomy = iHaveRoom && theyHaveRoom;
            bool ready = left <= 0f && roomy && !t.Accepted;
            bool over = button.Contains(mouse);
            ExaltSliced(button, "button_primary", ready ? Color.white : new Color(1f, 1f, 1f, 0.5f));
            if (left > 0f && roomy) ExaltSliced(new Rect(button.x, button.y, Mathf.Max(8f, button.width * (1f - left / TradeLockSeconds)), button.height), "button_primary", Color.white);
            if (ready && over) ExaltSliced(button, "button_hover", Color.white);
            HudArt.Text(new Rect(button.x, button.y, button.width, button.height - 2f), t.Accepted ? "Waiting" : "Trade", 18f,
                ready && over ? new Color(0.12f, 0.12f, 0.12f) : Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            if (ready && over && e.type == EventType.MouseDown && e.button == 0)
            {
                t.Accepted = true;
                AudioManager.Click();
                host.Send(new AcceptTradePacket { MyOffers = (bool[])t.MyOffer.Clone(), YourOffers = (bool[])t.TheirOffer.Clone() });
                e.Use();
            }

            if (hoverMine >= 0) DrawItemTooltip(t.Mine[hoverMine].Item, ItemDataInfo.Parse(t.Mine[hoverMine].Data), mouse, text, hoverMine < 4);
            else if (hoverTheirs >= 0) DrawItemTooltip(t.Theirs[hoverTheirs].Item, ItemDataInfo.Parse(t.Theirs[hoverTheirs].Data), mouse, text);
        }

        private void CancelTrade()
        {
            if (trading == null) return;
            trading = null;
            host.Send(new CancelTradePacket());
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
