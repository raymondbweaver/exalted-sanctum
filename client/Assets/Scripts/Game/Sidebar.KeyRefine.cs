using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const float RefineW = 664f, RefineH = 472f;
        private static readonly Color32 RefineNoGrade = new Color32(0x99, 0x99, 0x99, 255), RefineNoGradeDecor = new Color32(0x5A, 0x5A, 0x5A, 255),
            RefineStarBack = new Color32(0x1A, 0x1A, 0x1C, 255), RefineLockTint = new Color32(0x3C, 0x87, 0xA2, 0x23),
            RefinePanel = new Color32(0x2C, 0x2C, 0x2C, 255), RefinePanelEdge = new Color32(0x8C, 0x8C, 0x8C, 255),
            RefineChangeBack = new Color32(32, 32, 32, 255), RefineError = new Color32(0xFF, 0x68, 0x63, 255),
            RefineLockBorder = new Color32(0xDF, 0xC7, 0x6B, 255);
        private static readonly Color32 KeyTipNoGrade = new Color32(0x6B, 0x6B, 0x6B, 255), KeyTipNoGradeDecor = new Color32(0x4A, 0x4A, 0x4A, 255);
        private const string RefineUpgradeText = "Upgrade your key to access more and better mods! The dungeon mods that are currently unlocked will be changed";
        private const string RefineRerollText = "Reroll the active dungeon mods! The ones that are currently unlocked will be changed";

        private int refineSlot = -1, refineItem, refineLocks;
        private int refineLockCost;
        private byte refineConfirm;
        private bool refineSending;
        private float refineSentAt = -100f;
        private string refineError;

        internal bool KeyRefineOpen { get { return refineSlot >= 0; } }
        private static Rect RefineRect { get { return new Rect(MenuUi.W / 2f - RefineW / 2f, MenuUi.H / 2f - RefineH / 2f, RefineW, RefineH); } }
        private static Rect RefineConfirmRect { get { return new Rect(MenuUi.W / 2f - 175f, MenuUi.H / 2f - 142.3f - 24.03f, 350f, 284.61f); } }

        private ObjectInfo KeyPortal(int type)
        {
            ObjectInfo info, portal;
            if (Empty(type) || !data.Objects.TryGetValue(type, out info) || info.Activates == null) return null;
            foreach (var a in info.Activates)
                if (a.Kind == "CreatePortal" && a.Text("readonlymods") != "true" && data.ObjectsById.TryGetValue(a.Text("id"), out portal) && !string.IsNullOrEmpty(portal.DungeonName)) return portal;
            return null;
        }

        private bool OpenKeyRefine(int slot)
        {
            var portal = IsCarried(slot) ? KeyPortal(ItemAt(slot)) : null;
            int lockCost = portal == null ? 0 : DungeonMods.LockCost(portal.DungeonName);
            if (lockCost <= 0) return false;
            refineSlot = slot; refineItem = ItemAt(slot); refineLocks = 0; refineConfirm = 0; refineLockCost = lockCost;
            refineSending = false; refineError = null; refineAnswerAt = -100f; refineOldList = null; refineFlashSounded = true;
            refineOpenedAt = Time.realtimeSinceStartup;
            for (int i = 0; i < refineLockAt.Length; i++) refineLockAt[i] = -100f;
            AudioManager.Play("button_click");
            return true;
        }

        private void CloseKeyRefine() { refineNoGold = false; refineSlot = -1; refineConfirm = 0; refineSending = false; refineError = null; refineOldList = null; refineFlashSounded = true; }

        private DungeonModList RefineList() { var d = DataAt(refineSlot); return DungeonModList.Parse(d == null ? null : d.DungeonMods); }

        private int RefineLockCount(int mods)
        {
            int n = 0;
            for (int i = 0; i < mods; i++) if (((refineLocks >> i) & 1) != 0) n++;
            return n;
        }

        private void SendKeyRefine(WorldObject me, byte action, int mods)
        {
            var p = new KeyRefinePacket { ObjectId = me.Id, SlotId = IndexIn(refineSlot), ItemType = refineItem, Action = action };
            for (int i = 0; i < mods; i++) if (((refineLocks >> i) & 1) != 0) p.Locked.Add((byte)i);
            host.Send(p);
            refineOldList = RefineList(); refineSentAction = action;
            refineSending = true; refineSentAt = Time.realtimeSinceStartup; refineError = null;
        }

        public void SetKeyRefineResult(KeyRefineResultPacket p)
        {
            refineSending = false;
            refineConfirm = 0;
            if (!p.Success) { refineError = p.Data; refineOldList = null; AudioManager.Play("error"); return; }
            string grade; List<int> types;
            if (KeyRefine.Decode(p.Data, out grade, out types))
            {
                int kept = 0;
                for (int i = 0; i < 31; i++) if (((refineLocks >> i) & 1) != 0) kept++;
                refineLocks = (1 << Mathf.Min(kept, types.Count)) - 1;
                RefineAnimStart();
            }
            else refineOldList = null;
            refineError = null;
        }

        public void DrawKeyRefinePopup(WorldObject me)
        {
            if (refineSlot < 0) return;
            if (me == null || ItemAt(refineSlot) != refineItem) { CloseKeyRefine(); return; }
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                if (refineNoGold) refineNoGold = false;
                else if (refineConfirm == 0) CloseKeyRefine(); else if (!refineSending) refineConfirm = 0;
                e.Use();
                return;
            }
            if (refineSending && Time.realtimeSinceStartup - refineSentAt > 5f) { refineSending = false; refineOldList = null; }
            RefineAnimTick();
            var saved = GUI.matrix;
            var savedColour = GUI.color;
            float open = RefineOpenProgress;
            GUI.matrix = Matrix4x4.Translate(new Vector3(0f, -15f * MenuUi.K * (1f - open), 0f));
            GUI.color = new Color(savedColour.r, savedColour.g, savedColour.b, savedColour.a * Mathf.Lerp(0.3f, 1f, open));
            KeyboardMouseInput.Dragging = true;
            var held = EventType.Ignore;
            if ((refineConfirm != 0 || refineNoGold) && (e.isMouse || e.type == EventType.ScrollWheel)) { held = e.type; e.type = EventType.Ignore; }
            var list = RefineShownList();
            var r = RefineRect;
            string title = "Refine: " + ItemName(refineItem);
            MenuUi.Popup(r, "");
            MenuUi.Text(new Rect(r.x + 40f, r.y + 8f, r.width - 80f, 32f), title, MenuUi.TextWidth(title, 32f) <= r.width - 90f ? 32f : 24f, Color.white, TextAnchor.MiddleCenter);
            if (MenuUi.Button(RefineCloseRect(r), "X", "button_red", 18f, !RefineBusy)) { CloseKeyRefine(); GUI.matrix = saved; GUI.color = savedColour; return; }
            var ev = KeyEventOf(refineItem);
            refineEventTip = false;
            DrawRefineKey(r, list);
            if (ev != null) DrawRefineEventBonus(r);
            if (list.Grade.Length > 0 || ev != null) DrawRefineMods(r, list, ev);
            if (refineError != null)
                MenuUi.Text(new Rect(r.x + 323f, r.yMax - 26f, 320f, 20f), refineError, 15f, RefineError, TextAnchor.MiddleCenter);
            DrawRefineFlash(r);
            if (refineEventTip && refineConfirm == 0) EventInfoTip(MenuUi.Mouse);
            if (held != EventType.Ignore) e.type = held;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = savedColour;
            if (refineConfirm != 0)
            {
                var heldConfirm = EventType.Ignore;
                if (refineNoGold && (e.isMouse || e.type == EventType.ScrollWheel)) { heldConfirm = e.type; e.type = EventType.Ignore; }
                DrawRefineConfirm(me, list);
                if (heldConfirm != EventType.Ignore) e.type = heldConfirm;
            }
            if (refineNoGold) DrawRefineNoGold();
            if ((e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) && new Rect(0, 0, MenuUi.W, MenuUi.H).Contains(MenuUi.Mouse)) e.Use();
            GUI.matrix = saved;
        }

        private static Rect RefineCloseRect(Rect r) { return new Rect(r.xMax - 22f - 13.7f, r.y + 22f - 15f, 27.33f, 30f); }
        private static Rect RefineUpgradeRect(Rect r) { return new Rect(r.x + 179f - 87.5f, r.y + 352.5f - 17.96f, 175f, 35.92f); }
        private static Rect RefineRerollRect(Rect r) { return new Rect(r.x + 476f - 82f, r.y + 431.2f - 16f, 164f, 32f); }
        private static Rect RefineConfirmPrice(Rect box) { return new Rect(box.center.x - 76f, box.yMax - 32f - 16f, 152f, 32f); }
        private static Rect RefineConfirmClose(Rect box) { return new Rect(box.xMax - 22f - 13.7f, box.y + 22f - 15f, 27.33f, 30f); }

        private static List<Rect> RefineSlots(Rect r, DungeonModList list, DungeonEvent ev = null)
        {
            var slots = new List<Rect>();
            float y = RefineEventSlotsEnd(r, ev);
            foreach (var m in list.Mods)
            {
                var slot = new Rect(r.x + 328f, y, 280f, ModSlotHeight(DungeonMods.RowFor(m), 256f));
                slots.Add(slot);
                y = slot.yMax + 6f;
            }
            return slots;
        }

        private static Rect RefineLockRect(Rect slot) { return new Rect(slot.xMax + 5f, slot.center.y - 14f, 28f, 28f); }

        private void DrawRefineKey(Rect r, DungeonModList list)
        {
            string g = list.Grade;
            Color main, decor;
            if (!GradeColours(g, out main, out decor)) { main = RefineNoGrade; decor = RefineNoGradeDecor; }
            var panel = new Rect(r.x + 55f, r.y + 41f, 248f, 400f);
            MenuUi.Fill(panel, RefinePanel);
            MenuUi.Fill(new Rect(panel.x, panel.y, 2f, panel.height), RefinePanelEdge);
            MenuUi.Fill(new Rect(panel.xMax - 2f, panel.y, 2f, panel.height), RefinePanelEdge);
            ForgeImage(new Rect(panel.x + 2f, panel.yMax - 26f, 16f, 16f), "gui_deco_custom");
            ForgeImage(new Rect(panel.xMax - 18f, panel.yMax - 26f, 16f, 16f), "gui_deco_custom", null, false, true);
            float cx = panel.center.x, cy = r.y + 185f;
            AtlasDraw(new Rect(r.x + 48f, r.y + 140f, 262f, 89f), "bannerMain", main, true);
            var star = new Rect(cx - 76f, cy - 68f, 152f, 136f);
            AtlasDraw(star, "16x16 Dungeon Modifier Star Border UI Large fill", RefineStarBack, false);
            AtlasDraw(star, "16x16 Dungeon Modifier Star Border UI Large outlines", decor, false);
            AtlasDraw(star, "16x16 Dungeon Modifier Star Border UI Medium fill", RefineStarBack, false);
            AtlasDraw(star, "16x16 Dungeon Modifier Star Border UI Large outlines 2", main, false);
            DrawRefineOutline(star);
            DrawRefineRays(cx, cy);
            var icon = MenuUi.Px(new Rect(cx - 42f, cy - 42f, 84f, 84f));
            Icon(icon, refineItem);
            if (g.Length > 0) DrawRefineShine(icon, g);
            var head = new Rect(cx - 112f, r.y + 270f, 224f, 24f);
            AtlasDraw(head, "attributes_stats_list_dynamic", main, true);
            InCanvas(() => ModBannerDeco(head, decor));
            MenuUi.Text(new Rect(head.x, head.y - 1f, head.width, head.height), g.Length > 0 ? "Grade " + g : "No Grade", 24f, Color.white, TextAnchor.MiddleCenter);
            int gi = KeyRefine.GradeIndex(g);
            string next = KeyRefine.NextGrade(g);
            Color square = main, nextMain, nextDecor;
            bool canUpgrade = next != null && !RefineBusy && refineConfirm == 0;
            if (canUpgrade && MenuUi.Over(RefineUpgradeRect(r)) && GradeColours(next, out nextMain, out nextDecor)) { gi = KeyRefine.GradeIndex(next); square = nextMain; }
            for (int k = 0; k < 5; k++) AtlasDraw(new Rect(cx - 48f + k * 20f, r.y + 300f, 16f, 16f), "0", k <= gi ? square : Color.white, false);
            if (next == null) return;
            int locks = RefineLockCount(list.Mods.Count);
            if (RefineButton(RefineUpgradeRect(r), "Upgrade", KeyRefine.Price(KeyRefine.Upgrade, locks, refineLockCost), canUpgrade))
                OpenRefineConfirm(KeyRefine.Upgrade);
            RefineGradeChange(cx, r.y + 387f, g, next);
        }

        private void DrawRefineMods(Rect r, DungeonModList list, DungeonEvent ev)
        {
            Color main, decor;
            if (!GradeColours(list.Grade, out main, out decor)) { main = RefineNoGrade; decor = RefineNoGradeDecor; }
            var head = new Rect(r.x + 323f, r.y + 50f, 320f, 24f);
            AtlasDraw(head, "attributes_stats_list_dynamic", main, true);
            InCanvas(() => ModBannerDeco(head, decor));
            MenuUi.Text(new Rect(head.x, head.y - 1f, head.width, head.height), "Dungeon Mods", 22f, Color.white, TextAnchor.MiddleCenter);
            var rows = new List<DungeonMods.Row>();
            DrawRefineEventSlots(r, ev, rows);
            var slots = RefineSlots(r, list, ev);
            for (int i = 0; i < slots.Count; i++)
            {
                var row = DungeonMods.RowFor(list.Mods[i]);
                rows.Add(row);
                bool locked = ((refineLocks >> i) & 1) != 0;
                var slot = slots[i];
                InCanvas(() => DrawModSlot(slot, row));
                float overlay = RefineLockAlphaOf(i, locked);
                if (overlay > 0f) MenuUi.Fill(slot, new Color(RefineLockTint.r / 255f, RefineLockTint.g / 255f, RefineLockTint.b / 255f, overlay));
                var toggle = RefineLockRect(slot);
                ForgeImage(toggle, locked ? "icon_lock_with_bg_dungeonmods" : "icon_unlock_with_bg_dungeonmods");
                bool free = !RefineBusy && refineConfirm == 0;
                if (free && (locked || MenuUi.Over(toggle))) RefineFrame(toggle, RefineLockBorder, 2f);
                if (free && MenuUi.Clicked(toggle)) RefineToggleLock(i);
            }
            float y = slots.Count > 0 ? slots[slots.Count - 1].yMax + 4f : RefineEventSlotsEnd(r, ev) - 2f;
            InCanvas(() => DrawBonuses(r.x + 608f, y, 12.88f, 15f, 12f, 11f, 16f, 8f,
                DungeonMods.Total(rows, w => w.Loot), DungeonMods.Total(rows, w => w.Dust), DungeonMods.Total(rows, w => w.Xp), false));
            if (list.Grade.Length == 0) return;
            int locks = RefineLockCount(list.Mods.Count);
            if (RefineButton(RefineRerollRect(r), "Reroll Mods", KeyRefine.Price(KeyRefine.Reroll, locks, refineLockCost), !RefineBusy && refineConfirm == 0 && locks < list.Mods.Count))
                OpenRefineConfirm(KeyRefine.Reroll);
        }

        private static bool RefineButton(Rect b, string label, int price, bool enabled)
        {
            bool hit = MenuUi.Button(b, "", "button_buy", 22f, enabled);
            var tint = enabled ? Color.white : new Color(1f, 1f, 1f, 0.5f);
            MenuUi.Text(new Rect(b.x + 6f, b.y, b.width - 12f, b.height), label, 22f, tint);
            string ps = price.ToString();
            float pw = MenuUi.TextWidth(ps, 22f);
            MenuUi.Text(new Rect(b.xMax - 26f - pw, b.y, pw + 2f, b.height), ps, 22f, tint);
            ForgeImage(new Rect(b.xMax - 26f, b.center.y - 12f - 2f, 24f, 24f), "gold_icon", tint);
            return hit;
        }

        private static void RefineGradeChange(float cx, float cy, string from, string to)
        {
            float word = MenuUi.TextWidth("Grade", 18f) + 4f;
            float wFrom = (from.Length > 0 ? word : 0f) + 16f, wTo = to == null ? 0f : word + 16f;
            float total = wFrom + (to != null ? 26f + wTo : 0f);
            float x = cx - total / 2f;
            x = RefineGradePart(x, cy, from);
            if (to == null) return;
            var arrow = new Rect(x + 8f, cy - 7f, 10f, 14f);
            ForgeTurned(arrow, 90f, () => ForgeImage(arrow, "icon_arrow", Color.white, true));
            RefineGradePart(x + 26f, cy, to);
        }

        private static float RefineGradePart(float x, float cy, string g)
        {
            Color main, decor;
            bool graded = GradeColours(g, out main, out decor);
            if (g.Length > 0) { MenuUi.Text(new Rect(x, cy - 12f, MenuUi.TextWidth("Grade", 18f) + 4f, 24f), "Grade", 18f, Color.white); x += MenuUi.TextWidth("Grade", 18f) + 4f; }
            var box = new Rect(x, cy - 8f, 16f, 16f);
            AtlasDraw(box, "0", graded ? main : Color.white, false);
            if (graded) MenuUi.Text(new Rect(box.x - 4f, box.y - 1.5f, 24f, 18f), g, 16f, Color.white, TextAnchor.MiddleCenter);
            return x + 16f;
        }

        private void DrawRefineConfirm(WorldObject me, DungeonModList list)
        {
            var box = RefineConfirmRect;
            MenuUi.Fill(new Rect(0f, 0f, MenuUi.W, MenuUi.H), new Color(0f, 0f, 0f, 0x33 / 255f));
            float scale, alpha;
            RefineConfirmOpen(out scale, out alpha);
            var pivot = new Vector3(box.center.x * MenuUi.K, box.center.y * MenuUi.K, 0f);
            var oldMatrix = GUI.matrix; var oldColour = GUI.color;
            GUI.matrix = Matrix4x4.Translate(pivot) * Matrix4x4.Scale(new Vector3(scale, scale, 1f)) * Matrix4x4.Translate(-pivot);
            GUI.color = new Color(oldColour.r, oldColour.g, oldColour.b, oldColour.a * alpha);
            try { DrawRefineConfirmBox(me, list, box); }
            finally { GUI.matrix = oldMatrix; GUI.color = oldColour; }
        }

        private void OpenRefineConfirm(byte action) { refineConfirm = action; refineConfirmAt = Time.realtimeSinceStartup; }

        private void DrawRefineConfirmBox(WorldObject me, DungeonModList list, Rect box)
        {
            MenuUi.Popup(box, "Confirm Purchase", false);
            if (!refineSending && MenuUi.Button(RefineConfirmClose(box), "X", "button_red", 18f)) { refineConfirm = 0; return; }
            var pic = new Rect(box.center.x - 30f, box.y + 52f, 60f, 60f);
            MenuUi.Fill(pic, new Color32(65, 65, 65, 255));
            Icon(MenuUi.Px(new Rect(pic.x + 4f, pic.y + 4f, 52f, 52f)), refineItem);
            var panel = new Rect(box.center.x - 94.38f, box.center.y + 16f - 16f, 188.76f, 32f);
            MenuUi.Fill(panel, RefineChangeBack);
            bool upgrade = refineConfirm == KeyRefine.Upgrade;
            RefineGradeChange(panel.center.x, panel.center.y, list.Grade, upgrade ? KeyRefine.NextGrade(list.Grade) : null);
            MenuUi.Text(new Rect(box.x + 24f, box.yMax - 104f, box.width - 48f, 48f), upgrade ? RefineUpgradeText : RefineRerollText, 15f,
                new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.MiddleCenter, true);
            int price = KeyRefine.Price(refineConfirm, RefineLockCount(list.Mods.Count), refineLockCost);
            if (PurchasePriceButton(RefineConfirmPrice(box), price, 0, !refineSending) && !refineSending)
            {
                if (Stat(me, StatsType.Credits) < price) { refineNoGold = true; AudioManager.Play("error"); }
                else SendKeyRefine(me, refineConfirm, list.Mods.Count);
            }
            if (refineSending) PurchaseSendingFrame(box);
        }

        private static void InCanvas(System.Action draw)
        {
            var old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.Scale(new Vector3(MenuUi.K, MenuUi.K, 1f));
            try { draw(); }
            finally { GUI.matrix = old; }
        }

        private static bool KeyGradeColour(ItemDataInfo custom, out Color main)
        {
            main = Color.white;
            if (custom == null) return false;
            string s = custom.DungeonMods;
            if (string.IsNullOrEmpty(s) || s.Length < 2 || s[s.Length - 2] != '|') return false;
            int i = System.Array.IndexOf(KeyGradeLetters, s[s.Length - 1]);
            if (i < 0) return false;
            main = KeyGradeMains[i];
            return true;
        }
        private static readonly char[] KeyGradeLetters = { 'D', 'C', 'B', 'A', 'S' };
        private static readonly Color[] KeyGradeMains =
            { new Color32(0x2A, 0x80, 0x44, 255), new Color32(0x46, 0x62, 0xC8, 255), new Color32(0x78, 0x3F, 0xA1, 255), new Color32(0xE1, 0xB6, 0x1A, 255), new Color32(0x99, 0x10, 0x4D, 255) };

        private static void KeyCorner(Rect r, Color c)
        {
            float s = Mathf.Round(r.width * 0.22f), right = r.xMax - r.width * 0.1f, bottom = r.yMax - r.width * 0.1f;
            const int steps = 6;
            for (int i = 0; i < steps; i++)
            {
                float h = s * (i + 1) / steps;
                Fill(new Rect(right - s + i * s / steps, bottom - h, s / steps + 0.2f, h), c);
            }
        }

        private static float KeyTipHeight(DungeonModList mods, float lineH, float w)
        {
            if (mods == null) return 0f;
            float h = 9f + ModBannerH + 4f + lineH + 6f;
            if (mods.Grade.Length == 0) return h;
            foreach (var m in mods.Mods) h += ModSlotHeight(DungeonMods.RowFor(m), w - 16f - 24f) + 4f;
            return h + 12.88f + 6f;
        }

        private float DrawKeyTip(float x, float y, float w, DungeonModList mods, GUIStyle line, Color divider)
        {
            const float pad = 8f;
            float inner = w - pad * 2f;
            Fill(new Rect(x + pad, y + 3f, inner, 2f), divider); y += 9f;
            Color main, decor;
            bool graded = GradeColours(mods.Grade, out main, out decor);
            if (!graded) { main = KeyTipNoGrade; decor = KeyTipNoGradeDecor; }
            var banner = new Rect(x + pad, y, inner, ModBannerH);
            ModAtlas(banner, "attributes_stats_list_dynamic", main, true);
            ModBannerDeco(banner, decor);
            HudArt.Text(new Rect(banner.x, banner.y - 2.23f, banner.width, banner.height), graded ? "Dungeon Mods" : "No Grade", 20.2f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            y = banner.yMax + 4f;
            var ctrl = new TipLine("LeftControl+" + MouseMark + (graded ? " to change" : " to add dungeon modifiers"), Color.white);
            ctrl.Parts = ctrl.Text.Split(new[] { MouseMark }, System.StringSplitOptions.None);
            float lineH = TmpGui.LineHeight(line), mouseW = (lineH + 2f) * 13f / 16f + 3f;
            float tw = TmpGui.CalcSize(line, ctrl.Parts[0]).x + TmpGui.CalcSize(line, ctrl.Parts[1]).x + mouseW;
            FootLabel(new Rect(x + w / 2f - tw / 2f, y, tw + 4f, lineH), ctrl, line);
            y += lineH + 6f;
            if (!graded) return y;
            var rows = new List<DungeonMods.Row>();
            foreach (var m in mods.Mods)
            {
                var row = DungeonMods.RowFor(m);
                rows.Add(row);
                var slot = new Rect(x + pad, y, inner, ModSlotHeight(row, inner - 24f));
                DrawModSlot(slot, row);
                y = slot.yMax + 4f;
            }
            DrawBonuses(x + w - pad, y, 12.88f, 15f, 12f, 11f, 16f, 8f,
                DungeonMods.Total(rows, r => r.Loot), DungeonMods.Total(rows, r => r.Dust), DungeonMods.Total(rows, r => r.Xp), false);
            return y + 12.88f + 6f;
        }

    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
