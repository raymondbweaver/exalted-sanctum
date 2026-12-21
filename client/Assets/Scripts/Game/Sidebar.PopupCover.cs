using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private bool FullScreenOpen
        {
            get { return NewsShown || forgeOpen || enchantOpen || questsOpen || calendarOpen || accountLevelsOpen || shopOpen || petsOpen || wardrobeOpen || yardInfoOpen || evolved != null; }
        }

        private bool CentredPopupOpen { get { return dyesOpen || playerWardrobeOpen || ritualOpen || hatched != null || recycleSlot >= 0 || refineSlot >= 0; } }

        private bool PopupOverMouse()
        {
            if (dragSlot >= 0 || dragQuick >= 0) return false;
            var m = MenuUi.Mouse;
            if (FullScreenOpen) return true;
            float w = MenuUi.W, h = MenuUi.H;
            return (dyesOpen && DyeMenuRect().Contains(m)) || (playerWardrobeOpen && WardRect().Contains(m))
                || (ritualOpen && new Rect(w / 2f - 360f, h / 2f - 240.66f, 720f, 481.31f).Contains(m))
                || (hatched != null && new Rect(w / 2f - 250f, h / 2f - 180f, 500f, 360f).Contains(m))
                || (recycleSlot >= 0 && new Rect(w / 2f - 200f, h / 2f - 137.5f, 400f, 275f).Contains(m))
                || (refineSlot >= 0 && RefineRect.Contains(m));
        }

        private void DrawUnderPopup(WorldObject me, Vector2 myPos)
        {
            var e = Event.current;
            var was = e.type;
            var delta = e.delta;
            var at = e.mousePosition;
            bool held = e.isMouse || was == EventType.ScrollWheel;
            if (held) e.type = EventType.Ignore;
            Inert = true;
            try { DrawPanel(me, myPos); }
            finally
            {
                Inert = false;
                if (held) { e.type = was; e.delta = delta; e.mousePosition = at; }
            }
        }

    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
