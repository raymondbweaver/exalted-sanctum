using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;
using CharInfo = ExaltedSanctum.Protocol.CharacterInfo;

namespace ExaltedSanctum.Game
{
    public sealed class CharactersPanel
    {
        public bool Open;
        public bool InGame = true;
        public Func<AccountInfo> Account;
        public Func<int> CurrentCharId;
        public Action<int> Play;
        public Action<CharInfo> Delete, ViewDeath;
        public bool Refreshing;
        private bool showCurrent;
        private static Texture2D graveCrest;
        public Action NewCharacter, BuySlot;
        public string Status = "";

        private readonly GameData data;
        private readonly SheetLibrary sheets;
        private int tab;
        private float scroll;
        private int order;
        private bool orderOpen;
        private static readonly string[] OrderNames = { "Fame Desc.", "Fame Asc.", "Class", "Seasonality" };
        private CharInfo hoverChar; private float hoverY; private Rect lastPanel;

        public int FirstAliveId { get; private set; }

        public CharactersPanel(GameData data, SheetLibrary sheets) { this.data = data; this.sheets = sheets; }

        private ObjectInfo Info(int type) { ObjectInfo i; data.Objects.TryGetValue(type, out i); return i; }

        private void Portrait(Rect r, CharInfo c, ObjectInfo info)
        {
            var sp = CharAnim.PortraitFor(sheets, data, info, c.Skin, c.Tex1, c.Tex2);
            if (sp != null) MenuUi.Picture(r, sp.texture);
        }

        public static Rect PanelRect { get { return new Rect(2f, 44f, 311f, MenuUi.H - 164f); } }

        public void Draw()
        {
            if (!Open || Account == null || Account() == null) return;
            var panel = PanelRect;
            var mouse = MenuUi.Mouse;
            if (Input.GetMouseButtonDown(0) && !panel.Contains(mouse) && !orderOpen && !new Rect(0f, 0f, 215f * Sidebar.Scale / MenuUi.K, 40f * Sidebar.Scale / MenuUi.K).Contains(mouse)) { Open = false; return; }
            Draw(panel);
            if (panel.Contains(mouse)) KeyboardMouseInput.Dragging = true;
            DrawHoverCard();
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { Open = false; orderOpen = false; e.Use(); }
        }

