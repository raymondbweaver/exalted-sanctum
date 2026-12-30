using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        internal static readonly int[] FameGoals = { 20, 500, 1500, 5000, 15000 };

        private bool registerOpen;
        private string regName = "", regEmail = "", regPass = "", regPass2 = "", regError = "";
        private string statusTitle = "Sign in";
        private string statusLink;
        private const string Website = "https://exaltedsanctum.com/";
        private CharactersPanel menuChars;
        private NewsInfo selectedNews;
        private FameDetails newsFame;
        private float newsScroll;

        private static void DrawLandingBackground()
        {
            float W = MenuUi.W, H = MenuUi.H;
            MenuUi.Fill(new Rect(0, 0, W, H), Color.black);
            var m = MenuUi.Mouse;
            var shift = new Vector2(Mathf.Clamp(m.x / W - 0.5f, -0.5f, 0.5f), Mathf.Clamp(m.y / H - 0.5f, -0.5f, 0.5f)) * 2f;
            float h = H * 1.1f, w = h * 1.77778f;
            var layer = new Rect(W / 2f - w / 2f, H / 2f - h / 2f, w, h);
            MenuUi.Image(Offset(layer, shift * -10f), "TitleBackground");
            MenuUi.Image(Offset(layer, shift * 10f), "TitleMiddleground");
            MenuUi.Image(Offset(new Rect(layer.x, layer.y + 50f * 1.1f, w, h), shift * -30f), "TitleForeground");
        }
        private static Rect Offset(Rect r, Vector2 by) { return new Rect(r.x + by.x, r.y + by.y, r.width, r.height); }

        private CharactersPanel MenuCharacters()
        {
            if (menuChars == null)
                menuChars = new CharactersPanel(data, sheets)
                {
                    Account = () => account, CurrentCharId = () => 0, InGame = false,
                    Play = id => StartPlaying(id, -1),
                    NewCharacter = () => { creating = true; createClass = -1; status = ""; },
                    BuySlot = BuySlot, Delete = BeginDeleteCharacter, ViewDeath = OpenGraveyardCharacter
                };
            menuChars.Open = true;
            return menuChars;
        }

        private void DrawCharacters()
        {
            if (creating) { DrawCreateCharacter(); if (deleteCharacter == null) { GUI.enabled = true; DrawStatusPopup(); } return; }
            float W = MenuUi.W, H = MenuUi.H;
            if (menu.Open) { menu.Draw(); return; }
            DrawLandingBackground();
            bool popup = deleteCharacter != null || newsOpen || selectedNews != null || graveyardCharacter != null || (!busy && !string.IsNullOrEmpty(status));
            GUI.enabled = !busy && !popup;

            if (MenuUi.Button(new Rect(20f, 20f, 180f, 32f), account.Name, "button_secondary")) OpenAccount();
            if (MenuUi.Button(new Rect(20f, 57f, 180f, 32f), "Logout", "button_secondary")) Logout();
            if (MenuUi.Button(new Rect(20f, 94f, 180f, 32f), "News", "button_secondary")) { newsOpen = true; newsScroll = 0f; }
            if (!account.NameChosen)
            {
                newName = MenuUi.Field(new Rect(20f, 136f, 180f, 36f), newName, "choose name", "newname", false, 10);
                if (MenuUi.Button(new Rect(20f, 177f, 180f, 32f), "Set name", "button_primary", 18f, newName.Length > 0)) { statusTitle = "choose name"; ChooseName(); }
            }
            MenuUi.Text(new Rect(5f, 5f, 300f, 16f), "v" + Application.version, 18f, Color.white, TextAnchor.UpperLeft);
            if (MenuUi.Button(new Rect(W - 200f, H - 20f - 32f - 37f, 180f, 32f), "Options", "button_secondary")) menu.OpenOptions();
            if (MenuUi.Button(new Rect(W - 200f, H - 20f - 32f - 74f, 180f, 32f), "Legends", "button_secondary")) OpenLegends();
#if UNITY_WEBGL && !UNITY_EDITOR
            if (MenuUi.Button(new Rect(W - 200f, H - 20f - 32f, 180f, 32f), "Logout", "button_secondary")) Logout();
#else
            if (MenuUi.Button(new Rect(W - 200f, H - 20f - 32f, 180f, 32f), "Quit", "button_secondary")) Application.Quit();
#endif
            DrawFameAmount(new Rect(W - 20f - 300f, 20f, 300f, 26f), account.Fame);

            var panel = new Rect(W / 2f - 155.5f, 36f, 311f, H - 36f - 86f);
            var chars = MenuCharacters();
            chars.Status = "";
            chars.Draw(panel);
            int first = chars.FirstAliveId;
            if (MenuUi.Button(new Rect(W / 2f - 110f, H - 66f, 220f, 32f), first > 0 ? "Play" : "New Character", "button_primary"))
            {
                if (first > 0) StartPlaying(first, -1); else { creating = true; createClass = -1; }
            }
            GUI.enabled = true;
            if (busy) DrawConnecting(status);
            else if (deleteCharacter != null) DrawDeleteCharacter();
            else if (selectedNews != null) DrawNewsDetails();
            else if (newsOpen) DrawNews();
            else if (graveyardCharacter != null) { var m = GUI.matrix; uiK = Mathf.Max(1f, UnityEngine.Screen.height / 900f); GUI.matrix = Matrix4x4.Scale(new Vector3(uiK, uiK, 1f)); DrawGraveyardCharacter(UiW, UiH); GUI.matrix = m; }
            else DrawStatusPopup();
            chars.DrawHoverCard();
        }

        private void DrawFameAmount(Rect r, int fame)
        {
            var icon = sheets.Get("exaltLofiObj3", 0xE0);
            float iconW = icon != null ? 26f : 0f;
            MenuUi.Text(new Rect(r.x, r.y, r.width - iconW, r.height), fame.ToString(), 26f, Color.white, TextAnchor.MiddleRight);
            if (icon != null) MenuUi.Picture(new Rect(r.xMax - 24f, r.y + 1f, 24f, 24f), icon.texture);
        }

        private void BeginDeleteCharacter(ExaltedSanctum.Protocol.CharacterInfo character)
        {
            if (busy || character.Dead) return;
            if (screen == Screen.Playing && !CanUseCharacters) return;
            deleteLeavesWorld = screen == Screen.Playing && character.Id == pendingCharId;
            deleteCharacter = character; status = "";
            KeyboardMouseInput.Typing = screen == Screen.Playing;
            GUI.FocusControl(null);
        }

        private void DrawDeleteCharacter()
        {
            float w = 400f, h = 220f;
            var r = new Rect(MenuUi.W / 2f - w / 2f, MenuUi.H / 2f - h / 2f, w, h);
            MenuUi.Popup(r, "Verify Deletion");
            ObjectInfo info; data.Objects.TryGetValue(deleteCharacter.ObjectType, out info);
            string text = busy ? "Deleting..." : string.Format("Are you really sure you want to delete {0} the {1}?", account != null ? account.Name : "your character", info != null ? info.ClassName : "character");
            if (!busy && !string.IsNullOrEmpty(status)) text = status;
            MenuUi.Text(new Rect(r.x + 18f, r.y + 105f - 53f, 364f, 106f), text, 23f, Color.white, TextAnchor.MiddleCenter, true);
            float by = r.yMax - 35f - 16f;
            var e = Event.current;
            bool cancel = MenuUi.Button(new Rect(r.center.x - 100f - 45f, by, 90f, 32f), "Cancel", "button_secondary", 18f, !busy)
                || (!busy && e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape);
            if (cancel) { deleteCharacter = null; KeyboardMouseInput.Typing = false; status = ""; if (e.type == EventType.KeyDown) e.Use(); return; }
            if (MenuUi.Button(new Rect(r.center.x + 50f - 95f, by, 190f, 32f), "Delete", "button_primary", 18f, !busy)) DeleteConfirmedCharacter();
        }

        private int createTab;
        private readonly Dictionary<int, int> createSkins = new Dictionary<int, int>();
        private float skinScroll;
        private int hoverClass = -1;
        private int createHoverItem;

        private int BestFame(ObjectInfo cls) { if (account != null) foreach (var c in account.ClassHistory) if (c.ObjectType == cls.Type) return c.BestFame; return 0; }
        private int BestLevel(ObjectInfo cls) { if (account != null) foreach (var c in account.ClassHistory) if (c.ObjectType == cls.Type) return c.BestLevel; return 0; }
        internal static int StarsFor(int fame) { int n = 0; foreach (var g in FameGoals) if (fame >= g) n++; return n; }

        private List<string> UnlockedBy(ObjectInfo cls)
        {
            var lines = new List<string>();
            foreach (var other in PlayableClasses())
                foreach (var u in other.Unlocks)
                    if (u.ClassId.TrimStart('_') == cls.Id || u.ClassId.TrimStart('_') == cls.ClassName)
                        lines.Add(string.Format("Reach level {0} to unlock {1}", u.Level, other.ClassName));
            return lines;
        }

        private string LockedNeed(ObjectInfo cls)
        {
            if (cls.Unlocks.Count == 0) return "";
            var names = new List<string>();
            foreach (var u in cls.Unlocks) { ObjectInfo o; names.Add(data.ObjectsById.TryGetValue(u.ClassId.TrimStart('_'), out o) ? o.ClassName : u.ClassId.TrimStart('_')); }
            return "Reach level " + cls.Unlocks[0].Level + " with " + string.Join(" and ", names.ToArray());
        }

        private void DrawCreateCharacter()
        {
            float W = MenuUi.W, H = MenuUi.H;
            var classes = CreateClasses();
            if (createClass < 0 || createClass >= classes.Count) { createClass = Mathf.Max(0, classes.FindIndex(ClassAvailable)); createScroll = -1f; }
            var sel = classes.Count > 0 ? classes[createClass] : null;
            bool popup = deleteCharacter != null || (!busy && !string.IsNullOrEmpty(status));
            GUI.enabled = !busy && !popup;

            FullScreenPanel.Menu(new Rect(0, 0, W, H));
            MenuUi.Sliced(new Rect(24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco");
            MenuUi.Sliced(new Rect(W - 24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco", null, true);
            MenuUi.Text(new Rect(80f, 41f - 17f, 600f, 34f), "Create New Character", 40f, Color.white);
            var esc = Event.current;
            bool close = CreateHasClose && (MenuUi.Button(new Rect(W - 130f - 50f, 41f - 17f, 100f, 34f), "Close", "button_red")
                || (!busy && !popup && esc.type == EventType.KeyDown && esc.keyCode == KeyCode.Escape));
            if (close)
            {
                if (esc.type == EventType.KeyDown) esc.Use();
                if (CreatingInWorld) { CloseCreateInWorld(); return; }
                creating = false;
            }

            var content = new Rect(80f, 70f, W - 160f, 480f);
            MenuUi.Sliced(content, "options_volume_slider", new Color32(0x1F, 0x1F, 0x1F, 255));
            float cw = content.width, ch = content.height;
            var mouse = MenuUi.Mouse;
            if (sel != null)
            {
                var tabsRow = new Rect(content.x + 8f, content.y + 4f, cw - 275f - 16f, 32f);
                float tabW = (tabsRow.width - 2f) / 2f;
                if (MenuUi.Tab(new Rect(tabsRow.x, tabsRow.y, tabW, 32f), createTab == 0, "Overview")) createTab = 0;
                if (MenuUi.Tab(new Rect(tabsRow.x + tabW + 2f, tabsRow.y, tabW, 32f), createTab == 1, "Skins")) createTab = 1;
                var view = new Rect(content.x, content.y + 36f, cw - 275f, ch - 36f - 85f);
                MenuUi.Sliced(view, "background_element_bottom", new Color32(0x2F, 0x2F, 0x2F, 255));
                bool locked = !ClassAvailable(sel);
                if (createTab == 0) DrawClassOverview(view, sel, locked);
                else DrawClassSkins(view, sel, locked);
                DrawClassQuests(new Rect(content.xMax - 270f, content.y + 5f, 270f, 130f), sel);
                DrawCreateExaltations(new Rect(content.xMax - 270f, content.y + 140f, 270f, ch - 225f), sel);

                if (MenuUi.Button(new Rect(W / 2f - 80f, content.yMax + 23f - 16f, 160f, 32f), "Play", "button_primary", 18f, !locked))
                {
                    if (account != null && account.FreeCharacterSlots(CreatingInWorld ? pendingCharId : 0) <= 0) { statusTitle = "Create New Character"; status = "No free character slot. Buy one first."; }
                    else if (CreatingInWorld) CreateFromGame(sel.Type);
                    else { creating = false; StartPlaying(-1, sel.Type); }
                }
            }
            DrawClassList(new Rect(content.x, content.yMax - 80f, cw, 80f), classes);

            GUI.enabled = true;
            if (!popup) { DrawUpgradesTip(); DrawSeasonalTip(); DrawCreateExaltTip(sel); } else { upgradesTipAt = null; seasonalTipAt = null; createExaltTip = -1; }
            if (hoverClass >= 0 && hoverClass < classes.Count && !popup) DrawClassTooltip(classes[hoverClass], mouse);
            if (createHoverItem > 0)
            {
                var m = GUI.matrix; uiK = Mathf.Max(1f, UnityEngine.Screen.height / 900f); GUI.matrix = Matrix4x4.Scale(new Vector3(uiK, uiK, 1f));
                sidebar.DrawInspectionTooltip(createHoverItem, Event.current.mousePosition, UiW, UiH);
                GUI.matrix = m;
            }
            createHoverItem = 0;
            if (deleteCharacter != null) DrawDeleteCharacter();
        }

        private void DrawClassOverview(Rect v, ObjectInfo sel, bool locked)
        {
            MenuUi.Text(new Rect(v.x + 16f, v.y + 8f, v.width - 32f, 32f), sel.ClassName, 30f, Color.white, TextAnchor.MiddleCenter);
            var back = new Rect(v.center.x - 62f, v.y + 100f - 62f, 124f, 124f);
            MenuUi.Image(back, "character_characterBack");
            var sp = CharAnim.PortraitFor(sheets, data, sel, ChosenSkin(sel.Type), 0, 0) ?? sheets.Picture(sel);
            if (sp != null) MenuUi.Picture(new Rect(back.center.x - 48f, back.center.y - 48f, 96f, 96f), sp.texture, locked ? new Color(0.35f, 0.35f, 0.35f) : Color.white);
            if (locked) MenuUi.Image(new Rect(back.xMax - 30f, back.y + 6f, 24f, 24f), "icon_lock");
            DrawUpgradesToggle(v);
            DrawSeasonalToggle(v);
            float mid = v.center.y;
            MenuUi.Text(new Rect(v.x + 8f, mid - 5f, v.width - 16f, 34f), sel.Description ?? "", 18f, MenuUi.Grey, TextAnchor.UpperCenter, true);
            var div = new Rect(v.center.x - 15.3f, mid + 40f - 4.3f, 30.67f, 8.67f);
            MenuUi.Sliced(new Rect(div.center.x - 20f - 128.67f, div.y, 128.67f, 8.67f), "line");
            MenuUi.Sliced(new Rect(div.center.x + 20f, div.y, 128.67f, 8.67f), "line");
            MenuUi.Image(div, "line_detail", null, true);
            string info;
            if (locked) info = "<color=#FC8642>To Unlock:</color>\n" + UnlockText(sel);
            else
            {
                int fame = BestFame(sel), goal = 0;
                foreach (var g in FameGoals) if (fame < g) { goal = g; break; }
                info = goal > 0 ? "<color=#FC8642>Next Fame Goal:</color>\n" + string.Format("Earn {0} Fame with {1}", goal, "a " + sel.ClassName) : "Class Quests Completed";
                string next = NextExaltationText(sel);
                if (next.Length > 0) info += "\n\n" + next;
            }
            MenuUi.Text(new Rect(v.x + 8f, mid + 50f, v.width - 16f, 120f), info, 18f, MenuUi.Grey, TextAnchor.UpperCenter, true, true);
        }

        private int ChosenSkin(int classType)
        {
            int skin;
            ObjectInfo info;
            return createSkins.TryGetValue(classType, out skin) && data.Objects.TryGetValue(skin, out info) && GameData.OwnsSkin(account, info) ? skin : 0;
        }

        private List<ObjectInfo> OwnedSkinsOf(ObjectInfo cls)
        {
            var list = new List<ObjectInfo>();
            if (account == null) return list;
            foreach (var skin in account.OwnedSkins)
            {
                ObjectInfo info;
                if (data.Objects.TryGetValue(skin, out info) && info.Class == "Skin" && info.PlayerClass == cls.Type && !list.Contains(info)) list.Add(info);
            }
            foreach (var free in data.SkinsOf(cls.Type)) if (free.SkinUnlockLevel == 0 && !list.Contains(free)) list.Add(free);
            list.Sort((a, b) => a.Type.CompareTo(b.Type));
            return list;
        }

        private void DrawClassSkins(Rect v, ObjectInfo sel, bool locked)
        {
            var inner = new Rect(v.x + 5f, v.y + 5f, v.width - 10f, v.height - 10f);
            MenuUi.Sliced(inner, "options_volume_slider", new Color32(0x1F, 0x1F, 0x1F, 255));
            var owned = OwnedSkinsOf(sel);
            int chosen = ChosenSkin(sel.Type);
            const float rowH = 44f, gap = 5f;
            float max = Mathf.Max(0f, (owned.Count + 1) * (rowH + gap) + gap - inner.height);
            var e = Event.current;
            if (e.type == EventType.ScrollWheel && MenuUi.Over(inner)) { skinScroll += e.delta.y * 20f; e.Use(); }
            skinScroll = Mathf.Clamp(skinScroll, 0f, max);
            var skinTrack = new Rect(inner.xMax - 7f, inner.y, 4f, inner.height);
            float skinH = Mathf.Max(20f, inner.height * inner.height / (inner.height + max));
            skinScroll = ScrollDrag.Update("create.skins", skinTrack, ScrollDrag.Handle(skinTrack, skinH, skinScroll, max, true), skinScroll, max, inner.height, true, MenuUi.Mouse);
            GUI.BeginGroup(MenuUi.Px(inner));
            for (int i = 0; i <= owned.Count; i++)
            {
                var skin = i == 0 ? null : owned[i - 1];
                var slot = new Rect(5f, gap + i * (rowH + gap) - skinScroll, inner.width - 15f, rowH);
                if (slot.yMax < 0f || slot.y > inner.height) continue;
                bool on = skin == null ? chosen == 0 : chosen == skin.Type;
                MenuUi.Sliced(slot, on ? "characters_list_active" : "characters_list_normal");
                var sp = skin == null ? sheets.Picture(sel) : CharAnim.PortraitFor(sheets, data, sel, skin.Type, 0, 0);
                if (sp != null) MenuUi.Picture(new Rect(slot.x + 21f - 16f, slot.center.y - 16f, 32f, 32f), sp.texture, locked ? new Color(0.35f, 0.35f, 0.35f) : Color.white);
                MenuUi.Text(new Rect(slot.x + 48f, slot.y + 4f, slot.width - 56f, 18f), skin == null ? "Classic" : SkinName(skin), 18f, Color.white);
                MenuUi.Text(new Rect(slot.x + 48f, slot.y + 22f, slot.width - 56f, 14f), locked ? UnlockText(sel) : skin == null ? "The " + sel.ClassName + "'s own look" : "Owned", 14f, on ? MenuUi.Light : MenuUi.Grey);
                if (!locked && MenuUi.Clicked(new Rect(inner.x + slot.x, inner.y + slot.y, slot.width, slot.height)))
                {
                    if (skin == null) createSkins.Remove(sel.Type); else createSkins[sel.Type] = skin.Type;
                }
            }
            GUI.EndGroup();
            if (max > 0f) MenuUi.Fill(ScrollDrag.Handle(skinTrack, skinH, skinScroll, max, true), new Color(1f, 1f, 1f, 0.6f));
        }

        private static string SkinName(ObjectInfo skin)
        {
            return !string.IsNullOrEmpty(skin.DisplayId) && !skin.DisplayId.StartsWith("{") ? skin.DisplayId : skin.Id;
        }

        private static void DrawQuestGoals(float x, float cy, float[] widths, float starSize, int fame)
        {
            for (int i = 0; i < 5; i++)
            {
                float w = widths[i];
                int prev = i > 0 ? FameGoals[i - 1] : 0;
                var star = new Rect(x + w / 2f - starSize / 2f, cy - 12f - starSize / 2f, starSize, starSize);
                MenuUi.Image(star, fame >= FameGoals[i] ? "character_classQuest_starOn" : "character_classQuest_starOff", null, true);
                MenuUi.Text(new Rect(x, cy + 2f - 7f, w, 14f), FameGoals[i].ToString(), FameGoals[i] >= 10000 ? 15f : 18f, MenuUi.QuestOrange, TextAnchor.MiddleCenter);
                var bar = new Rect(x, cy + 14f - 3.5f, w, 7f);
                MenuUi.Sliced(bar, "character_classQuest_progress");
                float p = Mathf.Clamp01((fame - prev) / (float)(FameGoals[i] - prev));
                if (p > 0f) MenuUi.Sliced(new Rect(bar.x, bar.y, bar.width * p, bar.height), "character_classQuest_progress_bar");
                x += w + 2f;
            }
        }

        private void DrawClassQuests(Rect r, ObjectInfo sel)
        {
            MenuUi.Sliced(r, "options_volume_slider", new Color32(0x2F, 0x2F, 0x2F, 255));
            MenuUi.Sliced(new Rect(r.x, r.y, r.width, 24f), "background_element_top", new Color32(0x3B, 0x3B, 0x3B, 255));
            MenuUi.Text(new Rect(r.x + 8f, r.y + 4f, r.width - 16f, 16f), "Class Quests", 18f, Color.white);
            int fame = BestFame(sel);
            float[] flex = { 1f, 1.2f, 1.4f, 1.8f, 2f };
            float inner = r.width - 16f - 16f - 4 * 2f, total = 0f; foreach (var f in flex) total += f;
            var widths = new float[5]; for (int i = 0; i < 5; i++) widths[i] = inner * flex[i] / total;
            DrawQuestGoals(r.x + 8f + 8f, r.y + 24f + 8f + 19f, widths, 14f, fame);
            MenuUi.Text(new Rect(r.x, r.y + 65f + 18f, r.width, 18f), "Highest Alive Fame Achieved", 18f, MenuUi.Grey, TextAnchor.MiddleCenter);
            float tw = MenuUi.TextWidth(fame.ToString(), 24f);
            var value = new Rect(r.center.x - 12f - tw / 2f, r.y + 65f + 34f, tw, 20f);
            MenuUi.Text(value, fame.ToString(), 24f, Color.white, TextAnchor.MiddleCenter);
            var icon = sheets.Get("exaltLofiObj3", 0xE0);
            if (icon != null) MenuUi.Picture(new Rect(value.xMax + 2f, value.y - 2f, 24f, 24f), icon.texture);
        }

        private void DrawClassList(Rect r, List<ObjectInfo> classes)
        {
            MenuUi.Sliced(r, "options_volume_slider", new Color32(0x2F, 0x2F, 0x2F, 255));
            var view = new Rect(r.x + 5f, r.y + 15f, r.width - 10f, 60f);
            float total = classes.Count * 73f - 3f, max = Mathf.Max(0f, total - view.width);
            if (createScroll < 0f) createScroll = Mathf.Clamp(createClass * 73f - view.width / 2f, 0f, max);
            var e = Event.current;
            if (e.type == EventType.ScrollWheel && MenuUi.Over(r)) { createScroll += (e.delta.x + e.delta.y) * 20f; e.Use(); }
            createScroll = Mathf.Clamp(createScroll, 0f, max);
            var barTrack = new Rect(view.x, r.y + 5f, view.width, 5f);
            float hw = max > 0f ? Mathf.Max(20f, view.width * view.width / total) : 0f;
            createScroll = ScrollDrag.Update("create.classes", barTrack, ScrollDrag.Handle(barTrack, hw, createScroll, max, false), createScroll, max, view.width, false, MenuUi.Mouse);
            float start = max > 0f ? view.x - createScroll : view.center.x - total / 2f;
            if (max > 0f) MenuUi.Fill(ScrollDrag.Handle(barTrack, hw, createScroll, max, false), new Color(1f, 1f, 1f, 0.6f));
            hoverClass = -1;
            GUI.BeginGroup(MenuUi.Px(view));
            for (int i = 0; i < classes.Count; i++)
            {
                var cell = new Rect(start - view.x + i * 73f, 0f, 70f, 60f);
                if (cell.xMax < 0f || cell.x > view.width) continue;
                var abs = new Rect(view.x + cell.x, view.y, 70f, 60f);
                bool over = GUI.enabled && MenuUi.Over(abs) && MenuUi.Over(view);
                var cls = classes[i];
                bool open = ClassAvailable(cls);
                MenuUi.Sliced(cell, "character_charSelect", over || i == createClass ? Color.white : new Color(1f, 1f, 1f, 0.5f));
                if (i == createClass) MenuUi.Sliced(cell, "character_charSelect_selected");
                var sp = sheets.Picture(cls);
                if (sp != null) MenuUi.Picture(new Rect(cell.center.x - 17f, cell.y + 4f, 34f, 34f), sp.texture, open ? Color.white : new Color(0.35f, 0.35f, 0.35f));
                MenuUi.Text(new Rect(cell.x + 4f, cell.yMax - 20f - 7f - (open ? 0f : 3f), cell.width - 8f, 14f), cls.ClassName, cls.ClassName.Length > 8 ? 12f : 14f, i == createClass ? Color.white : MenuUi.Grey, TextAnchor.MiddleCenter);
                if (!open)
                {
                    MenuUi.Image(new Rect(cell.x + 8f - 8f + 4f, cell.y + 4f, 16f, 16f), "icon_lock");
                    MenuUi.Text(new Rect(cell.x + 4f, cell.yMax - 3f - 12f, cell.width - 8f, 12f), "Locked", 13f, Color.red, TextAnchor.MiddleCenter);
                }
                else
                {
                    int stars = StarsFor(BestFame(cls));
                    for (int s = 0; s < 5; s++)
                    {
                        var st = new Rect(cell.center.x - 24f + s * 10f + 1f - 1f, cell.yMax - 8f - 4f, 8f, 8f);
                        MenuUi.Image(st, "character_classRank_star", s < stars ? new Color32(0xD5, 0x64, 0x0E, 255) : new Color32(0x17, 0x0A, 0x01, 255), true);
                    }
                }
                if (over) hoverClass = i;
                if (over && MenuUi.Clicked(abs)) createClass = i;
            }
            GUI.EndGroup();
        }

        private static readonly float[] TooltipGoals = { 20f, 30f, 40f, 50f, 60f };

        private void DrawClassTooltip(ObjectInfo cls, Vector2 at)
        {
            float w = 240f, iw = 214f;
            string quest;
            int fame = BestFame(cls), goal = 0; foreach (var g in FameGoals) if (fame < g) { goal = g; break; }
            quest = goal == 20 ? string.Format("Earn 20 Fame with {0} to unlock the first star", cls.ClassName)
                : goal > 0 ? string.Format("Earn {0} Fame with {1} to unlock the next Star", goal, cls.ClassName) : "You have completed all Class Quests!";
            var unlocks = UnlockedBy(cls);
            string unlockText = string.Join("\n", unlocks.ToArray());
            string need = ClassAvailable(cls) ? "" : LockedNeed(cls);
            float needH = need.Length > 0 ? MenuUi.TextHeight(need, 15f, iw) + 5f : 0f;
            float descH = MenuUi.TextHeight(cls.Description ?? "", 15f, iw);
            float questH = MenuUi.TextHeight(quest, 15f, iw);
            float unlockH = unlocks.Count > 0 ? 15f + 14.5f + 14.63f + 6f + 6f + MenuUi.TextHeight(unlockText, 15f, iw) : 0f;
            float h = 50f + 8f + descH + 5f + 50f + 5f + needH + 13f + 18f + 5f + questH + 5f + 60f + 5f + 40f + unlockH + 8f;
            var r = new Rect(at.x + 6f, at.y - h - 6f, w, h);
            if (r.xMax > MenuUi.W - 4f) r.x = at.x - w - 6f;
            if (r.y < 4f) r.y = 4f;
            MenuUi.Sliced(new Rect(r.x - 9f, r.y - 6f, w + 19f, h + 19f), "tooltip_shadow");
            MenuUi.Fill(new Rect(r.x, r.y, w, 50f), new Color32(0x1F, 0x1F, 0x21, 255));
            MenuUi.Fill(new Rect(r.x + 8f, r.y + 5f, 40f, 40f), new Color32(0x2F, 0x2E, 0x31, 255));
            var sp = sheets.Picture(cls);
            if (sp != null) MenuUi.Picture(new Rect(r.x + 4f, r.y + 1f, 48f, 48f), sp.texture);
            MenuUi.Text(new Rect(r.x + 60f, r.y + 27f - 13f, 170f, 26f), cls.ClassName, 22f, Color.white);
            var info = new Rect(r.x, r.y + 50f, w, h - 50f);
            MenuUi.Fill(info, new Color32(0x33, 0x33, 0x33, 255));
            float x = r.x + 13f, y = info.y + 8f;
            MenuUi.Text(new Rect(x, y, iw, descH), cls.Description ?? "", 15f, new Color32(0xC5, 0xC5, 0xC5, 255), TextAnchor.UpperLeft, true);
            y += descH + 5f;
            var box = new Rect(x + (iw - 188f) / 2f, y, 188f, 50f);
            MenuUi.Sliced(box, "gui_container_equipment");
            for (int i = 0; i < 4; i++)
            {
                var slot = new Rect(box.x + 1f + 24f - 22f + i * 46f, box.center.y - 22f, 44f, 44f);
                MenuUi.Image(slot, "gui_equipment");
                ObjectInfo item;
                if (i < cls.Equipment.Length && cls.Equipment[i] > 0 && data.Objects.TryGetValue(cls.Equipment[i], out item) && item.Texture.IsValid)
                {
                    var isp = sheets.Picture(item);
                    if (isp != null) MenuUi.ItemPicture(new Rect(slot.center.x - 18f, slot.center.y - 18f, 36f, 36f), isp.texture);
                }
            }
            y += 50f + 5f;
            if (need.Length > 0) { MenuUi.Text(new Rect(x, y, iw, needH - 5f), need, 15f, new Color32(0xFF, 0x40, 0x40, 255), TextAnchor.UpperLeft, true); y += needH; }
            MenuUi.Fill(new Rect(x, y, 215f, 2f), new Color32(0x1F, 0x1F, 0x1F, 255));
            y += 2f + 5f + 1f + 5f;
            MenuUi.Text(new Rect(x, y, iw, 18f), "Class Quests", 18f, Color.white);
            y += 23f;
            MenuUi.Text(new Rect(x, y, iw, questH), quest, 15f, new Color32(0xFF, 0x8F, 0x00, 255), TextAnchor.UpperLeft, true);
            y += questH + 5f;
            DrawQuestGoals(x + 3f, y + 30f, TooltipGoals, 11.2f, fame);
            y += 60f + 5f;
            MenuUi.Text(new Rect(x, y, 125f, 18f), "Best Level", 16f, Color.white);
            MenuUi.Text(new Rect(x + iw - 65f, y, 65f, 18f), BestLevel(cls).ToString(), 16f, Color.white, TextAnchor.MiddleRight);
            MenuUi.Text(new Rect(x, y + 20f, 125f, 18f), "Best Alive Fame", 16f, Color.white);
            MenuUi.Text(new Rect(x + 198f - 65f, y + 20f, 65f, 18f), fame.ToString(), 16f, Color.white, TextAnchor.MiddleRight);
            var icon = sheets.Get("exaltLofiObj3", 0xE0);
            if (icon != null) MenuUi.Picture(new Rect(x + 199f, y + 21f, 16f, 16f), icon.texture);
            y += 40f;
            if (unlocks.Count > 0)
            {
                MenuUi.Fill(new Rect(x, y + 15f, 215f, 2f), new Color32(0x1F, 0x1F, 0x1F, 255));
                y += 15f + 14.5f;
                MenuUi.Text(new Rect(x, y, iw, 14.63f), "Class Unlocks", 18f, Color.white);
                y += 14.63f + 6f;
                MenuUi.Text(new Rect(x, y, iw, MenuUi.TextHeight(unlockText, 15f, iw)), unlockText, 15f, new Color32(0x80, 0xFF, 0x00, 255), TextAnchor.UpperLeft, true);
            }
            MenuUi.Sliced(new Rect(r.x - 5f, r.y - 5f, w + 10f, h + 10f), "tooltip_normal");
        }

    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
