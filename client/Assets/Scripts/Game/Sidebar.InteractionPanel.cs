using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const float PanelTop = 5f, PanelTitleH = 35.48f, PanelBottom = 10f, PanelButtonH = 32f;

        private static int interactKeyFrame = -10;
        private static bool panelKeyArmed;
        private void ArmPanelKey()
        {
            panelKeyArmed = Time.frameCount - interactKeyFrame <= 1 && !PanelKeyCovered;
            if (!panelKeyArmed) interactKeyFrame = -10;
        }

        private bool PanelKeyCovered
        {
            get
            {
                return FullScreenOpen || CentredPopupOpen || ModalOpen || VaultOpen || GiftOpen || ForgeChestOpen || PotionOpen || MarketOpen || PartyFinderOpen
                    || attrWindow || exaltWindow || petOverview || upgradeOpen || forgeUpgradeOpen || potionUpgradeOpen || trading != null;
            }
        }

        private static bool TakePanelKey()
        {
            if (!panelKeyArmed) return false;
            panelKeyArmed = false;
            interactKeyFrame = -10;
            return true;
        }

        private int InteractionPanel(string title, string info, Color infoColor, Vector2 mouse, Event e, params string[] buttons)
        {
            const float infoW = 184f;
            float infoSize = 20f, infoH = 0f;
            if (!string.IsNullOrEmpty(info))
            {
                float room = 100f - PanelTop - PanelTitleH - PanelBottom - (buttons.Length > 0 ? PanelButtonH : 0f);
                while ((infoH = HudArt.Height(info, infoSize, infoW)) > Mathf.Max(room, 24f) + 24f && infoSize > 12f) infoSize -= 1f;
            }
            float height = Mathf.Max(100f, PanelTop + PanelTitleH + infoH + (buttons.Length > 0 ? PanelButtonH : 0f) + PanelBottom);
            float top = Height - height;
            panelTop = top;
            HudArt.Text(new Rect(4f, top + PanelTop, Width - 8f, PanelTitleH), title, 22f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 14f);
            if (infoH > 0f)
                HudArt.Text(new Rect((Width - infoW) / 2f, top + PanelTop + PanelTitleH, infoW, infoH), info, infoSize, infoColor, TextAnchor.UpperCenter, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
            int clicked = -1;
            if (buttons.Length == 0) return clicked;
            float w = (168f - 8f * (buttons.Length - 1)) / buttons.Length;
            for (int i = 0; i < buttons.Length; i++)
            {
                var r = new Rect(16f + i * (w + 8f), Height - PanelBottom - PanelButtonH, w, PanelButtonH);
                if (InteractionButton(r, buttons[i], mouse, e)) clicked = i;
            }
            return clicked;
        }

        private static void PlainLabel(Rect r, string s, GUIStyle st, Color c)
        {
            HudArt.Text(r, s, st.fontSize > 0 ? st.fontSize : 14f, c, st.alignment, HudArt.Look.Plain, 0f, st.fontStyle, st.wordWrap);
        }

        private bool InteractionButton(Rect r, string label, Vector2 mouse, Event e)
        {
            bool over = r.Contains(mouse);
            DeathUi.Sliced(r, over ? "button_hover" : "button_secondary", Color.white);
            var c = over ? new Color(0.12f, 0.12f, 0.12f) : Color.white;
            float size = 18f;
            bool wrap = HudArt.Width(label, size) > r.width - 6f && label.IndexOf(' ') > 0;
            if (wrap) while (size > 12f && HudArt.Height(label, size, r.width - 6f) > r.height) size -= 1f;
            HudArt.Text(new Rect(r.x + 3f, r.y, r.width - 6f, r.height - 2f), label, size, c, TextAnchor.MiddleCenter, HudArt.Look.Plain, wrap ? 0f : 12f, FontStyle.Normal, wrap);
            if (TakePanelKey() || (e.type == EventType.MouseDown && e.button == 0 && over)) { if (e.type == EventType.MouseDown) e.Use(); AudioManager.Click(); return true; }
            return false;
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