        public void Draw(Rect panel)
        {
            var acc = Account != null ? Account() : null;
            if (acc == null) return;
            lastPanel = panel;
            var e = Event.current;
            var mouse = MenuUi.Mouse;
            hoverChar = null;
            MenuUi.Sliced(panel, "side_back");
            MenuUi.Text(new Rect(panel.x, panel.y + 5f, panel.width, 40f), "Characters", 26f, Color.white, TextAnchor.MiddleCenter);

            float tw = (panel.width - 4f - 8f - 2f) / 2f;
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !orderOpen;
            if (MenuUi.Tab(new Rect(panel.x + 6f, panel.y + 47f, tw, 32f), tab == 0, "Alive")) { tab = 0; scroll = 0f; }
            if (MenuUi.Tab(new Rect(panel.x + 6f + tw + 2f, panel.y + 47f, tw, 32f), tab == 1, "Graveyard")) { tab = 1; scroll = 0f; }
            GUI.enabled = enabled;

            var alive = new List<CharInfo>(); var dead = new List<CharInfo>();
            int current = CurrentCharId != null ? CurrentCharId() : 0;
            foreach (var c in acc.Characters)
            {
                if (c.Dead) { dead.Add(c); continue; }
                if (!InGame || showCurrent || c.Id != current) alive.Add(c);
            }
            Func<CharInfo, string> className = c => { var i = Info(c.ObjectType); return i != null ? i.ClassName : ""; };
            Comparison<CharInfo> cmp = order == 0 ? (Comparison<CharInfo>)((a, b) => { int d = b.Fame.CompareTo(a.Fame); return d != 0 ? d : b.Level.CompareTo(a.Level); })
                : order == 1 ? (a, b) => { int d = a.Fame.CompareTo(b.Fame); return d != 0 ? d : a.Level.CompareTo(b.Level); }
                : order == 3 ? (a, b) => { int d = b.Seasonal.CompareTo(a.Seasonal); return d != 0 ? d : b.Fame.CompareTo(a.Fame); }
                : (Comparison<CharInfo>)((a, b) => { int d = string.Compare(className(a), className(b), StringComparison.OrdinalIgnoreCase); return d != 0 ? d : b.Level.CompareTo(a.Level); });
            alive.Sort((a, b) => { bool fa = IsFavorite(acc, a), fb = IsFavorite(acc, b); return fa != fb ? (fa ? -1 : 1) : cmp(a, b); }); dead.Sort((a, b) => b.DeathTime.CompareTo(a.DeathTime));
            FirstAliveId = alive.Count > 0 ? alive[0].Id : 0;

            float top = tab == 0 ? 106.1f : 81.7f;
            var list = new Rect(panel.x + 6f, panel.y + top, panel.width - 12f, panel.height - top - 2f);
            var orderBox = new Rect(list.x, list.y - 13.5f - 11f, 144.2f, 22f);
            if (tab == 0)
            {
                MenuUi.Sliced(orderBox, "options_field_02", new Color32(0x66, 0x66, 0x66, 255));
                MenuUi.Sliced(new Rect(orderBox.x + 2f, orderBox.y + 2f, orderBox.width - 4f, orderBox.height - 4f), "options_field_02");
                MenuUi.Text(new Rect(orderBox.x + 7f, orderBox.y + 2.5f, orderBox.width - 19.9f, orderBox.height - 5f), order == 0 && !orderOpen ? "Order" : OrderNames[order], 16f, Color.white, TextAnchor.MiddleCenter);
                MenuUi.Image(new Rect(orderBox.xMax - 7.9f - 1.85f, orderBox.center.y - 3.23f, 3.7f, 6.46f), "options_arrow", null, false, false, -90f);
                if (InGame)
                {
                    var cur = new Rect(list.x + 214.3f - 63.7f, list.y - 13.4f - 9f, 127.4f, 18f);
                    MenuUi.Sliced(cur, "options_field_02", MenuUi.Over(cur) && GUI.enabled ? new Color(0.85f, 0.85f, 0.85f) : Color.white);
                    MenuUi.Text(cur, showCurrent ? "Hide current" : "Show current", 15f, Color.white, TextAnchor.MiddleCenter);
                    if (!orderOpen && MenuUi.Clicked(cur)) { showCurrent = !showCurrent; scroll = 0f; }
                }
            }
            MenuUi.Sliced(list, "side_list_back");

            int newSlots = tab == 0 && !Refreshing ? acc.FreeCharacterSlots(current) : 0;
            int rows = tab == 0 ? alive.Count + newSlots + 1 : dead.Count;
            float rowH = tab == 0 ? 44f : 60f, gap = 5f;
            float total = 5f + rows * (rowH + gap), max = Mathf.Max(0f, total - list.height);
            if (e.type == EventType.ScrollWheel && list.Contains(mouse) && !orderOpen) { scroll += e.delta.y * 20f; e.Use(); }
            scroll = Mathf.Clamp(scroll, 0f, max);
            var barTrack = new Rect(list.xMax - 5f - 5f, list.y + 6f, 5f, list.height - 12f);
            float hh = max > 0f ? Mathf.Max(20f, list.height * list.height / total) : 0f;
            if (!orderOpen) scroll = ScrollDrag.Update("chars", barTrack, ScrollDrag.Handle(barTrack, hh, scroll, max, true), scroll, max, list.height, true, mouse);

            bool inList = list.Contains(mouse) && !orderOpen && GUI.enabled;
            GUI.BeginGroup(MenuUi.Px(list));
            float rowW = list.width - 10f - 10f;
            for (int i = 0; i < rows; i++)
            {
                var r = new Rect(5f, 5f + i * (rowH + gap) - scroll, rowW, rowH);
                if (r.yMax < 0f || r.y > list.height) continue;
                var abs = new Rect(list.x + r.x, list.y + r.y, r.width, r.height);
                bool hot = inList && abs.Contains(mouse);
                if (tab == 1) { DrawDead(r, abs, dead[i], hot, e); continue; }
                if (i < alive.Count) DrawAlive(r, abs, alive[i], acc, current, hot, e);
                else if (i < alive.Count + newSlots) DrawNewCharacter(r, abs, acc, hot);
                else DrawBuySlot(r, abs, acc, hot);
            }
            GUI.EndGroup();
            if (max > 0f) { var grip = ScrollDrag.Handle(barTrack, hh, scroll, max, true); MenuUi.Fill(grip, ScrollDrag.Tint("chars", grip, true, mouse)); }
            MenuUi.Image(new Rect(list.x + 1f, list.yMax - 16f, list.width - 2f, 16f), "scrollView_gradient_bottom");
            if (rows == 0) MenuUi.Text(new Rect(list.x, list.y + 10f, list.width, 20f), "No dead characters.", 16f, MenuUi.Grey, TextAnchor.MiddleCenter);
            if (Refreshing) Status = "Refreshing characters...";
            if (!string.IsNullOrEmpty(Status)) MenuUi.Text(new Rect(panel.x + 10f, panel.yMax - 24f, panel.width - 20f, 18f), Status, 14f, new Color(1f, 0.8f, 0.3f));

            if (tab == 0 && !orderOpen && MenuUi.Clicked(orderBox)) orderOpen = true;
            else if (orderOpen)
            {
                var dl = new Rect(orderBox.x, orderBox.yMax, orderBox.width, OrderNames.Length * 22.66f + 6f);
                MenuUi.Sliced(dl, "options_field_02");
                for (int i = 0; i < OrderNames.Length; i++)
                {
                    var it = new Rect(dl.x + 2f, dl.y + 4f + i * 22.66f, dl.width - 4f, 22.66f);
                    if (it.Contains(mouse)) MenuUi.Sliced(it, "options_field_02", new Color(0.96f, 0.96f, 0.96f));
                    MenuUi.Text(new Rect(it.x + 6f, it.y, it.width - 6f, it.height), OrderNames[i], 13f, i == order ? Color.white : new Color(0.85f, 0.85f, 0.85f));
                    if (it.Contains(mouse) && e.type == EventType.MouseDown && e.button == 0) { order = i; orderOpen = false; scroll = 0f; e.Use(); break; }
                }
                if (orderOpen && e.type == EventType.MouseDown) { orderOpen = false; e.Use(); }
            }
        }

