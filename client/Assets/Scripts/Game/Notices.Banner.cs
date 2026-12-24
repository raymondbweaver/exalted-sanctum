using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static partial class Notices
    {
        public const float BannerView = 400f, BannerSpeed = 60f, BannerGap = 66f, BannerScrollSeconds = 20f;
        private const int BannerFont = 24;
        private static float bannerWidth;

        private static bool ScrollBanner(Rect banner, float alpha)
        {
            if (bannerWidth <= 0f)
            {
                bannerWidth = HudArt.Width(bannerText, BannerFont);
                if (bannerWidth > BannerView) bannerUntil = bannerBorn + BannerScrollSeconds;
            }
            if (bannerWidth <= BannerView) return false;
            float x = BannerLineX(Time.time - bannerBorn);
            GUI.BeginGroup(new Rect(banner.center.x - BannerView / 2f, banner.y, BannerView, banner.height));
            for (; x < BannerView; x += bannerWidth + BannerGap)
                UiText.Flat(new Rect(x, 0f, bannerWidth + 4f, banner.height), bannerText, bannerStyle, new Color(1f, 1f, 1f, alpha));
            GUI.EndGroup();
            return true;
        }

        private static float BannerLineX(float age)
        {
            float x = (BannerView - bannerWidth) / 2f - age * BannerSpeed, step = bannerWidth + BannerGap;
            return x + step * Mathf.Floor(-x / step);
        }

    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
