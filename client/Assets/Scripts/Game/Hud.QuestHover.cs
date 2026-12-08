using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Hud
    {
        public const float QuestHoverW = 135f, QuestHoverH = 64f;
        private static readonly Color32 QuestHoverRed = new Color32(0xDB, 0x27, 0x00, 255);
        public Rect QuestHoverShown;

        private void QuestHover(Rect marker, WorldObject quest, float k, float gameW, float H)
        {
            if (Event.current.type == EventType.Repaint) QuestHoverShown = new Rect();
            bool over = marker.Contains(Event.current.mousePosition);
            if (!over) return;
            float w = QuestHoverW * k, h = QuestHoverH * k;
            var r = new Rect(Mathf.Clamp(marker.x, 0f, Mathf.Max(0f, gameW - w)), Mathf.Clamp(marker.y, 0f, Mathf.Max(0f, H - h)), w, h);
            AtlasSlicedScaled(new Rect(r.x - k, r.y - k, r.width + 2f * k, r.height + 2f * k), "quests_border", QuestHoverRed, k);
            HudArt.Text(new Rect(r.x + 8f * k, r.y + 4f * k, 120f * k, 24f * k), "Quest!", 24f * k, QuestHoverRed, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            Portrait(new Rect(r.x + (24f - 16f) * k, r.y + (42f - 16f) * k, 32f * k, 32f * k), quest);
            string name = quest.Info == null ? "" : !string.IsNullOrEmpty(quest.Info.DisplayId) ? quest.Info.DisplayId : quest.Info.Id;
            HudArt.Text(new Rect(r.x + 44f * k, r.y + 28f * k, 85f * k, 32f * k), name, 14f * k, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f * k, FontStyle.Normal, true);
            if (Event.current.type == EventType.Repaint) QuestHoverShown = r;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