        internal const float ClassW = 137.2f, QuestW = 140.6f;
        internal const float PetFromRight = 80.8f, PetSize = 24f;
        private static float FitSize(string s, float max, float min, float width)
        {
            for (float z = max; z > min; z -= 1f) if (MenuUi.TextWidth(s, z) <= width) return z;
            return min;
        }

        private void DrawAlive(Rect r, Rect abs, CharInfo c, AccountInfo acc, int current, bool hot, Event e)
        {
            var info = Info(c.ObjectType);
            MenuUi.Sliced(r, c.Id == current && InGame ? "characters_list_active" : "characters_list_normal", hot ? new Color(1.15f, 1.15f, 1.15f) : Color.white);
            Portrait(new Rect(r.x + 21f - 17f, r.center.y - 17f, 34f, 34f), c, info);
            if (c.Seasonal) Sidebar.SeasonalTag(new Rect(r.xMax - 5f - 48f, r.y + 11.75f - 7.65f, 48f, 15.3f));
            RitualIcon(r.x + 33.48f, r.center.y + 12.08f, 12f, c);
            string title = (info != null ? info.ClassName : "Class") + " " + c.Level;
            MenuUi.Text(new Rect(r.x + 45f, r.y + 9f - 2f, ClassW, 18f), title, FitSize(title, 18f, 14f, ClassW), Color.white);
            int best = 0;
            foreach (var h in acc.ClassHistory) if (h.ObjectType == c.ObjectType) best = h.BestFame;
            best = Mathf.Max(best, c.Fame);
            int goal = 0; foreach (var g in GameClient.FameGoals) if (best < g) { goal = g; break; }
            string line = goal > 0 ? string.Format("Class Quest: {0} of {1} Fame", best, goal) : "Class Quests Completed";
            if (InGame && c.Id == current) line = "Playing";
            float qs = FitSize(line, 14f, 10f, QuestW);
            bool wrapQ = MenuUi.TextWidth(line, qs) > QuestW;
            MenuUi.Text(new Rect(r.x + 45f, r.center.y + 13.1f - (wrapQ ? 11f : 9f), QuestW, wrapQ ? 22f : 18f), line, qs, MenuUi.Light, TextAnchor.MiddleLeft, wrapQ);
            int maxed = MaxedStats(c, info);
            MenuUi.Text(new Rect(r.xMax - 60.3f - 13f, r.center.y + 9.5f - 22f, 26f, 44f), maxed + "/8", 18f, CountColor(maxed), TextAnchor.MiddleRight);
            var pet = c.PetSkin > 0 ? Info(c.PetSkin) : null;
            if (pet != null && pet.Texture.IsValid)
            {
                var sp = sheets.Picture(pet);
                if (sp != null) MenuUi.Picture(new Rect(r.xMax - PetFromRight - PetSize / 2f, r.center.y + 7.5f - PetSize / 2f, PetSize, PetSize), sp.texture);
            }
            var bin = new Rect(r.xMax - 34.3f - 11f, r.center.y + 7.5f - 11f - 6f, 22f, 22f);
            var binAbs = new Rect(abs.x + bin.x - r.x, abs.y + bin.y - r.y, bin.width, bin.height);
            if (!Refreshing)
            {
                bool overBin = hot && binAbs.Contains(MenuUi.Mouse);
                MenuUi.Image(new Rect(bin.x + 1f, bin.y + 1f, 20f, 20f), "icon_delete", overBin ? Color.white : new Color(0.8f, 0.8f, 0.8f), true, true);
                if (overBin)
                {
                    tooltip = "Delete"; tooltipAt = new Vector2(binAbs.xMax + 4f, binAbs.y);
                    if (e.type == EventType.MouseDown && e.button == 0) { e.Use(); AudioManager.Click(); if (Delete != null) Delete(c); return; }
                }
            }
            var fav = new Rect(r.xMax - 11f - 9.75f, r.center.y + 7.5f - 9.75f, 19.5f, 19.5f);
            var favAbs = new Rect(abs.x + fav.x - r.x, abs.y + fav.y - r.y, fav.width, fav.height);
            bool isFav = IsFavorite(acc, c), overFav = hot && favAbs.Contains(MenuUi.Mouse);
            MenuUi.Image(new Rect(fav.center.x - 8f, fav.center.y - 8f, 16f, 16f), "character_classRank_star", isFav ? new Color32(0xD5, 0x64, 0x0E, 255) : new Color32(0x17, 0x0A, 0x01, 255), true);
            if (!isFav) MenuUi.Image(new Rect(fav.center.x - 5.3f, fav.center.y - 5.3f, 10.7f, 10.7f), "character_classQuest_starOff", overFav ? Color.white : new Color(0.8f, 0.8f, 0.8f), true);
            if (overFav)
            {
                tooltip = "Favorite"; tooltipAt = new Vector2(favAbs.xMax + 4f, favAbs.y);
                if (e.type == EventType.MouseDown && e.button == 0) { e.Use(); SetFavorite(acc, c, !isFav); return; }
            }
            bool overBtn = binAbs.Contains(MenuUi.Mouse) || favAbs.Contains(MenuUi.Mouse);
            if (hot && !overBtn) { hoverChar = c; hoverY = abs.y; }
            if (hot && e.type == EventType.MouseDown && e.button == 0 && !Refreshing && !overBtn && (!InGame || c.Id != current))
            {
                e.Use(); if (InGame) Open = false; if (Play != null) Play(c.Id);
            }
        }

