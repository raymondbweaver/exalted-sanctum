using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class FullScreenPanel
    {
        private static readonly Color32 Top = new Color32(0x0F, 0x0F, 0x0F, 255), Bottom = new Color32(0x2C, 0x2C, 0x2C, 255);
        private static Texture2D gradient;

        public static void Background(Rect r)
        {
            if (gradient == null)
            {
                gradient = new Texture2D(1, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                gradient.SetPixel(0, 1, Top); gradient.SetPixel(0, 0, Bottom); gradient.Apply();
            }
            GuiBatch.DrawTextureWithTexCoords(r, gradient, new Rect(0, 0.25f, 1, 0.5f));
        }

        public static void Menu(Rect r) { Background(MenuUi.Px(r)); }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
