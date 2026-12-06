using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly Color ChestGridBack = new Color32(36, 34, 34, 255);

        private const float ChestLoaderSize = 32f;

        private static void ChestFill(Rect list, float age)
        {
            if (WindowFade.Filling(age)) WindowFade.Spinner(list.center, ChestLoaderSize, age);
            else WindowFade.Cover(new Rect(list.x + 2f, list.y + 2f, list.width - 4f, list.height - 4f), ChestGridBack, WindowFade.FillAlpha(age));
        }

        private static void ForgeListsFadeIn(Rect forgeView, Rect dismView)
        {
            float a = Mathf.Clamp01(WindowFade.Age("forge") / WindowFade.ForgeListSeconds);
            if (a >= 1f || Event.current.type != EventType.Repaint) return;
            var cover = new Color(ChestGridBack.r, ChestGridBack.g, ChestGridBack.b, 1f - a);
            MenuUi.Fill(new Rect(forgeView.x + 2f, forgeView.y + 61.64f, forgeView.width - 4f, forgeView.height - 63.64f), cover);
            MenuUi.Fill(new Rect(dismView.x + 2f, dismView.y + 2f, dismView.width - 4f, dismView.height - 4f), cover);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
