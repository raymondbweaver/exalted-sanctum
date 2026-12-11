using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static partial class Notices
    {
        public const float BehaviorHeight = 22f, BehaviorInside = 0.8f, BehaviorLight = 48f / 255f;
        public const float TriangleBlock = 3.34f, TrianglesPerSecond = 11f, TriangleRise = 68f;

        private static float Hash01(float a, float b)
        {
            float v = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        private static void BehaviorTriangles(Slot view, float full, Color inside, float born, float a)
        {
            var light = new Color(Mathf.Min(1f, inside.r + BehaviorLight), Mathf.Min(1f, inside.g + BehaviorLight), Mathf.Min(1f, inside.b + BehaviorLight), a);
            float age = Time.time - born, w = TriangleBlock * 5f, h = TriangleBlock * 3f;
            float life = (full + h) / TriangleRise;
            int last = Mathf.FloorToInt(age * TrianglesPerSecond), first = Mathf.Max(0, Mathf.FloorToInt((age - life) * TrianglesPerSecond));
            for (int i = first; i <= last; i++)
            {
                float t = age - i / TrianglesPerSecond;
                if (t < 0f || t > life) continue;
                float x = 1f + Hash01(i, born) * (Width - 2f - w), top = full - TriangleRise * t;
                for (int tier = 0; tier < 3; tier++)
                {
                    float tw = TriangleBlock * (1 + 2 * tier);
                    var r = Clip(new Rect(x + (w - tw) / 2f, top + tier * TriangleBlock, tw, TriangleBlock), new Rect(1f, 1f, Width - 2f, full - 2f));
                    if (r.width > 0f && r.height > 0f) Fill(view.Map(r.x, r.y, r.width, r.height), light);
                }
            }
        }

        private static Rect Clip(Rect r, Rect to)
        {
            return Rect.MinMaxRect(Mathf.Max(r.xMin, to.xMin), Mathf.Max(r.yMin, to.yMin), Mathf.Min(r.xMax, to.xMax), Mathf.Min(r.yMax, to.yMax));
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
