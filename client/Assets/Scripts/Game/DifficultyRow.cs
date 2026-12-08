using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class DifficultyRow
    {
        public const int Stones = 10;
        public const float StoneW = 18f, StoneH = 21f, Pitch = 23f, TooltipPitch = 21.5f;
        public const float ClipStart = 0.167f, StoneStep = 1f / 12f, EmptyFade = 0.083f, RiseEnd = 0.933f, Rise = 10f;

        public static float WidthAt(float pitch) { return (Stones - 1) * pitch + StoneW; }

        public static void Draw(Vector2 centre, float unit, float difficulty, float shown, float alpha, float pitch = Pitch)
        {
            var empty = ExaltedSanctum.UI.UiAtlas.Get("difficulty_empty");
            var full = ExaltedSanctum.UI.UiAtlas.Get("difficulty_filled");
            float t = shown - ClipStart;
            if (t < 0f) return;
            int reached = Mathf.FloorToInt(t / StoneStep) + 1;
            float emptyA = Mathf.Clamp01(t / EmptyFade), rise = Rise * (1f - Mathf.Clamp01(t / (RiseEnd - ClipStart)));
            float w = StoneW * unit, h = StoneH * unit, x0 = centre.x - WidthAt(pitch) * unit / 2f, y = centre.y + rise * unit - h / 2f;
            var old = GUI.color;
            for (int i = 0; i < Stones; i++)
            {
                var r = new Rect(x0 + i * pitch * unit, y, w, h);
                GUI.color = new Color(old.r, old.g, old.b, old.a * alpha * emptyA);
                Part(r, empty, 1f);
                GUI.color = new Color(old.r, old.g, old.b, old.a * alpha);
                if (i < reached) Part(r, full, Mathf.Clamp01(difficulty - i));
            }
            GUI.color = old;
        }

        private static void Part(Rect r, Sprite s, float fraction)
        {
            if (s == null || fraction <= 0f) return;
            var t = s.texture; var tr = s.textureRect;
            GuiBatch.DrawTextureWithTexCoords(new Rect(r.x, r.y, r.width * fraction, r.height), t,
                new Rect(tr.x / t.width, tr.y / t.height, tr.width * fraction / t.width, tr.height / t.height));
        }
    }

    public sealed partial class GameClient
    {
        private const float LoadRowBelowTitle = 42.5f, LoadTipBelowRow = 36f;
        private int loadDifficulty = -1;
        private float loadDifficultyAt;

        private void LoadDifficultyRow(Vector2 centre, float cu, float difficulty, float shown, float alpha)
        {
            DifficultyRow.Draw(centre, cu, difficulty, shown, alpha);
        }

    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
