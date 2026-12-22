using System;
using System.Globalization;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const float NavY = 206f;
        private static readonly float[] NavX = { 4f, 27f, 50f, 73f };
        private const float NexusX = 151f, MenuX = 174f, CombatX = 111.2f;
        private static readonly Rect XpRect = new Rect(5f, 230.7f, 190f, 19f), HpRect = new Rect(5f, 253.7f, 190f, 19f), MpRect = new Rect(5f, 276.7f, 190f, 19f);
        private static readonly Rect EquipArea = new Rect(6f, 300f, 188f, 50f), TabRow = new Rect(4f, 355.1f, 192f, 20.4f), InventoryBox = new Rect(4f, 374f, 192f, 126f);
        private const float EquipX = 9f, EquipY = 303f, InvX = 9f, InvY = 380f, SlotSize = 44f, SlotStep = 46f;
        private const float QuickX = 10f, QuickY = 471.4f, QuickH = 22.5f;
        private static Rect QuickRect(int k, int open) { float w = (182f - 2f * (open - 1)) / open; return new Rect(QuickX + k * (w + 2f), QuickY, w, QuickH); }
        private static int QuickOpen(WorldObject me) { return me != null && me.Stats.ContainsKey(StatsType.QuickSlot0 + 2) ? 3 : 2; }
        private static string QuickSprite(int k, int open) { return k == 0 ? "gui_inventory_potion_l" : k == open - 1 ? "gui_inventory_potion_r" : "gui_inventory_potion_c"; }
        private const float ListY = 500f;

        private static readonly Color PanelColor = new Color32(0x36, 0x36, 0x36, 255);
        internal static readonly Color HpFill = new Color32(0x87, 0xDA, 0x3E, 255), MpFill = new Color32(0x69, 0x91, 0xF5, 255),
            XpFill = new Color32(0xAF, 0x54, 0xFF, 255), FameFill = new Color32(0xFB, 0x84, 0x26, 255);
        private static readonly Color HpHalf = new Color32(0xFF, 0x80, 0x10, 255), HpLow = new Color32(0xDE, 0x38, 0x3D, 255), HpPlain = new Color32(0xFA, 0x4D, 0x53, 255);
        private static readonly Color UnusableRed = new Color32(0xFF, 0x00, 0x00, 255);

        private float hpDamage = -1f, mpDamage = -1f, hpDropAt, mpDropAt, hpLast = -1f, mpLast = -1f;

        internal const float BarTextDy = 1.9f;

        private static float Fraction(int value, int max) { return max > 0 ? Mathf.Clamp01(value / (float)max) : 0f; }

        internal static Color HpColour(float fraction)
        {
            if (!Options.Bool(OptionRows.HpColorsGuiOption, true)) return HpPlain;
            return fraction >= 0.5f ? HpFill : fraction >= 0.2f ? HpHalf : HpLow;
        }

        private static float FollowDamage(ref float damage, ref float dropAt, float fraction)
        {
            if (damage < 0f || fraction >= damage) { damage = fraction; return damage; }
            if (Event.current.type == EventType.Repaint && Time.time - dropAt > 0.35f) damage = Mathf.MoveTowards(damage, fraction, Time.deltaTime * 0.8f);
            return damage;
        }

        private static void NoteDrop(ref float last, ref float dropAt, float fraction)
        {
            if (last >= 0f && fraction < last - 0.0001f) dropAt = Time.time;
            last = fraction;
        }

        private void Bar(Rect r, float fraction, Color fill, string label, string value, GUIStyle style, Color? valueColor = null, float damage = -1f, float valueWidth = 130f, float labelX = 2.5f, bool fameBar = false)
        {
            HudArt.Sliced(r, "gui_bar_empty");
            if (damage > fraction) HudArt.FilledHorizontal(r, "gui_bar_masked", damage, Color.white);
            HudArt.FilledHorizontal(r, "gui_bar_masked", fraction, fill);
            if (!OptionRows.BarTextShown(fameBar) && !r.Contains(LocalMouse)) return;
            if (!string.IsNullOrEmpty(label)) HudArt.Text(new Rect(r.x + labelX, r.y + BarTextDy, r.width - 5f, r.height), label, 18f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Numbers);
            HudArt.Text(new Rect(r.center.x - valueWidth / 2f, r.y + BarTextDy, valueWidth, r.height), value, 18f, valueColor ?? Color.white, TextAnchor.MiddleCenter, HudArt.Look.Numbers, 14f);
        }

        private void DrawBars(WorldObject me, GUIStyle text)
        {
            int level = Stat(me, StatsType.Level), exp = Stat(me, StatsType.Experience), goal = Stat(me, StatsType.ExperienceGoal);
            int fameNow = Stat(me, StatsType.Fame), fameGoal = Stat(me, StatsType.FameGoal);
            if (level >= 20)
            {
                string fame = xpText.Fresh(fameNow, fameGoal, -1, 1) ? xpText.Text : xpText.Set(fameGoal > 0 ? fameNow + "/" + fameGoal : fameNow.ToString());
                Bar(XpRect, fameGoal > 0 ? Fraction(fameNow, fameGoal) : 1f, FameFill, "Fame", fame, text, null, -1f, 110f, 5f, true);
            }
            else
            {
                string lvl = levelText.Fresh(level, 0, 0, 0) ? levelText.Text : levelText.Set("Lvl " + level);
                string xp = xpText.Fresh(exp, goal, 0, 0) ? xpText.Text : xpText.Set(exp + "/" + goal);
                Bar(XpRect, Fraction(exp, goal), XpFill, lvl, xp, text, null, -1f, 110f, 5f, true);
            }

            int hp = Stat(me, StatsType.HP), maxHp = Mathf.Max(1, Stat(me, StatsType.MaximumHP));
            int mp = Stat(me, StatsType.MP), maxMp = Mathf.Max(1, Stat(me, StatsType.MaximumMP));
            float hf = Fraction(hp, maxHp), mf = Fraction(mp, maxMp);
            NoteDrop(ref hpLast, ref hpDropAt, hf); NoteDrop(ref mpLast, ref mpDropAt, mf);
            int hpBoost = Stat(me, StatsType.HPBoost), mpBoost = Stat(me, StatsType.MPBoost), percent = Options.Bool("barPercent", false) ? 1 : 0;
            string hpLine = hpText.Fresh(hp, maxHp, hpBoost, percent) ? hpText.Text : hpText.Set(BarText(hp, maxHp, hpBoost));
            string mpLine = mpText.Fresh(mp, maxMp, mpBoost, percent) ? mpText.Text : mpText.Set(BarText(mp, maxMp, mpBoost));
            Bar(HpRect, hf, HpColour(hf), "HP", hpLine, text, CharacterStatColors.For(me, StatsType.MaximumHP), FollowDamage(ref hpDamage, ref hpDropAt, hf));
            Bar(MpRect, mf, MpFill, "MP", mpLine, text, CharacterStatColors.For(me, StatsType.MaximumMP), FollowDamage(ref mpDamage, ref mpDropAt, mf));
        }

        private sealed class BarTextCache
        {
            private int a, b, c, d;
            public string Text { get; private set; }
            public bool Fresh(int na, int nb, int nc, int nd)
            {
                if (Text != null && na == a && nb == b && nc == c && nd == d) return true;
                a = na; b = nb; c = nc; d = nd;
                return false;
            }
            public string Set(string text) { return Text = text; }
        }
        private readonly BarTextCache levelText = new BarTextCache(), xpText = new BarTextCache(), hpText = new BarTextCache(), mpText = new BarTextCache();

        private static readonly string[] NavIcons = { "icon_stats", "icon_pet", "icon_exalted", "icon_invite" };
        private readonly List<KeyValuePair<float, string>> navButtons = new List<KeyValuePair<float, string>>();

        private string DrawNavigation(WorldObject me, Vector2 mouse, Event ev)
        {
            string over = null;
            for (int i = 0; i < NavX.Length; i++)
            {
                var b = new Rect(NavX[i], NavY, 22f, 22f);
                bool hot = b.Contains(mouse), selected = i == 0 && attrWindow || i == 1 && petOverview || i == 2 && exaltWindow || i == 3 && missionsWindow;
                if (selected || hot) HudArt.Sliced(b, "options_field_02", selected ? Color.white : new Color(1f, 1f, 1f, 0.6f));
                HudArt.Draw(new Rect(b.x + 1f, b.y + 1f, 20f, 20f), NavIcons[i], i == 3 ? new Color32(0xFC, 0xC0, 0x00, 255) : Color.white);
                if (!hot) continue;
                over = i == 0 ? "stats" : i == 1 ? "pet" : i == 2 ? "exaltation" : "missions";
                if (i == 0 && ev.type == EventType.MouseDown && ev.button == 0) { attrWindow = !attrWindow; if (attrWindow) exaltWindow = petOverview = false; ev.Use(); }
                if (i == 1 && ev.type == EventType.MouseDown && ev.button == 0) { TogglePetOverview(me); ev.Use(); }
                if (i == 2 && ev.type == EventType.MouseDown && ev.button == 0) { ToggleExaltations(); ev.Use(); }
                if (i == 3 && ev.type == EventType.MouseDown && ev.button == 0) { ToggleMissions(); ev.Use(); }
            }
            bool inCombat = (Stat(me, StatsType.Effects) & CombatSystem.FxInCombat) != 0;
            float combatX = CombatX;
            if (DrawBoostIcon(me, mouse, ref combatX)) over = "boost";
            HudArt.Draw(new Rect(combatX, NavY + 1f, 20f, 20f), inCombat ? "icon_combat" : "icon_combat_grey");
            if (new Rect(combatX - 1f, NavY, 22f, 22f).Contains(mouse)) over = "combat";

            var buttons = navButtons;
            buttons.Clear();
            if (AreaName != "Nexus") buttons.Add(new KeyValuePair<float, string>(NexusX, "nexus"));
            buttons.Add(new KeyValuePair<float, string>(MenuX, "menu"));
            foreach (var kv in buttons)
            {
                var b = new Rect(kv.Key, NavY, 22f, 22f);
                bool hot = b.Contains(mouse);
                if (hot) HudArt.Sliced(b, "options_field_02", new Color(1f, 1f, 1f, 0.6f));
                HudArt.Draw(new Rect(b.x + 1f, b.y + 1f, 20f, 20f), kv.Value == "nexus" ? "icon_nexus" : "icon_menu");
                if (!hot) continue;
                over = kv.Value;
                if (ev.type == EventType.MouseDown && ev.button == 0)
                {
                    if (kv.Value == "nexus") host.Send(new EscapePacket());
                    else if (OpenMenu != null) OpenMenu();
                    ev.Use(); AudioManager.Click();
                }
            }
            return over;
        }

        private void DrawSlotItem(Rect slot, int item, ItemDataInfo custom, int equipSlot, bool equipment)
        {
            float s = slot.width / SlotSize;
            Icon(new Rect(slot.x - 2f * s, slot.y - 2f * s, 48f * s, 48f * s), item, custom, equipSlot, equipment);
        }

        private static readonly string[] SlotNumbers = { "1", "2", "3", "4", "5", "6", "7", "8" };

        private void DrawInventorySlot(Rect slot, int index, int item, bool numbered)
        {
            string sprite = index == 0 ? "gui_inventory_tl" : index == 3 ? "gui_inventory_tr" : index == 4 ? "gui_inventory_bl" : index == 7 ? "gui_inventory_br" : "gui_inventory";
            HudArt.Draw(slot, sprite, Unusable(item) ? UnusableRed : Color.white);
            bool empty = item <= 0 || item == 0xffff;
            if (empty && numbered) HudArt.Text(new Rect(slot.x + 3f, slot.y + 7f, 38f, 29.8f), SlotNumbers[index], 36f, new Color32(0x46, 0x46, 0x46, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain);
        }

        private void DrawEquipment(WorldObject me, GUIStyle text)
        {
            HudArt.Sliced(EquipArea, "gui_container_equipment");
            for (int i = 0; i < 4; i++)
            {
                var r = slotRects[i] = new Rect(EquipX + i * SlotStep, EquipY, SlotSize, SlotSize);
                HudArt.Draw(r, "gui_equipment");
                int equipment = SlotItem(me, i);
                NoteEquipped(i, equipment);
                bool empty = equipment <= 0 || equipment == 0xffff;
                if (empty) { EquipmentSlots.DrawEmpty(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, r.height - 2f), EquipmentSlots.Kind(me.Info, i), sheets); continue; }
                if (i == dragSlot) continue;
                Color tint = Color.white;
                if (i == 1)
                {
                    ObjectInfo abi; data.Objects.TryGetValue(equipment, out abi);
                    if ((Stat(me, StatsType.Effects2) & CombatSystem.Fx2Silenced) != 0) tint = new Color32(0x60, 0x60, 0x60, 255);
                    else if (abi != null && Stat(me, StatsType.MP) < AbilityCost(abi)) tint = new Color32(0x80, 0x80, 0x80, 255);
                }
                var old = GUI.color; GUI.color = tint;
                DrawSlotItem(r, equipment, DataAt(i), i, true);
                GUI.color = old;
                if (i == 1 && Time.time < abilityUntil && abilityLength >= 0.9f)
                {
                    float left = Mathf.Clamp01((abilityUntil - Time.time) / abilityLength);
                    Fill(new Rect(r.x, r.yMax - r.height * left, r.width, r.height * left), new Color(0f, 0f, 0f, 0.8f));
                    HudArt.Text(new Rect(r.x, r.y + 3f, r.width, r.height - 6f), UiNumbers.Of(Mathf.CeilToInt(abilityUntil - Time.time)), 32f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Outline);
                }
            }
        }

        private static readonly string[] TabNames = { "Inventory", "Backpack", "Backpack Extender" };
        private static readonly string[] TabIcons = { "icon_inventory", "icon_backpack", "icon_extra_backpack" };
        private int inventoryTab, tabHover = -1;

        private static int TabCount(WorldObject me) { return 1 + BackpackSize(me) / 8; }

        private static Rect TabRect(int t, int tabs)
        {
            float w = (TabRow.width - 2f * (tabs - 1)) / tabs;
            return new Rect(TabRow.x + t * (w + 2f), TabRow.y, w, TabRow.height);
        }

        private static int TabAt(WorldObject me, Vector2 mouse)
        {
            int tabs = TabCount(me);
            for (int t = 0; t < tabs; t++) if (TabRect(t, tabs).Contains(mouse)) return t;
            return -1;
        }

        private static int TabFirst(int tab) { return tab == 0 ? 4 : PackFirst + (tab - 1) * 8; }

        private int FreeSlotIn(WorldObject me, int tab)
        {
            for (int i = 0; i < 8; i++) if (Empty(ItemAt(TabFirst(tab) + i))) return TabFirst(tab) + i;
            return -1;
        }

        private void DrawInventory(WorldObject me, Vector2 mouse)
        {
            int tabs = TabCount(me);
            if (inventoryTab >= tabs) inventoryTab = 0;
            tabHover = TabAt(me, mouse);
            if (dragSlot >= 0 && tabHover >= 0) inventoryTab = tabHover;
            for (int t = 0; t < tabs; t++)
            {
                var tab = TabRect(t, tabs);
                HudArt.Sliced(tab, t == inventoryTab ? "gui_inventory_tabOn" : "gui_inventory_tabOff");
                HudArt.Draw(new Rect(tab.center.x - 8f, tab.center.y - 8f, 16f, 16f), TabIcons[t]);
            }

            HudArt.Sliced(InventoryBox, "gui_container_bottom");
            for (int i = 4; i < BagFirst; i++) slotRects[i] = new Rect(-1000, -1000, 0, 0);
            for (int i = PackFirst; i < slotRects.Length; i++) slotRects[i] = new Rect(-1000, -1000, 0, 0);
            int first = TabFirst(inventoryTab);
            for (int i = 0; i < 8; i++)
            {
                var slot = slotRects[first + i] = new Rect(InvX + (i % 4) * SlotStep, InvY + (i / 4) * SlotStep, SlotSize, SlotSize);
                int item = ItemAt(first + i);
                DrawInventorySlot(slot, i, item, true);
                if (!Empty(item) && first + i != dragSlot) DrawSlotItem(slot, item, DataAt(first + i), -1, false);
            }
        }

        private int quickHover = -1;

        private void DrawQuickSlots(WorldObject me, Vector2 mouse)
        {
            quickHover = -1;
            int open = QuickOpen(me);
            for (int k = 0; k < open; k++)
            {
                var r = QuickRect(k, open);
                HudArt.Sliced(r, QuickSprite(k, open));
                int type = QuickType(me, k), n = me.QuickCounts[k];
                if (k == dragQuick) n--;
                ObjectInfo info;
                if (dragSlot >= 0 && r.Contains(mouse) && QuickFits(me, ItemAt(dragSlot), k)) Fill(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), new Color(1f, 1f, 1f, 0.18f));
                if (type <= 0 || n <= 0 || !data.Objects.TryGetValue(type, out info)) continue;
                if (r.Contains(mouse)) quickHover = k;
                Icon(new Rect(r.center.x - 28f, r.center.y - 14f, 28f, 28f), type);
                int max = Mathf.Max(1, info.QuickslotMax);
                var label = new Rect(r.center.x - 25f, r.center.y - 9f + 2f, 50f, 18f);
                string tail = UiNumbers.Prefixed("/", max);
                float tailWidth = HudArt.Width(tail, 16f);
                HudArt.Text(new Rect(label.x, label.y + 2f, label.width, label.height), tail, 16f, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.MiddleRight, HudArt.Look.Numbers);
                Color c = n >= max ? (Color)new Color32(0x00, 0xFF, 0x0F, 255) : n <= 1 ? (Color)new Color32(0xE7, 0x0E, 0x2E, 255) : (Color)new Color32(0xEC, 0x6F, 0x35, 255);
                HudArt.Text(new Rect(label.x, label.y, label.width - tailWidth, label.height), UiNumbers.Of(n), 24f, c, TextAnchor.MiddleRight, HudArt.Look.Numbers);
            }
        }

        private static int QuickType(WorldObject me, int k) { return Stat(me, (StatsType)((int)StatsType.QuickSlot0 + k)); }

        private int QuickAt(Vector2 mouse)
        {
            int open = QuickOpen(host.Me);
            for (int k = 0; k < open; k++) if (QuickRect(k, open).Contains(mouse)) return k;
            return -1;
        }

        private static readonly int[] ExaltStats = { 0, 1, 2, 3, 4, 5 };
        private static readonly string[] StatShort = { "ATT", "DEF", "SPD", "DEX", "VIT", "WIS" };

        private void StatCell(Rect r, int index, WorldObject me)
        {
            HudArt.Sliced(r, "tooltip_character_statFrame");
            HudArt.Text(new Rect(r.x, r.y - 4f, r.width, 14f), StatShort[index], 14f, new Color32(0x99, 0x99, 0x99, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain);
            int value = Stat(me, StatTypes[index]), exalted = Stat(me, ExaltedStats[index]), bonus = Stat(me, StatBonuses[index]) - exalted;
            string shown = value + (bonus != 0 ? " (" + (bonus > 0 ? "+" : "") + bonus + ")" : "");
            if (exalted != 0)
                shown = "<color=#" + ColorUtility.ToHtmlStringRGB(CharacterStatColors.For(me, StatTypes[index])) + ">" + shown + "</color> <color=#0095FF>(+" + exalted + ")</color>";
            HudArt.Text(new Rect(r.x, r.y + 7f, r.width, 23f), shown, 18f, exalted != 0 ? Color.white : CharacterStatColors.For(me, StatTypes[index]), TextAnchor.MiddleCenter, HudArt.Look.Plain, 14f);
        }

        private static void TooltipFrame(Rect r)
        {
            HudArt.Sliced(new Rect(r.x - 9f, r.y - 6f, r.width + 19f, r.height + 19f), "tooltip_shadow");
            HudArt.Sliced(new Rect(r.x - 5f, r.y - 5f, r.width + 10f, r.height + 10f), "tooltip_normal");
        }

        private static int CombatTrigger(int def)
        {
            float t = Mathf.Min(def, 15) + 0.75f * Mathf.Max(0, Mathf.Min(def, 35) - 15) + 0.5f * Mathf.Max(0, Mathf.Min(def, 65) - 35) + 0.25f * Mathf.Max(0, Mathf.Min(def, 125) - 65);
            return Mathf.Max(1, (int)t);
        }

        private void DrawCombatBox(WorldObject me)
        {
            bool inCombat = (Stat(me, StatsType.Effects) & CombatSystem.FxInCombat) != 0;
            var r = new Rect(AttrBox.x, AttrBox.y, AttrBox.width, 30f + 8f + 4 * 22f + 8f);
            Fill(new Rect(r.x, r.y, r.width, 30f), new Color32(0x1F, 0x1F, 0x21, 255));
            HudArt.Text(new Rect(r.x + 16f, r.y - 2f, r.width - 32f, 30f), inCombat ? "In Combat" : "Out of Combat", 21f, inCombat ? (Color)new Color32(0xD9, 0xA4, 0x0A, 255) : Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            Fill(new Rect(r.x, r.y + 30f, r.width, r.height - 30f), new Color32(0x2D, 0x2D, 0x2D, 255));
            string rate = inCombat ? "50%" : "100%";
            int def = Stat(me, StatsType.Defense) + Stat(me, StatsType.DefenseBonus);
            string[] names = { "VIT Regeneration", "WIS Regeneration", "Pet Assistance", "Combat Trigger" };
            string[] values = { rate, rate, inCombat ? "Slow" : "Normal", CombatTrigger(def) + " Damage" };
            for (int i = 0; i < 4; i++)
            {
                var row = new Rect(r.x + 16f, r.y + 38f + i * 22f, r.width - 32f, 20f);
                HudArt.Text(row, names[i], 16f, new Color32(0x9D, 0x9D, 0x9D, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain);
                HudArt.Text(row, values[i], 16f, Color.white, TextAnchor.MiddleRight, HudArt.Look.Plain);
            }
            TooltipFrame(r);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
