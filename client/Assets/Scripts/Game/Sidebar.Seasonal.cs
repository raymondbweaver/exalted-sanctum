using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        internal static readonly Color32 SeasonalGreen = new Color32(0x15, 0xDC, 0xA6, 255);
        private bool switchOpen;

        internal static bool IsSeasonal(WorldObject o) { return o != null && Stat(o, StatsType.Seasonal) > 0; }

        private bool PlaysSeasonal { get { return IsSeasonal(host.Me); } }

        private string StorageTitle(string plain) { return PlaysSeasonal ? "Seasonal " + plain : plain; }

        private static void DrawByItemOnly(float y)
        {
            HudArt.Text(new Rect(6, y, 188, 22), "Can only be expanded by item", 14f, Grey, TextAnchor.MiddleCenter, HudArt.Look.Plain, 11f);
        }

        internal static void SeasonalTag(Rect tag)
        {
            MenuUi.Sliced(tag, "attributes_stats_list_button_white", SeasonalGreen);
            MenuUi.Text(tag, "SEASONAL", 12f, Color.white, TextAnchor.MiddleCenter);
        }

        private Rect? seasonalTagAt;

        private void DrawSeasonalTipTag()
        {
            if (!seasonalTagAt.HasValue) return;
            HudArt.Sliced(seasonalTagAt.Value, "attributes_stats_list_button_white", SeasonalGreen);
            HudArt.Text(seasonalTagAt.Value, "SEASONAL", 12f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            seasonalTagAt = null;
        }

        private static bool AtSwitcher(WorldObject o) { return o != null && o.Info != null && o.Info.Class == "SeasonalitySwitcher"; }

        private void DrawSwitcherPanel(WorldObject me, float y, Vector2 mouse, Event e)
        {
            if (!IsSeasonal(me)) { InteractionPanel("Al", "It is regular character, can't convert", Color.white, mouse, e); return; }
            if (InteractionPanel("Al", "Convert seasonal character to regular", Color.white, mouse, e, "Convert") == 0) switchOpen = true;
        }

        public void DrawSwitchPopup(WorldObject me)
        {
            if (!switchOpen) return;
            if (me == null || !AtSwitcher(interactive) || !IsSeasonal(me)) { switchOpen = false; return; }
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { switchOpen = false; e.Use(); return; }
            KeyboardMouseInput.Dragging = true;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            var r = new Rect(MenuUi.W / 2f - 200f, MenuUi.H / 2f - 22.3f - 132.3f, 400f, 264.61f);
            MenuUi.Popup(r, "Are you sure?");
            MenuUi.Text(new Rect(r.center.x - 186.24f, r.y + 122.2f - 72.4f, 372.47f, 144.81f),
                "You are about to change your current character from seasonal to regular. It will allow you to trade with other regular characters. " +
                "It will remove access to seasonal vault. It will remove the special BXP bonus for this character.", 20f, Color.white, TextAnchor.MiddleCenter, true);
            if (MenuUi.Button(new Rect(r.center.x - 100f - 45f, r.yMax - 35f - 16f, 90f, 32f), "Cancel", "button_secondary")) switchOpen = false;
            if (MenuUi.Button(new Rect(r.center.x + 50f - 95f, r.yMax - 35f - 16f, 190f, 32f), "Convert character"))
            {
                host.Send(new ConvertSeasonalPacket());
                switchOpen = false;
            }
            if (e.type == EventType.MouseDown && r.Contains(MenuUi.Mouse)) e.Use();
            GUI.matrix = saved;
        }

    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
