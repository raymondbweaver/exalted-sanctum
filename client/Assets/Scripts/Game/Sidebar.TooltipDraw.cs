using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private void DrawBuiltTip(ItemTip t, Vector2 mouse, Rect? bounds)
        {
            const float w = 270f, pad = 8f, rule = 9f;
            var info = t.Info; var line = t.Line; var classLine = t.ClassLine; var me = host.Me;
            int itemType = t.ItemType, tipRarity = t.Rarity;
            float inner = w - pad * 2f, h = t.H, nameW = t.NameW, nameH = t.NameH, rarityH = t.RarityH, powerH = t.PowerH;
            float lineH = TmpGui.LineHeight(line);
            float cut = Mathf.Max(0f, h - t.HeaderH - t.StripH - 2f - TipMaxContent);
            h -= cut;
            if (tipScrollOf != t) { tipScrollOf = t; tipScroll = 0f; }
            if (cut > 0f && Event.current.type == EventType.Repaint) tipScroll -= Input.mouseScrollDelta.y * TipWheelStep;
            tipScroll = Mathf.Clamp(tipScroll, 0f, cut);

            float minX = -(UnityEngine.Screen.width - Width * Scale) / Scale + 2f;
            var at = TipBesideCursor(mouse, w, h, minX);
            float x = at.x, y = at.y;

            if (bounds.HasValue)
            {
                var area = bounds.Value;
                x = Mathf.Clamp(mouse.x - w - 10f, area.xMin + 2f, Mathf.Max(area.xMin + 2f, area.xMax - w - 2f));
                y = Mathf.Clamp(mouse.y - h / 2f, area.yMin + 2f, Mathf.Max(area.yMin + 2f, area.yMax - h - 2f));
            }

            bool blocked = t.Blocked;
            var tierTint = t.TierTint;
            Color divider = t.Divider;
            Fill(new Rect(x, y, w, h), blocked ? (Color)new Color32(0xA7, 0x50, 0x2F, 255) : tipRarity > 0 ? RarityColor(tipRarity) : tierTint ?? FrameGrey);
            Fill(new Rect(x + 2f, y + 2f, w - 4f, h - 4f), blocked ? (Color)new Color32(0x55, 0x1E, 0x0F, 247) : Body);
            if (!blocked) Fill(new Rect(x + 2f, y + 2f, w - 4f, t.HeaderH - 2f), HeaderBand);

            float ly = y + pad;
            var picture = new Rect(x + 6f, ly - 2f, 38f, 38f);
            Fill(picture, SlotColor);
            IconPlain(picture, itemType);
            if (rarityH > 0f) UiText.Flat(new Rect(x + 50f, ly - 3f, nameW, rarityH), EnchantRules.Rarities[tipRarity], line, RarityColor(tipRarity));
            UiText.Flat(new Rect(x + 50f, ly - 2f + rarityH, nameW, nameH), t.Name, t.NameStyle, t.NameColor);
            if (powerH > 0f) UiText.Flat(new Rect(x + 50f, ly - 4f + rarityH + nameH, nameW, powerH), t.PowerText, line, RarityColor(tipRarity));
            if (t.RealLine != null) UiText.Flat(new Rect(x + 50f, ly + rarityH + nameH + powerH, nameW, 18f), t.RealLine, classLine, ClassGrey);
            if (t.Wearable) DrawTipTier(t, picture, x, ly, w);
            ly += t.Head;
            if (t.ClassH > 0f) UiText.Flat(new Rect(x + pad, ly, inner, t.ClassH), t.Classes, classLine, t.WrongClass ? Orange : ClassGrey);
            ly = y + t.HeaderH + 4f;

            float x0 = x, y0 = y;
            var view = new Rect(x + 2f, y + t.HeaderH, w - 4f, TipMaxContent);
            if (cut > 0f)
            {
                GUI.BeginGroup(view);
                x -= view.x; y -= view.y + tipScroll; ly -= view.y + tipScroll;
            }

            if (t.Soulbound) { UiText.Flat(new Rect(x + pad, ly, inner, 15f), "Soulbound", line, SoulboundWhite); ly += t.SoulH; }
            if (t.LevelH > 0f) { UiText.Flat(new Rect(x + pad, ly, inner, 14f), t.LevelText, line, t.TooLow ? Orange : Label); ly += t.LevelH; }
            if (t.Big != null)
            {
                UiText.Flat(new Rect(x + pad, ly, inner, 14f), "Damage", line, Faint);
                UiText.Flat(new Rect(x + pad, ly + 14f, inner, 30f), t.Big, t.BigStyle, t.BigColor);
                if (t.BigExtra != null)
                    UiText.Flat(new Rect(x + pad + t.BigW + 8f, ly + 14f, 120f, 30f), t.BigExtra, t.BigExtraStyle, t.BigExtraColor);
                ly += 46f;
            }
            if (t.DescH > 0f) { UiText.Flat(new Rect(x + pad, ly, inner, t.DescH), t.Desc, line, Faint); ly += t.DescH; }
            if (t.KeyH > 0f)
                ly = DrawKeyTip(x, ly, w, t.KeyMods, line, divider);
            var rows = t.Rows;
            if (rows.Count > 0)
            {
                Fill(new Rect(x + pad, ly + 3f, inner, 2f), divider); ly += rule;
                for (int i = 0; i < rows.Count; i++)
                {
                    var r = rows[i];
                    float left = r.Left(lineH), rowH = t.RowH[i];
                    if (r.Icon != null) GuiBatch.DrawTexture(new Rect(x + pad + r.Indent, ly, lineH, lineH), r.Icon.texture, ScaleMode.ScaleToFit);
                    RichLabel(new Rect(x + pad + left, ly, inner - left, rowH), r.Text, line, r.Color);
                    ly += rowH + 1f;
                }
            }
            if (t.EquipBoxH > 0f) ly = DrawTipEquip(t, x, ly, inner, pad);
            if (t.EnchantH > 0f) ly = DrawEnchantSection(x + pad, ly, inner, line, tipRarity, t.Enchants);
            var set = t.Set;
            if (set != null) ly = DrawTipSet(t, x, ly, inner, pad, rule, lineH);
            if (t.ChestH > 0f) ly = DrawChestPreview(t.Chest, t.ChestHead, t.ChestFoot, x + pad, ly, inner, line, classLine, divider);
            var foot = t.Foot;
            if (foot.Count > 0)
            {
                Fill(new Rect(x + pad, ly + 3f, inner, 2f), divider); ly += rule;
                for (int i = 0; i < foot.Count; i++)
                {
                    float rowH = t.FootH[i];
                    FootLabel(new Rect(x + pad, ly, inner, rowH), foot[i], line);
                    ly += rowH + 1f;
                }
            }
            if (cut > 0f)
            {
                GUI.EndGroup();
                x = x0; y = y0;
                DrawTipScrollBar(view, cut, blocked);
            }
            if (t.KeyH > 0f && t.KeyMods.Grade.Length > 0) DrawPortalGrade(new Rect(x, y, w, t.HeaderH), t.KeyMods);
            if (t.KeyH > 0f) DrawKeyEventTip(itemType, x, y + h);
            var extra = t.Extra;
            if (extra != null) DrawTipStrip(t, x, y, w, h, pad, inner, lineH);
        }

        private static void DrawTipStrip(ItemTip t, float x, float y, float w, float h, float pad, float inner, float lineH)
        {
            float stripH = t.StripH;
            var strip = new Rect(x + 2f, y + h - 2f - stripH, w - 4f, stripH);
            Fill(strip, FootStrip);
            if (t.FeedText != null) UiText.Flat(new Rect(x + pad, strip.y, inner, stripH), t.FeedText, t.Mid, Color.white);
            if (t.DismantleText != null)
            {
                float icon = lineH + 2f;
                if (t.Material != null) GuiBatch.DrawTexture(new Rect(x + w - pad - icon, strip.y + (stripH - icon) / 2f, icon, icon), t.Material, ScaleMode.ScaleToFit);
                UiText.Flat(new Rect(x + pad, strip.y, inner - icon - 4f, stripH), t.DismantleText, t.MidRight, Color.white);
            }
        }

        private static float DrawTipSet(ItemTip t, float x, float ly, float inner, float pad, float rule, float lineH)
        {
            var set = t.Set; var line = t.Line;
            Fill(new Rect(x + pad, ly + 3f, inner, 2f), t.Divider); ly += rule;
            float titleH = t.SetTitleH;
            UiText.Flat(new Rect(x + pad, ly, inner, titleH), set.Name, t.SetTitle, SetOrange);
            ly += titleH + 4f;
            float colW = inner / 3f;
            for (int k = 0; k < 3; k++)
            {
                bool lit = t.SetWorn >= SetTierNeeds[k];
                float cy = ly;
                UiText.Flat(new Rect(x + pad + k * colW, cy, colW, lineH + 1f), SetTierNames[k], line, lit ? SetOrange : SetDimOrange);
                foreach (var s in t.SetLines[k])
                {
                    cy += lineH + 1f;
                    UiText.Flat(new Rect(x + pad + k * colW, cy, colW, lineH + 1f), s, line, lit ? Same : SetDimYellow);
                }
            }
            ly += t.SetH - rule - titleH - 4f;
            return ly;
        }

        private static float DrawTipEquip(ItemTip t, float x, float ly, float inner, float pad)
        {
            var line = t.Line;
            ly += 4f;
            UiText.Flat(new Rect(x + pad, ly, inner, t.EquipHeaderH), "On Equip:", line, Label); ly += t.EquipHeaderH;
            Fill(new Rect(x + pad, ly, inner, t.EquipBoxH), EquipBox);
            int cols = t.Cols;
            float colW = (inner - 12f) / cols, bonusH = t.BonusH;
            var bonuses = t.Bonuses;
            for (int i = 0; i < bonuses.Count; i++)
                UiText.Flat(new Rect(x + pad + 6f + (i % cols) * colW, ly + 3f + (i / cols) * bonusH, colW, bonusH), bonuses[i].Text, line, bonuses[i].Color);
            float el0 = ly + 3f + t.BonusRows * bonusH;
            for (int i = 0; i < t.EquipLines.Count; i++)
            {
                var el = t.EquipLines[i];
                float elH = t.EquipLineH[i];
                UiText.Flat(new Rect(x + pad + 6f, el0, inner - 12f, elH), el.Text, line, el.Color);
                el0 += elH + 2f;
            }
            ly += t.EquipBoxH + 4f;
            return ly;
        }

        private static void DrawTipTier(ItemTip t, Rect picture, float x, float ly, float w)
        {
            var info = t.Info; var tierTint = t.TierTint; int tipRarity = t.Rarity;
            if (tipRarity > 0)
            {
                float k = picture.width / 48f;
                AtlasSprite(new Rect(picture.x + 29.25f * k, picture.y + 29.27f * k, 13.68f * k, 13.73f * k), t.RarityIcon);
            }
            else
                HudArt.Text(new Rect(picture.x + 8.4f * picture.width / 48f, picture.y + 32f * picture.width / 48f, 34f * picture.width / 48f, 12f * picture.width / 48f),
                    TierBadge(info), 20f * picture.width / 48f, tierTint ?? t.TierShade, TextAnchor.MiddleRight, HudArt.Look.Numbers);
            var badge = t.Badge;
            if (badge != null) GuiBatch.DrawTexture(new Rect(x + w - 26f, ly - 4f, 16f, 16f), badge, ScaleMode.ScaleToFit);
            UiText.Flat(badge != null ? new Rect(x + w - 44f, ly + 12f, 36f, 20f) : new Rect(x + w - 44f, ly - 2f, 36f, 36f), TierBadge(info),
                t.TierStyle, tierTint ?? t.TierShade);
        }

        private const float TipMaxContent = 440f;
        private const float TipWheelStep = 30f;
        private ItemTip tipScrollOf;
        private float tipScroll;

        private void DrawTipScrollBar(Rect view, float cut, bool blocked)
        {
            var tint = blocked ? new Color32(0x27, 0x1B, 0x1D, 255) : new Color32(0x22, 0x22, 0x24, 255);
            HudArt.Draw(new Rect(view.x, view.yMax - 12.01f + 0.41f, view.width, 12.01f), "scrollView_gradient_bottom_white", tint);
            var track = new Rect(view.xMax - 11.21f, view.y + 2.56f, 8.45f, view.height - 21.34f);
            HudArt.Sliced(track, "attributes_stats_list_dynamic", tint);
            float handleH = track.height * view.height / (view.height + cut);
            float top = track.y + (track.height - handleH) * (cut > 0f ? tipScroll / cut : 0f);
            HudArt.Sliced(new Rect(track.x + 1f, top + 1f, track.width - 2f, handleH - 2f), "attributes_stats_list_dynamic");
        }

        private GUIStyle inspectionStyle;

        internal void DrawInspectionTooltip(int itemType, Vector2 mouse, float width, float height)
        {
            if (boldFont == null) boldFont = UiText.GetFont(UiText.ChronoFont);
            if (inspectionStyle == null || inspectionStyle.font != boldFont) inspectionStyle = new GUIStyle(GUI.skin.label) { font = boldFont };
            DrawItemTooltip(itemType, null, mouse, inspectionStyle, bounds: new Rect(0, 0, width, height), inspection: true);
        }

        private void IconPlain(Rect r, int itemType)
        {
            ObjectInfo info;
            if (itemType <= 0 || itemType == 0xffff || !data.Objects.TryGetValue(itemType, out info) || !info.Texture.IsValid) return;
            var sp = sheets.Picture(info);
            sheets.Animate(sp);
            if (sp == null) return;
            var pic = new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4);
            if (!StyledItemPicture(pic, info, sp)) { ItemOutline.Fit(pic, sp.texture); GuiBatch.DrawTexture(pic, sp.texture, ScaleMode.ScaleToFit); }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
