using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        public const float PortalTipW = 240f, PortalTipH = 80f, PortalInfoIcon = 14f;
        internal Rect PortalInfoIconShown, PortalTipShown;

        private void DrawPortalName(WorldObject o, string name, Vector2 mouse)
        {
            var rect = new Rect(4, Height - 78f - 22f, 192, 44);
            int difficulty = Stat(o, StatsType.PortalDifficulty);
            PortalInfoIconShown = PortalTipShown = new Rect();
            if (difficulty <= 0) { HudArt.Text(rect, name, 22f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 14f, FontStyle.Normal, true); return; }
            float w = HudArt.Width(name, 22f), gap = 4f, total = w + gap + PortalInfoIcon;
            Rect icon;
            if (total <= rect.width)
            {
                float x = rect.center.x - total / 2f;
                HudArt.Text(new Rect(x, rect.y, w + 2f, rect.height), name, 22f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                icon = new Rect(x + w + gap, rect.center.y - PortalInfoIcon / 2f, PortalInfoIcon, PortalInfoIcon);
            }
            else
            {
                HudArt.Text(new Rect(rect.x, rect.y, rect.width - PortalInfoIcon - gap, rect.height), name, 22f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 14f, FontStyle.Normal, true);
                icon = new Rect(rect.xMax - PortalInfoIcon, rect.center.y - PortalInfoIcon / 2f, PortalInfoIcon, PortalInfoIcon);
            }
            HudArt.Draw(icon, "icon_info");
            PortalInfoIconShown = icon;
            bool over = icon.Contains(mouse);
            if (over) { tipPortal = o; tipName = name; tipDifficulty = difficulty / 1000f; tipIcon = icon; }
        }

        private WorldObject tipPortal;
        private string tipName;
        private float tipDifficulty;
        private Rect tipIcon;

        private void DrawPendingPortalTip()
        {
            if (tipPortal == null) return;
            DrawPortalTip(tipPortal, tipName, tipDifficulty, tipIcon);
            tipPortal = null;
        }

        private void DrawPortalTip(WorldObject o, string name, float difficulty, Rect icon)
        {
            var mods = PortalMods(o);
            float info = ModInfoHeight(mods), h = PortalTipH + info;
            var r = new Rect(52f - PortalTipW, Mathf.Clamp(icon.center.y - 10f - h / 2f, 8f, Height - h - 8f), PortalTipW, h);
            Fill(r, new Color32(0x1F, 0x1F, 0x21, 255));
            Fill(new Rect(r.x + 8f, r.y + 5f, 40f, 40f), new Color32(0x2F, 0x2E, 0x31, 255));
            Portrait(new Rect(r.x + 12f, r.y + 9f, 32f, 32f), o);
            DrawPortalGrade(r, mods);
            HudArt.Text(new Rect(r.x + 56f, r.y, r.width - 64f - (PortalGradeShown.Length > 0 ? 22f : 0f), 50f), name, 22f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 12f);
            DrawPortalModInfo(r, r.y + 50f, mods);
            DifficultyRow.Draw(new Vector2(r.center.x, r.y + 50f + info + 15f), 1f, difficulty, 10f, 1f, DifficultyRow.TooltipPitch);
            TooltipFrame(r);
            PortalTipShown = r;
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
