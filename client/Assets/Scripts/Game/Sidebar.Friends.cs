using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        public const string TradeFriendsOption = "tradeFriendsOnly";
        public const string WhisperFriendsOption = "chatFriend";

        private const float SocialW = 295f, SocialTop = 100f, SocialBottom = 40f, InviteH = 38f, FriendH = 32f;
        private static readonly Color SocialOff = new Color32(0x7B, 0x7C, 0x7D, 255);
        private static readonly string[] SocialTabs = { "Playing Now", "Friends", "Guild" };
        private static readonly Color FriendOffline = new Color32(0xCC, 0xCC, 0xCC, 255), FriendOnline = new Color32(0x00, 0xFF, 0x00, 255),
            FriendInParty = new Color32(0xE6, 0xCD, 0xFF, 255);

        private bool socialOpen, friendFilterFocus, friendsBusy;
        private int socialTab;
        private List<FriendInfo> friends = new List<FriendInfo>(), friendInvites = new List<FriendInfo>();
        private string friendFilter = "", friendsError = "";
        private float friendsPollAt, friendsScroll;
        private int friendOptionsSent = -1;
        private const float FriendNoteH = 69f, NoteSavePace = 1.5f;
        private const int NoteLimit = 100;
        private string noteFor, noteText = "", noteBefore = "";
        private float noteSaveAt;
        private Rect noteRow;

        public bool SocialOpen { get { return socialOpen; } }
        public bool HasFriendInvites { get { return friendInvites.Count > 0; } }

        public void ToggleSocial()
        {
            socialOpen = !socialOpen;
            friendFilterFocus = false;
            HideNoteEditor();
            if (!socialOpen) return;
            partyOpen = false;
            socialTab = 0;
            friendsPollAt = 0f;
            discoverSorted = false; discoverPage = 0; discoverScroll = 0f; guildAsked = false; guildScroll = 0f; pickIconOpen = false;
        }

        private static Rect SocialRect { get { return new Rect(-(UnityEngine.Screen.width - PixelWidth) / Scale + 4f, SocialTop, SocialW, Height - SocialTop - SocialBottom); } }

        private void FriendsTick()
        {
            if (CallApi == null || friendsBusy || Time.unscaledTime < friendsPollAt) return;
            PollFriends();
        }

        private void PollFriends()
        {
            friendsBusy = true;
            bool list = socialOpen;
            CallApi((api, guid, pw) => new object[] { list ? api.GetFriends(guid, pw) : null, api.GetFriendRequests(guid, pw) }, (result, error) =>
            {
                friendsBusy = false;
                friendsPollAt = Time.unscaledTime + (socialOpen ? 10f : 30f);
                if (error != null) { friendsError = error; return; }
                var r = (object[])result;
                if (r[0] != null) friends = (List<FriendInfo>)r[0];
                friendInvites = (List<FriendInfo>)r[1];
                friendsError = "";
            });
        }

        private void FriendCall(string action, string name, string done)
        {
            if (CallApi == null) return;
            CallApi((api, guid, pw) => api.FriendAction(guid, pw, action, name), (result, error) =>
            {
                string failed = error ?? (string)result;
                if (failed != null) { friendErrorText = failed; sendInviteOpen = false; friendActionDo = null; }
                else if (done != null) Hud.AddToast(done, new Color32(0x62, 0xE0, 0x30, 255));
                friendsPollAt = 0f;
            });
        }

        internal void AddFriend(string name)
        {
            FriendCall("requestFriend", name, "Friend request sent");
        }

        private void SyncFriendOptions()
        {
            bool trade = Options.Bool(TradeFriendsOption, false), whisper = Options.Bool(WhisperFriendsOption, false);
            int now = (trade ? 1 : 0) | (whisper ? 2 : 0);
            if (now == friendOptionsSent) return;
            friendOptionsSent = now;
            host.Send(new FriendOptionsPacket { TradeFriendsOnly = trade, WhisperFriendsOnly = whisper });
        }

        private bool FriendPartyInvite(string myName)
        {
            if (partyInfo == null || partyInfo.Mine == null) return false;
            return partyInfo.AllowInvites || partyInfo.Members.Exists(m => m.Leader && string.Equals(m.Name, myName, StringComparison.OrdinalIgnoreCase));
        }

        private PartyPerson FriendInMyParty(string name)
        {
            if (partyInfo == null || partyInfo.Mine == null) return null;
            return partyInfo.Members.Find(m => string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        private string socialMe = "";

        private bool FriendMatches(FriendInfo f)
        {
            return friendFilter.Length == 0 || f.Name.IndexOf(friendFilter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void DrawSocialPanel(WorldObject me, GUIStyle text, Vector2 mouse, Event e)
        {
            SyncFriendOptions();
            SyncDiscoverable();
            FriendsTick();
            if (!socialOpen) return;
            socialMe = me != null ? me.Name ?? "" : "";
            var p = SocialRect;
            bool over = p.Contains(mouse) || pickIconOpen && socialTab == 0 && PickIconRect.Contains(mouse);
            if (over) KeyboardMouseInput.Dragging = true;
            string tip = null;
            FriendInfo tipFriend = null;
            if (e.type == EventType.Repaint) PfSlice(p, "side_back", 43, 66, 43, 17, Color.white);
            HudArt.Text(new Rect(p.x + (SocialW - 240f) / 2f, p.y + 8f, 240f, 36f), "Social", 28f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);

            float tabW = (SocialW - 16f - 4f) / 3f;
            for (int i = 0; i < SocialTabs.Length; i++)
            {
                var tab = new Rect(p.x + 8f + i * (tabW + 2f), p.y + 48f, tabW, 32f);
                if (e.type == EventType.Repaint) PfSlice(tab, i == socialTab ? "tab_on" : "tab_off", 4, 4, 4, 9, Color.white);
                HudArt.Text(new Rect(tab.x, tab.y - 1f, tab.width, tab.height), SocialTabs[i], 18f, i == socialTab ? Color.white : SocialOff, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
                if (e.type == EventType.MouseDown && e.button == 0 && tab.Contains(mouse)) { socialTab = i; friendFilterFocus = false; HideNoteEditor(); e.Use(); }
            }
            var back = new Rect(p.x + 8f, p.y + 80f, SocialW - 16f, p.height - 88f);
            if (e.type == EventType.Repaint) PfSlice(back, "side_list_back", 5, 1, 5, 5, Color.white);
            WorldObject card = null;
            if (socialTab == 0) DrawPlayingNowTab(me, p, mouse, e, ref tip, ref card);
            else if (socialTab == 2) DrawGuildTab(me, p, mouse, e, ref tip, ref tipFriend);
            else DrawFriendsTab(p, mouse, e, ref tip, ref tipFriend);
            if (pickIconOpen && socialTab == 0) DrawPickIcon(mouse, e, ref tip);

            if (tipFriend != null) DrawFriendTooltip(tipFriend, mouse);
            else if (tip != null && socialTab == 0) DrawVaultTip(tip, mouse, 220f);
            else if (tip != null) DrawTip(tip, mouse, text);
            else if (card != null && menuFor == null) DrawPlayerTooltip(card, mouse, text);
            if (e.type == EventType.MouseDown && !over && mouse.x < 0f && !ModalOpen && menuFor == null && !menuBox.Contains(mouse))
            {
                socialOpen = false; friendFilterFocus = false;
                HideNoteEditor();
                KeyboardMouseInput.Dragging = true;
                e.Use();
            }
        }

        private void DrawFriendsTab(Rect p, Vector2 mouse, Event e, ref string tip, ref FriendInfo tipFriend)
        {
            if (noteFor != null)
            {
                if (e.type == EventType.MouseDown && !noteRow.Contains(mouse)) HideNoteEditor();
                else if (e.type == EventType.KeyDown)
                {
                    if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { HideNoteEditor(); e.Use(); }
                    else if (e.keyCode == KeyCode.Escape) { noteText = noteBefore; HideNoteEditor(); e.Use(); }
                    else TypeInto(e, ref noteText, NoteLimit, null, false);
                }
            }
            var filter = new Rect(p.x + SocialW / 2f - 128f, p.y + 84f, 256f, 32f);
            var add = new Rect(filter.x + 2f, filter.y + 2f, 28f, 30f);
            bool overAdd = add.Contains(mouse);
            if (e.type == EventType.Repaint)
            {
                PfSlice(add, "button_primary", 4, 4, 4, 8, Color.white);
                if (overAdd) PfSlice(add, "button_hover", 4, 4, 4, 8, Color.white);
            }
            HudArt.Draw(new Rect(add.center.x - 8f, add.center.y - 9f, 16f, 16f), "button_add_icon");
            if (overAdd) tip = "Add Friend";
            if (overAdd && e.type == EventType.MouseDown && e.button == 0)
            {
                e.Use(); AudioManager.Click(); friendFilterFocus = false;
                OpenSendInvitation();
            }
            var input = new Rect(filter.x + 34f, filter.y, 222f, 32f);
            if (e.type == EventType.Repaint) ExaltUi.Slice(input, "Menus/shop_competition_back", 5, 5, 5, 5, PfScale, new Color32(0x80, 0x80, 0x80, 255));
            HudArt.Draw(new Rect(input.x + 5f, input.y + 6f, 20f, 20f), "icon_search");
            string shown = friendFilterFocus ? WithCaret(friendFilter) : friendFilter;
            HudArt.Text(new Rect(input.x + 26f, input.y + 1f, input.width - 36f, input.height - 2f), shown.Length == 0 ? "Filter" : shown, 16f,
                shown.Length == 0 ? new Color(1f, 1f, 1f, 0.5f) : Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f);
            if (e.type == EventType.MouseDown && e.button == 0)
            {
                if (input.Contains(mouse)) { friendFilterFocus = true; e.Use(); }
                else friendFilterFocus = false;
            }
            if (friendFilterFocus && e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { friendFilterFocus = false; e.Use(); }
                else TypeInto(e, ref friendFilter, 10, char.IsLetter, false);
            }

            var view = new Rect(p.x + 8f, p.y + 120f, SocialW - 16f, p.height - 128f);
            if (view.Contains(mouse) && e.type == EventType.ScrollWheel) { friendsScroll += e.delta.y * 12f; e.Use(); }
            var invites = friendInvites.FindAll(FriendMatches);
            var list = friends.FindAll(FriendMatches);
            list.Sort((a, b) => a.Online != b.Online ? (a.Online ? -1 : 1) : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            float rowW = view.width - 10f - 10f;
            float content = 5f + 16f + 2f + Math.Max(1, invites.Count) * (InviteH + 2f) + 5f + 16f + 2f + Math.Max(1, list.Count) * (FriendH + 2f) + 5f;
            if (noteFor != null && list.Exists(f => f.Name == noteFor)) content += FriendNoteH - FriendH;
            friendsScroll = Mathf.Clamp(friendsScroll, 0f, Mathf.Max(0f, content - view.height));
            float friendsMax = Mathf.Max(0f, content - view.height);
            if (friendsMax > 0f)
            {
                var track = new Rect(view.xMax - 10f, view.y + 6f, 5f, view.height - 12f);
                float hl = Mathf.Max(10f, track.height * view.height / content);
                friendsScroll = ScrollDrag.Update("friends", track, ScrollDrag.Handle(track, hl, friendsScroll, friendsMax, true), friendsScroll, friendsMax, view.height, true, mouse);
                var grip = ScrollDrag.Handle(track, hl, friendsScroll, friendsMax, true);
                if (e.type == EventType.Repaint) Fill(grip, ScrollDrag.Tint("friends", grip, true, mouse));
            }
            float y = view.y + 5f - friendsScroll, x = view.x + 5f;

            SectionLabel(view, x, ref y, "Invitations (" + friendInvites.Count + ")");
            if (invites.Count == 0) EmptyLine(view, x, ref y, InviteH, friendsError.Length > 0 ? friendsError : "No invitations.");
            foreach (var f in invites)
            {
                var row = new Rect(x, y, rowW, InviteH);
                y += InviteH + 2f;
                if (row.y < view.y || row.yMax > view.yMax) continue;
                DrawInviteSlot(row, f, mouse, e, ref tip, ref tipFriend);
            }
            y += 5f - 2f;
            SectionLabel(view, x, ref y, "Friends (" + friends.Count + ")");
            if (list.Count == 0) EmptyLine(view, x, ref y, FriendH, "No friends. Invite people to your friends list!");
            foreach (var f in list)
            {
                float h = f.Name == noteFor ? FriendNoteH : FriendH;
                var row = new Rect(x, y, rowW, h);
                y += h + 2f;
                if (f.Name == noteFor) noteRow = row;
                if (row.y < view.y || row.yMax > view.yMax) continue;
                DrawFriendSlot(row, f, mouse, e, ref tip, ref tipFriend);
            }
            if (e.type == EventType.Repaint) ExaltUi.Draw(new Rect(view.x, view.yMax - 16f, view.width, 16f), "Menus/scrollView_gradient_bottom", Color.white);
        }

        private static void SectionLabel(Rect view, float x, ref float y, string label)
        {
            if (y >= view.y && y + 16f <= view.yMax) HudArt.Text(new Rect(x, y, 250f, 16f), label, 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            y += 16f + 2f;
        }

        private static void EmptyLine(Rect view, float x, ref float y, float h, string line)
        {
            if (y >= view.y && y + h <= view.yMax)
                HudArt.Text(new Rect(x, y, view.width - 20f, h), line, 16f, SocialOff, TextAnchor.MiddleLeft, HudArt.Look.Plain, 11f, FontStyle.Normal, true);
            y += h + 2f;
        }

        private void FriendHead(Rect row, FriendInfo f)
        {
            ObjectInfo cls;
            if (f.ObjectType != 0 && data.Objects.TryGetValue(f.ObjectType, out cls))
            {
                var sp = CharAnim.PortraitFor(sheets, data, cls, -1, 0, 0);
                if (sp != null) SocialFace(new Rect(row.x + 4f, row.center.y - 16f, 32f, 32f), sp, f.Online);
            }
            Color nameColor = !f.Online ? FriendOffline : FriendInMyParty(f.Name) != null ? FriendInParty : FriendOnline;
            HudArt.Text(new Rect(row.x + 48f, row.center.y - 15f + 2f, 120f, 30f), f.Name, 18f, nameColor, TextAnchor.MiddleLeft, HudArt.Look.Plain, 12f);
        }

        private static readonly Dictionary<Texture2D, Texture2D> greyFaces = new Dictionary<Texture2D, Texture2D>();

        private static void SocialFace(Rect r, Sprite sp, bool online)
        {
            var tex = sp.texture;
            if (!online)
            {
                Texture2D grey;
                if (!greyFaces.TryGetValue(tex, out grey))
                {
                    grey = null;
                    if (tex.isReadable)
                    {
                        var px = tex.GetPixels32();
                        for (int i = 0; i < px.Length; i++)
                        {
                            byte l = (byte)Mathf.RoundToInt(0.299f * px[i].r + 0.587f * px[i].g + 0.114f * px[i].b);
                            px[i] = new Color32(l, l, l, px[i].a);
                        }
                        grey = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false) { filterMode = tex.filterMode, wrapMode = TextureWrapMode.Clamp };
                        grey.SetPixels32(px);
                        grey.Apply(false, true);
                    }
                    greyFaces[tex] = grey;
                }
                if (grey != null) tex = grey;
            }
            GuiBatch.DrawTexture(r, tex, ScaleMode.ScaleToFit);
        }

        private static Rect SlotButton(Rect row, int fromRight, int count)
        {
            return new Rect(row.xMax - 5f - (count - fromRight) * 22f, row.center.y - 11f, 22f, 22f);
        }

        private void DrawInviteSlot(Rect row, FriendInfo f, Vector2 mouse, Event e, ref string tip, ref FriendInfo tipFriend)
        {
            bool over = row.Contains(mouse);
            if (e.type == EventType.Repaint) PfSlice(row, !f.Online ? "characters_list_invite_inactive" : over ? "characters_list_invite_active" : "characters_list_invite", 15, 4, 7, 4, Color.white);
            FriendHead(row, f);
            string name = f.Name;
            bool party = FriendPartyInvite(socialMe);
            int count = party ? 4 : 3, at = 0;
            var shown = new List<string>();
            if (party)
            {
                shown.Add("Party");
                if (GuildButton(SlotButton(row, at++, count), "icon_heart", false, mouse, e, "Invite player to your party", ref tip)) host.Send(new PartyInvitePacket { Name = name });
            }
            shown.Add("Accept");
            if (GuildButton(SlotButton(row, at++, count), "icon_accept", false, mouse, e, "Accept", ref tip)) FriendCall("acceptRequest", name, null);
            shown.Add("Remove");
            if (GuildButton(SlotButton(row, at++, count), "icon_remove", false, mouse, e, "Reject", ref tip)) FriendCall("rejectRequest", name, null);
            shown.Add("Block");
            if (GuildButton(SlotButton(row, at, count), "icon_ignore", false, mouse, e, "Block", ref tip))
                OpenFriendAction("Block this person", "Are you sure you want to block this person forever?", "Block",
                    () => FriendCall("blockRequest", name, "Invitations and messages from this player are now blocked."));
            if (over && tip == null && mouse.x < row.xMax - 5f - count * 22f) tipFriend = f;
        }

        private void DrawFriendSlot(Rect slot, FriendInfo f, Vector2 mouse, Event e, ref string tip, ref FriendInfo tipFriend)
        {
            var row = new Rect(slot.x, slot.y, slot.width, FriendH);
            bool over = row.Contains(mouse);
            if (e.type == EventType.Repaint)
            {
                if (f.Online) PfSlice(row, "characters_list_normal", 64, 4, 4, 4, Color.white);
                else PfSlice(row, "characters_list_inactive", 66, 4, 4, 4, Color.white);
            }
            FriendHead(row, f);
            string name = f.Name;
            if (name == noteFor) DrawNoteEditor(slot);
            bool party = FriendPartyInvite(socialMe);
            var member = f.Online ? FriendInMyParty(name) : null;
            int count = 2 + (f.Online ? 1 : 0) + (member != null ? 1 : 0) + (party ? 1 : 0), at = 0;
            var shown = new List<string>();
            if (f.Online)
            {
                shown.Add("Whisper");
                if (GuildButton(SlotButton(row, at++, count), "icon_whisper", false, mouse, e, "Whisper", ref tip) && PrefillChat != null) PrefillChat("/tell " + name + " ");
            }
            if (member != null)
            {
                shown.Add("Join");
                JoinMemberButton(SlotButton(row, at++, count), member, mouse, e);
            }
            if (party)
            {
                shown.Add("Party");
                if (GuildButton(SlotButton(row, at++, count), "icon_heart", false, mouse, e, "Invite player to your party", ref tip)) host.Send(new PartyInvitePacket { Name = name });
            }
            shown.Add("Note");
            if (GuildButton(SlotButton(row, at++, count), "icon_note", false, mouse, e, "Add a note", ref tip))
            {
                bool wasOpen = name == noteFor;
                HideNoteEditor();
                if (!wasOpen) OpenNoteEditor(f);
            }
            shown.Add("Remove");
            if (GuildButton(SlotButton(row, at, count), "icon_remove", false, mouse, e, "Remove friend", ref tip))
                OpenFriendAction("Remove Friend", string.Format("Are you sure you want to remove {0} from your friend list?", name), "Remove friend",
                    () => FriendCall("removeFriend", name, null));
            if (over && tip == null && mouse.x < row.xMax - 5f - count * 22f) tipFriend = f;
        }

        private void OpenNoteEditor(FriendInfo f)
        {
            noteFor = f.Name;
            noteText = noteBefore = f.Note ?? "";
            friendFilterFocus = false;
        }

        private void HideNoteEditor()
        {
            if (noteFor == null) return;
            string name = noteFor;
            noteFor = null;
            if (noteText == noteBefore) return;
            string note = noteText.Replace("\\", "").Replace("<", "").Replace(">", "");
            var f = friends.Find(x => x.Name == name);
            if (f != null) f.Note = note;
            if (CallApi == null || Time.unscaledTime < noteSaveAt) return;
            noteSaveAt = Time.unscaledTime + NoteSavePace;
            CallApi((api, guid, pw) => api.SetFriendNote(guid, pw, name, note), (result, error) =>
            {
                string failed = error ?? (string)result;
                if (failed != null) friendErrorText = failed;
            });
        }

        private void DrawNoteEditor(Rect slot)
        {
            var field = new Rect(slot.x, slot.y + FriendH, slot.width, 23.43f);
            if (Event.current.type == EventType.Repaint)
            {
                DeathUi.Sliced(field, "attributes_stats_list_dynamic", new Color32(0x15, 0x15, 0x15, 255));
                var icon = HudArt.Texture("icon_note");
                if (icon != null) GuiBatch.DrawTexture(new Rect(field.center.x - 121.3f - 7.5f, field.center.y - 7.5f, 15f, 15f), icon, ScaleMode.ScaleToFit, true, 0f, new Color(1f, 1f, 1f, 0x94 / 255f), 0f, 0f);
            }
            var area = new Rect(field.x + 18.4f, field.y + 5.3f, field.width - 28.4f, field.height - 7f);
            bool empty = noteText.Length == 0;
            HudArt.Text(area, empty ? "Note" : WithCaret(noteText), 16f, empty ? new Color(1f, 1f, 1f, 0.5f) : Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f);
            HudArt.Text(new Rect(field.x, field.yMax, field.width, 16.21f), noteText.Length + "/" + NoteLimit, 14f, new Color(1f, 1f, 1f, 0.5f), TextAnchor.MiddleRight, HudArt.Look.Plain, 10f);
        }

        private void DrawFriendTooltip(FriendInfo f, Vector2 mouse)
        {
            string line = FriendLastSeen(f, DateTime.UtcNow);
            string note = f.Note ?? "";
            float noteH = note.Length > 0 ? HudArt.Height(note, 16f, 234f - 45f) + 16f : 0f;
            float infoH = line.Length > 0 ? 32f : 0f;
            var r = new Rect(mouse.x + 10f, mouse.y + 20f, 234f, 36f + infoH + noteH);
            if (r.yMax > Height - 4f) r.y = Height - 4f - r.height;
            Fill(r, new Color32(0x2D, 0x2D, 0x2D, 255));
            Fill(new Rect(r.x, r.y, r.width, 36f), new Color32(0x22, 0x22, 0x24, 255));
            HudArt.Text(new Rect(r.x + 16f, r.y + 8f, r.width - 32f, 22f), f.Name, 18f, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain, 12f);
            if (line.Length > 0)
                HudArt.Text(new Rect(r.x + 16f, r.y + 42f, r.width - 32f, 20f), line, 16f, new Color32(0x6C, 0x6C, 0x6C, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain, 12f);
            if (noteH > 0f)
            {
                var n = new Rect(r.x, r.y + 36f + infoH, r.width, noteH);
                Fill(n, new Color32(0x39, 0x39, 0x39, 255));
                var icon = HudArt.Texture("icon_note");
                if (icon != null) GuiBatch.DrawTexture(new Rect(n.x + 19.75f - 7.5f, n.y + 13.05f - 7.5f, 15f, 15f), icon, ScaleMode.ScaleToFit, true, 0f, new Color32(0xCC, 0xCC, 0xCC, 255), 0f, 0f);
                HudArt.Text(new Rect(n.x + 29f, n.y + 8f, n.width - 45f, noteH - 16f), note, 16f, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.UpperLeft, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
            }
            HudArt.Sliced(new Rect(r.x - 5f, r.y - 5f, r.width + 13f, r.height + 16f), "tooltip_shadow");
            HudArt.Sliced(new Rect(r.x - 2f, r.y - 5f, r.width + 6f, r.height + 10f), "tooltip_small_normal");
        }

        internal static string FriendLastSeen(FriendInfo f, DateTime nowUtc)
        {
            if (f.Online || f.LastLogin == DateTime.MinValue) return "";
            return "Last Seen: " + FriendAgo(nowUtc - f.LastLogin) + " ago!";
        }

        internal static string FriendAgo(TimeSpan t)
        {
            int total = (int)t.TotalSeconds, d = t.Days, h = t.Hours, m = t.Minutes;
            Func<int, string, string, string> n = (v, one, many) => v + (v > 1 ? many : one);
            if (total < 86400)
            {
                if (total < 3600) return total < 60 ? "less than a minute" : n(m, " minute", " minutes");
                return m == 0 ? n(h, " hour", " hours") : n(h, " hour", " hours") + " and " + n(m, " minute", " minutes");
            }
            if (h == 0 && m == 0) return n(d, " day", " days");
            if (m == 0) return n(d, " day", " days") + ", " + n(h, " hour", " hours");
            return n(d, " day", " days") + ", " + n(h, " hour", " hours") + " and " + n(m, " minute", " minutes");
        }

        private bool sendInviteOpen;
        private string sendInviteName = "";
        private string friendActionTitle, friendActionText, friendActionButton;
        private Action friendActionDo;

        private string friendErrorText;

        private bool FriendPopupOpen { get { return sendInviteOpen || friendActionDo != null || friendErrorText != null; } }

        private void OpenSendInvitation() { sendInviteOpen = true; sendInviteName = ""; friendActionDo = null; }

        private void OpenFriendAction(string title, string text, string button, Action act)
        {
            friendActionTitle = title; friendActionText = text; friendActionButton = button; friendActionDo = act; sendInviteOpen = false;
        }

        private void DrawFriendPopup(Vector2 mouse, Event e)
        {
            if (friendErrorText != null) DrawFriendError(mouse, e);
            else if (sendInviteOpen) DrawSendInvitation(mouse, e);
            else if (friendActionDo != null) DrawFriendAction(mouse, e);
        }

        private void DrawFriendError(Vector2 mouse, Event e)
        {
            var w = Centred(400f, 200f);
            ExaltPopup(w, "Friends List Error", 32f);
            HudArt.Text(new Rect(w.x + 20f, w.y + 43f + 4f, w.width - 40f, 102.6f), friendErrorText, 18f, new Color32(0xCC, 0xCC, 0xCC, 255),
                TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f, FontStyle.Normal, true);
            bool ok = ExaltButton(new Rect(w.center.x - 70f, w.yMax - 35f - 16f, 140f, 32f), "OK", "button_primary", mouse, e);
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)) { ok = true; e.Use(); }
            if (ok) friendErrorText = null;
        }

        private void DrawSendInvitation(Vector2 mouse, Event e)
        {
            var w = Centred(300f, 160f);
            ExaltPopup(w, "Send Invitation", 32f);
            bool close = ExaltButton(new Rect(w.xMax - 22f - 13.67f, w.y + 22f - 15f, 27.33f, 30f), "X", "button_red", mouse, e);
            var field = new Rect(w.x + 20f, w.y + 72f - 20f, w.width - 40f, 40f);
            HudArt.Sliced(field, "attributes_stats_list");
            var area = new Rect(field.x + 10f, field.y + 6.5f, field.width - 20f, field.height - 13f);
            if (sendInviteName.Length == 0) HudArt.Text(area, "Account name", 16f, new Color(1f, 1f, 1f, 0.5f), TextAnchor.MiddleLeft, HudArt.Look.Plain);
            else HudArt.Text(area, WithCaret(sendInviteName), 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            bool send = ExaltButton(new Rect(w.center.x - 95f, w.yMax - 35f - 16f, 190f, 32f), "Send", "button_primary", mouse, e);
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { close = true; e.Use(); }
            else if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)) { send = true; e.Use(); }
            else TypeInto(e, ref sendInviteName, 10, char.IsLetter, false);
            if (close) sendInviteOpen = false;
            else if (send && sendInviteName.Trim().Length > 0) { sendInviteOpen = false; AddFriend(sendInviteName.Trim()); }
        }

        private void DrawFriendAction(Vector2 mouse, Event e)
        {
            var w = Centred(400f, 200f);
            ExaltPopup(w, friendActionTitle, 32f);
            HudArt.Text(new Rect(w.x + 20f, w.y + 43f + 4f, w.width - 40f, 102.6f), friendActionText, 18f, new Color32(0xCC, 0xCC, 0xCC, 255),
                TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f, FontStyle.Normal, true);
            bool act = ExaltButton(new Rect(w.center.x - 75f - 70f, w.yMax - 35f - 16f, 140f, 32f), friendActionButton, "button_primary", mouse, e);
            bool close = !act && ExaltButton(new Rect(w.center.x + 75f - 70f, w.yMax - 35f - 16f, 140f, 32f), "Close", "button_red", mouse, e);
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { close = true; e.Use(); }
            if (act) { var a = friendActionDo; friendActionDo = null; a(); }
            else if (close) friendActionDo = null;
        }

    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
