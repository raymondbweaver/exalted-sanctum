using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly Color BoostTitle = new Color32(0x18, 0xFF, 0x00, 255), BoostLabel = new Color32(0x6C, 0x6C, 0x6C, 255),
            BoostTime = new Color32(0xFD, 0xFF, 0x93, 255), BoostHead = new Color32(0x22, 0x22, 0x24, 255), BoostBody = new Color32(0x2D, 0x2D, 0x2D, 255);
        private const float BoostTipW = 240f, BoostTipHead = 31f, BoostLine = 15.5f, BoostPad = 9f;

        private static bool BoostRuns(WorldObject me) { return Stat(me, StatsType.LootDropTimer) > 0 || Stat(me, StatsType.LootTierTimer) > 0; }

        private bool DrawBoostIcon(WorldObject me, Vector2 mouse, ref float combatX)
        {
            if (!BoostRuns(me)) return false;
            var icon = new Rect(CombatX - 10.5f, NavY + 1f, 20f, 20f);
            combatX = icon.xMax + 1f;
            HudArt.Draw(icon, "icon_boost");
            return new Rect(icon.x - 1f, NavY, 21.5f, 22f).Contains(mouse);
        }

        internal static string BoostLeft(int seconds)
        {
            if (seconds < 0) seconds = 0;
            return (seconds / 60) + "m:" + (seconds % 60).ToString("00") + "s";
        }

        private void DrawBoostBox(WorldObject me, Vector2 mouse)
        {
            int drop = Stat(me, StatsType.LootDropTimer), tier = Stat(me, StatsType.LootTierTimer);
            int lines = (drop > 0 ? 2 : 0) + (tier > 0 ? 2 : 0);
            if (lines == 0) return;
            float h = BoostTipHead + BoostPad * 2f + lines * BoostLine;
            float minX = -(UnityEngine.Screen.width - Width * Scale) / Scale + 4f;
            var r = new Rect(Mathf.Max(minX, mouse.x - 10f - BoostTipW), Mathf.Clamp(mouse.y + 10f, 4f, Height - h - 8f), BoostTipW, h);
            HudArt.Sliced(new Rect(r.x - 5f, r.y - 5f, r.width + 13f, r.height + 16f), "tooltip_shadow");
            Fill(new Rect(r.x, r.y, r.width, BoostTipHead), BoostHead);
            Fill(new Rect(r.x, r.y + BoostTipHead, r.width, h - BoostTipHead), BoostBody);
            HudArt.Text(new Rect(r.x + 16f, r.y + 7f, r.width - 32f, 18f), "Active Boosts", 18f, BoostTitle, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            float y = r.y + BoostTipHead + BoostPad;
            if (drop > 0)
            {
                HudArt.Text(new Rect(r.x + 16f, y, r.width - 32f, BoostLine), string.Format("{0} drop rate", "1.5x"), 16f, BoostLabel, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                HudArt.Text(new Rect(r.x + 16f, y + BoostLine, r.width - 32f, BoostLine), BoostLeft(drop), 16f, BoostTime, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                y += 2f * BoostLine;
            }
            if (tier > 0)
            {
                HudArt.Text(new Rect(r.x + 16f, y, r.width - 32f, BoostLine), "Tier level increased", 16f, BoostLabel, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                HudArt.Text(new Rect(r.x + 16f, y + BoostLine, r.width - 32f, BoostLine), BoostLeft(tier), 16f, BoostTime, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            }
            HudArt.Sliced(new Rect(r.x - 2f, r.y - 5f, r.width + 6f, r.height + 10f), "tooltip_booster");
        }
    }
}
// Last modified by raymond at 6:35 PM EST December 17th, 2026
