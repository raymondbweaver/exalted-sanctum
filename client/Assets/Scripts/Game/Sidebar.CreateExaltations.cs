using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        internal Texture2D ExaltRingFill(string frame, float fraction) { return RadialPart(frame, fraction); }

        internal static void MenuInfoTip(Vector2 m, string head, string body)
        {
            const float w = 253f, headH = 34f;
            float bodyH = MenuUi.TextHeight(body, 14f, w - 32f) + 16f;
            var r = new Rect(Mathf.Clamp(m.x + 12f, 4f, MenuUi.W - w - 4f), Mathf.Clamp(m.y + 12f, 4f, MenuUi.H - headH - bodyH - 4f), w, headH + bodyH);
            MenuUi.Fill(r, PetPanelBack);
            MenuUi.Fill(new Rect(r.x, r.y, w, headH), PetHead);
            ForgeSliced(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), "tooltip_normal");
            MenuUi.Text(new Rect(r.x + 16f, r.y, w - 32f, headH), head, 16f, Color.white);
            MenuUi.Text(new Rect(r.x + 16f, r.y + headH + 8f, w - 32f, bodyH - 16f), body, 14f, MenuUi.Grey, TextAnchor.UpperLeft, true);
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
