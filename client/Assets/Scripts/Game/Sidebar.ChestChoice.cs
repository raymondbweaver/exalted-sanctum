using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private ChestContentsPacket chestOpen;
        private int chestSlot = -1;
        private int chestUsedSlot = -1, chestUsedType = -1;
        private int chestPicked;
        private float chestScroll;
        private int[] chestDrops;
        private float dropsScroll;
        private const float ChestRowH = 42f, ChestRowGap = 5f, ChestPopupW = 497.8f;
        internal const float ChestOpenSeconds = 0.1f, ChestOpenScale = 1.1f;
        private float chestOpenedAt = -100f;
        private float chestTestSince = -1f;
        private float ChestOpenProgress { get { return Mathf.Clamp01((chestTestSince >= 0f ? chestTestSince : Time.realtimeSinceStartup - chestOpenedAt) / ChestOpenSeconds); } }

        public void OnChestContents(ChestContentsPacket p)
        {
            bool asked = chestAsked.Remove(p.ObjectType);
            chestKnown[p.ObjectType] = p;
            if (asked || p.Items.Length == 0) return;
            var me = host.Me;
            int slot = chestUsedType == p.ObjectType && chestUsedSlot >= 4 ? chestUsedSlot : me == null ? -1 : OwnSlotHolding(me, p.ObjectType);
            if (slot < 0) return;
            chestOpen = p;
            chestOpenedAt = Time.realtimeSinceStartup;
            chestSlot = slot;
            chestPicked = 0;
            chestScroll = 0f;
        }

        public void OnChestResult(ChestResultPacket p)
        {
            chestOpen = null;
            if (p.Items.Length == 0) return;
            chestDrops = p.Items;
            dropsScroll = 0f;
        }

        private static int OwnSlotHolding(WorldObject me, int type)
        {
            for (int s = 4; s < 12 + BackpackSize(me); s++) if (SlotItem(me, s) == type) return s;
            return -1;
        }

        private static string ChestPrompt(byte kind)
        {
            if (ChestKind.IsSelection(kind)) return "Choose <color=#ffb741>one item</color> to receive";
            if (ChestKind.IsRandom(kind)) return "You will receive <color=#ffb741>one random item</color> from this list.";
            return "You will receive <color=#ffb741>all items</color> from this list.";
        }

        public void DrawChestChoicePopup()
        {
            PumpChestAsks();
            if (chestDrops != null) { DrawChestDrops(); return; }
            var p = chestOpen;
            if (p == null) return;
            var me = host.Me;
            if (me == null) { chestOpen = null; return; }
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { CancelChest(); e.Use(); return; }
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            KeyboardMouseInput.Dragging = true;
            float W = MenuUi.W, H = MenuUi.H;
            var mouse = MenuUi.Mouse;
            bool choose = ChestKind.IsSelection(p.Kind);
            float h = 48f + 42.17f + 4f + 350f + 73f;
            var r = new Rect(W / 2f - ChestPopupW / 2f, H / 2f - h / 2f, ChestPopupW, h);
            float open = ChestOpenProgress;
            MenuUi.Fill(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, open * 100f / 255f));
            if (open < 1f)
            {
                float scale = Mathf.Lerp(ChestOpenScale, 1f, open);
                var pivot = new Vector3(W / 2f * MenuUi.K, H / 2f * MenuUi.K, 0f);
                GUI.matrix = Matrix4x4.Translate(pivot) * Matrix4x4.Scale(new Vector3(scale, scale, 1f)) * Matrix4x4.Translate(-pivot);
            }
            MenuUi.Popup(r, "Chest preview", false);
            var prompt = new Rect(r.x + 12f, r.y + 48f, r.width - 24f, 42.17f);
            MenuUi.Text(prompt, ChestPrompt(p.Kind), 18f, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.MiddleCenter, true, true);
            var box = new Rect(r.x + 12f, prompt.yMax + 4f, r.width - 24f, 350f);
            int over = ChestRows(box, p.Items, ref chestScroll, choose ? chestPicked : -1, choose);
            if (choose && over >= 0 && MenuUi.Clicked(ChestRowRect(box, over, chestScroll))) chestPicked = over;
            var ok = new Rect(r.center.x - 74.9f - 90f, r.yMax - 35f - 16f, 180f, 32f);
            var close = new Rect(r.center.x + 95.2f - 66.05f, r.yMax - 35f - 16f, 132.11f, 32f);
            if (MenuUi.Button(ok, "OK", "button_primary", 18f))
            {
                host.Send(ChestConfirm(true));
                chestOpen = null;
            }
            else if (MenuUi.Button(close, "Close", "button_red")) CancelChest();
            GUI.matrix = Matrix4x4.identity;
            if (chestOpen != null && over >= 0 && e.type == EventType.Repaint) DrawScreenItemTooltip(p.Items[over]);
            if ((e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) && new Rect(0, 0, W, H).Contains(mouse)) e.Use();
            GUI.matrix = saved;
        }

        private ChestConfirmPacket ChestConfirm(bool ok)
        {
            var p = chestOpen;
            return new ChestConfirmPacket
            {
                Confirm = ok, ObjectId = host.Me != null ? host.Me.Id : 0, SlotId = chestSlot, ObjectType = p.ObjectType,
                Choice = (short)(ok && ChestKind.IsSelection(p.Kind) ? chestPicked : 0)
            };
        }

        private void CancelChest()
        {
            host.Send(ChestConfirm(false));
            chestOpen = null;
        }

        private void DrawChestDrops()
        {
            var e = Event.current;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.Return)) { chestDrops = null; e.Use(); return; }
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            KeyboardMouseInput.Dragging = true;
            float W = MenuUi.W, H = MenuUi.H;
            float h = 48f + 42.17f + 4f + 240f + 73f;
            var r = new Rect(W / 2f - ChestPopupW / 2f, H / 2f - h / 2f, ChestPopupW, h);
            MenuUi.Popup(r, "Drops from the chest");
            var desc = new Rect(r.x + 12f, r.y + 48f, r.width - 24f, 42.17f);
            MenuUi.Text(desc, "You received these items:", 18f, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.MiddleCenter);
            var box = new Rect(r.x + 12f, desc.yMax + 4f, r.width - 24f, 240f);
            var items = chestDrops;
            int over = ChestRows(box, items, ref dropsScroll, -1, false);
            if (MenuUi.Button(new Rect(r.center.x - 90f, r.yMax - 35f - 16f, 180f, 32f), "OK", "button_primary", 18f)) chestDrops = null;
            if (chestDrops != null && over >= 0 && e.type == EventType.Repaint) DrawScreenItemTooltip(items[over]);
            if ((e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) && new Rect(0, 0, W, H).Contains(MenuUi.Mouse)) e.Use();
            GUI.matrix = saved;
        }

        private static Rect ChestRowRect(Rect box, int i, float scroll)
        {
            return new Rect(box.x + (box.width - 452.2f) / 2f - 5f, box.y + 8f + i * (ChestRowH + ChestRowGap) - scroll, 452.2f, ChestRowH);
        }

        private int ChestRows(Rect box, int[] items, ref float scroll, int lit, bool hover)
        {
            var e = Event.current;
            var mouse = MenuUi.Mouse;
            ForgeSliced(box, "options_volume_slider", new Color32(0x1A, 0x1A, 0x1C, 0x3C));
            float top = box.y + 8f, bottom = box.yMax - 8f;
            float most = Mathf.Max(0f, items.Length * (ChestRowH + ChestRowGap) - ChestRowGap - (bottom - top));
            if (e.type == EventType.ScrollWheel && box.Contains(mouse)) { scroll = Mathf.Clamp(scroll + e.delta.y * 20f, 0f, most); e.Use(); }
            scroll = Mathf.Clamp(scroll, 0f, most);
            float k = MenuUi.Px(new Rect(0f, 0f, 1f, 1f)).width;
            int over = -1;
            for (int i = 0; i < items.Length; i++)
            {
                var row = ChestRowRect(box, i, scroll);
                if (row.y < top - 0.5f || row.yMax > bottom + 0.5f) continue;
                ForgeSliced(row, "gui_container", new Color(1f, 1f, 1f, 0x99 / 255f));
                float icon = 13f + 6f / k;
                Icon(MenuUi.Px(new Rect(row.x + 14f - icon / 2f, row.center.y - icon / 2f, icon, icon)), items[i]);
                var name = new Rect(row.x + 29.94f, row.y, row.width - 29.94f - 7f, row.height);
                string label = ItemName(items[i]);
                MenuUi.Text(name, label, FitSize(label, 14f, name.width), new Color32(0xE9, 0xE9, 0xE9, 255));
                if (i == lit) ForgeSliced(row, "gui_inventory_inUse", new Color(1f, 1f, 1f, 0x64 / 255f));
                if (row.Contains(mouse) && over < 0) over = i;
            }
            if (most > 0f) scroll = DrawPetScrollbar("chestchoice.scroll.186", new Rect(box.xMax - 10.21f, box.y + 4f, 6f, box.height - 8f), scroll, most, bottom - top);
            return over;
        }

    }
}
// Last modified by raymond at 7:34 PM EST December 15th, 2026
