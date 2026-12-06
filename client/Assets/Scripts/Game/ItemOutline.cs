using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class ItemOutline
    {
        private static readonly Rect Whole = new Rect(0f, 0f, 1f, 1f);

        public static void Fit(Rect r, Texture t)
        {
            if (t == null || t.width <= 0 || t.height <= 0) return;
            float k = Mathf.Min(r.width / t.width, r.height / t.height), w = t.width * k, h = t.height * k;
            Draw(new Rect(r.center.x - w / 2f, r.center.y - h / 2f, w, h), t, Whole);
        }

        public static void Draw(Rect r, Texture t, Rect uv)
        {
            if (t == null || Event.current == null || Event.current.type != EventType.Repaint) return;
            float px = 1f / Mathf.Max(0.01f, Mathf.Abs(GUI.matrix.m00)), py = 1f / Mathf.Max(0.01f, Mathf.Abs(GUI.matrix.m11));
            var was = GUI.color;
            float b = was.a * was.a, a = b > 0.99f ? b : 0.666f * b * b * b;
            if (a <= 0.001f) return;
            GUI.color = new Color(0f, 0f, 0f, a);
            GuiBatch.DrawTextureWithTexCoords(new Rect(r.x + px, r.y + py, r.width, r.height), t, uv);
            GuiBatch.DrawTextureWithTexCoords(new Rect(r.x - px, r.y - py, r.width, r.height), t, uv);
            GuiBatch.DrawTextureWithTexCoords(new Rect(r.x + px, r.y - py, r.width, r.height), t, uv);
            GuiBatch.DrawTextureWithTexCoords(new Rect(r.x - px, r.y + py, r.width, r.height), t, uv);
            GUI.color = was;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
