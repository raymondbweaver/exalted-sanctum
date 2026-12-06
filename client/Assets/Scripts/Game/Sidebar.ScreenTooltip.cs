using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private void DrawScreenItemTooltip(int itemType, ItemDataInfo custom = null)
        {
            float s = Scale;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            DrawItemTooltip(itemType, custom, MenuUi.Mouse * MenuUi.K / s, new GUIStyle(GUI.skin.label), false, new Rect(0, 0, UnityEngine.Screen.width / s, UnityEngine.Screen.height / s));
            GUI.matrix = saved;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
