using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        public Action<Func<AccountApi, string, string, object>, Action<object, string>> CallApi;
        public bool IsStaff;
        public bool IsAdmin;
        public Action<string> ChatLine;

        private static readonly Color Gold = new Color32(0xFC, 0xDF, 0x00, 255);
        private static readonly Color PartyBlue = new Color32(0x70, 0x9B, 0xFF, 255);
        private static readonly Color GuildGreen = new Color32(0xA6, 0xFF, 0x5D, 255);
        private static readonly Color BadRed = new Color32(0xFF, 0x40, 0x40, 255);
        private static readonly Color GoodGreen = new Color32(0x62, 0xE0, 0x30, 255);
        private static readonly Color Grey = new Color32(0xB3, 0xB3, 0xB3, 255);

        public void ResetSocial()
        {
            trading = null;
            invites.Clear();
            partyInfo = null; partyPollAt = 0f; partyField = 0;
            menuFor = null;
            CloseGuildWindows();
            friendOptionsSent = -1;
            discoverSent = -1;
        }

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

        private enum InviteKind { Trade, Guild }

        private sealed class Invite
        {
            public InviteKind Kind;
            public string Name, Guild;
            public float Until;
        }

        private readonly List<Invite> invites = new List<Invite>();

        private void AddInvite(Invite invite)
        {
            invites.RemoveAll(i => i.Kind == invite.Kind && i.Name == invite.Name);
            invite.Until = Time.time + 20f;
            invites.Add(invite);
        }

        public void OnTradeRequested(string name)
        {
            if (Options.Bool("tradePopup", true)) AddInvite(new Invite { Kind = InviteKind.Trade, Name = name });
            else if (ChatLine != null) ChatLine(name + " wants to trade with you.  Type \"/trade " + name + "\" to trade.");
        }

        public void OnInvitedToParty(InvitedToPartyPacket p) { partyPollAt = 0f; }
        public void OnInvitedToGuild(InvitedToGuildPacket p)
        {
            if (Options.Bool("guildPopup", true)) AddInvite(new Invite { Kind = InviteKind.Guild, Name = p.Name, Guild = p.GuildName });
            else if (ChatLine != null) ChatLine(p.Name + " invited you to " + p.GuildName + ".  Type \"/join " + p.GuildName + "\" to join.");
        }

        private bool DrawInvite(float y, GUIStyle text, Vector2 mouse, Event e)
        {
            invites.RemoveAll(i => Time.time > i.Until);
            if (invites.Count == 0) return false;
            var invite = invites[0];
            string line = invite.Kind == InviteKind.Trade ? invite.Name + " wants to trade with you"
                : invite.Name + " invited you to:\n" + invite.Guild;
            Fill(new Rect(0f, Height - 100f, Width, 100f), new Color32(0x36, 0x36, 0x36, 255));
            HudArt.Text(new Rect(10f, Height - 100f, Width - 20f, 49.39f), line, 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f, FontStyle.Normal, true);
            if (Button(new Rect(16f, Height - 14f - 32f, 80f, 32f), "Reject", text, mouse, e, true)) { invites.Remove(invite); return true; }
            if (Button(new Rect(104f, Height - 14f - 32f, 80f, 32f), "Accept", text, mouse, e, true))
            {
                invites.Remove(invite);
                if (invite.Kind == InviteKind.Trade) host.Send(new RequestTradePacket { Name = invite.Name });
                else host.Send(new JoinGuildPacket { GuildName = invite.Guild });
            }
            return true;
        }

        private readonly HashSet<int> locked = new HashSet<int>(), ignored = new HashSet<int>();

        public void OnAccountList(AccountListPacket p)
        {
            var list = p.ListId == EditAccountListPacket.Locked ? locked : p.ListId == EditAccountListPacket.Ignored ? ignored : null;
            if (list == null) return;
            list.Clear();
            foreach (var id in p.AccountIds) list.Add(id);
        }

        public bool IsIgnored(int objectId)
        {
            var o = world.Find(objectId);
            return o != null && ignored.Contains(Stat(o, StatsType.AccountId));
        }

        public void OpenPlayerMenu(WorldObject o)
        {
            menuFor = o;
            menuAt = LocalMouse;
        }

        private void EditList(WorldObject o, int listId, bool add)
        {
            host.Send(new EditAccountListPacket { ListId = listId, Add = add, ObjectId = o.Id });
        }

        private List<KeyValuePair<string, Action>> PlayerMenuItems(WorldObject o)
        {
            var me = host.Me;
            string name = o.Name;
            int account = Stat(o, StatsType.AccountId);
            var items = new List<KeyValuePair<string, Action>>();
            Action<string, Action> add = (label, act) => items.Add(new KeyValuePair<string, Action>(label, act));
            Action<string> say = line => host.Send(new PlayerTextPacket { Text = line });

            if (AllowTeleport && minimap.TeleportWait <= 0f)
                add("Teleport", () => { host.Send(new TeleportPacket { ObjectId = o.Id }); minimap.TeleportUsed(); });
            bool isLocked = locked.Contains(account), isIgnored = ignored.Contains(account);
            add(isLocked ? "Unlock" : "Lock", () => EditList(o, EditAccountListPacket.Locked, !isLocked));
            bool canTrade = trading == null && me != null && Stat(me, StatsType.NameChosen) != 0 && Stat(o, StatsType.NameChosen) != 0;
            add("Trade", canTrade ? (Action) (() => host.Send(new RequestTradePacket { Name = name })) : null);
            add("Whisper", () => { if (PrefillChat != null) PrefillChat("/tell " + name + " "); });
            add(isIgnored ? "Unignore" : "Ignore", () => EditList(o, EditAccountListPacket.Ignored, !isIgnored));
            add("Add Friend", () => AddFriend(name));
            if (me != null && Stat(me, StatsType.GuildRank) >= 20 && !string.IsNullOrEmpty(me.Guild) && string.IsNullOrEmpty(o.Guild))
                add("Invite to Guild", () => host.Send(new GuildInvitePacket { Name = name }));
            int myParty = me != null ? Stat(me, StatsType.Party) : 0;
            bool inMyParty = myParty > 0 && Stat(o, StatsType.Party) == myParty, leader = me != null && Stat(me, StatsType.PartyLeader) != 0;
            if (!inMyParty && (myParty <= 0 || leader)) add("Invite to Party", () => host.Send(new PartyInvitePacket { Name = name }));
            if (inMyParty && leader) add("Kick from Party", () => say("/pkick " + name));
            if (IsAdmin)
            {
                add("Kick", () => say("/kick " + name));
                add("Mute", () => say("/mute " + name));
                add("Unmute", () => say("/unmute " + name));
                add("Auto Trade", () => say("/autotrade " + name));
            }
            return items;
        }

        private Rect menuBox;

        private static readonly Color MenuHeadBack = new Color32(0x1F, 0x1E, 0x21, 255), MenuBack = new Color32(0x29, 0x28, 0x2B, 255),
            MenuPictureBack = new Color32(0x2B, 0x2A, 0x2D, 255), MenuHover = new Color32(0x7B, 0x7B, 0x7B, 255),
            MenuTeleport = new Color32(0xE1, 0xFF, 0xFE, 255), MenuGrey = new Color32(0x52, 0x52, 0x52, 255);

        private static string MenuIcon(string label)
        {
            switch (label)
            {
                case "Teleport": return "icon_teleport";
                case "Lock": return "icon_lock";
                case "Unlock": return "icon_unlock";
                case "Trade": return "icon_trade";
                case "Whisper": return "icon_whisper";
                case "Ignore": return "icon_ignore";
                case "Unignore": return "icon_unignore";
                case "Add Friend": return "icon_social";
                case "Invite to Guild": case "Invite to Party": return "icon_invite";
                case "Kick": case "Kick from Party": return "icon_kick";
                case "Mute": return "icon_mute";
                case "Unmute": return "icon_unmute";
                default: return null;
            }
        }

        private void DrawPlayerMenu(GUIStyle text, Vector2 mouse, Event e)
        {
            menuBox = new Rect();
            if (menuFor == null) return;
            var items = PlayerMenuItems(menuFor);
            const float boxW = 170f, head = 50f, rowH = 24f;
            float boxH = head + items.Count * rowH;
            var box = new Rect(Mathf.Min(menuAt.x, Width - boxW - 10f), Mathf.Max(0f, Mathf.Min(menuAt.y, Height - boxH - 8f)), boxW, boxH);
            menuBox = box;
            Fill(new Rect(box.x, box.y, boxW, head), MenuHeadBack);
            Fill(new Rect(box.x + 5f, box.y + 5f, 40f, 40f), MenuPictureBack);
            Portrait(new Rect(box.x + 5f, box.y + 5f, 40f, 40f), menuFor);
            HudArt.Text(new Rect(box.x + 53f, box.y + 6f, boxW - 57f, 24f), menuFor.Name, 24f, PlayerNameColor(host.Me, menuFor, IsLocked(menuFor)), TextAnchor.MiddleLeft, HudArt.Look.Plain, 14f);
            string kind = (menuFor.Info != null ? menuFor.Info.ClassName : "") + " " + Stat(menuFor, StatsType.Level);
            HudArt.Text(new Rect(box.x + 53f, box.y + 24f, boxW - 57f, 20f), kind, 18f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 12f);
            Fill(new Rect(box.x, box.y + head, boxW, boxH - head), MenuBack);
            for (int i = 0; i < items.Count; i++)
            {
                var item = new Rect(box.x, box.y + head + i * rowH, boxW, rowH);
                bool grey = items[i].Value == null, over = item.Contains(mouse) && !grey;
                if (over) Fill(item, MenuHover);
                string label = items[i].Key, icon = MenuIcon(label);
                Color c = grey ? MenuGrey : label == "Teleport" ? MenuTeleport : Color.white;
                if (icon != null) HudArt.Draw(new Rect(item.x + 10f, item.center.y - 6.5f, 13f, 13f), icon, c);
                HudArt.Text(new Rect(item.x + 32f, item.y, boxW - 36f, rowH), label, 18f, c, TextAnchor.MiddleLeft, HudArt.Look.Plain, 12f);
                if (over && e.type == EventType.MouseDown && e.button == 0)
                {
                    items[i].Value();
                    menuFor = null; e.Use();
                    return;
                }
            }
            if (e.type == EventType.MouseDown && !box.Contains(mouse)) menuFor = null;
        }

        private readonly List<WorldObject> partyMembers = new List<WorldObject>();

        public List<WorldObject> PartyMembers()
        {
            partyMembers.Clear();
            var me = host.Me;
            int myParty = me != null ? Stat(me, StatsType.Party) : 0;
            if (myParty <= 0) return partyMembers;
            foreach (var o in world.Players)
                if (o != me && o.Info != null && !string.IsNullOrEmpty(o.Name) && Stat(o, StatsType.Party) == myParty) partyMembers.Add(o);
            return partyMembers;
        }

        public enum ListView { Auto, Players, Party }
        public ListView View;
        public bool HasInvites { get { return invites.Exists(i => Time.time <= i.Until) || (partyInfo != null && partyInfo.Invitations.Count > 0) || HasFriendInvites; } }

        public int AreaMaxPlayers, AreaDifficulty = -1;

        internal static string WorldLineName(string area)
        {
            if (string.IsNullOrEmpty(area)) return "";
            if (Hud.IsRealm(area)) return "Realm";
            if (area.StartsWith("Guild Hall", StringComparison.Ordinal)) return "Guild Hall";
            return area;
        }

        internal static string DifficultyText(int thousandths)
        {
            return thousandths > 0 ? (thousandths / 1000f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) : null;
        }

        private string worldLine, worldLineDiff, worldLineArea;
        private int worldLineCount, worldLineMax, worldLineDifficulty;

        private void DrawWorldLine(WorldObject me, float y)
        {
            int n = Stat(me, StatsType.WorldPlayers);
            if (n <= 0) n = world.Players.Count;
            if (worldLine == null || n != worldLineCount || AreaMaxPlayers != worldLineMax || AreaDifficulty != worldLineDifficulty || !string.Equals(AreaName, worldLineArea, StringComparison.Ordinal))
            {
                worldLineCount = n; worldLineMax = AreaMaxPlayers; worldLineDifficulty = AreaDifficulty; worldLineArea = AreaName;
                worldLine = WorldLineName(AreaName) + " (" + n + (AreaMaxPlayers > 0 ? "/" + AreaMaxPlayers : "") + ")";
                worldLineDiff = DifficultyText(AreaDifficulty);
            }
            string name = worldLine, diff = worldLineDiff;
            float nameW = HudArt.Width(name, 18f);
            const float pad = 4.5f, gap = 2f, iconW = 7.5f, iconH = 8.75f, padR = 4f, between = 4f, diffSize = 14f;
            float boxW = diff == null ? 0f : pad + HudArt.Width(diff, diffSize) + gap + iconW + padR;
            float total = nameW + (diff == null ? 0f : between + boxW);
            float x = Mathf.Max(2f, (Width - total) / 2f);
            HudArt.Text(new Rect(x, y, Mathf.Min(nameW + 2f, Width - 4f), 22), name, 18f, MenuUi.Grey, TextAnchor.MiddleLeft, HudArt.Look.Plain, 12f);
            if (diff == null) return;
            var box = new Rect(Mathf.Min(x + nameW + between, Width - 2f - boxW), y + 3f, boxW, 16f);
            HudArt.Sliced(box, "hud_keys_back");
            HudArt.Text(new Rect(box.x + pad, box.y, boxW, 16f), diff, diffSize, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            HudArt.Draw(new Rect(box.xMax - padR - iconW, box.y + (16f - iconH) / 2f, iconW, iconH), "difficulty_filled");
        }

        private WorldObject DrawPlayerList(WorldObject me, float y, GUIStyle text, Vector2 mouse, Event e)
        {
            int inParty = PartyMembers().Count;
            bool hasParty = Stat(me, StatsType.Party) > 0, partyOnly = View == ListView.Party;
            int partyCount = partyInfo != null && partyInfo.Mine != null ? Math.Max(partyInfo.Members.Count, inParty + 1) : inParty + 1;
            if (partyOnly) HudArt.Text(new Rect(0, y + 2, Width, 22), "Party (" + (hasParty ? partyCount : 0) + ")", 18f, MenuUi.Grey, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
            else DrawWorldLine(me, y + 2);
            if (partyOnly && !hasParty) PlainLabel(new Rect(4, y + 24, Width - 8, 40), "You are not in a party.\nClick a player to invite them.", new GUIStyle(text) { fontSize = 12, alignment = TextAnchor.UpperCenter, wordWrap = true }, Grey);
            if (hasParty)
            {
                var leave = new Rect(Width - 84, y - 1, 80, 16);
                bool over = leave.Contains(mouse);
                PlainLabel(leave, "Leave party", new GUIStyle(text) { fontSize = 11, alignment = TextAnchor.MiddleRight }, over ? Color.white : PartyBlue);
                if (over && e.type == EventType.MouseDown && e.button == 0) { host.Send(new PlayerTextPacket { Text = "/pleave" }); e.Use(); }
            }
            y += 22f;
            WorldObject hovered = null;
            int shown = 0, most = hasParty ? 8 : 6;
            foreach (var o in partyMembers) if (shown < most) PlayerRow(me, o, true, y, mouse, e, ref shown, ref hovered);
            if (partyOnly && hasParty && partyInfo != null && partyInfo.Mine != null)
                foreach (var p in partyInfo.Members)
                    if (shown < most && p.Name != me.Name && world.FindPlayerNamed(p.Name) == null) AwayMemberRow(p, y, text, mouse, e, ref shown);
            if (!partyOnly || !hasParty)
            {
                NearPlayers(me);
                foreach (var o in nearPlayers)
                {
                    if (shown >= most) break;
                    if (o.Dead || partyMembers.Contains(o)) continue;
                    PlayerRow(me, o, false, y, mouse, e, ref shown, ref hovered);
                }
            }
            return hovered;
        }

        private readonly List<WorldObject> nearPlayers = new List<WorldObject>();
        private float nearPlayersAt = -1f;
        private int nearPlayersLocked = -1;
        private Comparison<WorldObject> nearOrder;
        private Vector2 nearFrom;
        internal const float PlayerListRange = 50f;

        private void NearPlayers(WorldObject me)
        {
            if (Time.unscaledTime < nearPlayersAt && locked.Count == nearPlayersLocked) return;
            nearPlayersAt = Time.unscaledTime + 0.5f;
            nearPlayersLocked = locked.Count;
            nearPlayers.Clear();
            nearFrom = me.Position;
            foreach (var o in world.Players)
            {
                if (o == me || o.Info == null || string.IsNullOrEmpty(o.Name)) continue;
                if ((o.Position - nearFrom).sqrMagnitude <= PlayerListRange * PlayerListRange || IsLocked(o)) nearPlayers.Add(o);
            }
            if (nearOrder == null)
                nearOrder = (a, b) =>
                {
                    bool la = IsLocked(a), lb = IsLocked(b);
                    if (la != lb) return la ? -1 : 1;
                    int d = (a.Position - nearFrom).sqrMagnitude.CompareTo((b.Position - nearFrom).sqrMagnitude);
                    return d != 0 ? d : a.Id.CompareTo(b.Id);
                };
            nearPlayers.Sort(nearOrder);
        }

        private void PlayerRow(WorldObject me, WorldObject o, bool member, float y, Vector2 mouse, Event e, ref int shown, ref WorldObject hovered)
        {
            float rx = 2f + (shown % 2) * 98f, ry = y + (shown / 2) * 26f;
            if (ry + 24f > Height) return;
            var box = new Rect(rx, ry, 96, 24);
            bool over = box.Contains(mouse);
            if (over) { hovered = o; Fill(box, new Color(1f, 1f, 1f, 0.08f)); }
            int maxHp = Stat(o, StatsType.MaximumHP);
            if (member && maxHp > 0 && Stat(o, StatsType.HP) < maxHp * 0.2f)
                Fill(box, new Color(1f, 0f, 0f, Mathf.Floor(Mathf.Abs(Mathf.Sin(Time.time * 5f)) * 10f) / 10f * 0.5f));
            bool isLocked = IsLocked(o);
            var nameColor = PlayerNameColor(me, o, isLocked);
            if (!isLocked) nameColor.a = UnlockedListAlpha;
            var keep = GUI.color;
            GUI.color = new Color(keep.r, keep.g, keep.b, keep.a * nameColor.a);
            Portrait(new Rect(rx, ry, 24, 24), o);
            GUI.color = keep;
            HudArt.Text(new Rect(rx + 25, ry, 70, 24), o.Name, 15.1f, nameColor, TextAnchor.MiddleLeft, HudArt.Look.Numbers, 9f);
            if (over && menuFor == null && e.type == EventType.MouseDown && e.button == 0) { OpenPlayerMenu(o); e.Use(); }
            shown++;
        }

        private void AwayMemberRow(PartyPerson p, float y, GUIStyle text, Vector2 mouse, Event e, ref int shown)
        {
            float rx = 2f + (shown % 2) * 98f, ry = y + (shown / 2) * 26f;
            if (ry + 24f > Height) return;
            var keep = GUI.color;
            GUI.color = new Color(keep.r, keep.g, keep.b, keep.a * UnlockedListAlpha);
            PfPicture(new Rect(rx, ry, 24, 24), p.Type);
            GUI.color = keep;
            Color name = NameParty; name.a = UnlockedListAlpha;
            HudArt.Text(new Rect(rx + 25, ry, 52, 24), p.Name, 15.1f, name, TextAnchor.MiddleLeft, HudArt.Look.Numbers, 9f);
            pfTip = null;
            JoinMemberButton(new Rect(rx + 77, ry + 3, 18, 18), p, mouse, e, 16f);
            if (pfTip != null) DrawTip(pfTip, mouse, text);
            pfTip = null;
            shown++;
        }

        private static void TypeInto(Event e, ref string value, int max, Func<char, bool> allow, bool newlines)
        {
            if (e.type != EventType.KeyDown) return;
            bool ctrl = (e.modifiers & (EventModifiers.Control | EventModifiers.Command)) != 0;
            if (e.keyCode == KeyCode.Backspace) { if (value.Length > 0) value = value.Substring(0, value.Length - 1); e.Use(); }
            else if (ctrl && e.keyCode == KeyCode.V)
            {
                foreach (char c in GUIUtility.systemCopyBuffer ?? "")
                    if (value.Length < max && (allow == null ? c >= ' ' || (newlines && c == '\n') : allow(c))) value += c;
                e.Use();
            }
            else if (newlines && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)) { if (value.Length < max) value += "\n"; e.Use(); }
            else if (!ctrl && e.character >= ' ' && e.character != 127)
            {
                if (value.Length < max && (allow == null || allow(e.character))) value += e.character;
                e.Use();
            }
        }

        private static string WithCaret(string value) { return value + ((int)(Time.time * 2f) % 2 == 0 ? "|" : ""); }

        private string inputTitle, inputText = "", inputError = "";
        private int inputMax;
        private Func<char, bool> inputAllow;
        private Action<string> inputDone;
        private Action inputCancelled;
        private string confirmText, confirmYes, confirmTitle;
        private Action confirmDo;

        private bool ModalOpen { get { return inputDone != null || confirmDo != null || membersOpen || dialogs.Count > 0 || giveOpen || FriendPopupOpen; } }

        public bool WantsKeyboard { get { return ModalOpen || (partyOpen && partyField != 0) || (socialOpen && (friendFilterFocus || noteFor != null)) || (vaultSearching && VaultOpen) || (matSearching && ForgeChestOpen) || GiftSearching || MarketTyping || dyesOpen || EnchantSearching || ShopTyping; } }

        private static void ExaltPopup(Rect p, string title, float size)
        {
            HudArt.Sliced(new Rect(p.x + 2f, p.y + 2f, p.width - 4f, 42f), "popup_back_top");
            HudArt.Sliced(new Rect(p.x, p.y + 43f, p.width, p.height - 43f), "popup_back_bottom");
            HudArt.Text(new Rect(p.x + 10f, p.y + 6f, p.width - 20f, 34f), title, size, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 16f);
        }

        private static void ExaltSliced(Rect r, string sprite, Color tint)
        {
            if (HudArt.Texture(sprite) != null) { HudArt.Sliced(r, sprite, tint); return; }
            var m = GUI.matrix;
            var p = m.MultiplyPoint3x4(new Vector3(r.x, r.y, 0f));
            float k = m.m00, u = 1f / MenuUi.K;
            GUI.matrix = Matrix4x4.identity;
            MenuUi.Sliced(new Rect(p.x * u, p.y * u, r.width * k * u, r.height * k * u), sprite, tint);
            GUI.matrix = m;
        }

        private static void ExaltImage(Rect r, string sprite, Color tint, bool flipX)
        {
            var tex = HudArt.Texture(sprite);
            if (tex == null) return;
            var old = GUI.color; GUI.color = old * tint;
            GuiBatch.DrawTextureWithTexCoords(r, tex, flipX ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f));
            GUI.color = old;
        }

        private static bool ExaltButton(Rect r, string label, string sprite, Vector2 mouse, Event e, string coin = null, float size = 18f)
        {
            bool over = r.Contains(mouse);
            ExaltSliced(r, sprite, over ? new Color(0.85f, 0.85f, 0.85f) : Color.white);
            if (coin == null) HudArt.Text(new Rect(r.x, r.y - 1f, r.width, r.height), label, size, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
            else
            {
                float tw = HudArt.Width(label, size), x = r.center.x - (tw + 26f) / 2f;
                HudArt.Text(new Rect(x, r.y - 1f, tw + 2f, r.height), label, size, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                HudArt.Draw(new Rect(x + tw + 4f, r.center.y - 11f, 22f, 22f), coin);
            }
            if (TakePanelKey()) { AudioManager.Play("button_click"); return true; }
            if (over && e.type == EventType.MouseDown && e.button == 0) { AudioManager.Play("button_click"); e.Use(); return true; }
            return false;
        }

        private void AskText(string title, int max, Func<char, bool> allow, Action<string> done)
        {
            inputTitle = title; inputMax = max; inputAllow = allow; inputDone = done; inputCancelled = null; inputText = ""; inputError = "";
        }

        private void Confirm(string question, string yes, Action act, string title = "Confirm")
        {
            confirmText = question; confirmYes = yes; confirmDo = act; confirmTitle = title;
        }

        private static float GameCentreX { get { return -(UnityEngine.Screen.width - PixelWidth) / Scale / 2f; } }

        private static Rect Centred(float w, float h) { return new Rect(GameCentreX - w / 2f, 300f - h / 2f, w, h); }

        private void DrawModal(WorldObject me, GUIStyle text, Vector2 mouse, Event e)
        {
            if (e.type == EventType.Repaint) Fill(new Rect(-3000, 0, 3000 + Width, Height), new Color(0f, 0f, 0f, 0.39f));
            bool onTop = inputDone != null || confirmDo != null || dialogs.Count > 0 || FriendPopupOpen;
            if (membersOpen) DrawMembers(me, text, onTop ? new Vector2(-9999f, -9999f) : mouse, onTop ? IdleEvent : e);
            if (giveOpen) DrawGive(text, onTop ? new Vector2(-9999f, -9999f) : mouse, onTop ? IdleEvent : e);
            if (inputDone != null) DrawInput(text, mouse, e);
            else if (confirmDo != null) DrawConfirm(text, mouse, e);
            else if (dialogs.Count > 0) DrawDialog(text, mouse, e);
            else if (FriendPopupOpen) DrawFriendPopup(mouse, e);
        }

        private void DrawInput(GUIStyle text, Vector2 mouse, Event e)
        {
            bool cancel, submit;
            InputPopupBox(inputTitle, inputText, inputError, mouse, e, out cancel, out submit);
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { cancel = true; e.Use(); }
            else if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)) { submit = true; e.Use(); }
            else TypeInto(e, ref inputText, inputMax, inputAllow, false);
            if (cancel) { inputDone = null; if (inputCancelled != null) inputCancelled(); inputCancelled = null; }
            else if (submit && inputText.Trim().Length > 0) { inputError = ""; inputDone(inputText.Trim()); }
        }

        private void DrawConfirm(GUIStyle text, Vector2 mouse, Event e)
        {
            bool no, yes;
            ConfirmPopupBox(confirmTitle ?? "Confirm", confirmText, confirmYes, mouse, e, out no, out yes);
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { no = true; e.Use(); }
            if (no) confirmDo = null;
            else if (yes) { var act = confirmDo; confirmDo = null; act(); }
        }

        private const int GuildPrice = 1000;

        private static string RankName(int rank)
        {
            switch (rank)
            {
                case 0: return "Initiate";
                case 10: return "Member";
                case 20: return "Officer";
                case 30: return "Leader";
                case 40: return "Founder";
                default: return "Unknown";
            }
        }

        private static int NextRank(int rank) { return rank <= 0 ? 10 : rank == 10 ? 20 : rank == 20 ? 30 : 40; }
        private static int PreviousRank(int rank) { return rank == 40 ? 30 : rank == 30 ? 20 : rank == 20 ? 10 : 0; }

        private static bool MayChangeRank(int myRank, int rank, int newRank)
        {
            if (rank == newRank) return false;
            if (myRank == 40) return rank < 40 && newRank < 40;
            if (myRank == 30) return rank < 30 && newRank <= 30;
            if (myRank == 20) return rank < 20 && newRank < 20;
            return false;
        }

        private void AskGuildName()
        {
            AskText("Create a new Guild", 20, c => char.IsLetter(c) && c < 128 || c == ' ', name => host.Send(new CreateGuildPacket { Name = name }));
        }

        public void OnGuildResult(CreateGuildResultPacket p)
        {
            if (!p.Success)
            {
                if (inputDone != null) inputError = p.Message ?? "";
                else Hud.AddToast(p.Message ?? "", new Color32(0xE0, 0x40, 0x40, 255));
                return;
            }
            inputDone = null;
            if (membersOpen) RefreshMembers();
        }

        public void OnNameResult(NameResultPacket p)
        {
            if (p.Success) { inputDone = null; return; }
            if (inputDone != null) inputError = p.Message ?? "";
            else Hud.AddToast(p.Message ?? "", new Color32(0xE0, 0x40, 0x40, 255));
        }

        private void CloseGuildWindows()
        {
            boardEditing = membersOpen = false;
            inputDone = null; confirmDo = null;
        }

        private bool boardEditing, boardBusy;
        private string boardText = "", boardDraft = "";
        private float boardScroll;

        internal void OpenGuildWindow()
        {
            membersOpen = true; guild = null; membersScroll = 0f;
            RefreshMembers();
            LoadBoard();
        }

        private void LoadBoard()
        {
            boardEditing = false; boardBusy = true; boardText = "Loading..."; boardScroll = 0f;
            CallApi((api, guid, pw) => api.GetGuildBoard(guid, pw), (result, error) =>
            {
                boardBusy = false;
                boardText = error ?? (string)result;
            });
        }

        private void SaveBoard()
        {
            boardBusy = true;
            string draft = boardDraft;
            CallApi((api, guid, pw) => api.SetGuildBoard(guid, pw, draft), (result, error) =>
            {
                boardBusy = false;
                if (error != null) { Hud.AddToast(error, new Color32(0xE0, 0x40, 0x40, 255)); return; }
                boardText = (string)result;
                boardEditing = false;
            });
        }

        private void DrawBoardPane(Rect pane, WorldObject me, GUIStyle text, Vector2 mouse, Event e)
        {
            HudArt.Sliced(pane, "side_list_back");
            var area = new Rect(pane.x + 8f, pane.y + 8f, pane.width - 16f, pane.height - 8f - 48f);
            var body = new GUIStyle(text) { fontSize = 15, wordWrap = true, alignment = TextAnchor.UpperLeft, clipping = TextClipping.Clip };
            string shown = boardEditing ? WithCaret(boardDraft) : boardText;
            float h = TmpGui.CalcHeight(body, shown, area.width - 12);
            if (area.Contains(mouse) && e.type == EventType.Repaint) boardScroll -= Input.mouseScrollDelta.y * 24f;
            boardScroll = boardEditing ? Mathf.Max(0f, h - area.height + 12f) : Mathf.Clamp(boardScroll, 0f, Mathf.Max(0f, h - area.height + 12f));
            float boardMax = Mathf.Max(0f, h - area.height + 12f);
            if (boardMax > 0f)
            {
                var track = new Rect(area.xMax - 5f, area.y, 5f, area.height);
                float hl = Mathf.Max(10f, track.height * area.height / (h + 12f));
                if (!boardEditing) boardScroll = ScrollDrag.Update("guild.board", track, ScrollDrag.Handle(track, hl, boardScroll, boardMax, true), boardScroll, boardMax, area.height, true, mouse);
                var grip = ScrollDrag.Handle(track, hl, boardScroll, boardMax, true);
                if (e.type == EventType.Repaint) Fill(grip, ScrollDrag.Tint("guild.board", grip, true, mouse));
            }
            GUI.BeginClip(area);
            TmpGui.Label(new Rect(6, 6 - boardScroll, area.width - 12, h), shown, new GUIStyle(body) { normal = { textColor = Grey } });
            GUI.EndClip();

            var button = new Rect(pane.center.x - 50f, pane.yMax - 8f - 32f, 100f, 32f);
            if (boardEditing)
            {
                if (Button(button, "Save", text, mouse, e)) { if (!boardBusy) SaveBoard(); }
                else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { boardEditing = false; e.Use(); }
                else TypeInto(e, ref boardDraft, 2000, null, true);
            }
            else if (Stat(me, StatsType.GuildRank) >= 20 && Button(button, "Edit", text, mouse, e) && !boardBusy) { boardDraft = boardText; boardEditing = true; }
        }

        private bool membersOpen;
        private GuildInfo guild;
        private string membersStatus = "";
        private float membersScroll;

        private void RefreshMembers()
        {
            membersStatus = "Loading...";
            CallApi((api, guid, pw) => api.ListGuildMembers(guid, pw, 50, 0), (result, error) =>
            {
                membersStatus = error ?? "";
                guild = (GuildInfo)result;
            });
        }

        private void DrawMembers(WorldObject me, GUIStyle text, Vector2 mouse, Event e)
        {
            float f = Mathf.Min(1f, ((UnityEngine.Screen.width - PixelWidth) / Scale - 16f) / 880f);
            if (f >= 0.999f) { DrawGuildWindow(me, text, mouse, e); return; }
            var c = new Vector2(GameCentreX, 300f);
            var old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(c, Quaternion.identity, new Vector3(f, f, 1f)) * Matrix4x4.TRS(-c, Quaternion.identity, Vector3.one);
            DrawGuildWindow(me, text, (mouse - c) / f + c, e);
            GUI.matrix = old;
        }

        private void DrawGuildWindow(WorldObject me, GUIStyle text, Vector2 mouse, Event e)
        {
            var w = Centred(880, 540);
            Fill(w, new Color32(0x2E, 0x2E, 0x2E, 255));
            HudArt.Sliced(w, "side_back");
            HudArt.Text(new Rect(w.x + 24f, w.y + 12f, 200f, 34f), "Guild", 32f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            var close = new Rect(w.xMax - 20f - 100f, w.y + 12f, 100f, 34f);
            HudArt.Sliced(close, "button_red");
            if (close.Contains(mouse)) HudArt.Sliced(close, "button_hover");
            HudArt.Text(new Rect(close.x, close.y - 1f, close.width, close.height), "Close", 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            bool closeClicked = e.type == EventType.MouseDown && e.button == 0 && close.Contains(mouse);
            if (closeClicked) AudioManager.Click();
            if (guild != null)
            {
                HudArt.Text(new Rect(w.x + 24f, w.y + 46f, 300f, 20f), guild.Name, 18f, GuildGreen, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                float iconX = close.x - 40f - 4f;
                HudArt.Text(new Rect(iconX - 6f - 120f, w.y + 20f, 120f, 18f), guild.CurrentFame.ToString(), 20f, Color.white, TextAnchor.MiddleRight, HudArt.Look.Numbers);
                var fameIcon = sheets.Get("exaltLofiObj3", 0xE2);
                if (fameIcon != null) GuiBatch.DrawTexture(new Rect(iconX, w.y + 13f, 32f, 32f), fameIcon.texture, ScaleMode.ScaleToFit);
            }

            var pane = new Rect(w.x + 22f, w.y + 74f, 280f, w.height - 74f - 20f);
            DrawBoardPane(pane, me, text, mouse, e);
            string tip = null;
            var list = new Rect(pane.xMax + 12f, w.y + 74f, w.xMax - 22f - pane.xMax - 12f, w.height - 74f - 20f);
            HudArt.Sliced(list, "side_list_back");
            if (!string.IsNullOrEmpty(membersStatus)) HudArt.Text(new Rect(list.x, list.center.y - 12f, list.width, 24f), membersStatus, 18f, WindowGrey, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            if (guild != null)
            {
                const float rowH = 44f, pitch = 47f;
                int fits = (int)((list.height - 6f) / pitch), count = guild.Members.Count;
                if (list.Contains(mouse) && e.type == EventType.Repaint) membersScroll -= Input.mouseScrollDelta.y;
                membersScroll = Mathf.Clamp(membersScroll, 0f, Mathf.Max(0, count - fits));
                int first = (int)membersScroll, myRank = Stat(me, StatsType.GuildRank);
                int myParty = Stat(me, StatsType.Party); bool partyLeader = Stat(me, StatsType.PartyLeader) != 0;
                for (int i = 0; i < fits && first + i < count; i++)
                {
                    var m = guild.Members[first + i];
                    var row = new Rect(list.x + 4f, list.y + 4f + i * pitch, 520f, rowH);
                    bool self = string.Equals(m.Name, me.Name, StringComparison.OrdinalIgnoreCase);
                    HudArt.Sliced(row, "attributes_stats_list");
                    HudArt.Text(new Rect(row.x - 1f, row.y, 50f, rowH), (first + i + 1).ToString(), 18f, WindowGrey, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                    ObjectInfo cls;
                    if (m.ObjectType != 0 && data.Objects.TryGetValue(m.ObjectType, out cls))
                    {
                        var sp = CharAnim.PortraitFor(sheets, data, cls, m.Skin, m.Tex1, m.Tex2);
                        if (sp != null) GuiBatch.DrawTexture(new Rect(row.x + 34f, row.y + 2f, 40f, 40f), sp.texture, ScaleMode.ScaleToFit);
                    }
                    if (new Rect(row.x + 80f, row.y + 10f, 24f, 24f).Contains(mouse)) tip = RankName(m.Rank);
                    HudArt.Draw(new Rect(row.x + 80f, row.y + 10f, 24f, 24f), "icon_guild_" + (m.Rank >= 40 ? 40 : m.Rank >= 30 ? 30 : m.Rank >= 20 ? 20 : m.Rank >= 10 ? 10 : 0));
                    HudArt.Text(new Rect(row.x + 106f, row.y, 220f, rowH - 2f), m.Name, 18f, self ? Gold : Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                    float fameRight = row.xMax - 117.1f - 22f;
                    HudArt.Text(new Rect(fameRight - 150f, row.y, 150f, rowH - 2f), m.Fame.ToString(), 18f, FameFill, TextAnchor.MiddleRight, HudArt.Look.Plain);
                    var guildIcon = sheets.Get("exaltLofiObj3", 0xE2);
                    if (guildIcon != null) GuiBatch.DrawTexture(new Rect(fameRight + 8f, row.y + 14f, 16f, 16f), guildIcon.texture, ScaleMode.ScaleToFit);
                    if (self)
                    {
                        if (GuildButton(new Rect(row.xMax - 96.8f + 49.86f, row.center.y - 11f, 22f, 22f), "icon_remove", false, mouse, e, "Leave Guild", ref tip))
                            Confirm("Are you sure you want to quit:\n" + me.Guild, "Leave", () => host.Send(new GuildRemovePacket { Name = me.Name }), "Leave Guild");
                        continue;
                    }
                    int up = NextRank(m.Rank), down = PreviousRank(m.Rank);
                    string who = m.Name;
                    float bx = row.xMax - 96.8f, by = row.center.y - 11f;
                    if (MayChangeRank(myRank, m.Rank, up) && GuildButton(new Rect(bx, by, 22f, 22f), "icon_arrow", false, mouse, e, "Promote", ref tip))
                        Confirm("Are you sure you want to promote " + who + " to " + RankName(up) + " ?", "Promote", () => host.Send(new ChangeGuildRankPacket { Name = who, GuildRank = up }));
                    if (MayChangeRank(myRank, m.Rank, down) && GuildButton(new Rect(bx + 24.93f, by, 22f, 22f), "icon_arrow", true, mouse, e, "Demote", ref tip))
                        Confirm("Are you sure you want to demote " + who + " to " + RankName(down) + " ?", "Demote", () => host.Send(new ChangeGuildRankPacket { Name = who, GuildRank = down }));
                    if (myRank >= 20 && m.Rank < myRank && GuildButton(new Rect(bx + 49.86f, by, 22f, 22f), "icon_remove", false, mouse, e, "Remove friend", ref tip))
                        Confirm("Are you sure you want to remove " + who + " from the guild?", "Remove", () => host.Send(new GuildRemovePacket { Name = who }));
                    if ((myParty <= 0 || partyLeader) && GuildButton(new Rect(bx + 74.79f, by, 22f, 22f), "icon_heart", false, mouse, e, "Invite player to your party", ref tip))
                        host.Send(new PartyInvitePacket { Name = who });
                }
                if (count > fits)
                {
                    float track = list.height - 48f, handle = Mathf.Max(20f, track * fits / count);
                    var bar = new Rect(list.xMax - 5f - 14f, list.y + 26f, 12f, track - 4f);
                    var up = new Rect(list.xMax - 5f - 16f, list.y + 4f, 16f, 16f);
                    var down = new Rect(list.xMax - 5f - 16f, list.yMax - 20f, 16f, 16f);
                    bool press = e.type == EventType.MouseDown && e.button == 0;
                    if (press && up.Contains(mouse)) { membersScroll = Mathf.Max(0f, first - 1); e.Use(); }
                    else if (press && down.Contains(mouse)) { membersScroll = Mathf.Min(count - fits, first + 1); e.Use(); }
                    else membersScroll = Mathf.Round(ScrollDrag.Update("guild.members", bar, ScrollDrag.Handle(bar, handle, first, count - fits, true), membersScroll, count - fits, fits, true, mouse));
                    HudArt.Sliced(new Rect(list.xMax - 5f - 16f, list.y + 24f, 16f, track), "attributes_stats_list");
                    Fill(ScrollDrag.Handle(bar, handle, membersScroll, count - fits, true), new Color(0.7f, 0.7f, 0.7f, 1f));
                    HudArt.Draw(up, "scroll_up");
                    HudArt.Draw(down, "scroll_down");
                }
            }
            if (tip != null) DrawTip(tip, mouse, text);
            if (closeClicked) { membersOpen = false; boardEditing = false; e.Use(); }
        }

        private bool GuildButton(Rect r, string icon, bool flip, Vector2 mouse, Event e, string tipText, ref string tip)
        {
            bool over = r.Contains(mouse);
            if (over) { Fill(r, new Color(1f, 1f, 1f, 0.18f)); tip = tipText; }
            var t = HudArt.Texture(icon);
            if (t != null) GuiBatch.DrawTextureWithTexCoords(new Rect(r.x + 1f, r.y + 1f, 20f, 20f), t, new Rect(0f, flip ? 1f : 0f, 1f, flip ? -1f : 1f));
            if (over && e.type == EventType.MouseDown && e.button == 0) { e.Use(); AudioManager.Click(); return true; }
            return false;
        }

        private void DrawGuildRegister(WorldObject me, float y, GUIStyle centered, GUIStyle text, Vector2 mouse, Event e)
        {
            if (string.IsNullOrEmpty(me.Guild))
            {
                HudArt.Text(new Rect(6, y + 4, 188, 30), "Create a Guild", 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                if (ExaltButton(new Rect(12, y + 44, 176, 30), "Create " + GuildPrice, "button_buy", mouse, e, "fame_icon")) AskGuildName();
                return;
            }
            string name = me.Guild;
            HudArt.Text(new Rect(6, y + 4, 188, 22), RankName(Stat(me, StatsType.GuildRank)) + " of", 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            HudArt.Text(new Rect(6, y + 24, 188, 24), name, 20f, GuildGreen, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
            if (ExaltButton(new Rect(12, y + 56, 176, 30), "Renounce", "button_red", mouse, e))
                Confirm("Are you sure you want to quit:\n" + name, "Yes, I'll quit", () => host.Send(new GuildRemovePacket { Name = me.Name }));
        }

        private void DrawGuildWindowPanel(WorldObject me, float y, GUIStyle centered, GUIStyle text, Vector2 mouse, Event e, string title, Action open)
        {
            HudArt.Text(new Rect(6, y + 4, 188, 30), title, 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            if (string.IsNullOrEmpty(me.Guild)) { HudArt.Text(new Rect(8, y + 44, 184, 30), "Not In Guild", 20f, new Color32(0xE0, 0x40, 0x40, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain); return; }
            if (ExaltButton(new Rect(12, y + 44, 176, 30), "View", "button_primary", mouse, e)) open();
        }

        private const int NamePrice = 1000;

        private void DrawNameChanger(WorldObject me, float y, GUIStyle centered, GUIStyle text, Vector2 mouse, Event e)
        {
            bool named = Stat(me, StatsType.NameChosen) != 0;
            if (named)
            {
                HudArt.Text(new Rect(6, y + 4, 188, 22), "Your name is:", 18f, new Color32(0xB4, 0xB4, 0xB4, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain);
                HudArt.Text(new Rect(6, y + 24, 188, 28), me.Name, 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 14f);
            }
            else HudArt.Text(new Rect(6, y + 4, 188, 40), "Choose your name", 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 14f);
            bool click = named ? ExaltButton(new Rect(12, y + 58, 176, 30), "Change " + NamePrice, "button_buy", mouse, e, "gold_icon")
                               : ExaltButton(new Rect(12, y + 58, 176, 30), "Choose", "button_primary", mouse, e);
            if (click)
                AskText("Choose your name", 10, c => char.IsLetter(c) && c < 128, name => host.Send(new ChooseNamePacket { Name = name }));
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
