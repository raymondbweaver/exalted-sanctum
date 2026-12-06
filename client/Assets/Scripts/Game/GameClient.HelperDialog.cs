using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private readonly HashSet<string> helperClosed = new HashSet<string>();
        private string helperShown;
        private bool helperDontShow;
        private const float HelperReach = 1f;

        private WorldObject NearestHelper()
        {
            if (me == null || world == null) return null;
            WorldObject best = null; float bestD = float.MaxValue;
            foreach (var o in world.Objects)
            {
                if (o == me || o.Info == null || o.Info.HelperText.Length == 0) continue;
                float d = Vector2.Distance(o.Position, myPos);
                if (d <= (o.Info.HelperRadius > 0f ? o.Info.HelperRadius : HelperReach) && d < bestD) { bestD = d; best = o; }
            }
            return best;
        }

        private struct HelperCard { public string Title, Text; public float K, BodyH; public Rect Card, X, Box, Label; public Vector2 Mouse; }

        private bool LayOutHelper(out HelperCard c)
        {
            c = default(HelperCard);
            var o = Options.Bool("protips", true) ? NearestHelper() : null;
            string title = o != null ? o.Info.HelperTitle : null;
            if (title != helperShown)
            {
                if (helperShown != null) helperClosed.Remove(helperShown);
                helperShown = title;
                helperDontShow = false;
            }
            if (o == null || helperClosed.Contains(title) || PlayerPrefs.GetInt("helper:" + title, 0) == 1 && !helperDontShow) return false;

            float H = UnityEngine.Screen.height, k = H / DeathUi.CanvasH, cw = UnityEngine.Screen.width / k;
            c.Title = title; c.K = k;
            c.Mouse = MenuUi.Mouse * MenuUi.K / k;
            c.Text = o.Info.HelperText.Replace("{0}", "(" + Options.KeyName(Options.Key(Act.EscapeNexus)) + ")");
            c.BodyH = TmpGui.CalcHeight(DeathUi.S(14, TextAnchor.UpperLeft, true), c.Text, 354f);
            float h = 10f + 14.47f + 2f + c.BodyH + 7f;
            c.Card = new Rect(cw - 212f - 400f, DeathUi.CanvasH - 20.7f - h, 400f, h);
            c.X = new Rect(c.Card.xMax - 15f - 11f, c.Card.y + 15.8f - 12f, 22f, 24f);
            c.Box = new Rect(c.Card.xMax - 149.3f - 15.38f, c.Card.y - 13.8f - 10f, 20.76f, 20f);
            c.Label = new Rect(c.Box.xMax + 3f, c.Box.center.y - 16f, c.Card.xMax - c.Box.xMax - 3f, 32f);
            return true;
        }

        private void DrawHelperDialog()
        {
            HelperCard c;
            bool up = LayOutHelper(out c);
            if (!up) return;
            var oldMatrix = GUI.matrix;
            GUI.matrix = oldMatrix * Matrix4x4.Scale(new Vector3(c.K, c.K, 1f));
            var card = c.Card;
            var titleStyle = DeathUi.S(18, TextAnchor.LowerLeft);
            var body = DeathUi.S(14, TextAnchor.UpperLeft, true);
            DeathUi.Sliced(new Rect(card.x, card.y, card.width, card.height + 4f), "slot_mask", new Color32(0x1F, 0x52, 0x41, 120));
            DeathUi.Sliced(card, "slot_mask", new Color32(0x39, 0x71, 0x5E, 184));
            DeathUi.Sliced(new Rect(card.x, card.y, card.width, card.height + 1f), "slot_inUse", new Color32(0x4F, 0xBD, 0x99, 232));
            TmpGui.Label(new Rect(card.x + 10f, card.y + 10f - 4f, 300f, 18.47f), c.Title, Tinted(titleStyle, new Color32(0xFF, 0xF9, 0xA8, 255)), UiText.GuiEmbed);
            TmpGui.Label(new Rect(card.x + 10f, card.y + 10f + 14.47f + 2f, 354f, c.BodyH), c.Text, body, UiText.GuiEmbed);

            bool overX = c.X.Contains(c.Mouse);
            DeathUi.Sliced(c.X, overX ? "button_hover" : "button_red", Color.white);
            DeathUi.Label(c.X, "x", 18, overX ? new Color(0.12f, 0.12f, 0.12f) : Color.white);

            DeathUi.Draw(c.Box, "attributes_stats_list", Color.white);
            DeathUi.Sliced(c.Box, "slot_inUse", new Color32(0x9F, 0x9F, 0x9F, 255));
            var check = MenuUi.Tex("check");
            if (helperDontShow && check != null) GuiBatch.DrawTexture(new Rect(c.Box.center.x - 8.5f, c.Box.center.y - 8.5f, 17f, 17f), check, ScaleMode.ScaleToFit);
            TmpGui.Label(c.Label, "Don’t show this informational panel again", Tinted(DeathUi.S(14, TextAnchor.MiddleLeft, true), new Color32(0x9F, 0x9F, 0x9F, 255)), UiText.GuiNumbers);
            GUI.matrix = oldMatrix;
        }

        private void HelperDialogClick()
        {
            var e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 0) return;
            HelperCard c;
            if (!LayOutHelper(out c)) return;
            if (c.Box.Contains(c.Mouse) || c.Label.Contains(c.Mouse))
            {
                helperDontShow = !helperDontShow;
                PlayerPrefs.SetInt("helper:" + c.Title, helperDontShow ? 1 : 0);
                e.Use();
            }
            else if (c.X.Contains(c.Mouse)) { helperClosed.Add(c.Title); e.Use(); }
            else if (!c.Card.Contains(c.Mouse)) helperClosed.Add(c.Title);
        }

        private static GUIStyle Tinted(GUIStyle s, Color c) { s.normal.textColor = c; return s; }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
