using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const int ForgeCostBarLimit = 8;

        private void DrawCostBar(ForgeRecipe r, float x, float cy, float right)
        {
            int shown = 0;
            for (int m = ForgeRules.Materials - 1; m >= 0; m--)
            {
                if (r.Costs[m] <= 0) continue;
                string s = r.Costs[m].ToString();
                float w = MenuUi.TextWidth(s, 16f), size = m == 3 ? 22f : 24f;
                if (x + w + size > right) { MenuUi.Text(new Rect(x, cy - 9f, 14f, 18f), "...", 18f, Color.white); return; }
                MenuUi.Text(new Rect(x, cy - 9f, w + 1f, 18f), s, 16f, ForgeGets(m) >= r.Costs[m] ? ReqEnough : ReqShort);
                ForgeImage(new Rect(x + w, cy - size / 2f, size, size), MaterialSprites[m]);
                x += w + size + 4f;
                shown++;
            }
            foreach (var it in r.Items)
            {
                if (shown >= ForgeCostBarLimit) break;
                string s = it.Value.ToString();
                float w = MenuUi.TextWidth(s, 18f);
                if (x + w + 18f > right) { MenuUi.Text(new Rect(x, cy - 9f, 14f, 18f), "...", 18f, Color.white); return; }
                MenuUi.Text(new Rect(x, cy - 9f, w + 1f, 18f), s, 18f, forgeOfferedTypes.Count(t => t == it.Key) >= it.Value ? ReqEnough : ReqShort);
                Icon(MenuUi.Px(new Rect(x + w, cy - 10f, 20f, 20f)), it.Key, null, -1, false, 12f * MenuUi.K);
                x += w + 24f;
                shown++;
            }
            if (ForgeCostBarMore(r)) MenuUi.Text(new Rect(x, cy - 9f, 14f, 18f), "...", 18f, Color.white);
        }

        private static bool ForgeCostBarMore(ForgeRecipe r) { return r.Labels.Length > 0 || r.Costs.Count(c => c > 0) + r.Items.Length >= ForgeCostBarLimit; }

        private int ForgeDetailsColumns(ForgeRecipe r) { return r.Costs.Count(c => c > 0) + r.Labels.Length + r.Items.Length; }

        private int ForgeDetailsLines(ForgeRecipe r, float width)
        {
            int perLine = Mathf.Max(1, Mathf.FloorToInt((width - 16f) / ForgeDetailsCol));
            return Mathf.Max(1, Mathf.CeilToInt(ForgeDetailsColumns(r) / (float)perLine));
        }

        private float ForgeDetailsHeight(ForgeRecipe r, ForgeOutcome outcome, float width)
        {
            string need = ForgeDescription(r);
            float h = (outcome.Ok ? 10f : 25f) + ForgeDetailsLines(r, width) * ForgeDetailsLine + (forgeMinRarity > 0 ? 20f : 0f)
                - 4f + (need != "" ? MenuUi.TextHeight(need, 14f, width - 80f) : 0f) + 8f;
            return Mathf.Max(ForgeDetailsMin, h);
        }

        private void DrawForgeDetails(ForgeRecipe r, ForgeOutcome outcome, Rect panel)
        {
            ForgeSliced(panel, "forge_details_panel");
            float y = panel.y + 10f;
            if (!outcome.Ok)
            {
                MenuUi.Text(new Rect(panel.x + 8f, panel.y + 5f, panel.width - 16f, 16f), ForgeReason(r, outcome), 14f, ForgeError, TextAnchor.MiddleCenter);
                y = panel.y + 25f;
            }
            var cols = new List<Action<Rect>>();
            for (int m = ForgeRules.Materials - 1; m >= 0; m--)
            {
                if (r.Costs[m] <= 0) continue;
                int mm = m;
                cols.Add(c =>
                {
                    string s = r.Costs[mm].ToString();
                    float w = MenuUi.TextWidth(s, 16f), left = c.center.x - (w + 24f) / 2f;
                    MenuUi.Text(new Rect(left, c.y, w + 1f, 18f), s, 16f, ForgeGets(mm) >= r.Costs[mm] ? ReqEnough : ReqShort);
                    ForgeImage(new Rect(left + w, c.y + 9f - 12f, 24f, 24f), MaterialSprites[mm]);
                    ForgeColumnName(c, ForgeRules.Names[mm]);
                });
            }
            foreach (var l in r.Labels)
            {
                var need = l;
                cols.Add(c =>
                {
                    int have = forgeOfferedTypes.Count(t => need.Matches(LabelsOf(t)));
                    string s = need.Amount.ToString();
                    float w = MenuUi.TextWidth(s, 16f), iw = DrawLabelIcons(need, 0f, 0f, 20f, false);
                    if (iw < 0f) MenuUi.Text(new Rect(c.x, c.y, c.width, 18f), s, 16f, have >= need.Amount ? ReqEnough : ReqShort, TextAnchor.MiddleCenter);
                    else
                    {
                        float left = c.center.x - (w + 4f + iw) / 2f;
                        MenuUi.Text(new Rect(left, c.y, w + 1f, 18f), s, 16f, have >= need.Amount ? ReqEnough : ReqShort);
                        DrawLabelIcons(need, left + w + 4f, c.y + 9f, 20f);
                    }
                    ForgeColumnName(c, string.Join(" or ", need.AnyOf.Select(LabelText).ToArray()));
                });
            }
            foreach (var it in r.Items)
            {
                var need = it;
                cols.Add(c =>
                {
                    int have = forgeOfferedTypes.Count(t => t == need.Key);
                    string s = need.Value.ToString();
                    float w = MenuUi.TextWidth(s, 16f), left = c.center.x - (w + 24f) / 2f;
                    MenuUi.Text(new Rect(left, c.y, w + 1f, 18f), s, 16f, have >= need.Value ? ReqEnough : ReqShort);
                    Icon(MenuUi.Px(new Rect(left + w + 4f, c.y - 1f, 20f, 20f)), need.Key, null, -1, false, 12f * MenuUi.K);
                    ForgeColumnName(c, ItemName(need.Key));
                });
            }
            int perLine = Mathf.Max(1, Mathf.FloorToInt((panel.width - 16f) / ForgeDetailsCol));
            for (int i = 0; i < cols.Count; i++)
            {
                int line = i / perLine, inLine = Mathf.Min(perLine, cols.Count - line * perLine);
                float cx = panel.center.x - inLine * ForgeDetailsCol / 2f + (i % perLine) * ForgeDetailsCol;
                cols[i](new Rect(cx, y + line * ForgeDetailsLine, ForgeDetailsCol, ForgeDetailsLine));
            }
            if (cols.Count == 0) MenuUi.Text(new Rect(panel.x, y, panel.width, 18f), "No materials", 14f, MenuUi.Grey, TextAnchor.MiddleCenter);
            y += ForgeDetailsLines(r, panel.width) * ForgeDetailsLine - 4f;
            EnchantSlotsDef madeSlots;
            if (forgeMinRarity > 0 && data.Enchant.Slots.TryGetValue(r.Type, out madeSlots))
            {
                bool exact = forgeMinRarity >= EnchantRules.MaxSlots || madeSlots.SlotChance[forgeMinRarity] * madeSlots.ForgeSlotMod <= 0f;
                MenuUi.Text(new Rect(panel.x + 20f, y, panel.width - 40f, 18f), "Will produce item of rarity " + EnchantRules.Rarities[forgeMinRarity] + (exact ? "" : " or higher"),
                    14f, RarityColor(forgeMinRarity), TextAnchor.UpperCenter);
                y += 20f;
            }
            string text = ForgeDescription(r);
            if (text != "") MenuUi.Text(new Rect(panel.x + 40f, y, panel.width - 80f, panel.yMax - y), text, 14f, ForgeNeedText, TextAnchor.UpperCenter, true);
            ForgeImage(new Rect(panel.x + 22f - 15.67f, panel.yMax - 22f - 15.67f, 31.33f, 31.33f), "gui_deco");
            ForgeImage(new Rect(panel.xMax - 22f - 15.67f, panel.yMax - 22f - 15.67f, 31.33f, 31.33f), "gui_deco", null, false, true);
        }

        private static void ForgeColumnName(Rect c, string name)
        {
            float size = 16f, room = c.width - 16f;
            while (size > 8f && MenuUi.TextWidth(name, size) > room) size -= 0.5f;
            MenuUi.Text(new Rect(c.x, c.y + 17f, c.width, 16f), name, size, Color.white, TextAnchor.MiddleCenter);
        }

        private static void DrawScreenScrollbar(Rect track, float scroll, float total, float view, bool always, out Rect up, out Rect down, out Rect handle)
        {
            float max = Mathf.Max(0f, total - view);
            ForgeSliced(track, "attributes_stats_list_dynamic", new Color32(0x32, 0x32, 0x32, 255));
            up = new Rect(track.center.x - 8f, track.y - 10f - 8f, 16f, 16f);
            down = new Rect(track.center.x - 8f, track.yMax + 10f - 8f, 16f, 16f);
            ForgeImage(up, "scroll_up");
            ForgeImage(down, "scroll_down");
            float hh = Mathf.Max(20f, track.height * Mathf.Min(1f, view / Mathf.Max(1f, total)));
            handle = new Rect(track.x, track.y + (track.height - hh) * (max > 0f ? Mathf.Clamp01(scroll / max) : 0f), track.width, hh);
            if (always || max > 0f) ForgeSliced(handle, "attributes_stats_list_dynamic", new Color32(0xB3, 0xB3, 0xB3, 255));
        }

        private float ForgeScrollbar(Rect track, float scroll, float total, float view, int id, Vector2 mouse, Event e)
        {
            float max = Mathf.Max(0f, total - view);
            Rect up, down, handle;
            DrawScreenScrollbar(track, scroll, total, view, true, out up, out down, out handle);
            if (!ForgeTakesInput) return Mathf.Clamp(scroll, 0f, max);
            if (MenuUi.Clicked(up)) scroll -= ForgeRowH;
            else if (MenuUi.Clicked(down)) scroll += ForgeRowH;
            else scroll = ScrollDrag.Update("forge" + id, track, handle, Mathf.Clamp(scroll, 0f, max), max, view, true, mouse);
            return Mathf.Clamp(scroll, 0f, max);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
