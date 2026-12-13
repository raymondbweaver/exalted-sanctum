using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class ScrollDrag
    {
        private const float MinGrip = 14f;
        private const float RepeatSeconds = 0.08f;

        private static string held;
        private static bool paging;
        private static float grab, nextPage;

        public static bool Busy(string key) { return held == key; }

        public static Color32 Tint(string key, Rect handle, bool vertical, Vector2 mouse)
        {
            if (held == key && !paging) return new Color32(0xC8, 0xC8, 0xC8, 255);
            return held == null && Grip(handle, vertical).Contains(mouse) ? new Color32(0xF5, 0xF5, 0xF5, 255) : new Color32(0x66, 0x66, 0x66, 255);
        }

        public static Rect Handle(Rect track, float len, float scroll, float max, bool vertical)
        {
            float f = max > 0f ? Mathf.Clamp01(scroll / max) : 0f;
            return vertical ? new Rect(track.x, track.y + (track.height - len) * f, track.width, len)
                            : new Rect(track.x + (track.width - len) * f, track.y, len, track.height);
        }

        public static float Update(string key, Rect track, Rect handle, float scroll, float max, float page, bool vertical, Vector2 mouse)
        {
            float s = Take(key, track, handle, scroll, max, page, vertical, mouse);
            return s;
        }

        private static float Take(string key, Rect track, Rect handle, float scroll, float max, float page, bool vertical, Vector2 mouse)
        {
            var e = Event.current;
            if (max <= 0f) { if (held == key) held = null; return scroll; }
            float m = vertical ? mouse.y : mouse.x;
            float start = vertical ? track.y : track.x;
            float hStart = vertical ? handle.y : handle.x, hLen = vertical ? handle.height : handle.width;
            float run = Mathf.Max(1f, (vertical ? track.height : track.width) - hLen);
            if (held == key)
            {
                if ((e.type == EventType.MouseUp && e.button == 0) || !ButtonHeld()) { held = null; return scroll; }
                if (!paging)
                {
                    scroll = Mathf.Clamp((m - grab - start) / run * max, 0f, max);
                    if (e.type == EventType.MouseDrag) e.Use();
                }
                else if (e.type == EventType.Repaint && Time.unscaledTime >= nextPage)
                {
                    scroll = Page(scroll, max, page, m, hStart, hLen);
                    nextPage = Time.unscaledTime + RepeatSeconds;
                }
                return scroll;
            }
            if (e.type != EventType.MouseDown || e.button != 0 || !GUI.enabled) return scroll;
            if (Grip(handle, vertical).Contains(mouse))
            {
                held = key; paging = false; grab = m - hStart; e.Use();
            }
            else if (Grip(track, vertical).Contains(mouse))
            {
                held = key; paging = true; e.Use();
                scroll = Page(scroll, max, page, m, hStart, hLen);
                nextPage = Time.unscaledTime + RepeatSeconds * 3f;
            }
            return scroll;
        }

        private static float Page(float scroll, float max, float page, float m, float hStart, float hLen)
        {
            if (m >= hStart && m <= hStart + hLen) return scroll;
            return Mathf.Clamp(scroll + (m < hStart ? -page : page), 0f, max);
        }

        private static Rect Grip(Rect r, bool vertical)
        {
            if (vertical && r.width < MinGrip) return new Rect(r.center.x - MinGrip / 2f, r.y, MinGrip, r.height);
            if (!vertical && r.height < MinGrip) return new Rect(r.x, r.center.y - MinGrip / 2f, r.width, MinGrip);
            return r;
        }

        private static bool ButtonHeld()
        {
            return Input.GetMouseButton(0);
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
