using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        internal string AreaMods = "";
        private string areaModsParsed;
        private DungeonModList areaModList;
        private float modsViewSince = -1f;
        internal const float ModsViewW = 230f, ModsViewTop = 71.2f, ModsViewRightIn = 473.4f, ModsCompactW = 220f;
        internal const float DungeonIconW = 43.76f, DungeonIconH = 38.81f, DungeonColumnTop = 82.7f, DungeonColumnStep = 43.81f;
        private const float ModsViewGrowSeconds = 0.333f;
        private static readonly Color32 CompactDesc = new Color32(0xD8, 0xD8, 0xD8, 255), ModsDivider = new Color32(0x7B, 0x7C, 0x7D, 255);
        internal Rect DungeonIconShown;
        internal readonly List<Rect> ModsViewRowsShown = new List<Rect>();
        internal Rect ModsViewShown;

        private DungeonModList AreaModList()
        {
            if (areaModsParsed != AreaMods)
            {
                areaModsParsed = AreaMods;
                areaModList = string.IsNullOrEmpty(AreaMods) ? null : DungeonModList.Parse(AreaMods);
                if (areaModList != null) areaModList.Mods.RemoveAll(m => !DungeonMods.Known(m));
            }
            return areaModList != null && areaModList.Mods.Count > 0 ? areaModList : null;
        }

        internal void DrawDungeonModsView(float gameW, string mapName, bool input)
        {
            ModsViewRowsShown.Clear(); ModsViewShown = new Rect(); DungeonIconShown = new Rect();
            float top = DrawCommunityButton(gameW, mapName, input);
            var mods = AreaModList();
            if (mods == null) { modsViewSince = -1f; return; }
            var box = new Rect(gameW - 20.9f - DungeonIconW / 2f, top, DungeonIconW, DungeonIconH);
            DungeonIconShown = box;
            var c = new Vector2(box.xMax - 25f, box.center.y);
            HudArt.Sliced(new Rect(c.x - 20f, c.y - 20f, 40f, 40f), "quests_checkbox");
            int portal = PortalOf(mapName ?? "");
            if (portal >= 0) Icon(new Rect(c.x - 19f, c.y - 19f, 38f, 38f), portal);
            ModAtlas(new Rect(box.xMax - 35.8f - 7.095f, box.center.y - 10.09f - 7.095f, 14.19f, 14.19f), "icon_info", Color.white, false);

            var mouse = new Vector2(Input.mousePosition.x, UnityEngine.Screen.height - Input.mousePosition.y) / Scale;
            bool over = input && box.Contains(mouse);
            if (!over) { modsViewSince = -1f; return; }
            if (modsViewSince < 0f) modsViewSince = Time.unscaledTime;
            float grow = Mathf.Clamp01((Time.unscaledTime - modsViewSince) / ModsViewGrowSeconds);
            DrawModsList(new Vector2(gameW + Width - ModsViewRightIn, ModsViewTop), mods, grow);
        }

        private void DrawModsList(Vector2 at, DungeonModList mods, float grow)
        {
            var rows = new List<DungeonMods.Row>();
            foreach (var m in mods.Mods) rows.Add(DungeonMods.RowFor(m));
            float h = 0f;
            foreach (var r in rows) h += CompactSlotHeight(r) + 4f;
            h += 12.88f + 4f + 8f + 4f;
            ModsViewShown = new Rect(at.x, at.y, ModsViewW, h);
            if (grow <= 0f) return;
            var old = GUI.matrix;
            if (grow < 1f) GUI.matrix = old * Matrix4x4.TRS(new Vector3(0f, at.y, 0f), Quaternion.identity, new Vector3(1f, grow, 1f)) * Matrix4x4.TRS(new Vector3(0f, -at.y, 0f), Quaternion.identity, Vector3.one);
            float y = at.y;
            foreach (var r in rows)
            {
                var slot = new Rect(at.x + 6f, y, ModsCompactW, CompactSlotHeight(r));
                DrawCompactSlot(slot, r);
                ModsViewRowsShown.Add(slot);
                y = slot.yMax + 4f;
            }
            float right = at.x + 6f + ModsCompactW;
            DrawBonuses(right, y, 12.88f, 15f, 12f, 11f, 16f, 8f,
                DungeonMods.Total(rows, r => r.Loot), DungeonMods.Total(rows, r => r.Dust), DungeonMods.Total(rows, r => r.Xp), false);
            y += 12.88f + 4f;
            HudArt.Sliced(new Rect(at.x + 6f, y + 3f, ModsCompactW, 2f), "tooltip_separateLine", ModsDivider);
            GUI.matrix = old;
        }

        private static float CompactSlotHeight(DungeonMods.Row row)
        {
            float desc = string.IsNullOrEmpty(row.Desc) ? 0f : Mathf.Max(11.38f, HudArt.Height(row.Desc, 16f, 204f));
            return Mathf.Max(39.64f, 8f + 16.26f + desc + 4f);
        }

        private static void DrawCompactSlot(Rect slot, DungeonMods.Row row)
        {
            ModAtlas(slot, "attributes_stats_list", ModSlotBack, true);
            ModAtlas(slot, "attributes_stats_list_mask_border", row.Category == 1 ? ModUniqueBorder : row.Category == 3 ? ModRewardBorder : ModSlotBorder, true);
            float x = slot.x + 8f, top = slot.y + 8f;
            string icon = row.Category == 1 ? "Unique" : row.Category == 2 ? "DungeonUnique" : row.Category == 3 ? "Reward" : null;
            if (icon != null) ModAtlas(new Rect(x, top + 8.13f - 6f, 12f, 12f), icon, Color.white, false);
            float tx = x + (icon != null ? 16f : 0f);
            HudArt.Text(new Rect(tx, top, 204f - (tx - x), 16.26f), row.Name, 18f, ModTitle, TextAnchor.MiddleLeft, HudArt.Look.Shadows);
            DrawBonuses(slot.xMax - 4f, top + 8.13f - 6f, 12f, 12f, 8f, 8f, 12f, 2f, row.Loot, row.Dust, row.Xp, true);
            if (!string.IsNullOrEmpty(row.Desc))
                HudArt.Text(new Rect(x, top + 16.26f, 204f, Mathf.Max(11.38f, HudArt.Height(row.Desc, 16f, 204f))), row.Desc, 16f, CompactDesc, TextAnchor.UpperLeft, HudArt.Look.Shadows, 0f, FontStyle.Normal, true);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
