using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class WindowFade
    {
        public const float FillSeconds = 0.65f, FillFadeSeconds = 0.3f, ForgeListSeconds = 0.75f;
        public const float LoaderStep = 0.125f;

        private static readonly Dictionary<string, int> seenFrame = new Dictionary<string, int>();
        private static readonly Dictionary<string, float> openedAt = new Dictionary<string, float>();

        public static float Age(string key)
        {
            int f = Time.frameCount;
            int last;
            if (!seenFrame.TryGetValue(key, out last) || last < f - 1) openedAt[key] = Time.unscaledTime;
            seenFrame[key] = f;
            return Time.unscaledTime - openedAt[key];
        }

        public static bool Filling(float age) { return age < FillSeconds; }

        public static float FillAlpha(float age) { return Mathf.Clamp01((age - FillSeconds) / FillFadeSeconds); }

        public static void Cover(Rect r, Color background, float alpha)
        {
            if (alpha >= 1f || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = new Color(background.r, background.g, background.b, background.a * (1f - Mathf.Clamp01(alpha)));
            GuiBatch.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        public static void Spinner(Vector2 centre, float size, float age)
        {
            var t = MenuUi.Tex("Loader"); if (t == null || Event.current.type != EventType.Repaint) return;
            t.filterMode = FilterMode.Point;
            var m = GUI.matrix;
            int steps = 1 + Mathf.FloorToInt(Mathf.Max(0f, age) / LoaderStep);
            GUI.matrix = m * Matrix4x4.Translate(centre) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 90f * (steps % 4))) * Matrix4x4.Translate(-centre);
            GuiBatch.DrawTexture(new Rect(centre.x - size / 2f, centre.y - size / 2f, size, size), t);
            GUI.matrix = m;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