        private static string FavKey(AccountInfo acc, CharInfo c) { return "fav_" + acc.AccountId + "_" + c.Id; }
        public static bool IsFavorite(AccountInfo acc, CharInfo c) { try { return PlayerPrefs.GetInt(FavKey(acc, c), 0) != 0; } catch { return false; } }
        private static void SetFavorite(AccountInfo acc, CharInfo c, bool on) { try { if (on) PlayerPrefs.SetInt(FavKey(acc, c), 1); else PlayerPrefs.DeleteKey(FavKey(acc, c)); PlayerPrefs.Save(); } catch { } }

        internal static Color CountColor(int maxed) { return maxed >= 8 ? CharacterStatColors.Gold : Color.white; }

        internal static int MaxedStats(CharInfo c, ObjectInfo info)
        {
            if (info == null || info.MaxStats == null) return 0;
            int[] v = { c.MaxHp, c.MaxMp, c.Att, c.Def, c.Spd, c.Dex, c.Vit, c.Wis };
            int n = 0;
            for (int i = 0; i < 8 && i < info.MaxStats.Length; i++) if (v[i] >= info.MaxStats[i]) n++;
            return n;
        }

        private void DrawNewCharacter(Rect r, Rect abs, AccountInfo acc, bool hot)
        {
            MenuUi.Sliced(r, "characters_list_normal", hot ? new Color(1.15f, 1.15f, 1.15f) : Color.white);
            MenuUi.Image(new Rect(r.x + 21f - 16f, r.center.y - 16f, 32f, 32f), "characters_newChar_icon");
            MenuUi.Text(new Rect(r.x + 54f, r.y + 9f - 2f, 200f, 18f), "New Character", 18f, MenuUi.Grey);
            int open = 0;
            foreach (var cls in data.PlayableClasses())
            {
                int best = 0; foreach (var h in acc.ClassHistory) if (h.ObjectType == cls.Type) best = h.BestFame;
                open += 5 - GameClient.StarsFor(best);
            }
            MenuUi.Text(new Rect(r.x + 54f, r.yMax - 18f, 220f, 14f), string.Format("{0} Class quests not yet completed", open), 14f, MenuUi.Light);
            if (MenuUi.Clicked(abs)) { AudioManager.Click(); if (InGame) Open = false; if (NewCharacter != null) NewCharacter(); }
        }

