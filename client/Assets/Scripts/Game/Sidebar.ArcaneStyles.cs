using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private int styleCategory;
        private bool styleCategoryOpen;
        private int styleRemoverPicked;
        private Material styleMaterial;

        private static readonly int[] StyleRemovers = { 0x300b, 0x3153 };
        private static readonly int[] RemoverPrices = { 50, 300 };
        private const string StyleSheet = "exaltLofiObj3";
        private const int RemoverIcon = 0x5b9;
        private const float StyleCell = 40.27f, StyleIcon = 30f;
        private const int StyleColumns = 13;
        private static readonly Color StyleGridBack = new Color32(45, 45, 45, 255), StylePickedBack = new Color32(97, 97, 97, 255),
            StylePickedEdge = new Color32(112, 112, 112, 255), StyleTipEdge = new Color32(139, 139, 137, 255),
            StyleTipTitle = new Color32(34, 33, 38, 255), StyleTipPrice = new Color32(120, 120, 120, 255);

        private ArcaneStyles.Style ChosenStyleInfo(WorldObject me)
        {
            int id = ChosenStyle(me);
            return id > 0 ? data.ArcaneStyles.Find(id) : null;
        }

        private ArcaneStyles.Style StyleToBuy()
        {
            if (dyeStyle <= 0 || ownedDyes.Contains(dyeStyle)) return null;
            return data.ArcaneStyles.Find(dyeStyle);
        }

        private Sprite StyleItemIcon(ArcaneStyles.Style st)
        {
            return st == null ? null : sheets.Get(string.IsNullOrEmpty(st.IconFile) ? StyleSheet : st.IconFile, st.IconIndex);
        }

        private Sprite RemoverPicture()
        {
            ObjectInfo o;
            var sp = data.Objects.TryGetValue(StyleRemovers[0], out o) ? sheets.Picture(o) : null;
            return sp ?? sheets.Get(StyleSheet, RemoverIcon);
        }

        private void StylePicture(Rect r, Sprite sp, ArcaneStyles.Style style, Color tint, bool bottom = true, Rect? clip = null, bool canvas = true)
        {
            if (sp == null) return;
            float k = Mathf.Min(r.width / sp.rect.width, r.height / sp.rect.height);
            float w = sp.rect.width * k, h = sp.rect.height * k;
            var at = new Rect(r.center.x - w / 2f, bottom ? r.yMax - h : r.center.y - h / 2f, w, h);
            var t = sp.texture;
            var uv = sp.textureRect;
            bool styled = style != null && style.Drawable;
            if (styled && styleMaterial == null)
            {
                var shader = Shader.Find("ExaltedSanctum/Arcane Style UI");
                if (shader != null) styleMaterial = new Material(shader);
            }
            styled = styled && styleMaterial != null;
            if (styled)
            {
                int scale = Mathf.Max(1, Mathf.RoundToInt(sp.pixelsPerUnit / 8f));
                ArcaneStyleLook.Rect(styleMaterial.SetVector, t, uv, scale);
                float b = ArcaneStyleLook.Border * scale, px = at.width / uv.width;
                at = new Rect(at.x - b * px, at.y - b * px, at.width + 2f * b * px, at.height + 2f * b * px);
                uv = new Rect(uv.x - b, uv.y - b, uv.width + 2f * b, uv.height + 2f * b);
            }
            if (clip.HasValue)
            {
                var c = clip.Value;
                float x0 = Mathf.Max(at.x, c.x), x1 = Mathf.Min(at.xMax, c.xMax), y0 = Mathf.Max(at.y, c.y), y1 = Mathf.Min(at.yMax, c.yMax);
                if (x1 <= x0 || y1 <= y0) return;
                uv = Rect.MinMaxRect(uv.x + (x0 - at.x) / at.width * uv.width, uv.yMax - (y1 - at.y) / at.height * uv.height,
                    uv.x + (x1 - at.x) / at.width * uv.width, uv.yMax - (y0 - at.y) / at.height * uv.height);
                at = Rect.MinMaxRect(x0, y0, x1, y1);
            }
            var src = new Rect(uv.x / t.width, uv.y / t.height, uv.width / t.width, uv.height / t.height);
            if (!styled)
            {
                var was = GUI.color;
                GUI.color = was * tint;
                ItemOutline.Draw(canvas ? MenuUi.Px(at) : at, t, src);
                GuiBatch.DrawTextureWithTexCoords(canvas ? MenuUi.Px(at) : at, t, src);
                GUI.color = was;
                return;
            }
            if (Event.current.type != EventType.Repaint) return;
            styleMaterial.SetColor("_Tint", tint);
            styleMaterial.SetColor("_InnerGlow", WorldView.StyleColour(style.InnerGlow));
            styleMaterial.SetColor("_PulseColor", WorldView.StyleColour(style.Pulse));
            styleMaterial.SetColor("_HoloColor", WorldView.StyleColour(style.Holo));
            styleMaterial.SetFloat("_PulseSpeed", style.PulseSpeed);
            styleMaterial.SetFloat("_HoloFrequency", style.HoloFrequency);
            styleMaterial.SetFloat("_HoloSpeed", style.HoloSpeed);
            ArcaneStyleLook.Set(styleMaterial, style);
            GuiBatch.Flush();
            Graphics.DrawTexture(canvas ? MenuUi.Px(at) : at, t, src, 0, 0, 0, 0, styleMaterial);
        }

        private List<ArcaneStyles.Style> StylesShown()
        {
            string q = (dyeSearch ?? "").Trim();
            string cat = ArcaneStyles.Categories[styleCategory];
            return data.ArcaneStyles.All.Where(st => st.Offered && (styleCategory == 0 || st.Category == cat)
                && (q == "" || st.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0))
                .OrderBy(st => StyleStrength(st.Name)).ThenBy(st => st.Name.Substring(StyleStrengthWord(st.Name).Length), StringComparer.Ordinal).ToList();
        }

        private static readonly string[] StyleStrengths = { "High ", "Medium ", "Mid ", "Low " };

        private static string StyleStrengthWord(string name)
        {
            return StyleStrengths.FirstOrDefault(w => name.StartsWith(w, StringComparison.Ordinal)) ?? "";
        }

        private static int StyleStrength(string name)
        {
            int i = Array.IndexOf(StyleStrengths, StyleStrengthWord(name));
            return i < 0 ? StyleStrengths.Length : i;
        }

        private bool RemoversShown()
        {
            string q = (dyeSearch ?? "").Trim();
            return styleCategory == 0 && (q == "" || "Arcane Style Remover".IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private void DrawArcaneStyles(WorldObject me, Rect bar, Rect area, Event e)
        {
            var drop = new Rect(bar.x, bar.center.y - 13f, 151f, 26f);
            DrawStyleFilter(new Rect(drop.xMax + 7f, drop.y, bar.xMax - drop.xMax - 7f, 26f), e);
            MenuUi.Fill(area, StyleGridBack);
            if (!dyesListed) { MenuUi.Loader(new Rect(area.center.x - 16f, area.center.y - 16f, 32f, 32f)); DrawStyleCategory(drop, e); return; }
            var list = StylesShown();
            int removers = RemoversShown() ? StyleRemovers.Length : 0;
            var view = new Rect(area.x + 4.2f, area.y + 0.5f, StyleColumns * StyleCell, area.height - 1f);
            int count = list.Count + removers;
            float most = Mathf.Max(0f, Mathf.Ceil(count / (float)StyleColumns) * StyleCell - view.height);
            if (!styleCategoryOpen && e.type == EventType.ScrollWheel && area.Contains(MenuUi.Mouse)) dyeScroll = Mathf.Clamp(dyeScroll + e.delta.y * 30f, 0f, most);
            dyeScroll = Mathf.Clamp(dyeScroll, 0f, most);
            int worn = Stat(me, StatsType.ArcaneStyle);
            ArcaneStyles.Style hover = null;
            int hoverRemover = -1;
            Sprite remover = removers > 0 ? RemoverPicture() : null;
            for (int i = 0; i < count; i++)
            {
                var c = new Rect(view.x + (i % StyleColumns) * StyleCell, view.y + (i / StyleColumns) * StyleCell - dyeScroll, StyleCell, StyleCell);
                if (c.yMax <= view.y || c.y >= view.yMax) continue;
                var icon = new Rect(c.center.x - StyleIcon / 2f, c.center.y - StyleIcon / 2f, StyleIcon, StyleIcon);
                bool over = !styleCategoryOpen && MenuUi.Over(c) && MenuUi.Over(view);
                if (i < removers)
                {
                    bool on = dyeStyle == DyeRules.Plain && styleRemoverPicked == i;
                    if (on) StylePickedSquare(c, view);
                    StylePicture(icon, remover, null, Color.white, false, view);
                    if (over) hoverRemover = i;
                    if (over && MenuUi.Clicked(c)) { styleRemoverPicked = i; SetStyleChoice(DyeRules.Plain); }
                    continue;
                }
                var st = list[i - removers];
                bool chosen = dyeStyle == st.Id || (dyeStyle == DyeRules.Keep && worn == st.Id);
                if (chosen) StylePickedSquare(c, view);
                StylePicture(icon, StyleItemIcon(st), st, Color.white, false, view);
                if (over) hover = st;
                if (over && st.Drawable && MenuUi.Clicked(c)) SetStyleChoice(st.Id);
            }
            if (count == 0)
                MenuUi.Text(new Rect(view.x, view.y + StyleCell, view.width, 30f), "No results for \"" + (dyeSearch ?? "").Trim() + "\"", 16f, MenuUi.Grey, TextAnchor.MiddleCenter);
            if (most > 0f) dyeScroll = DrawPetScrollbar("arcanestyles.dyeScroll.204", new Rect(area.xMax - 6f, area.y + 4f, 4.3f, area.height - 8f), dyeScroll, most, view.height);
            if (hover != null) StyleTooltip(hover.Name, ownedDyes.Contains(hover.Id) ? 0 : hover.Price);
            else if (hoverRemover >= 0) StyleTooltip("Arcane Style Remover", RemoverPrices[hoverRemover], hoverRemover == 1);
            DrawStyleCategory(drop, e);
        }

        private static void StylePickedSquare(Rect c, Rect view)
        {
            var sq = new Rect(c.center.x - 17.5f, c.center.y - 17.5f, 35f, 35f);
            ClippedFill(sq, view, StylePickedEdge);
            ClippedFill(new Rect(sq.x + 1.5f, sq.y + 1.5f, sq.width - 3f, sq.height - 3f), view, StylePickedBack);
        }

        private static void ClippedFill(Rect r, Rect clip, Color colour)
        {
            var cut = Rect.MinMaxRect(Mathf.Max(r.x, clip.x), Mathf.Max(r.y, clip.y), Mathf.Min(r.xMax, clip.xMax), Mathf.Min(r.yMax, clip.yMax));
            if (cut.width > 0f && cut.height > 0f) MenuUi.Fill(cut, colour);
        }

        private static void StyleTooltip(string name, int price, bool fame = false)
        {
            PriceTooltip(name, price, fame);
        }

        private static void PriceTooltip(string name, int price, bool fame)
        {
            const float pad = 15.6f, band = 30.6f, size = 17f;
            float w = MenuUi.TextWidth(name, size) + 2f * pad, h = price > 0 ? 2f * band : band;
            var m = MenuUi.Mouse;
            var box = new Rect(Mathf.Min(m.x + 8f, MenuUi.W - w - 4f), Mathf.Min(m.y + 10f, MenuUi.H - h - 4f), w, h);
            MenuUi.Fill(new Rect(box.x - 1.5f, box.y - 1.5f, box.width + 3f, box.height + 3f), StyleTipEdge);
            MenuUi.Fill(box, StyleTipTitle);
            MenuUi.Text(new Rect(box.x + pad, box.y, w - 2f * pad, band), name, size, Color.white);
            if (price <= 0) return;
            var low = new Rect(box.x, box.y + band, w, band);
            MenuUi.Fill(low, StyleGridBack);
            string p = price.ToString();
            float tw = MenuUi.TextWidth(p, 16f);
            MenuUi.Text(new Rect(low.x + pad, low.y, tw, band), p, 16f, StyleTipPrice);
            ForgeImage(new Rect(low.x + pad + tw + 4f, low.center.y - 6.5f, 13f, 13f), fame ? "fame_icon" : "gold_icon");
        }

        private static GUIStyle styleFieldStyle;

        private void DrawStyleFilter(Rect f, Event e)
        {
            MenuUi.Sliced(f, "options_field_01", new Color(0.66f, 0.66f, 0.66f));
            ForgeImage(new Rect(f.x + 5f, f.center.y - 8f, 16f, 16f), "icon_search");
            var clear = new Rect(f.xMax - 24f, f.center.y - 9f, 18f, 18f);
            var area = new Rect(f.x + 23f, f.y + 2f, clear.x - f.x - 27f, f.height - 4f);
            if (styleFieldStyle == null)
            {
                styleFieldStyle = new GUIStyle(GUI.skin.textField);
                styleFieldStyle.normal.background = styleFieldStyle.focused.background = styleFieldStyle.hover.background = styleFieldStyle.active.background = null;
                styleFieldStyle.normal.textColor = styleFieldStyle.focused.textColor = styleFieldStyle.hover.textColor = Color.white;
                styleFieldStyle.padding = new RectOffset(0, 0, 0, 0);
                styleFieldStyle.border = new RectOffset(0, 0, 0, 0);
                styleFieldStyle.alignment = TextAnchor.MiddleLeft;
            }
            styleFieldStyle.font = MenuUi.Font;
            styleFieldStyle.fontSize = Mathf.RoundToInt(15f * MenuUi.K);
            if (string.IsNullOrEmpty(dyeSearch) && GUI.GetNameOfFocusedControl() != "dyeSearch")
                MenuUi.Text(area, "Filter", 15f, MenuUi.Grey);
            GUI.SetNextControlName("dyeSearch");
            string was = dyeSearch ?? "";
            dyeSearch = TmpGui.TextField(MenuUi.Px(area), was, 40, styleFieldStyle, default(char));
            if (dyeSearch != was) dyeScroll = 0f;
            ForgeImage(clear, "icon_decline");
            if (!styleCategoryOpen && MenuUi.Clicked(clear)) { dyeSearch = ""; dyeScroll = 0f; GUI.FocusControl(null); }
        }

        private void DrawStyleCategory(Rect drop, Event e)
        {
            MenuUi.Sliced(drop, "options_field_02");
            MenuUi.Text(new Rect(drop.x + 8f, drop.y, drop.width - 30f, drop.height), ArcaneStyles.Categories[styleCategory], 17f, Color.white);
            MenuUi.Image(new Rect(drop.xMax - 18f - 3f, drop.center.y - 5.25f, 6f, 10.5f), "options_arrow", null, false, false, styleCategoryOpen ? 90f : -90f);
            if (!styleCategoryOpen) { if (MenuUi.Clicked(drop)) styleCategoryOpen = true; return; }
            const float itemH = 30f;
            var list = new Rect(drop.x, drop.yMax, drop.width + 40f, ArcaneStyles.Categories.Length * (itemH + 2f) + 6f);
            MenuUi.Sliced(list, "options_field_01");
            for (int i = 0; i < ArcaneStyles.Categories.Length; i++)
            {
                var it = new Rect(list.x + 4f, list.y + 3f + i * (itemH + 2f), list.width - 8f, itemH);
                bool over = MenuUi.Over(it);
                MenuUi.Sliced(it, "options_field_02", over ? new Color(0.96f, 0.96f, 0.96f) : new Color(0.8f, 0.8f, 0.8f));
                MenuUi.Text(new Rect(it.x + 8f, it.y, it.width - 16f, it.height), ArcaneStyles.Categories[i], 16f, i == styleCategory ? Color.white : new Color(0.85f, 0.85f, 0.85f));
                if (over && e.type == EventType.MouseDown && e.button == 0) { styleCategory = i; dyeScroll = 0f; styleCategoryOpen = false; e.Use(); return; }
            }
            if (e.type == EventType.MouseDown) { styleCategoryOpen = false; e.Use(); }
        }

        private void SetStyleChoice(int id)
        {
            dyeStyle = id;
            presetChosen = 0;
        }

    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
