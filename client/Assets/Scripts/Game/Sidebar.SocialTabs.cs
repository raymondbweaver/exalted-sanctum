using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        public const string DiscoverableOption = "discoverable";
        private const int DiscoverPerPage = 40;
        private const float DiscoverRowH = 40f, DiscoverGap = 5f;
        private static readonly Color DiscoverGold = new Color32(0xFF, 0xB7, 0x41, 255);
        private static readonly Color DiscoverTitle = new Color32(0xEF, 0xA2, 0x4A, 255);
        private static readonly Color DiscoverClass = new Color32(0xB2, 0xB2, 0xB2, 255);
        private static readonly Color ToggleOff = new Color32(0x52, 0x15, 0x15, 255);
        private static readonly StatsType[] MaxedTypes = { StatsType.MaximumHP, StatsType.MaximumMP, StatsType.Attack, StatsType.Defense, StatsType.Speed, StatsType.Dexterity, StatsType.Vitality, StatsType.Wisdom };

        private const int SummonPowerMax = 9;

        private int discoverSent = -1;
        private int discoverPage;
        private float discoverScroll;
        private bool discoverSorted;
        private readonly List<WorldObject> discovered = new List<WorldObject>();
        private Comparison<WorldObject> discoverOrder, discoverArrival;
        private bool guildAsked;
        private GuildInfo guildTab;
        private string guildTabStatus = "";
        private float guildScroll;

        private void SyncDiscoverable()
        {
            int now = Options.Bool(DiscoverableOption, true) ? 1 : 0, icon = PickedIcon;
            if (now == discoverSent && icon == discoverIconSent) return;
            discoverSent = now;
            discoverIconSent = icon;
            host.Send(new DiscoverablePacket { Visible = now == 1, Icon = (short) icon });
        }

        internal static int MaxedCount(WorldObject o)
        {
            int n = 0;
            foreach (var s in MaxedTypes) if (CharacterStatColors.Maxed(o, s)) n++;
            if (Stat(o, StatsType.SummonPower) >= SummonPowerMax) n++;
            return n;
        }

        private void BuildDiscovered(WorldObject me)
        {
            discovered.Clear();
            foreach (var o in world.Players)
                if (o != me && o.Info != null && !string.IsNullOrEmpty(o.Name) && Stat(o, StatsType.Discoverable) > 0) discovered.Add(o);
            if (discoverArrival == null) discoverArrival = (a, b) => a.Id.CompareTo(b.Id);
            if (discoverOrder == null)
                discoverOrder = (a, b) =>
                {
                    int c = Stat(b, StatsType.Stars).CompareTo(Stat(a, StatsType.Stars));
                    if (c == 0) c = MaxedCount(b).CompareTo(MaxedCount(a));
                    return c != 0 ? c : string.Compare(a.Name, b.Name, StringComparison.Ordinal);
                };
            discovered.Sort(discoverSorted ? discoverOrder : discoverArrival);
        }

        private static void AtlasSprite(Rect r, string name, Color tint, bool mirror = false)
        {
            var sp = ExaltedSanctum.UI.UiAtlas.Get(name);
            if (sp == null) return;
            var t = sp.texture; var tr = sp.textureRect;
            var uv = new Rect(tr.x / t.width, tr.y / t.height, tr.width / t.width, tr.height / t.height);
            if (mirror) uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height);
            var old = GUI.color; GUI.color = old * tint;
            GuiBatch.DrawTextureWithTexCoords(r, t, uv);
            GUI.color = old;
        }

        private static void DiscoverTitleBar(Rect r)
        {
            var sp = ExaltedSanctum.UI.UiAtlas.Get("player_discovery_title");
            if (sp == null) { Fill(r, new Color32(0x5A, 0x5A, 0x5A, 255)); return; }
            var t = sp.texture; var tr = sp.textureRect;
            float side = 10f * 100f / sp.pixelsPerUnit, u = 10f / t.width;
            float x0 = tr.x / t.width, x1 = tr.xMax / t.width, y0 = tr.y / t.height, h = tr.height / t.height;
            GuiBatch.DrawTextureWithTexCoords(new Rect(r.x, r.y, side, r.height), t, new Rect(x0, y0, u, h));
            GuiBatch.DrawTextureWithTexCoords(new Rect(r.x + side, r.y, r.width - 2f * side, r.height), t, new Rect(x0 + u, y0, x1 - x0 - 2f * u, h));
            GuiBatch.DrawTextureWithTexCoords(new Rect(r.xMax - side, r.y, side, r.height), t, new Rect(x1 - u, y0, u, h));
        }

        private void DrawPlayingNowTab(WorldObject me, Rect p, Vector2 mouse, Event e, ref string tip, ref WorldObject hoverPlayer)
        {
            bool repaint = e.type == EventType.Repaint;
            bool visible = Options.Bool(DiscoverableOption, true);
            var status = new Rect(p.x + 8f, p.y + 88f, SocialW - 16f, 20f);
            if (repaint) DiscoverTitleBar(status);
            HudArt.Text(new Rect(status.x + 10f, status.y, 150f, 20f), "Your Status", 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 11f);
            var toggle = new Rect(status.xMax - 8f - 80f, status.center.y - 8f, 80f, 16f);
            HudArt.Text(new Rect(toggle.x - 66f, status.y, 60f, 20f), "Visible:", 12f, Color.white, TextAnchor.MiddleRight, HudArt.Look.Plain, 9f);
            if (repaint) AtlasSprite(toggle, visible ? "options_on" : "options_off", Color.white);
            HudArt.Text(new Rect(visible ? toggle.center.x : toggle.x, toggle.y, toggle.width / 2f, toggle.height), visible ? "ON" : "OFF", 16f, visible ? Color.white : ToggleOff, TextAnchor.MiddleCenter, HudArt.Look.Plain, 11f);
            if (e.type == EventType.MouseDown && e.button == 0 && toggle.Contains(mouse))
            {
                Options.SetBool(DiscoverableOption, !visible);
                AudioManager.Click(); e.Use();
                SyncDiscoverable();
                visible = !visible;
            }

            if (me != null) DrawDiscoverRow(new Rect(p.x + 12f, p.y + 113f, SocialW - 24f, DiscoverRowH), me, true, mouse, e, ref tip, ref hoverPlayer);

            BuildDiscovered(me);
            int count = discovered.Count + (visible ? 1 : 0);
            var avail = new Rect(p.x + 8f, p.y + 158f, SocialW - 16f, 20f);
            if (repaint) DiscoverTitleBar(avail);
            string where = Hud.IsRealm(AreaName) ? "Realm" : AreaName ?? "";
            HudArt.Text(new Rect(avail.x + 10f, avail.y, avail.width - 40f, 20f), "Available Players in <color=#ffb741>" + where + "</color> (<color=#ffb741>" + count + "</color>)",
                16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f);
            var sort = new Rect(avail.xMax - 6f - 20f, avail.y, 20f, 20f);
            bool overSort = sort.Contains(mouse);
            if (repaint)
            {
                if (overSort) Fill(sort, new Color(1f, 1f, 1f, 0.25f));
                AtlasSprite(sort, "icon_sort", Color.white);
            }
            if (overSort) tip = "Sort Item";
            if (overSort && e.type == EventType.MouseDown && e.button == 0) { discoverSorted = true; discoverPage = 0; discoverScroll = 0f; AudioManager.Click(); e.Use(); BuildDiscovered(me); }

            int pages = Math.Max(1, (discovered.Count + DiscoverPerPage - 1) / DiscoverPerPage);
            discoverPage = Mathf.Clamp(discoverPage, 0, pages - 1);
            var pager = new Rect(p.center.x - 120f, p.yMax - 8f - 40f, 240f, 40f);
            var view = new Rect(p.x + 8f, avail.yMax + 4f, SocialW - 16f, pager.y - 4f - avail.yMax - 4f);
            int first = discoverPage * DiscoverPerPage, onPage = Math.Min(DiscoverPerPage, discovered.Count - first);
            float content = DiscoverGap + onPage * (DiscoverRowH + DiscoverGap);
            if (view.Contains(mouse) && e.type == EventType.ScrollWheel) { discoverScroll += e.delta.y * 12f; e.Use(); }
            discoverScroll = Mathf.Clamp(discoverScroll, 0f, Mathf.Max(0f, content - view.height));
            float y = view.y + DiscoverGap - discoverScroll;
            for (int i = 0; i < onPage; i++)
            {
                var row = new Rect(view.x + 4f, y, view.width - 8f - 6f, DiscoverRowH);
                y += DiscoverRowH + DiscoverGap;
                var o = discovered[first + i];
                if (row.y < view.y || row.yMax > view.yMax) continue;
                DrawDiscoverRow(row, o, false, mouse, e, ref tip, ref hoverPlayer);
            }
            if (repaint) ExaltUi.Draw(new Rect(view.x, view.yMax - 16f, view.width, 16f), "Menus/scrollView_gradient_bottom", Color.white);

            float cy = pager.center.y;
            if (DiscoverPagerButton(new Rect(pager.center.x - 77f - 16f, cy - 14f, 32f, 28f), "1", null, false, mouse, e)) discoverPage = 0;
            if (DiscoverPagerButton(new Rect(pager.center.x - 45f - 13f, cy - 14f, 26f, 28f), null, "options_arrow", false, mouse, e)) discoverPage = Math.Max(0, discoverPage - 1);
            HudArt.Text(new Rect(pager.center.x - 20f, cy - 14f, 40f, 28f), (discoverPage + 1).ToString(), 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
            if (DiscoverPagerButton(new Rect(pager.center.x + 44f - 13f, cy - 14f, 26f, 28f), null, "options_arrow", true, mouse, e)) discoverPage = Math.Min(pages - 1, discoverPage + 1);
            if (DiscoverPagerButton(new Rect(pager.center.x + 78f - 16f, cy - 14f, 32f, 28f), pages.ToString(), null, false, mouse, e)) discoverPage = pages - 1;
        }

        private bool DiscoverPagerButton(Rect r, string label, string arrow, bool mirror, Vector2 mouse, Event e)
        {
            bool over = r.Contains(mouse);
            if (e.type == EventType.Repaint)
            {
                PfSlice(r, "button_secondary", 4, 4, 4, 8, Color.white);
                if (over) PfSlice(r, "button_hover", 4, 4, 4, 8, Color.white);
                if (arrow != null) AtlasSprite(new Rect(r.center.x - 4.8f, r.center.y - 8.4f - 1f, 9.6f, 16.8f), arrow, Color.white, mirror);
            }
            if (label != null) HudArt.Text(new Rect(r.x, r.y - 1f, r.width, r.height), label, 14f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 10f);
            if (over && e.type == EventType.MouseDown && e.button == 0) { e.Use(); AudioManager.Click(); discoverScroll = 0f; return true; }
            return false;
        }

        private void DrawDiscoverRow(Rect row, WorldObject o, bool own, Vector2 mouse, Event e, ref string tip, ref WorldObject hoverPlayer)
        {
            bool over = row.Contains(mouse);
            if (e.type == EventType.Repaint)
                PfSlice(row, "characters_list_normal", 64, 4, 4, 4, over ? new Color(0.96f, 0.96f, 0.96f, 0.70f) : new Color(1f, 1f, 1f, 0.70f * 0.75f));
            if (e.type == EventType.Repaint) Portrait(new Rect(row.x + 20f - 22f, row.center.y - 22f, 44f, 44f), o);
            string title = own ? ShownTitleOf(data, o) : "";
            string name = title.Length > 0 ? o.Name + " <color=#EFA24A>" + title + "</color>" : o.Name;
            HudArt.Text(new Rect(row.x + 48f, row.y + 2f, 138f, row.height - 4f), name, 14f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f, FontStyle.Normal, title.Length > 0);
            if (e.type == EventType.Repaint && o.Info != null)
                AtlasSprite(new Rect(row.x + 160f - 13f, row.center.y - 13f, 26f, 26f), "classIcon_" + o.Info.Type, DiscoverClass);
            HudArt.Text(new Rect(row.xMax - 53f - 32f, row.y + 18.8f - 10f, 32f, 20f), MaxedCount(o) + "/8", 16f, Color.white, TextAnchor.MiddleRight, HudArt.Look.Plain, 11f);
            if (e.type == EventType.Repaint) HudArt.Draw(new Rect(row.xMax - 32f - 18f, row.y + 9f, 18f, 16f), "character_classRank_star", StarColor(Stat(o, StatsType.Stars), data));
            var pick = new Rect(row.xMax - 30f, row.y, 30f, row.height);
            var picture = new Rect(row.xMax - 15f - 10f, row.center.y - 10f, 20f, 20f);
            int icon = own ? PickedIcon : Stat(o, StatsType.Discoverable);
            if (own && e.type == EventType.Repaint) HudArt.Sliced(pick, "options_field_02_right", pick.Contains(mouse) ? Color.white : new Color(0.9f, 0.9f, 0.9f));
            DrawDiscoveryIcon(picture, icon, e);
            if (own && pick.Contains(mouse) && e.type == EventType.MouseDown && e.button == 0) { pickIconOpen = !pickIconOpen; AudioManager.Click(); e.Use(); }
            if (DiscoveryIcons.Picture(icon) && picture.Contains(mouse)) { tip = DiscoveryIcons.Text(icon); return; }
            if (!over || own) return;
            hoverPlayer = o;
            if (e.type == EventType.MouseDown && e.button == 1) { OpenPlayerMenu(o); e.Use(); }
        }

        private bool GuildRowButtons(Rect row, WorldObject me, string who, int rank, bool self, bool online, Vector2 mouse, Event e, ref string tip)
        {
            int myRank = Stat(me, StatsType.GuildRank), up = NextRank(rank), down = PreviousRank(rank);
            bool promote = !self && MayChangeRank(myRank, rank, up), demote = !self && MayChangeRank(myRank, rank, down);
            bool whisper = !self && online;
            bool party = !self && online && (Stat(me, StatsType.Party) <= 0 || Stat(me, StatsType.PartyLeader) != 0);
            bool remove = self || myRank >= 20, mayRemove = self || rank < myRank;
            int count = (promote ? 1 : 0) + (demote ? 1 : 0) + (whisper ? 1 : 0) + (party ? 1 : 0) + (remove ? 1 : 0), at = 0;
            if (count == 0) return false;
            bool on = new Rect(SlotButton(row, 0, count).x, SlotButton(row, 0, count).y, count * 22f, 22f).Contains(mouse);
            if (promote && GuildButton(SlotButton(row, at++, count), "icon_arrow", false, mouse, e, "Promote", ref tip))
                Confirm("Are you sure you want to promote " + who + " to " + RankName(up) + " ?", "Promote", () => host.Send(new ChangeGuildRankPacket { Name = who, GuildRank = up }));
            if (demote && GuildButton(SlotButton(row, at++, count), "icon_arrow", true, mouse, e, "Demote", ref tip))
                Confirm("Are you sure you want to demote " + who + " to " + RankName(down) + " ?", "Demote", () => host.Send(new ChangeGuildRankPacket { Name = who, GuildRank = down }));
            if (whisper && GuildButton(SlotButton(row, at++, count), "icon_whisper", false, mouse, e, "Whisper", ref tip) && PrefillChat != null) PrefillChat("/tell " + who + " ");
            if (party && GuildButton(SlotButton(row, at++, count), "icon_heart", false, mouse, e, "Invite player to your party", ref tip)) host.Send(new PartyInvitePacket { Name = who });
            if (!remove) return on;
            var old = GUI.color;
            if (!mayRemove) GUI.color = old * new Color(1f, 1f, 1f, 0.4f);
            bool click = GuildButton(SlotButton(row, at, count), "icon_remove", false, mouse, e, self ? "Leave Guild" : "Remove Member", ref tip);
            GUI.color = old;
            if (!click || !mayRemove) return on;
            if (self) Confirm("Are you sure you want to quit:\n" + me.Guild, "Leave", () => host.Send(new GuildRemovePacket { Name = who }), "Leave Guild");
            else Confirm("Are you sure you want to remove " + who + " from the guild?", "Remove", () => host.Send(new GuildRemovePacket { Name = who }), "Remove " + who);
            return on;
        }

        private void DrawGuildTab(WorldObject me, Rect p, Vector2 mouse, Event e, ref string tip, ref FriendInfo tipFriend)
        {
            if (string.IsNullOrEmpty(me != null ? me.Guild : null))
            {
                HudArt.Text(new Rect(p.x + 18f, p.y + 90f, SocialW - 36f, 60f), "You are not in a guild.", 16f, SocialOff, TextAnchor.UpperCenter, HudArt.Look.Plain, 12f, FontStyle.Normal, true);
                return;
            }
            if (!guildAsked && CallApi != null)
            {
                guildAsked = true;
                guildTabStatus = "Loading...";
                CallApi((api, guid, pw) => api.ListGuildMembers(guid, pw, 50, 0), (result, error) =>
                {
                    guildTabStatus = error ?? "";
                    if (result != null) guildTab = (GuildInfo)result;
                });
            }
            var view = new Rect(p.x + 8f, p.y + 84f, SocialW - 16f, p.height - 92f);
            if (guildTab == null)
            {
                HudArt.Text(new Rect(view.x + 10f, view.y + 10f, view.width - 20f, 60f), guildTabStatus, 16f, SocialOff, TextAnchor.UpperCenter, HudArt.Look.Plain, 12f, FontStyle.Normal, true);
                return;
            }
            var g = guildTab;
            float rowH = FriendH, gap = 2f;
            float content = 60f + 4f + 20f + g.Members.Count * (rowH + gap) + 5f;
            if (view.Contains(mouse) && e.type == EventType.ScrollWheel) { guildScroll += e.delta.y * 12f; e.Use(); }
            guildScroll = Mathf.Clamp(guildScroll, 0f, Mathf.Max(0f, content - view.height));
            float y = view.y - guildScroll;
            var box = new Rect(view.center.x - 123f, y + 3f, 246f, 54f);
            if (box.y >= view.y - 54f && e.type == EventType.Repaint) ExaltUi.Slice(box, "Menus/shop_competition_back", 5, 5, 5, 5, PfScale, Color.white);
            if (box.y >= view.y)
            {
                HudArt.Text(new Rect(box.x, box.y + 2f, box.width, 30f), g.Name, 28f, new Color32(0x80, 0xFF, 0x00, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain, 14f);
                HudArt.Text(new Rect(box.x, box.y + 30f, box.width, 20f), g.TotalFame.ToString(), 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
            }
            y += 64f;
            if (y >= view.y) HudArt.Text(new Rect(view.x + 4f, y, 259f, 20f), "Guild Members (" + g.Members.Count + "/50)", 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 11f);
            y += 20f;
            var order = new List<GuildMemberInfo>(g.Members);
            int mine = order.FindIndex(m => me != null && string.Equals(m.Name, me.Name, StringComparison.OrdinalIgnoreCase));
            if (mine > 0) { var m0 = order[mine]; order.RemoveAt(mine); order.Insert(0, m0); }
            foreach (var m in order)
            {
                var row = new Rect(view.x + 4f, y, view.width - 8f, rowH);
                y += rowH + gap;
                bool self = me != null && string.Equals(m.Name, me.Name, StringComparison.OrdinalIgnoreCase);
                bool online = m.Online || self;
                if (row.y < view.y || row.yMax > view.yMax) continue;
                bool over = row.Contains(mouse);
                if (e.type == EventType.Repaint)
                {
                    if (online) PfSlice(row, "characters_list_normal", 64, 4, 4, 4, Color.white);
                    else PfSlice(row, "characters_list_inactive", 66, 4, 4, 4, Color.white);
                }
                ObjectInfo cls;
                if (m.ObjectType != 0 && data.Objects.TryGetValue(m.ObjectType, out cls) && e.type == EventType.Repaint)
                {
                    var sp = CharAnim.PortraitFor(sheets, data, cls, m.Skin, m.Tex1, m.Tex2);
                    if (sp != null) SocialFace(new Rect(row.x + 4f, row.center.y - 16f, 32f, 32f), sp, online);
                }
                var rank = new Rect(row.x + 44f, row.center.y - 10f, 20f, 20f);
                HudArt.Draw(rank, "icon_guild_" + (m.Rank >= 40 ? 40 : m.Rank >= 30 ? 30 : m.Rank >= 20 ? 20 : m.Rank >= 10 ? 10 : 0));
                Color nameColor = !online ? FriendOffline : FriendInMyParty(m.Name) != null ? FriendInParty : FriendOnline;
                HudArt.Text(new Rect(row.x + 67f, row.y + 1f, row.width - 72f, rowH - 2f), m.Name, 18f, nameColor, TextAnchor.MiddleLeft, HudArt.Look.Plain, 12f);
                bool onButton = GuildRowButtons(row, me, m.Name, m.Rank, self, online, mouse, e, ref tip);
                if (rank.Contains(mouse)) tip = RankName(m.Rank);
                else if (over && !onButton) tipFriend = new FriendInfo { Name = m.Name, Online = online, LastLogin = m.LastLogin };
            }
            if (e.type == EventType.Repaint) ExaltUi.Draw(new Rect(view.x, view.yMax - 16f, view.width, 16f), "Menus/scrollView_gradient_bottom", Color.white);
        }

    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
