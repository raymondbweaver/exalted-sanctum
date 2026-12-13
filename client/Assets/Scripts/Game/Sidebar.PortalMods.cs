using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        internal const float ModSlotW = 224f, ModBannerW = 224.42f, ModBannerH = 17.61f, ModFooterH = 30f;
        private static readonly Color32 ModInfoBack = new Color32(0x33, 0x33, 0x33, 255), ModTitle = new Color32(0xB3, 0xB3, 0xB3, 255),
            ModDesc = new Color32(0xD9, 0xD9, 0xD9, 255), ModSlotBack = new Color32(0x16, 0x16, 0x16, 0xBF), ModSlotBorder = new Color32(0x51, 0x53, 0x56, 255),
            NoGradeBanner = new Color32(0x4B, 0x46, 0xC8, 255), NoGradeDecor = new Color32(0x2E, 0x2B, 0x7B, 255),
            ModUniqueBorder = new Color32(149, 163, 182, 255), ModRewardBorder = new Color32(171, 138, 47, 255);
        internal readonly System.Collections.Generic.List<Rect> PortalModRowsShown = new System.Collections.Generic.List<Rect>();
        internal string PortalGradeShown = "";

        internal static bool GradeColours(string grade, out Color main, out Color decor)
        {
            string a = null, b = null;
            switch (grade)
            {
                case "D": a = "#2A8044"; b = "#1E552F"; break;
                case "C": a = "#4662C8"; b = "#384994"; break;
                case "B": a = "#783FA1"; b = "#482561"; break;
                case "A": a = "#E1B61A"; b = "#D18218"; break;
                case "S": a = "#99104D"; b = "#7A0D3E"; break;
            }
            main = decor = Color.white;
            return a != null && ColorUtility.TryParseHtmlString(a, out main) && ColorUtility.TryParseHtmlString(b, out decor);
        }

        private static DungeonModList PortalMods(WorldObject o)
        {
            if (o == null || string.IsNullOrEmpty(o.DungeonMods)) return null;
            var list = DungeonModList.Parse(o.DungeonMods);
            list.Mods.RemoveAll(m => !DungeonMods.Known(m));
            return list;
        }

        private static float ModInfoHeight(DungeonModList mods)
        {
            if (mods == null || mods.Mods.Count == 0) return 0f;
            float h = 6f + ModBannerH + 4f;
            foreach (var m in mods.Mods) h += ModSlotHeight(DungeonMods.RowFor(m)) + 4f;
            return h + 12.88f + 7f;
        }

        private static float ModSlotHeight(DungeonMods.Row row, float textW = 200f)
        {
            float title = Mathf.Max(16f, HudArt.Height(row.Name, 18f, textW));
            float desc = string.IsNullOrEmpty(row.Desc) ? 0f : HudArt.Height(row.Desc, 16f, textW);
            return Mathf.Max(52f, 8f + title + 2f + desc + 8f);
        }

        private void DrawPortalGrade(Rect tip, DungeonModList mods)
        {
            PortalGradeShown = "";
            Color main, decor;
            if (mods == null || !GradeColours(mods.Grade, out main, out decor)) return;
            var box = new Rect(tip.xMax - 12.7f - 9f, tip.y + 25f - 9f, 18f, 18f);
            ModAtlas(box, "0", main, false);
            HudArt.Text(new Rect(box.x - 4f, box.y - 1.38f, 26f, 18f), mods.Grade, 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            PortalGradeShown = mods.Grade;
        }

        private float DrawPortalModInfo(Rect tip, float y, DungeonModList mods)
        {
            PortalModRowsShown.Clear();
            float h = ModInfoHeight(mods);
            if (h <= 0f) return 0f;
            Fill(new Rect(tip.x, y, tip.width, h), ModInfoBack);
            Color main, decor;
            if (!GradeColours(mods.Grade, out main, out decor)) { main = NoGradeBanner; decor = NoGradeDecor; }
            var banner = new Rect(tip.x + (tip.width - ModBannerW) / 2f, y + 6f, ModBannerW, ModBannerH);
            ModAtlas(banner, "attributes_stats_list_dynamic", main, true);
            ModBannerDeco(banner, decor);
            HudArt.Text(new Rect(banner.x, banner.y - 2.23f, banner.width, banner.height), "Dungeon Mods", 20.2f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            float sy = banner.yMax + 4f;
            foreach (var m in mods.Mods)
            {
                var row = DungeonMods.RowFor(m);
                var slot = new Rect(tip.x + 8f, sy, ModSlotW, ModSlotHeight(row));
                DrawModSlot(slot, row);
                PortalModRowsShown.Add(slot);
                sy = slot.yMax + 4f;
            }
            var rows = new System.Collections.Generic.List<DungeonMods.Row>();
            foreach (var m in mods.Mods) rows.Add(DungeonMods.RowFor(m));
            DrawBonuses(tip.x + tip.width - 8f, sy, 12.88f, 15f, 12f, 11f, 16f, 8f,
                DungeonMods.Total(rows, r => r.Loot), DungeonMods.Total(rows, r => r.Dust), DungeonMods.Total(rows, r => r.Xp), false);
            return h;
        }

        private void DrawModSlot(Rect slot, DungeonMods.Row row)
        {
            ModAtlas(slot, "attributes_stats_list", ModSlotBack, true);
            ModAtlas(slot, "attributes_stats_list_mask_border", row.Category == 1 ? ModUniqueBorder : row.Category == 3 ? ModRewardBorder : ModSlotBorder, true);
            float x = slot.x + 12f, top = slot.y + 8f, textW = slot.width - 24f;
            float titleH = Mathf.Max(16f, HudArt.Height(row.Name, 18f, textW));
            string icon = row.Category == 1 ? "Unique" : row.Category == 2 ? "DungeonUnique" : row.Category == 3 ? "Reward" : null;
            if (icon != null) ModAtlas(new Rect(x, top + titleH / 2f - 6f, 12f, 12f), icon, Color.white, false);
            float tx = x + (icon != null ? 20f : 0f);
            HudArt.Text(new Rect(tx, top, textW - (tx - x), titleH), row.Name, 18f, ModTitle, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            DrawBonuses(slot.xMax - 8f, top + titleH / 2f - 6f, 12f, 12f, 8f, 8f, 12f, 2f, row.Loot, row.Dust, row.Xp, true);
            if (!string.IsNullOrEmpty(row.Desc))
                HudArt.Text(new Rect(x, top + titleH + 2f, textW, HudArt.Height(row.Desc, 16f, textW)), row.Desc, 16f, ModDesc, TextAnchor.UpperLeft, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
        }

        private static void DrawBonuses(float right, float y, float h, float size, float loot, float dust, float xp, float gap, string lootText, string dustText, string xpText, bool brackets)
        {
            string[] texts = { lootText, dustText, xpText };
            float[] icons = { loot, dust, xp };
            float[] widths = new float[3];
            float total = 0f; int n = 0;
            for (int i = 0; i < 3; i++)
            {
                if (string.IsNullOrEmpty(texts[i])) continue;
                widths[i] = icons[i] + (i == 2 ? -1f : 1f) + HudArt.Width(texts[i], size);
                total += widths[i] + (n > 0 ? gap : 0f); n++;
            }
            if (n == 0) return;
            float x = right - total;
            if (brackets) { ModAtlas(new Rect(x - 3f, y, 4.67f, h), "IndividualBracketBorder", Color.white, true); ModAtlas(new Rect(right - 1.67f, y, 4.67f, h), "IndividualBracketBorder", Color.white, true, true); }
            for (int i = 0; i < 3; i++)
            {
                if (string.IsNullOrEmpty(texts[i])) continue;
                var box = new Rect(x, y + (h - icons[i]) / 2f, icons[i], icons[i]);
                if (i == 0) ExaltUi.Draw(box, "LootBag", Color.white);
                else ModAtlas(box, i == 1 ? "purpleDust_NoColorIcon" : "icon_xp", Color.white, false);
                float tx = box.xMax + (i == 2 ? -1f : 1f);
                HudArt.Text(new Rect(tx, y - 1f, HudArt.Width(texts[i], size) + 2f, h + 2f), texts[i], size, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                x += widths[i] + gap;
            }
        }

        private static void ModBannerDeco(Rect banner, Color decor)
        {
            var sp = ExaltedSanctum.UI.UiAtlas.Get("refinement_deco");
            if (sp == null) return;
            var t = sp.texture; var tr = sp.textureRect;
            float full = banner.height * 3f, w = Mathf.Min(full, banner.width / 2f), fu = w / full;
            float u0 = tr.x / t.width, du = tr.width * fu / t.width, v0 = tr.y / t.height, dv = tr.height / t.height;
            var old = GUI.color; GUI.color = old * decor;
            GuiBatch.DrawTextureWithTexCoords(new Rect(banner.x, banner.y, w, banner.height), t, new Rect(u0, v0, du, dv));
            GuiBatch.DrawTextureWithTexCoords(new Rect(banner.xMax - w, banner.y, w, banner.height), t, new Rect(u0 + du, v0, -du, dv));
            GUI.color = old;
        }

        private static void ModAtlas(Rect r, string name, Color tint, bool sliced, bool mirror = false)
        {
            var sp = ExaltedSanctum.UI.UiAtlas.Get(name);
            if (sp == null) return;
            var t = sp.texture; var tr = sp.textureRect;
            float k = 100f / sp.pixelsPerUnit;
            var b = sliced ? sp.border : Vector4.zero;
            float sx = Mathf.Min(1f, r.width / Mathf.Max(0.001f, (b.x + b.z) * k)), sy = Mathf.Min(1f, r.height / Mathf.Max(0.001f, (b.y + b.w) * k));
            float[] xs = { r.x, r.x + b.x * k * sx, r.xMax - b.z * k * sx, r.xMax }, ys = { r.y, r.y + b.w * k * sy, r.yMax - b.y * k * sy, r.yMax };
            float[] us = { tr.x, tr.x + b.x, tr.xMax - b.z, tr.xMax }, vs = { tr.yMax, tr.yMax - b.w, tr.y + b.y, tr.y };
            var old = GUI.color; GUI.color = old * tint;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    var dest = new Rect(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]);
                    if (dest.width <= 0f || dest.height <= 0f || us[i + 1] <= us[i] || vs[j] <= vs[j + 1]) continue;
                    var uv = new Rect(us[i] / t.width, vs[j + 1] / t.height, (us[i + 1] - us[i]) / t.width, (vs[j] - vs[j + 1]) / t.height);
                    if (mirror) { dest.x = r.x + r.xMax - dest.xMax; uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height); }
                    GuiBatch.DrawTextureWithTexCoords(dest, t, uv);
                }
            GUI.color = old;
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