        private void DrawBuySlot(Rect r, Rect abs, AccountInfo acc, bool hot)
        {
            MenuUi.Sliced(r, "characters_list_normal");
            MenuUi.Image(new Rect(r.x + 21f - 12.7f, r.center.y - 12.7f, 25.45f, 25.45f), "characters_newSlot_icon");
            MenuUi.Text(new Rect(r.x + 54f, r.y + 2f, 130f, 44f), "Buy Character Slot", 18f, MenuUi.Grey);
            var buy = new Rect(r.center.x + 90f - 35f, r.center.y - 16f, 70f, 32f);
            var buyAbs = new Rect(abs.x + buy.x - r.x, abs.y + buy.y - r.y, buy.width, buy.height);
            MenuUi.Sliced(buy, "button_buy");
            if (hot && buyAbs.Contains(MenuUi.Mouse)) MenuUi.Sliced(buy, "button_hover");
            int price = AccountApi.NextSlotPrice(acc.MaxChars);
            var icon = sheets.Get("exaltLofiObj3", 0xE0);
            float tw = MenuUi.TextWidth(price.ToString(), 18f), x = buy.center.x - (tw + 22f) / 2f;
            MenuUi.Text(new Rect(x, buy.y, tw, buy.height), price.ToString(), 18f, Color.white);
            if (icon != null) MenuUi.Picture(new Rect(x + tw, buy.center.y - 11f + 1f, 22f, 22f), icon.texture);
            if (MenuUi.Clicked(buyAbs) && BuySlot != null) { AudioManager.Click(); BuySlot(); }
        }

