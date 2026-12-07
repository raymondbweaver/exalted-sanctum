using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class MenuUi
    {
        public const float H = 600f;
        public static float K { get { return Mathf.Max(0.5f, UnityEngine.Screen.height / H); } }
        public static float W { get { return UnityEngine.Screen.width / K; } }
        public static Vector2 Mouse { get { return MouseCut ? new Vector2(-9999f, -9999f) : new Vector2(Input.mousePosition.x, UnityEngine.Screen.height - Input.mousePosition.y) / K; } }
        internal static bool MouseCut;

        public static readonly Color Grey = new Color32(0x7B, 0x7C, 0x7D, 255);
        public static readonly Color Light = new Color32(0xB4, 0xB4, 0xB4, 255);
        public static readonly Color FameOrange = new Color32(0xFB, 0x84, 0x26, 255);
        public static readonly Color QuestOrange = new Color32(0xD2, 0x65, 0x2D, 255);
        public static readonly Color GoalOrange = new Color32(0xFC, 0x86, 0x42, 255);
        public static readonly Color UnlockGreen = new Color32(0x3C, 0xD4, 0x3C, 255);

        private sealed class Piece { public Texture2D Tex; public Vector4 Border; public float Ppu = 100f; public string Png; }
        private const int AtlasSide = 256;
        private static Dictionary<string, Piece> pieces;
        private static Font font;
        private static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();

        public static Font Font { get { if (font == null) font = Resources.Load<Font>("ChronoType"); return font; } }

        public static Rect Px(Rect r) { float k = K; return new Rect(r.x * k, r.y * k, r.width * k, r.height * k); }

        private static void Load()
        {
            pieces = new Dictionary<string, Piece>(StringComparer.Ordinal);
            string folder = "UI/Menus";
            string index = folder + "/sprites.json";
            if (!AssetFiles.Exists(index)) { Debug.LogWarning("MenuUi: " + index + " is missing"); return; }
            var entry = new Regex("\"([^\"]+)\":\\s*\\{[^}]*?\"border\":\\s*\\[([^\\]]*)\\][^}]*?\"ppu\":\\s*([0-9.]+)");
            foreach (Match m in entry.Matches(AssetFiles.ReadText(index)))
            {
                var b = m.Groups[2].Value.Split(',');
                var piece = new Piece { Ppu = float.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture) };
                piece.Border = new Vector4(float.Parse(b[0], CultureInfo.InvariantCulture), float.Parse(b[1], CultureInfo.InvariantCulture),
                    float.Parse(b[2], CultureInfo.InvariantCulture), float.Parse(b[3], CultureInfo.InvariantCulture));
                string png = folder + "/" + m.Groups[1].Value + ".png";
                if (!AssetFiles.Exists(png)) continue;
                piece.Png = png;
                pieces[m.Groups[1].Value] = piece;
            }
        }

        private static Piece Get(string name)
        {
            if (pieces == null) Load();
            Piece p;
            if (!pieces.TryGetValue(name, out p)) return null;
            if (p.Tex == null) Decode(p, name);
            return p;
        }

        private static void Decode(Piece p, string name)
        {
            var bytes = AssetFiles.ReadBytes(p.Png);
            int w, h;
            bool big = PngPixels.Size(bytes, out w, out h) && (w > AtlasSide || h > AtlasSide);
            p.Tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            p.Tex.LoadImage(bytes, big);
            p.Tex.name = name;
            if (!big) GuiAtlas.Allow(p.Tex);
        }

        public static void ReleaseBig()
        {
            if (pieces == null) return;
            foreach (var p in pieces.Values)
                if (p.Tex != null && (p.Tex.width > AtlasSide || p.Tex.height > AtlasSide)) { UnityEngine.Object.Destroy(p.Tex); p.Tex = null; }
        }

        public static Texture2D Tex(string name) { var p = Get(name); return p != null ? p.Tex : null; }

        private static Color Tint(Color tint) { var old = GUI.color; GUI.color = old * tint; return old; }

        public static void Fill(Rect r, Color c) { var old = Tint(c); GuiBatch.DrawTexture(HudArt.Snap(Px(r)), Texture2D.whiteTexture); GUI.color = old; }

        public static void Image(Rect r, string name, Color? tint = null, bool preserveAspect = false, bool flipX = false, float angle = 0f)
        {
            var p = Get(name); if (p == null) return;
            var px = Px(r);
            if (preserveAspect)
            {
                float a = p.Tex.width / (float)p.Tex.height;
                if (px.width / px.height > a) { float w = px.height * a; px = new Rect(px.center.x - w / 2f, px.y, w, px.height); }
                else { float h = px.width / a; px = new Rect(px.x, px.center.y - h / 2f, px.width, h); }
            }
            var uv = flipX ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1);
            var m = GUI.matrix;
            if (angle != 0f) GUIUtility.RotateAroundPivot(angle, px.center);
            var old = Tint(tint ?? Color.white);
            GuiBatch.DrawTextureWithTexCoords(px, p.Tex, uv);
            GUI.color = old;
            GUI.matrix = m;
        }

        public static void Sliced(Rect r, string name, Color? tint = null, bool flipX = false)
        {
            var p = Get(name); if (p == null) return;
            float u = 100f / p.Ppu;
            float l = p.Border.x * u, b = p.Border.y * u, rt = p.Border.z * u, t = p.Border.w * u;
            float sx = l + rt > r.width ? r.width / (l + rt) : 1f, sy = b + t > r.height ? r.height / (b + t) : 1f;
            l *= sx; rt *= sx; b *= sy; t *= sy;
            float tw = p.Tex.width, th = p.Tex.height;
            float ul = p.Border.x / tw, ur = p.Border.z / tw, vb = p.Border.y / th, vt = p.Border.w / th;
            float[] xs = sliceXs, ys = sliceYs, us = sliceUs, vs = sliceVs;
            if (flipX) { xs[0] = r.x; xs[1] = r.x + rt; xs[2] = r.xMax - l; xs[3] = r.xMax; }
            else { xs[0] = r.x; xs[1] = r.x + l; xs[2] = r.xMax - rt; xs[3] = r.xMax; }
            ys[0] = r.y; ys[1] = r.y + t; ys[2] = r.yMax - b; ys[3] = r.yMax;
            float k = K;
            for (int i = 0; i < 4; i++) { xs[i] *= k; ys[i] *= k; }
            HudArt.SnapEdges(xs, ys);
            us[0] = 0f; us[1] = ul; us[2] = 1f - ur; us[3] = 1f;
            vs[0] = 1f; vs[1] = 1f - vt; vs[2] = vb; vs[3] = 0f;
            var old = Tint(tint ?? Color.white);
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    var cell = new Rect(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]);
                    if (cell.width <= 0.01f || cell.height <= 0.01f) continue;
                    int ti = flipX ? 2 - i : i;
                    float u0 = flipX ? us[ti + 1] : us[ti], u1 = flipX ? us[ti] : us[ti + 1];
                    var uv = new Rect(u0, vs[j + 1], u1 - u0, vs[j] - vs[j + 1]);
                    GuiBatch.DrawTextureWithTexCoords(cell, p.Tex, uv);
                }
            GUI.color = old;
        }
        private static readonly float[] sliceXs = new float[4], sliceYs = new float[4], sliceUs = new float[4], sliceVs = new float[4];

        public static void Picture(Rect r, Texture t, Color? tint = null)
        {
            if (t == null) return;
            var old = Tint(tint ?? Color.white);
            GuiBatch.DrawTexture(Px(r), t, ScaleMode.ScaleToFit);
            GUI.color = old;
        }

        public static void ItemPicture(Rect r, Texture t, Color? tint = null)
        {
            if (t == null) return;
            var old = Tint(tint ?? Color.white);
            var p = Px(r); ItemOutline.Fit(p, t); GuiBatch.DrawTexture(p, t, ScaleMode.ScaleToFit);
            GUI.color = old;
        }

        public static GUIStyle Style(float size, Color color, TextAnchor anchor, bool wrap = false, bool rich = false)
        {
            int px = Mathf.Max(6, Mathf.RoundToInt(size * K));
            int key = px * 64 + (int)anchor * 4 + (wrap ? 2 : 0) + (rich ? 1 : 0);
            GUIStyle s;
            if (!styles.TryGetValue(key, out s) || s.font == null)
            {
                s = new GUIStyle(GUI.skin.label) { font = Font, fontSize = px, alignment = anchor, wordWrap = wrap, richText = rich, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
                styles[key] = s;
            }
            s.normal.textColor = color;
            return s;
        }

        public static void Text(Rect r, string text, float size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false, bool rich = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            TmpGui.Label(Px(r), text, Style(size, color, anchor, wrap, rich));
        }

        public static float TextHeight(string text, float size, float width, bool rich = false)
        {
            return TmpGui.CalcHeight(Style(size, Color.white, TextAnchor.UpperLeft, true, rich), text, width * K) / K;
        }

        public static float TextWidth(string text, float size) { return TmpGui.CalcSize(Style(size, Color.white, TextAnchor.MiddleLeft), text).x / K; }

        public static bool Over(Rect r) { return r.Contains(Mouse); }

        public static bool Clicked(Rect r)
        {
            var e = Event.current;
            if (GUI.enabled && e.type == EventType.MouseDown && e.button == 0 && r.Contains(Mouse)) { e.Use(); return true; }
            return false;
        }

        public static bool Button(Rect r, string label, string sprite = "button_primary", float size = 18f, bool enabled = true)
        {
            bool was = GUI.enabled; GUI.enabled = was && enabled;
            Sliced(r, sprite, GUI.enabled ? Color.white : new Color(0.78f, 0.78f, 0.78f, 0.5f));
            if (GUI.enabled && Over(r)) Sliced(r, "button_hover");
            Text(new Rect(r.x, r.y - 1f, r.width, r.height), label, size, Color.white, TextAnchor.MiddleCenter);
            bool hit = Clicked(r);
            if (hit) AudioManager.Click();
            GUI.enabled = was;
            return hit;
        }

        private static GUIStyle fieldStyle;

        public static string Field(Rect r, string value, string placeholder, string control, bool password = false, int maxLength = 128, float size = 18f)
        {
            Sliced(r, "attributes_stats_list");
            var area = new Rect(r.x + 10f, r.y + 6.5f - 0.5f, r.width - 20f, r.height - 13f);
            if (fieldStyle == null) fieldStyle = new GUIStyle(GUI.skin.textField);
            fieldStyle.font = Font; fieldStyle.fontSize = Mathf.RoundToInt(size * K); fieldStyle.alignment = TextAnchor.MiddleLeft;
            fieldStyle.normal.background = null; fieldStyle.focused.background = null; fieldStyle.hover.background = null; fieldStyle.active.background = null;
            fieldStyle.normal.textColor = fieldStyle.focused.textColor = fieldStyle.hover.textColor = Color.white;
            fieldStyle.padding = new RectOffset(0, 0, 0, 0); fieldStyle.border = new RectOffset(0, 0, 0, 0);
            if (string.IsNullOrEmpty(value) && GUI.GetNameOfFocusedControl() != control)
                Text(area, placeholder, size, new Color(1f, 1f, 1f, 0.5f));
            GUI.SetNextControlName(control);
            value = TmpGui.TextField(Px(area), value, maxLength, fieldStyle, password ? '*' : default(char));
            return value;
        }

        public static bool Toggle(Rect r, bool on, string label, float size = 18f)
        {
            var box = new Rect(r.x, r.center.y - 10f - 1f, 20f, 20f);
            Sliced(box, "toggle_bg", Over(r) ? new Color32(0xC9, 0xC9, 0xC9, 255) : Color.white);
            if (on) Image(new Rect(box.center.x + 0.9f - 12.9f, box.center.y - 2.9f - 12.9f, 25.8f, 25.8f), "check", new Color32(0xB0, 0xCA, 0x3A, 255));
            Text(new Rect(r.x + 27.5f, r.y, r.width - 27.5f, r.height), label, size, Color.white);
            if (Clicked(r)) on = !on;
            return on;
        }

        public static bool Tab(Rect r, bool on, string label, float size = 18f)
        {
            Sliced(r, on ? "tab_on" : "tab_off");
            Text(r, label, size, on ? Color.white : Grey, TextAnchor.MiddleCenter);
            return !on && Clicked(r);
        }

        public static Rect Popup(Rect r, string title, bool fade = true)
        {
            if (fade) Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 100f / 255f));
            Sliced(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, 42f), "popup_back_top");
            var body = new Rect(r.x, r.y + 41f, r.width, r.height - 41f);
            Sliced(body, "popup_back_bottom");
            Sliced(new Rect(r.xMax - 22f - 16f, body.y + 8f, 32f, body.height - 16f), "popup_deco");
            Sliced(new Rect(r.x + 22f - 16f, body.y + 8f, 32f, body.height - 16f), "popup_deco", null, true);
            Sliced(r, "popup frame");
            Text(new Rect(r.x, r.y + 8f, r.width, 32f), title, title.Length > 22 ? 24f : 32f, Color.white, TextAnchor.MiddleCenter);
            return body;
        }

        public static void Loader(Rect r)
        {
            var t = Tex("Loader"); if (t == null) return;
            var m = GUI.matrix;
            var px = Px(r);
            GUIUtility.RotateAroundPivot(-90f * Mathf.Floor(Time.unscaledTime / 0.125f), px.center);
            GuiBatch.DrawTexture(px, t);
            GUI.matrix = m;
        }
    }
}
// Last modified by raymond at 6:56 AM EST December 7th, 2026
