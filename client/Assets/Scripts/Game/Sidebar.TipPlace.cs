using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const float TipGapX = 10f, TipGapY = 15f;

        private static Vector2 TipBesideCursor(Vector2 mouse, float w, float h, float minX)
        {
            float midX = (minX - 2f + Width) / 2f;
            float x = mouse.x > midX ? mouse.x - TipGapX - w : mouse.x + TipGapX;
            float y = mouse.y > Height / 2f ? mouse.y - TipGapY - h : mouse.y + TipGapY;
            x = Mathf.Clamp(x, minX, Mathf.Max(minX, Width - w - 2f));
            y = Mathf.Clamp(y, 2f, Mathf.Max(2f, Height - h - 2f));
            return new Vector2(x, y);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
