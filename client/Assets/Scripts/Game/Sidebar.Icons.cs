using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private void Icon(Rect r, int itemType, ItemDataInfo custom = null, int equipSlot = -1, bool? content = null, float labelFloor = 0f)
        {
            ObjectInfo info;
            if (itemType <= 0 || itemType == 0xffff || !data.Objects.TryGetValue(itemType, out info) || !info.Texture.IsValid) return;
            var sp = sheets.Picture(info);
            if (sp == null) return;
            sheets.Animate(sp);
            if (equipSlot >= 0 && equipShine[equipSlot] >= 0f) sp = sheets.Swept(sp, equipSlot, Time.time - equipShine[equipSlot]);
            float inset = content.HasValue ? r.width * 0.1f : 3f;
            var pic = new Rect(r.x + inset, r.y + inset, r.width - 2f * inset, r.height - 2f * inset);
            if (!StyledItemPicture(pic, info, sp)) { ItemOutline.Fit(pic, sp.texture); GuiBatch.DrawTexture(pic, sp.texture, ScaleMode.ScaleToFit); }
            if (info.MeterMax > 0 && r.width >= 30f)
            {
                float full = Mathf.Clamp01((custom != null ? custom.Meter : 0) / (float)info.MeterMax);
                var bar = new Rect(r.x + 4, r.yMax - 6, r.width - 8, 3);
                Fill(bar, new Color(0f, 0f, 0f, 0.7f));
                if (full > 0f) Fill(new Rect(bar.x, bar.y, bar.width * full, bar.height), info.MeterColor(full));
            }
            if (info.IsShiny && r.width >= 30f)
            {
                float b = Mathf.Round(r.width * ShinyBadgeSize);
                GuiBatch.DrawTexture(new Rect(r.x + Mathf.Round(r.width * ShinyBadgeInset), r.y + Mathf.Round(r.width * ShinyBadgeInset), b, b), sheets.ShinyBadge, ScaleMode.StretchToFill);
            }
            Color keyGrade;
            if (r.width >= 30f && KeyGradeColour(custom, out keyGrade)) KeyCorner(r, keyGrade);
            if (info.Quantity > 0 && r.width >= 30f)
            {
                float k = r.width / 48f;
                HudArt.Text(new Rect(r.x + 5f * k, r.y + 6f * k, 34f * k, 12f * k), UiNumbers.Of(info.Quantity), 16f * k, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Numbers);
            }
            int rarity = custom == null ? 0 : TipRarity(info, custom);
            bool tierShown = rarity == 0 && Options.Bool(OptionRows.TierLevelOption, true) && (r.width >= 30f || labelFloor > 0f) && !info.Consumable && info.SlotType > 0 && info.SlotType != 10;
            if (tierShown && content.HasValue && labelFloor > 20f * r.width / 48f)
            {
                float u = labelFloor / 12f;
                var label = new Rect(r.xMax - 0.19f * u - 48f * u, r.yMax - 4.75f * u - 9f * u, 48f * u, 18f * u);
                HudArt.Text(label, TierBadge(info), labelFloor, TierColor(info), TextAnchor.MiddleRight, HudArt.Look.Numbers);
            }
            else if (tierShown && content.HasValue)
            {
                float k = r.width / 48f;
                var label = content.Value ? new Rect(r.x + 8.4f * k, r.y + 32f * k, 34f * k, 12f * k) : new Rect(r.x + 9.16f * k, r.y + 34f * k, 33.68f * k, 12f * k);
                HudArt.Text(label, TierBadge(info), 20f * k, TierColor(info), TextAnchor.MiddleRight, HudArt.Look.Numbers);
            }
            else if (tierShown)
            {
                if (badgeStyle == null || badgeStyle.font != boldFont)
                    badgeStyle = new GUIStyle(GUI.skin.label) { font = boldFont, fontSize = 9, alignment = TextAnchor.LowerRight, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0) };
                GameClient.OutlinedLabel(new Rect(r.x, r.y, r.width - 2, r.height - 1), TierBadge(info), badgeStyle, TierColor(info));
            }
            if (rarity > 0 && r.width >= 30f)
            {
                var box = content.HasValue ? r : new Rect(r.x - r.width * 2f / 44f, r.y - r.width * 2f / 44f, r.width * 48f / 44f, r.width * 48f / 44f);
                float k = box.width / 48f;
                AtlasSprite(new Rect(box.x + 29.25f * k, box.y + 29.27f * k, 13.68f * k, 13.73f * k), UiNumbers.Prefixed("RarityIcon_", rarity));
            }
        }
        private GUIStyle badgeStyle;

        private static void AtlasSprite(Rect r, string name)
        {
            var sp = ExaltedSanctum.UI.UiAtlas.Get(name);
            if (sp == null) return;
            var t = sp.texture;
            var tr = sp.textureRect;
            GuiBatch.DrawTextureWithTexCoords(r, t, new Rect(tr.x / t.width, tr.y / t.height, tr.width / t.width, tr.height / t.height));
        }

        private void Portrait(Rect r, WorldObject o)
        {
            var sp = o != null ? world.PictureOf(o) : null;
            if (sp != null) GuiBatch.DrawTexture(r, sp.texture, ScaleMode.ScaleToFit);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
