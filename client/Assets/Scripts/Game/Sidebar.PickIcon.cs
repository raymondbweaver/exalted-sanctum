using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        public const string DiscoverIconOption = "discoverIcon";
        private bool pickIconOpen;
        private int discoverIconSent = -1;

        private static int PickedIcon
        {
            get { int icon = Options.Int(DiscoverIconOption, DiscoveryIcons.None); return DiscoveryIcons.Picture(icon) ? icon : DiscoveryIcons.None; }
        }

        private static Rect PickIconRect { get { var p = SocialRect; return new Rect(p.xMax, p.y + 115.5f, 274f, 304f); } }

        private static Rect PickIconSlot(int icon)
        {
            int k = icon - DiscoveryIcons.None;
            var r = PickIconRect;
            return new Rect(r.x + 10f + (k % 8) * 32f, r.y + 40f + (k / 8) * 32f, 30f, 30f);
        }

        private static void DrawDiscoveryIcon(Rect r, int icon, Event e)
        {
            if (!DiscoveryIcons.Picture(icon) || e.type != EventType.Repaint) return;
            var t = HudArt.Texture("discovery_icons");
            if (t == null) return;
            int k = icon - DiscoveryIcons.None;
            GuiBatch.DrawTextureWithTexCoords(r, t, new Rect((k % 8) / 8f, 1f - (k / 8 + 1) / 8f, 0.125f, 0.125f));
        }

        private void DrawPickIcon(Vector2 mouse, Event e, ref string tip)
        {
            var r = PickIconRect;
            if (e.type == EventType.Repaint) ExaltUi.Slice(r, "Menus/shop_content_box", 5, 5, 5, 5, PfScale, Color.white);
            HudArt.Text(new Rect(r.center.x - 100f, r.y + 10f, 200f, 20f), "Pick an icon", 26f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 16f);
            var x = new Rect(r.xMax - 33f, r.y + 3f, 30f, 30f);
            bool click = e.type == EventType.MouseDown && e.button == 0;
            HudArt.Sliced(x, "button_red");
            if (x.Contains(mouse)) HudArt.Sliced(x, "button_hover");
            HudArt.Text(new Rect(x.x, x.y - 1f, x.width, x.height), "X", 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            if (click && x.Contains(mouse)) { pickIconOpen = false; AudioManager.Click(); e.Use(); return; }
            for (int icon = DiscoveryIcons.None; icon <= DiscoveryIcons.Last; icon++)
            {
                var slot = PickIconSlot(icon);
                HudArt.Sliced(slot, "slot_off", new Color(1f, 1f, 1f, 0.494f));
                var picture = new Rect(slot.x + 5f, slot.y + 5f, 20f, 20f);
                if (icon == DiscoveryIcons.None) HudArt.Draw(picture, "icon_ignore"); else DrawDiscoveryIcon(picture, icon, e);
                if (!slot.Contains(mouse)) continue;
                tip = DiscoveryIcons.Text(icon);
                if (!click) continue;
                Options.SetInt(DiscoverIconOption, icon);
                pickIconOpen = false;
                AudioManager.Click(); e.Use();
                SyncDiscoverable();
                return;
            }
        }

    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
