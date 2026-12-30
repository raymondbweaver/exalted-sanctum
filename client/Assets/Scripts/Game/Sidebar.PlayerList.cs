using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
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
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
