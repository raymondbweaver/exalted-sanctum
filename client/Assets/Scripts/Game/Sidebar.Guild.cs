using System;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {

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
            bool closeClicked = Clicked(close, mouse, e);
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
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