        private void DrawDead(Rect r, Rect abs, CharInfo c, bool hot, Event e)
        {
            var info = Info(c.ObjectType);
            MenuUi.Sliced(r, "characters_list_normal", hot ? new Color(1.15f, 1.15f, 1.15f) : Color.white);
            var crest = MenuUi.Px(new Rect(r.x + 4f, r.center.y - 19f, 34f, 38f));
            DrawGraveCrest(crest);
            MenuUi.Text(new Rect(r.x + 54f, r.y + 7f, 144f, 34f), "Your " + (info != null ? info.ClassName : "character") + " died at " + (c.Level > 0 ? "level " + c.Level : "an unknown level"), 18f, Color.white, TextAnchor.MiddleLeft, true);
            MenuUi.Text(new Rect(r.x + 54f, r.yMax - 20f, 202f, 14f), "You earned " + c.DeathFame + " glorious Fame", 14f, MenuUi.FameOrange);
            MenuUi.Text(new Rect(r.xMax - 4f - 60f, r.center.y + 6.4f - 17f, 60f, 34f), Ago(c.DeathTime), 18f, MenuUi.Light, TextAnchor.MiddleRight);
            if (c.Seasonal) Sidebar.SeasonalTag(new Rect(r.xMax - 33.6f - 28.8f, r.center.y - 15.2f - 7.65f, 57.6f, 15.3f));
            if (hot && e.type == EventType.MouseDown && e.button == 0) { e.Use(); AudioManager.Click(); if (ViewDeath != null) ViewDeath(c); }
        }

        private static string Ago(int unixTime)
        {
            if (unixTime <= 0) return "";
            var span = DateTime.UtcNow - DateTimeOffset.FromUnixTimeSeconds(unixTime).UtcDateTime;
            if (span.TotalHours < 24) return Math.Max(1, (int)span.TotalHours) + (span.TotalHours < 2 ? " hour" : " hours");
            return (int)span.TotalDays + "d";
        }

        private string tooltip; private Vector2 tooltipAt;

        public void DrawHoverCard()
        {
            if (tooltip != null)
            {
                float w = MenuUi.TextWidth(tooltip, 16f) + 16f;
                var t = new Rect(tooltipAt.x, tooltipAt.y, w, 24f);
                MenuUi.Fill(t, new Color32(0x33, 0x33, 0x33, 255));
                MenuUi.Sliced(new Rect(t.x - 5f, t.y - 5f, t.width + 10f, t.height + 10f), "tooltip_normal");
                MenuUi.Text(t, tooltip, 16f, Color.white, TextAnchor.MiddleCenter);
                tooltip = null; hoverChar = null; return;
            }
            var acc = Account != null ? Account() : null;
            if (hoverChar == null || orderOpen || acc == null) return;
            float x = lastPanel.xMax + 6f;
            if (x + 382f > MenuUi.W - 4f) x = lastPanel.x - 6f - 382f;
            x = Mathf.Clamp(x, 4f, Mathf.Max(4f, MenuUi.W - 382f - 4f));
            DrawCard(hoverChar, acc, x, Mathf.Clamp(hoverY - 20f, 4f, MenuUi.H - 262f - 4f));
            hoverChar = null;
        }

        public void DrawCardAt(CharInfo c, AccountInfo acc, Vector2 at)
        {
            DrawCard(c, acc, Mathf.Clamp(at.x, 4f, MenuUi.W - 382f - 4f), Mathf.Clamp(at.y, 4f, MenuUi.H - 262f - 4f));
        }

