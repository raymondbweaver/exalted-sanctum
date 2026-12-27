using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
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

        internal void MenuExaltTip(ObjectInfo cls, Dictionary<int, int[]> all, int[] levels, int[] done, int armor, int weapon, int milestone, int stat, Vector2 at)
        {
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(MenuUi.K, MenuUi.K, 1f));
            if (milestone >= 0)
            {
                var n = new ExaltNow { Levels = levels, Sum = levels.Sum(), All = Exaltation.AllStats(levels), Armor = armor, Weapon = weapon };
                NameExaltGroups(n, cls);
                exaltClassLevels = all;
                DrawExaltMilestoneTip(n, milestone, at);
            }
            else DrawExaltTooltip(stat, levels[stat], done[stat], at);
            GUI.matrix = old;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
