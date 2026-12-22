using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const float PfW = 340f, PfH = 460f, PfTop = 80f, PfScale = 100f / 150f;

        private static readonly string[] PfActivities = { "Dungeons", "Realm", "Other" };
        private static readonly string[] PfPrivacy = { "Public", "Private" };
        private const byte PfPublic = 0;
        private const int PfMinSize = 2, PfMaxSize = 50, PfMaxPower = 2000, PfPerPage = 6;
        private const float PfCreateLock = 10f;
        private const string PfServer = "Local";

        private bool partyOpen;
        private int partyTab;
        private PartyInfoPacket partyInfo;
        private List<PartyEntry> partyBrowse = new List<PartyEntry>();
        private float partyPollAt;
        private int partyField;
        private string partyFilter = "", partyDescription = "", partyAddName = "", partyPower = "0";
        private int partyPage, partyInfoScroll;
        private int formActivity, formPrivacy, formMaxed, formSize = PfMinSize;
        private bool formAllowInvites;
        private float partyCreatedAt = -100f;
        private string partyFilterShown = "";
        private string pfTip;

        public bool PartyFinderOpen { get { return partyOpen; } }

        public void TogglePartyFinder()
        {
            partyOpen = !partyOpen;
            partyField = 0;
            if (!partyOpen) return;
            socialOpen = false;
            partyTab = partyInfo != null && (partyInfo.Mine != null || partyInfo.Invitations.Count > 0) ? 2 : 0;
            partyPollAt = 0f;
        }

        public void OnPartyInfo(PartyInfoPacket p)
        {
            if (partyOpen && p.Mine != null && (partyInfo == null || partyInfo.Mine == null)) partyTab = 2;
            partyInfo = p;
            if (p.HasBrowse) partyBrowse = p.Browse;
        }

        private void PartyTick()
        {
            if (Time.unscaledTime < partyPollAt) return;
            partyPollAt = Time.unscaledTime + (partyOpen ? 2f : 5f);
            host.Send(new PartyActionPacket { Action = partyOpen && partyTab == 0 ? PartyActions.Browse : PartyActions.Refresh });
        }

        private static Rect PfPanel { get { return new Rect(-(UnityEngine.Screen.width - PixelWidth) / Scale + 4f, PfTop, PfW, PfH); } }

        private static void PfSlice(Rect r, string name, float left, float top, float right, float bottom, Color tint)
        {
            ExaltUi.Slice(r, "Menus/" + name, left, top, right, bottom, PfScale, tint);
        }

        private static Color PfDim(bool on) { return on ? Color.white : new Color(1f, 1f, 1f, 0.45f); }

        private bool PfButton(Rect r, string label, bool enabled, bool primary, Vector2 mouse, Event e, GUIStyle text, int size = 14)
        {
            bool over = enabled && r.Contains(mouse);
            if (e.type == EventType.Repaint)
            {
                PfSlice(r, primary ? "button_primary" : "button_secondary", 4, 4, 4, 8, PfDim(enabled));
                if (over) PfSlice(r, "button_hover", 4, 4, 4, 8, Color.white);
            }
            PlainLabel(r, label, new GUIStyle(text) { fontSize = size, alignment = TextAnchor.MiddleCenter }, PfDim(enabled));
            if (over && e.type == EventType.MouseDown && e.button == 0) { e.Use(); partyField = 0; AudioManager.Click(); return true; }
            return false;
        }

        private bool PfSquare(Rect r, string icon, string tip, Vector2 mouse, Event e, float iconSize = 20f, bool mirror = false, bool enabled = true)
        {
            bool over = r.Contains(mouse);
            if (e.type == EventType.Repaint)
            {
                var t = ExaltUi.Tex(icon);
                var ir = new Rect(r.center.x - iconSize / 2f, r.center.y - iconSize / 2f, iconSize, iconSize);
                var old = GUI.color; GUI.color = !enabled ? new Color(0.5f, 0.5f, 0.5f, 0.45f) : over ? Color.white : new Color(0.82f, 0.82f, 0.82f);
                if (t != null) GuiBatch.DrawTextureWithTexCoords(ir, t, mirror ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f));
                GUI.color = old;
            }
            if (over) pfTip = tip;
            if (enabled && over && e.type == EventType.MouseDown && e.button == 0) { e.Use(); partyField = 0; AudioManager.Click(); return true; }
            return false;
        }

        private bool JoinMemberButton(Rect r, PartyPerson p, Vector2 mouse, Event e, float iconSize = 20f)
        {
            WorldObject there;
            bool can = JoinMemberOn(p, out there);
            string tip = "Join this party member in their location" + (there == null && !string.IsNullOrEmpty(p.World) ? ": " + WorldLineName(p.World) : "");
            if (!PfSquare(r, "icon_teleport", tip, mouse, e, iconSize, false, can)) return false;
            if (there != null) { host.Send(new TeleportPacket { ObjectId = there.Id }); minimap.TeleportUsed(); }
            else host.Send(new PartyActionPacket { Action = PartyActions.JoinMember, Name = p.Name });
            return true;
        }

        private bool JoinMemberOn(PartyPerson p, out WorldObject there)
        {
            there = world.FindPlayerNamed(p.Name);
            return there != null ? AllowTeleport : p.CanJoin;
        }

        private void PfField(Rect r, ref string value, int field, int max, string hint, Vector2 mouse, Event e, GUIStyle text, Func<char, bool> allow = null,
            bool back = true, float padLeft = 10f, float padRight = 10f)
        {
            if (back && e.type == EventType.Repaint) ExaltUi.Slice(r, "shop_competition_back", 5, 5, 5, 5, PfScale, Color.white);
            bool focus = partyField == field;
            string shown = focus ? WithCaret(value) : value;
            var area = new Rect(r.x + padLeft, r.y, r.width - padLeft - padRight, r.height);
            var st = new GUIStyle(text) { fontSize = 14 };
            while (st.fontSize > 9 && TmpGui.CalcSize(st, shown).x > area.width) st.fontSize--;
            PlainLabel(area, shown.Length == 0 ? hint : shown, st, shown.Length == 0 ? new Color(0.55f, 0.55f, 0.55f) : Color.white);
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(mouse)) { partyField = field; e.Use(); }
            if (focus && e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Escape) { partyField = 0; e.Use(); }
                else TypeInto(e, ref value, max, allow, false);
            }
        }

        private void PfPicture(Rect r, int classType)
        {
            ObjectInfo info;
            var sp = data.Objects.TryGetValue(classType, out info) ? world.PictureOfInfo(info) : null;
            if (sp != null) GuiBatch.DrawTexture(r, sp.texture, ScaleMode.ScaleToFit);
        }

        private float PfPartyRow(Rect r, PartyEntry p, bool invitation, GUIStyle text, Vector2 mouse, Event e)
        {
            if (e.type == EventType.Repaint) PfSlice(r, "attributes_stats_list", 4, 4, 4, 4, Color.white);
            var go = new Rect(r.xMax - 5.5f - 55f - (invitation ? 26 : 0), r.y + 3.4f, 55f, 19.7f);
            float textW = go.x - 6f - (r.x + 7f);
            string title = invitation ? "Invitation from " + p.Leader : "[" + p.Activity + "] " + p.Description;
            var ts = new GUIStyle(text) { fontSize = 19 };
            if (TmpGui.CalcSize(ts, title).x > textW) ts.fontSize = 14;
            PlainLabel(new Rect(r.x + 7f, r.y + 13f - 9f, textW, 18f), title, ts, Color.white);
            string details = "Min. " + p.MaxedStats + "/8 required. Min. " + p.PowerLevel + " power level. " + PfServer;
            var ds = new GUIStyle(text) { fontSize = 15 };
            if (TmpGui.CalcSize(ds, details).x > textW) ds.fontSize = 13;
            PlainLabel(new Rect(r.x + 7f, r.y + 29f - 8f, textW, 16f), details, ds, PfDetailGrey);
            PlainLabel(new Rect(go.x - 10f, r.y + 31f - 7f, go.width + 20f, 14f), p.Count + " / " + p.Size, new GUIStyle(text) { fontSize = 14, alignment = TextAnchor.MiddleCenter }, PfDetailGrey);
            bool full = p.Count >= p.Size;
            bool apply = !invitation && p.Privacy != PfPublic;
            if (PfButton(go, apply ? "Apply" : "Join", !full, false, mouse, e, text, 17))
                host.Send(new PartyActionPacket { Action = invitation ? PartyActions.AcceptInvite : PartyActions.Join, PartyId = p.Id });
            if (invitation && PfSquare(new Rect(r.xMax - 30, r.y + (r.height - 22) / 2, 22, 22), "icon_decline", "Reject request to join", mouse, e))
                host.Send(new PartyActionPacket { Action = PartyActions.DeclineInvite, PartyId = p.Id });
            return r.height;
        }

        private void PfPersonRow(Rect r, PartyPerson p, int kind, bool iAmLeader, bool me, GUIStyle text, Vector2 mouse, Event e)
        {
            if (e.type == EventType.Repaint) PfSlice(r, "characters_list_normal", 64, 4, 4, 4, Color.white);
            PfPicture(new Rect(r.x + 4, r.y, 32, 32), p.Type);
            float nx = r.x + 42;
            if (p.Leader) { ExaltUi.Draw(new Rect(nx, r.y + 2, 16, 28), "icon_guild_40", Color.white); nx += 20; }
            PlainLabel(new Rect(nx, r.y, r.width - 150, r.height), p.Name, new GUIStyle(text) { fontSize = 14 }, me ? Gold : Color.white);
            float x = r.xMax - 22;
            string name = p.Name;
            var square = new Func<string, string, bool, bool>((icon, tip, mirror) =>
            {
                var b = new Rect(x, r.y + 5, 22, 22);
                x -= 22;
                return PfSquare(b, icon, tip, mouse, e, 20f, mirror);
            });
            if (kind == 0)
            {
                if (iAmLeader && !me && square("icon_remove", "Remove party member", true)) Confirm("Do you want to kick " + name + " from the party?", "Kick", () => host.Send(new PartyActionPacket { Action = PartyActions.Kick, Name = name }));
                if (!me && square("icon_whisper", "PM", false) && PrefillChat != null) PrefillChat("/tell " + name + " ");
                if (iAmLeader && !p.Leader && square("icon_filter_accessory", "Promote to party leader", false)) Confirm("Do you want to promote " + name + " to party leader?", "Promote", () => host.Send(new PartyActionPacket { Action = PartyActions.Promote, Name = name }));
                if (!me) { JoinMemberButton(new Rect(x, r.y + 5, 22, 22), p, mouse, e); x -= 22; }
                if (me && square("icon_remove", PfLeaveTip, false)) LeavePartyAsk();
            }
            else if (kind == 1)
            {
                if (square("icon_remove", "Reject request to join", true)) host.Send(new PartyActionPacket { Action = PartyActions.RejectRequest, Name = name });
                if (square("icon_accept", "Accept request to join", false)) host.Send(new PartyActionPacket { Action = PartyActions.AcceptRequest, Name = name });
            }
            else if (square("icon_remove", "Cancel the invitation", true)) host.Send(new PartyActionPacket { Action = PartyActions.CancelInvite, Name = name });
        }

        private const string PfNoParty = "You are not in any party", PfLeaveTip = "Leave party";

        private void LeavePartyAsk()
        {
            Confirm("Do you want to leave the party?", "Proceed", () => host.Send(new PartyActionPacket { Action = PartyActions.Leave }), "Are you sure?");
        }

        private static void PfLabel(Rect r, string s, GUIStyle text, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft)
        {
            PlainLabel(r, s, new GUIStyle(text) { fontSize = size, alignment = a }, c);
        }

        private void DrawPartyFinder(WorldObject me, GUIStyle text, Vector2 mouse, Event e)
        {
            if (!partyOpen) return;
            var panel = PfPanel;
            pfTip = null;
            PfListInput(mouse, e);
            bool over = panel.Contains(mouse) || (pfOpenId != 0 && PfListRect().Contains(mouse));
            if (over) KeyboardMouseInput.Dragging = true;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && partyField == 0) { partyOpen = false; e.Use(); return; }
            if (e.type == EventType.MouseDown && e.button == 0 && over && partyField != 0) partyField = 0;

            if (e.type == EventType.Repaint) PfSlice(panel, "side_back", 43, 66, 43, 17, Color.white);
            PfLabel(new Rect(panel.x + 50, panel.y + 8, 240, 36), "Party Finder", text, 22, Color.white, TextAnchor.MiddleCenter);

            string[] names = { "Join", "Create", "Info" };
            for (int i = 0; i < 3; i++)
            {
                var t = new Rect(panel.x + 8 + i * 108f, panel.y + 48, 108, 32);
                if (e.type == EventType.Repaint) PfSlice(t, partyTab == i ? "tab_on" : "tab_off", 4, 4, 4, 9, Color.white);
                PfLabel(t, names[i], text, 15, partyTab == i ? Color.white : Grey, TextAnchor.MiddleCenter);
                if (e.type == EventType.MouseDown && e.button == 0 && t.Contains(mouse)) { partyTab = i; partyField = 0; partyPollAt = 0f; e.Use(); }
            }
            var body = new Rect(panel.x + 8, panel.y + 80, 324, 372);
            if (e.type == EventType.Repaint) PfSlice(body, "side_list_back", 5, 1, 5, 5, Color.white);

            if (partyTab == 0) DrawPartyJoin(body, text, mouse, e);
            else if (partyTab == 1) DrawPartyCreate(body, text, mouse, e);
            else DrawPartyInfo(body, me, text, mouse, e);

            PfListDraw(mouse, e, text);
            if (pfTip != null && pfOpenId == 0) DrawTip(pfTip, mouse, text);
        }

        private void DrawPartyJoin(Rect body, GUIStyle text, Vector2 mouse, Event e)
        {
            var field = new Rect(body.x + 14.2f, body.y + 9.9f, 244.5f, 32);
            if (e.type == EventType.Repaint) ExaltUi.Slice(field, "shop_competition_back", 5, 5, 5, 5, PfScale, new Color32(0x80, 0x80, 0x80, 255));
            if (e.type == EventType.Repaint) ExaltUi.Draw(new Rect(field.x + 5, field.y + 6, 20, 20), "icon_search", Color.white);
            if (PfSquare(new Rect(field.xMax - 25.1f, field.center.y - 11.1f, 22.1f, 22.1f), "icon_decline", "Clear", mouse, e, 22.1f)) partyFilter = "";
            PfField(field, ref partyFilter, 1, 30, "Filter", mouse, e, text, null, false, 26f, 36f);
            var refresh = new Rect(body.x + 267.4f, body.y + 10, 38.2f, 32);
            if (PfButton(refresh, "", true, false, mouse, e, text)) { partyPollAt = 0f; }
            if (e.type == EventType.Repaint) ExaltUi.Draw(new Rect(refresh.center.x - 8, refresh.center.y - 9.3f, 16, 16), "button_refresh_icon", Color.white);

            var words = partyFilter.ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var shown = partyBrowse.FindAll(p =>
            {
                string search = (p.Description ?? "").ToLowerInvariant() + "\nactivity:" + (p.Activity ?? "").ToLowerInvariant() + "\nserver:" + PfServer.ToLowerInvariant();
                return Array.TrueForAll(words, w => search.Contains(w));
            });
            if (partyFilter != partyFilterShown) { partyFilterShown = partyFilter; partyPage = 0; partyJoinScroll = 0f; }
            int pages = Math.Max(1, (shown.Count + PfPerPage - 1) / PfPerPage);
            partyPage = Mathf.Clamp(partyPage, 0, pages - 1);
            if (shown.Count == 0)
                PfLabel(new Rect(body.x, body.y + 100, body.width, 40), "No parties found", text, 15, Grey, TextAnchor.MiddleCenter);
            int onPage = Math.Min(PfPerPage, shown.Count - partyPage * PfPerPage);
            if (partyPage != partyPageShown) { partyPageShown = partyPage; partyJoinScroll = 0f; }
            var view = new Rect(body.x, body.y + 43.78f, body.width, body.height - 86.79f);
            float y0 = PfScrollList("party.join", view, new Rect(view.xMax - 10f, view.y, 5f, body.height - 92.31f), ref partyJoinScroll, onPage, mouse, e);
            for (int i = 0; i < onPage; i++)
            {
                var row = new Rect(view.x + 5f, y0 + i * (PfRowH + 5f), view.width - 20f, PfRowH);
                if (row.y >= view.y - 0.5f && row.yMax <= view.yMax + 0.5f) PfPartyRow(row, shown[partyPage * PfPerPage + i], false, text, mouse, e);
            }

            const float k = 0.8f;
            var pg = new Rect(body.center.x - 120f * k, body.yMax - 22.8f - 21.5f * k, 240f * k, 43f * k);
            if (PfButton(PfPageButton(pg, 24f, 40f), "1", partyPage > 0, false, mouse, e, text)) partyPage = 0;
            if (PfButton(PfPageButton(pg, 64f, 32f), "", partyPage > 0, false, mouse, e, text)) partyPage--;
            PfPageArrow(PfPageButton(pg, 64f, 32f), true, partyPage > 0);
            PfLabel(new Rect(pg.x + 82f * k, pg.y, pg.width - 164f * k, pg.height), (partyPage + 1).ToString(), text, 14, Color.white, TextAnchor.MiddleCenter);
            if (PfButton(PfPageButton(pg, -64f, 32f), "", partyPage < pages - 1, false, mouse, e, text)) partyPage++;
            PfPageArrow(PfPageButton(pg, -64f, 32f), false, partyPage < pages - 1);
            if (PfButton(PfPageButton(pg, -24f, 40f), pages.ToString(), partyPage < pages - 1, false, mouse, e, text)) partyPage = pages - 1;
        }

        private static Rect PfPageButton(Rect pg, float at, float w)
        {
            const float k = 0.8f;
            float cx = at >= 0f ? pg.x + at * k : pg.xMax + at * k;
            return new Rect(cx - w * k / 2f, pg.center.y - 1f * k - 18f * k, w * k, 36f * k);
        }

        private static void PfPageArrow(Rect b, bool left, bool enabled)
        {
            var t = ExaltUi.Tex("Menus/options_arrow");
            if (t == null || Event.current.type != EventType.Repaint) return;
            var r = new Rect(b.center.x - 1f * 0.8f - 3.84f, b.center.y - 6.72f, 7.68f, 13.44f);
            var old = GUI.color; GUI.color = PfDim(enabled);
            GuiBatch.DrawTextureWithTexCoords(r, t, left ? new Rect(0f, 0f, 1f, 1f) : new Rect(1f, 0f, -1f, 1f));
            GUI.color = old;
        }

        private const float PfRowH = 38.5f;
        private static readonly Color PfDetailGrey = new Color32(0xA4, 0xA4, 0xA4, 255);
        private float partyJoinScroll, partyInviteScroll;
        private int partyPageShown;

        private float PfScrollList(string key, Rect view, Rect track, ref float scroll, int rows, Vector2 mouse, Event e)
        {
            float content = rows <= 0 ? 0f : 5f + rows * PfRowH + (rows - 1) * 5f + 5f, max = Mathf.Max(0f, content - view.height);
            if (view.Contains(mouse) && e.type == EventType.ScrollWheel) { scroll += e.delta.y > 0 ? PfRowH + 5f : -(PfRowH + 5f); e.Use(); }
            scroll = Mathf.Clamp(scroll, 0f, max);
            if (max > 0f)
            {
                float hl = Mathf.Max(10f, track.height * view.height / content);
                scroll = ScrollDrag.Update(key, track, ScrollDrag.Handle(track, hl, scroll, max, true), scroll, max, view.height, true, mouse);
                var grip = ScrollDrag.Handle(track, hl, scroll, max, true);
                if (e.type == EventType.Repaint) Fill(grip, ScrollDrag.Tint(key, grip, true, mouse));
            }
            return view.y + 5f - scroll;
        }

        private int PfCycle(Rect r, int id, string title, string tip, string[] options, int index, float boxW, float boxRight, Vector2 mouse, Event e, GUIStyle text)
        {
            if (pfPickedId == id) { index = pfPicked; pfPickedId = 0; }
            var label = new Rect(r.x, r.y, r.width - boxRight - boxW - 4, r.height);
            PfName(label, title, text);
            if (label.Contains(mouse)) pfTip = tip;
            var box = new Rect(r.xMax - boxRight - boxW, r.center.y - 13.7f, boxW, 27.4f);
            if (e.type == EventType.Repaint) PfSlice(box, "options_field_02", 4, 4, 4, 4, Color.white);
            PfLabel(new Rect(box.x + 8, box.y, box.width - 34, box.height), options[index], text, 14, Color.white, TextAnchor.MiddleCenter);
            var arrow = ExaltUi.Tex("Menus/options_arrow");
            if (arrow != null && e.type == EventType.Repaint)
                GuiBatch.DrawTextureWithTexCoords(new Rect(box.xMax - 18.1f, box.center.y - 6.9f, 7.9f, 13.8f), arrow, new Rect(1f, 0f, -1f, 1f));
            if (box.Contains(mouse)) pfTip = tip;
            if (e.type == EventType.MouseDown && e.button == 0 && box.Contains(mouse))
            {
                PfListOpen(id, box, options, index);
                partyField = 0; e.Use();
            }
            return index;
        }

        private const float PfItemH = 36f, PfListMax = 280f;
        private int pfOpenId, pfPickedId, pfPicked, pfOpenIndex;
        private Rect pfOpenBox;
        private string[] pfOpenOptions;
        internal string PfListShownForCheck = "";
        private float pfOpenScroll;

        private void PfListOpen(int id, Rect box, string[] options, int index)
        {
            pfOpenId = id; pfOpenBox = box; pfOpenOptions = options; pfOpenIndex = index;
            float view = PfListRect().height - 8f;
            pfOpenScroll = Mathf.Clamp(index * PfItemH - (view - PfItemH) / 2f, 0f, Mathf.Max(0f, options.Length * PfItemH - view));
        }

        private Rect PfListRect()
        {
            float h = Mathf.Min(PfListMax, pfOpenOptions.Length * PfItemH + 8f);
            float top = pfOpenBox.yMax;
            if (top + h > Height) top = pfOpenBox.y - h;
            return new Rect(pfOpenBox.x, top, pfOpenBox.width, h);
        }

        private void PfListInput(Vector2 mouse, Event e)
        {
            if (pfOpenId == 0) return;
            if (partyTab != 1) { pfOpenId = 0; return; }
            var list = PfListRect();
            float view = list.height - 8f, content = pfOpenOptions.Length * PfItemH;
            if (content > view)
            {
                var bar = new Rect(list.xMax - 5f, list.y + 6f, 5f, list.height - 12f);
                pfOpenScroll = ScrollDrag.Update("partyfinder", bar, ScrollDrag.Handle(bar, bar.height * view / content, pfOpenScroll, content - view, true), pfOpenScroll, content - view, view, true, mouse);
            }
            if (e.type == EventType.ScrollWheel && list.Contains(mouse))
            {
                pfOpenScroll = Mathf.Clamp(pfOpenScroll + (e.delta.y > 0 ? PfItemH : -PfItemH), 0f, Mathf.Max(0f, content - view));
                e.Use();
            }
            else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { pfOpenId = 0; e.Use(); }
            else if (e.type == EventType.MouseDown)
            {
                int i = PfListItemAt(list, mouse);
                if (i >= 0 && e.button == 0) { pfPickedId = pfOpenId; pfPicked = i; }
                pfOpenId = 0; e.Use();
            }
        }

        private int PfListItemAt(Rect list, Vector2 mouse)
        {
            var viewport = new Rect(list.x, list.y + 4f, list.width - 13f, list.height - 8f);
            if (!viewport.Contains(mouse)) return -1;
            int i = Mathf.FloorToInt((mouse.y - viewport.y + pfOpenScroll) / PfItemH);
            return i >= 0 && i < pfOpenOptions.Length ? i : -1;
        }

        private void PfListDraw(Vector2 mouse, Event e, GUIStyle text)
        {
            if (pfOpenId == 0 || e.type != EventType.Repaint) return;
            var list = PfListRect();
            PfSlice(list, "options_field_01", 4, 4, 4, 4, Color.white);
            var viewport = new Rect(list.x, list.y + 4f, list.width - 13f, list.height - 8f);
            int hot = PfListItemAt(list, mouse);
            PfListShownForCheck = "";
            for (int i = 0; i < pfOpenOptions.Length; i++)
            {
                var item = new Rect(viewport.x, viewport.y + i * PfItemH - pfOpenScroll, viewport.width, PfItemH);
                if (item.y < viewport.y - 0.5f || item.yMax > viewport.yMax + 0.5f) continue;
                var back = new Rect(item.x, item.y + 2f, item.width, item.height - 4f);
                if (i == pfOpenIndex) PfSlice(back, "options_field_02", 4, 4, 4, 4, Color.white);
                else if (i == hot) PfSlice(back, "options_field_02", 4, 4, 4, 4, new Color(1f, 1f, 1f, 0.5f));
                PfLabel(new Rect(item.x + 6f, item.y + 1f, item.width - 12f, item.height - 2f), pfOpenOptions[i], text, 14, Color.white);
                PfListShownForCheck += (PfListShownForCheck.Length > 0 ? "|" : "") + pfOpenOptions[i];
            }
            float content = pfOpenOptions.Length * PfItemH;
            if (content > viewport.height)
            {
                var bar = new Rect(list.xMax - 5f, list.y + 6f, 5f, list.height - 12f);
                float size = bar.height * viewport.height / content, at = (bar.height - size) * pfOpenScroll / (content - viewport.height);
                Fill(new Rect(bar.x, bar.y + at, bar.width, size), new Color32(0x66, 0x66, 0x66, 255));
            }
        }

        private static void PfName(Rect r, string s, GUIStyle text)
        {
            var st = new GUIStyle(text) { fontSize = 14 };
            while (st.fontSize > 9 && TmpGui.CalcSize(st, s).x > r.width) st.fontSize--;
            PlainLabel(r, s, st, Color.white);
        }

        private static string[] PfNumbers(int from, int to)
        {
            var a = new string[to - from + 1];
            for (int i = 0; i < a.Length; i++) a[i] = (from + i).ToString();
            return a;
        }

        private static int PfPower(string s)
        {
            int v; if (!int.TryParse(s, out v)) v = 0;
            return Mathf.Clamp(v, 0, PfMaxPower);
        }

        private void DrawPartyCreate(Rect body, GUIStyle text, Vector2 mouse, Event e)
        {
            bool inParty = partyInfo != null && partyInfo.Mine != null;
            float px = body.x - 8f, py = body.y - 80f;
            float[] at = { 21f, 55.5f, 90.2f, 125.1f, 161.3f, 196.7f, 233.1f, 268.5f };
            Func<int, Rect> row = i => new Rect(px + 34f, py + 94.9f + at[i] - 16f, 272f, 32f);
            const float wide = 141.9f, narrow = 100.6f, input = 175.5f;

            formActivity = PfCycle(row(0), 1, "Activity", "What will your party set out to do?", PfActivities, formActivity, wide, 0f, mouse, e, text);
            PfName(new Rect(row(1).x, row(1).y, row(1).width - input - 4, 32), "Description", text);
            PfField(new Rect(row(1).xMax - input, row(1).y, input, 32), ref partyDescription, 2, 50, "Desc", mouse, e, text,
                c => char.IsLetterOrDigit(c) || c == ' ' || c == ',' || c == '-' || c == '.');
            formPrivacy = PfCycle(row(2), 2, "Privacy", "Only public parties can be found in party browser", PfPrivacy, formPrivacy, wide, 0f, mouse, e, text);
            var sr = row(3);
            PfName(new Rect(sr.x, sr.y, sr.width - wide - 4, 32), "Server", text);
            var server = new Rect(sr.xMax - wide, sr.center.y - 13.7f, wide, 27.4f);
            if (e.type == EventType.Repaint) PfSlice(server, "options_field_02", 4, 4, 4, 4, PfDim(false));
            PfLabel(new Rect(server.x + 8, server.y, server.width - 34, server.height), PfServer, text, 14, Grey, TextAnchor.MiddleCenter);
            if (sr.Contains(mouse)) pfTip = "Server where activity happens";
            formMaxed = PfCycle(row(4), 3, "Required Maxed Stats", "Only characters with this number of Maxed Stats or above will be able to join the party",
                PfNumbers(0, 8), formMaxed, narrow, 41.3f, mouse, e, text);
            formSize = PfMinSize + PfCycle(row(5), 4, "Max Party Size", "Max number of players that can join your party",
                PfNumbers(PfMinSize, PfMaxSize), formSize - PfMinSize, narrow, 41.3f, mouse, e, text);
            PfName(new Rect(row(6).x, row(6).y, row(6).width - input - 4, 32), "Min. Power Level", text);
            PfField(new Rect(row(6).xMax - input, row(6).y, input, 32), ref partyPower, 6, 4, "Power Level", mouse, e, text, char.IsDigit);
            if (partyField != 6 && partyPower.Length > 0) partyPower = PfPower(partyPower).ToString();
            var tr = row(7);
            PfName(new Rect(tr.x, tr.y, 112.6f, 32), "Allow Members to Invite", text);
            var tog = new Rect(tr.center.x + 51.3f - 57f, tr.center.y - 15f, 114f, 30f);
            if (e.type == EventType.Repaint) PfSlice(tog, "toggle_bg", 4, 4, 4, 4, Color.white);
            PfLabel(new Rect(tog.center.x - 41f, tog.y + 3, 32, 24), "OFF", text, 13, formAllowInvites ? Grey : Color.white, TextAnchor.MiddleCenter);
            PfLabel(new Rect(tog.center.x + 12f, tog.y + 3, 32, 24), "ON", text, 13, formAllowInvites ? GoodGreen : Grey, TextAnchor.MiddleCenter);
            if (e.type == EventType.MouseDown && e.button == 0 && tog.Contains(mouse)) { formAllowInvites = !formAllowInvites; partyField = 0; e.Use(); }

            var cb = new Rect(px + 171.9f - 60f, py + 424.3f - 16f, 120f, 32f);
            float wait = partyCreatedAt + PfCreateLock - Time.unscaledTime;
            if (PfButton(cb, "Create", !inParty && wait <= 0f, true, mouse, e, text, 16))
            {
                host.Send(new PartyActionPacket
                {
                    Action = PartyActions.Create, Activity = PfActivities[formActivity], Description = partyDescription.Trim(),
                    Privacy = (byte)formPrivacy, MaxedStats = (byte)formMaxed, Size = (byte)formSize, AllowInvites = formAllowInvites,
                    PowerLevel = (ushort)PfPower(partyPower)
                });
                partyCreatedAt = Time.unscaledTime;
                partyTab = 2; partyPollAt = 0f;
            }
            if (wait > 0f && e.type == EventType.Repaint)
                Fill(new Rect(cb.x + 3, cb.yMax - 5, (cb.width - 6) * (1f - wait / PfCreateLock), 2), GoodGreen);

            if (inParty)
            {
                var form = new Rect(px + 24f, py + 94.9f, 292f, 300f);
                if (e.type == EventType.Repaint) Fill(form, new Color(0f, 0f, 0f, 0.6f));
                PfLabel(new Rect(form.center.x - 116f, form.center.y - 27.1f - 38.6f, 232f, 77.2f), "You can't create a new party before you leave current one",
                    new GUIStyle(text) { wordWrap = true }, 15, Color.white, TextAnchor.MiddleCenter);
            }
        }

        private void DrawPartyInfo(Rect body, WorldObject me, GUIStyle text, Vector2 mouse, Event e)
        {
            var info = partyInfo;
            if (info == null || info.Mine == null)
            {
                int n = info != null ? info.Invitations.Count : 0;
                PfLabel(new Rect(body.x + 10, body.y + 4, body.width - 20, 20), PfNoParty, text, 13, Color.white);
                PfLabel(new Rect(body.x + 10, body.y + 22, body.width - 20, 20), "Invitations (" + n + ")", text, 13, Color.white);
                var noParty = new Rect(body.x + 2.5f, body.y, body.width - 5f, body.height);
                var view = new Rect(noParty.x, noParty.y + 43.05f, noParty.width, noParty.height - 43.05f);
                float y0 = PfScrollList("party.invites", view, new Rect(noParty.xMax - 10f, noParty.y + 47.93f, 5f, noParty.height - 52.82f), ref partyInviteScroll, n, mouse, e);
                for (int i = 0; i < n; i++)
                {
                    var row = new Rect(view.x + 5f, y0 + i * (PfRowH + 5f), view.width - 20f, PfRowH);
                    if (row.y >= view.y - 0.5f && row.yMax <= view.yMax + 0.5f) PfPartyRow(row, info.Invitations[i], true, text, mouse, e);
                }
                return;
            }
            bool leader = Stat(me, StatsType.PartyLeader) != 0;
            var mine = info.Mine;
            PfLabel(new Rect(body.x + 10, body.y + 6, body.width - 20, 22), string.IsNullOrEmpty(mine.Description) ? mine.Leader + "'s party" : mine.Description, text, 14, Grey);

            var list = new Rect(body.x + 4, body.y + 32, body.width - 8, body.height - 32 - 78);
            float contentH = 24f + info.Members.Count * 36f;
            if (info.Requests.Count > 0) contentH += 28f + info.Requests.Count * 36f;
            if (info.Sent.Count > 0) contentH += 28f + info.Sent.Count * 36f;
            if (list.Contains(mouse) && e.type == EventType.ScrollWheel) { partyInfoScroll += e.delta.y > 0 ? 36 : -36; e.Use(); }
            partyInfoScroll = Mathf.Clamp(partyInfoScroll, 0, Mathf.Max(0, (int)(contentH - list.height)));
            int infoMax = Mathf.Max(0, (int)(contentH - list.height));
            if (infoMax > 0)
            {
                var track = new Rect(list.xMax - 10f, list.y + 5f, 5f, list.height - 10f);
                float hl = Mathf.Max(10f, track.height * list.height / contentH);
                partyInfoScroll = Mathf.Clamp(Mathf.RoundToInt(ScrollDrag.Update("party.info", track, ScrollDrag.Handle(track, hl, partyInfoScroll, infoMax, true), partyInfoScroll, infoMax, list.height, true, mouse)), 0, infoMax);
                var grip = ScrollDrag.Handle(track, hl, partyInfoScroll, infoMax, true);
                if (e.type == EventType.Repaint) Fill(grip, ScrollDrag.Tint("party.info", grip, true, mouse));
            }
            float y = list.y - partyInfoScroll;
            var cell = new Func<float, Rect>(yy => new Rect(list.x + 4, yy, list.width - 8, 32));
            Func<float, float, bool> fits = (yy, h) => yy >= list.y - 0.5f && yy + h <= list.yMax + 0.5f;
            if (fits(y, 22)) PfLabel(new Rect(list.x + 6, y, list.width, 22), "Party members (" + info.Members.Count + "/" + mine.Size + ")", text, 14, Color.white);
            y += 24;
            foreach (var m in info.Members) { if (fits(y, 32)) PfPersonRow(cell(y), m, 0, leader, string.Equals(m.Name, me.Name, StringComparison.OrdinalIgnoreCase), text, mouse, e); y += 36; }
            if (info.Requests.Count > 0)
            {
                if (fits(y + 4, 22)) PfLabel(new Rect(list.x + 6, y + 4, list.width, 22), "Join requests (" + info.Requests.Count + ")", text, 14, Color.white);
                y += 28;
                foreach (var m in info.Requests) { if (fits(y, 32)) PfPersonRow(cell(y), m, 1, leader, false, text, mouse, e); y += 36; }
            }
            if (info.Sent.Count > 0)
            {
                if (fits(y + 4, 22)) PfLabel(new Rect(list.x + 6, y + 4, list.width, 22), "Invitations (" + info.Sent.Count + ")", text, 14, Color.white);
                y += 28;
                foreach (var m in info.Sent) { if (fits(y, 32)) PfPersonRow(cell(y), m, 2, leader, false, text, mouse, e); y += 36; }
            }

            bool mayInvite = leader || info.AllowInvites;
            var allow = new Rect(body.x + 10, body.yMax - 76, 290, 22);
            if (leader)
            {
                var box = new Rect(allow.x, allow.y, 18, 18);
                Fill(new Rect(box.x - 1, box.y - 1, 20, 20), new Color(0.55f, 0.55f, 0.55f));
                Fill(box, new Color(0.13f, 0.13f, 0.13f));
                if (info.AllowInvites) ExaltUi.Draw(new Rect(box.x + 1, box.y + 1, 16, 16), "Menus/check", Color.white);
                PfLabel(new Rect(allow.x + 26, allow.y - 2, 260, 22), "Allow Members to Invite", text, 13, Color.white);
                if (e.type == EventType.MouseDown && e.button == 0 && new Rect(allow.x, allow.y - 2, 200, 22).Contains(mouse))
                { host.Send(new PartyActionPacket { Action = PartyActions.SetAllowInvites, AllowInvites = !info.AllowInvites }); e.Use(); }
            }
            var nameBox = new Rect(body.x + 10, body.yMax - 46, 240, 32);
            bool full = info.Members.Count >= mine.Size;
            if (mayInvite)
            {
                PfField(nameBox, ref partyAddName, 3, 10, "Invite player to your party", mouse, e, text, c => char.IsLetter(c) && c < 128);
                bool enter = partyField == 3 && e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
                if ((PfButton(new Rect(nameBox.xMax + 8, nameBox.y, 56, 32), "Add", !full && partyAddName.Trim().Length > 0, true, mouse, e, text, 14) || enter) && partyAddName.Trim().Length > 0)
                {
                    host.Send(new PartyActionPacket { Action = PartyActions.Invite, Name = partyAddName.Trim() });
                    partyAddName = "";
                }
            }
            else PfLabel(new Rect(body.x + 10, body.yMax - 46, body.width - 20, 32), "You are not allowed to invite players to this party", text, 12, Grey);
        }

    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