        internal static void DrawGraveCrest(Rect rect)
        {
            if (graveCrest == null)
            {
                graveCrest = new Texture2D(12, 14, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                for (int y = 0; y < 14; y++) for (int x = 0; x < 12; x++)
                {
                    bool border = y >= 5 && x >= Math.Max(0, y - 8) && x < 12 - Math.Max(0, y - 8);
                    bool notch = y < 9 && x >= 2 && x < 10 && y < 5 + Math.Min(x - 2, 9 - x);
                    graveCrest.SetPixel(x, 13 - y, border && !notch ? new Color32(240, 145, 30, 255) : Color.clear);
                }
                graveCrest.Apply();
            }
            GuiBatch.DrawTexture(rect, graveCrest);
        }

        private void DrawCard(CharInfo c, AccountInfo acc, float x, float y)
        {
            var info = Info(c.ObjectType);
            var card = new Rect(x, y, 382f, 262f);
            MenuUi.Fill(card, new Color32(0x33, 0x33, 0x33, 255));
            MenuUi.Fill(new Rect(card.x, card.y, card.width, 40f), new Color32(0x1F, 0x1F, 0x21, 255));
            MenuUi.Sliced(new Rect(card.x - 5f, card.y - 5f, card.width + 10f, card.height + 10f), "tooltip_normal");
            Portrait(new Rect(card.x + 6f, card.y + 2f, 36f, 36f), c, info);
            if (c.Seasonal) Sidebar.SeasonalTag(new Rect(card.xMax - 41.8f - 27.3f, card.y + 17.2f - 7.65f, 54.58f, 15.3f));
            RitualIcon(card.x + 35f, card.y + 31f, 10f, c);
            MenuUi.Text(new Rect(card.x + 46f, card.y + 3f, 300f, 18f), acc.Name, 18f, new Color32(0x62, 0xE0, 0x30, 255));
            MenuUi.Text(new Rect(card.x + 46f, card.y + 21f, 300f, 14f), (info != null ? info.ClassName : "") + " " + GameClient.LevelOrFame(c.Level, c.Fame), 14f, MenuUi.Light);
            Bar(new Rect(card.x + 8f, card.y + 46f, 234f, 14f), Sidebar.HpFill, "HP", c.MaxHp.ToString(), CharacterStatColors.ForBase(info, 0, c.MaxHp));
            Bar(new Rect(card.x + 8f, card.y + 64f, 234f, 14f), Sidebar.MpFill, "MP", c.MaxMp.ToString(), CharacterStatColors.ForBase(info, 1, c.MaxMp));
            string[] names = { "ATT", "DEF", "SPD", "DEX", "VIT", "WIS" };
            int[] vals = { c.Att, c.Def, c.Spd, c.Dex, c.Vit, c.Wis };
            for (int i = 0; i < 6; i++)
            {
                var b = new Rect(card.x + 8f + (i % 2) * 118f, card.y + 84f + (i / 2) * 38f, 116f, 34f);
                MenuUi.Sliced(b, "tooltip_character_statFrame");
                MenuUi.Text(new Rect(b.x, b.y + 2f, b.width, 12f), names[i], 14f, new Color32(0x99, 0x99, 0x99, 255), TextAnchor.MiddleCenter);
                MenuUi.Text(new Rect(b.x, b.y + 14f, b.width, 18f), vals[i].ToString(), 18f, CharacterStatColors.ForBase(info, i + 2, vals[i]), TextAnchor.MiddleCenter);
            }
            for (int s = 0; s < 16; s++)
            {
                var slot = new Rect(card.x + 250f + (s % 4) * 31f, card.y + 46f + (s / 4) * 31f, 29f, 29f);
                MenuUi.Image(slot, "gui_equipment");
                int idx = s + 4;
                if (idx < c.Equipment.Length && c.Equipment[idx] > 0) Item(new Rect(slot.x + 3f, slot.y + 3f, 23f, 23f), c.Equipment[idx]);
            }
            for (int i = 0; i < 4; i++)
            {
                var slot = new Rect(card.x + 8f + i * 59f, card.y + 204f, 52f, 52f);
                MenuUi.Image(slot, "gui_equipment");
                if (i < c.Equipment.Length && c.Equipment[i] > 0 && c.Equipment[i] != 0xffff) Item(new Rect(slot.x + 6f, slot.y + 6f, 40f, 40f), c.Equipment[i]);
                else EquipmentSlots.DrawEmpty(MenuUi.Px(slot), EquipmentSlots.Kind(info, i), sheets);
            }
        }

        private static void RitualIcon(float cx, float cy, float size, CharInfo c)
        {
            if (c.BloodRitual > 0) MenuUi.Image(new Rect(cx - size / 2f, cy - size / 2f, size, size), "blood_drop", new Color32(0xFF, 0x86, 0x00, 255), true);
        }

        private void Item(Rect r, int type)
        {
            var info = Info(type);
            if (info == null || !info.Texture.IsValid) return;
            var sp = sheets.Picture(info);
            if (sp != null) MenuUi.ItemPicture(r, sp.texture);
        }

        private static void Bar(Rect r, Color fill, string label, string value, Color valueColor)
        {
            MenuUi.Fill(r, new Color32(0x26, 0x26, 0x26, 255)); MenuUi.Fill(r, fill);
            MenuUi.Text(new Rect(r.x + 4f, r.y, 30f, r.height), label, 13f, Color.white);
            MenuUi.Text(r, value, 13f, valueColor, TextAnchor.MiddleCenter);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
