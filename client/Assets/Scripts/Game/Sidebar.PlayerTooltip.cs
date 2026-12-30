using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private void DrawPlayerTooltip(WorldObject o, Vector2 mouse, GUIStyle text)
        {
            string title = ShownTitleOf(data, o);
            string guild = o.Guild ?? "";
            const float w = 210f, head = 50f;
            bool more = MoreInfoHeld;
            float extra = more ? 121f + 38.11f + 38.11f : 0f;
            float infoH = 6f + (guild.Length > 0 ? 20f + 4f : 0f) + 48f + 4f + 50f + extra, foot = 55f;
            float h = head + infoH + foot;
            float minX = -(UnityEngine.Screen.width - Width * Scale) / Scale + 8f;
            float x = Mathf.Max(minX, mouse.x - w - 8f), y = Mathf.Clamp(mouse.y - h, 8f, Height - h - 14f);
            HudArt.Sliced(new Rect(x - 6f, y + 6f, w + 15f, h + 7f), "tooltip_shadow");
            Fill(new Rect(x, y, w, head), new Color32(0x1F, 0x1F, 0x21, 255));
            Fill(new Rect(x + 8f, y + 5f, 40f, 40f), new Color32(0x2F, 0x2E, 0x31, 255));
            Portrait(new Rect(x + 4f, y + 1f, 48f, 48f), o);
            var drop = Stat(o, StatsType.BloodRitual) > 0 ? MenuUi.Tex("blood_drop") : null;
            if (drop != null) { var was = GUI.color; GUI.color = new Color32(0xFF, 0x86, 0x00, 255); GuiBatch.DrawTexture(new Rect(x + 36f, y + 33f, 12f, 12f), drop, ScaleMode.ScaleToFit); GUI.color = was; }
            string kind = (o.Info != null ? o.Info.ClassName : "") + " " + Stat(o, StatsType.Level);
            bool titled = title.Length > 0;
            HudArt.Text(new Rect(x + 58f, y + (titled ? 3f : 6f), 113f, 24f), o.Name, 22f, PlayerNameColor(host.Me, o, IsLocked(o)), TextAnchor.MiddleLeft, HudArt.Look.Shadows, 14f);
            HudArt.Text(new Rect(x + 58f, y + (titled ? 20f : 28f), 113f, 16f), kind, 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Shadows, 12f);
            if (titled) HudArt.Text(new Rect(x + 57.7f, y + 42.2f - 9f, 140f, 18f), title, 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Shadows, 11f);
            int stars = Stat(o, StatsType.Stars);
            var old = GUI.color; GUI.color = StarColor(stars, data);
            HudArt.Draw(new Rect(x + w - 28f, y + 16f, 18f, 16f), "character_classRank_star");
            GUI.color = old;
            HudArt.Text(new Rect(x + w - 60.3f, y + 16f, 32f, 20f), UiNumbers.Of(stars), 16f, Color.white, TextAnchor.MiddleRight, HudArt.Look.Shadows);

            if (IsSeasonal(o))
                seasonalTagAt = new Rect(x + w - 41.62f - 27.33f, y + 48.9f - 7.65f, 54.65f, 15.3f);
            float iy = y + head;
            Fill(new Rect(x, iy, w, infoH), new Color32(0x33, 0x33, 0x33, 255));
            DrawSeasonalTipTag();
            iy += 6f;
            if (guild.Length > 0)
            {
                string icon = UiNumbers.Prefixed("icon_guild_", Stat(o, StatsType.GuildRank));
                if (HudArt.Texture(icon) == null) icon = null;
                if (icon != null) HudArt.Draw(new Rect(x + 12f, iy, 20f, 20f), icon);
                HudArt.Text(new Rect(x + 34f, iy - 2f, 150f, 20f), guild, 16f, new Color32(0x80, 0xFF, 0x00, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain, 11f);
                iy += 24f;
            }
            int hp = Stat(o, StatsType.HP), maxHp = Mathf.Max(1, Stat(o, StatsType.MaximumHP));
            int mp = Stat(o, StatsType.MP), maxMp = Mathf.Max(1, Stat(o, StatsType.MaximumMP));
            Bar(new Rect(x + 10f, iy + 3f, 190f, 19f), hp / (float)maxHp, HpColour(hp / (float)maxHp), "HP", UiNumbers.Ratio(hp, maxHp), text, CharacterStatColors.For(o, StatsType.MaximumHP));
            Bar(new Rect(x + 10f, iy + 26f, 190f, 19f), mp / (float)maxMp, new Color32(0x69, 0x91, 0xF5, 255), "MP", UiNumbers.Ratio(mp, maxMp), text, CharacterStatColors.For(o, StatsType.MaximumMP));
            iy += 52f;
            var box = new Rect(x + 11f, iy, 188f, 50f);
            HudArt.Sliced(box, "gui_container_equipment");
            for (int i = 0; i < 4; i++)
            {
                var slot = new Rect(box.x + 1f + i * 46f, box.center.y - 22f, 44f, 44f);
                HudArt.Draw(slot, "gui_equipment");
                Icon(slot, Stat(o, (StatsType)((int)StatsType.Inventory0 + i)));
            }
            iy += 54f;
            if (more)
            {
                var block = new Color32(0x2D, 0x2D, 0x2D, 255);
                iy -= 4f;
                Fill(new Rect(x, iy, w, 121f), block);
                for (int i = 0; i < ExaltStats.Length; i++)
                    StatCell(new Rect(x + 12.5f + (i % 2) * 95f, iy + 8f + (i / 2) * 40f, 90f, 30f), ExaltStats[i], o);
                iy += 121f;
                int summon = Stat(o, StatsType.SummonPower);
                Fill(new Rect(x, iy, w, 38.11f), block);
                WideCell(new Rect(x + w / 2f - 91.98f, iy + (38.11f - 28.43f) / 2f, 183.96f, 28.43f), "SUMMON POWER", summon.ToString(), summon >= 9 ? CharacterStatColors.Gold : Color.white);
                iy += 38.11f;
                Fill(new Rect(x, iy, w, 38.11f), block);
                WideCell(new Rect(x + w / 2f - 91.98f, iy + (38.11f - 28.43f) / 2f, 183.96f, 28.43f), "POWER LEVEL", Stat(o, StatsType.PowerLevel).ToString(), Color.white);
            }

            var footer = new Rect(x, y + head + infoH, w, foot);
            Fill(footer, new Color32(0x1F, 0x1F, 0x21, 255));
            var greyIcon = new Color32(0x8D, 0x8D, 0x8D, 255);
            HudArt.Draw(new Rect(footer.x + 8f, footer.y + 5f, 20f, 20f), "icon_info", greyIcon);
            HudArt.Text(new Rect(footer.x + 33f, footer.y, 168.29f, 30f), "Hold " + MoreInfoKeyName + " to see more info", 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Shadows, 0f, FontStyle.Normal, true);
            var open = new Rect(footer.x, footer.y + 25f, w, 30f);
            float mw = 22f * 13f / 16f, tw = HudArt.Width("to open menu", 16f), fx = open.x + 8.5f;
            HudArt.Draw(new Rect(fx, open.center.y - 11f, mw, 22f), "mouse_input");
            HudArt.Text(new Rect(fx + mw + 4f, open.y, tw + 4f, open.height), "to open menu", 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Shadows);
            HudArt.Sliced(new Rect(x - 5f, y - 5f, w + 10f, h + 10f), "tooltip_normal");
        }

        private const KeyCode MoreInfoKey = KeyCode.LeftControl;
        private const string MoreInfoKeyName = "LeftControl";
        private bool MoreInfoHeld
        {
            get
            {
                return Input.GetKey(MoreInfoKey);
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
