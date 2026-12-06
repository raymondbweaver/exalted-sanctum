using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const int PetYardPortalType = 0x0753;
        private float panelTop;
        internal Rect LockDrawnForCheck;
        internal string LockedPanelForCheck;

        private static int AccountLevelOf(WorldObject me)
        {
            int level;
            return me != null && me.Stats.TryGetValue(StatsType.AccountLevel, out level) ? level : AccountLevels.Default;
        }

        private bool AccountLocked(int needed, string text, string title)
        {
            if (AccountLevelOf(host.Me) >= needed) return false;
            LockedPanelForCheck = text;
            InteractionPanel(title, text, new Color32(0xFF, 0x88, 0x00, 255), LocalMouse, Event.current);
            DrawLockSymbol();
            return true;
        }

        private void DrawLockSymbol()
        {
            LockDrawnForCheck = default(Rect);
            var sp = ExaltedSanctum.UI.UiAtlas.Get("symbols_3");
            if (sp == null || Event.current.type != EventType.Repaint) return;
            var tr = sp.textureRect;
            var t = sp.texture;
            var r = new Rect(12f, panelTop + PanelTop + (PanelTitleH - 16f) / 2f, 16f, 16f);
            GuiBatch.DrawTextureWithTexCoords(r, t, new Rect(tr.x / t.width, tr.y / t.height, tr.width / t.width, tr.height / t.height));
            LockDrawnForCheck = r;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
