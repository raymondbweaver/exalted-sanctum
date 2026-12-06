using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class HudArt
    {
        private sealed class Art { public Texture2D Texture; public float Left, Bottom, Right, Top, U0, U1, V0, V1; }
        private static Dictionary<string, Art> arts;

        private static void Load()
        {
            arts = new Dictionary<string, Art>();
            string folder = "UI";
            try
            {
                foreach (var line in AssetFiles.ReadLines(folder + "/sprites.txt"))
                {
                    if (line.Length == 0 || line[0] == '#') continue;
                    var parts = line.Split('\t');
                    var b = parts[2].Split(' ');
                    float k = 100f / float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
                    Func<int, float> px = i => float.Parse(b[i], System.Globalization.CultureInfo.InvariantCulture);
                    var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                    t.LoadImage(AssetFiles.ReadBytes(folder + "/" + parts[0] + ".png"));
                    t.name = parts[0];
                    GuiAtlas.Allow(t);
                    arts[parts[0]] = new Art { Texture = t, Left = px(0) * k, Bottom = px(1) * k, Right = px(2) * k, Top = px(3) * k,
                        U0 = px(0) / t.width, V0 = px(1) / t.height, U1 = px(2) / t.width, V1 = px(3) / t.height };
                }
            }
            catch (Exception e) { Debug.LogWarning("HUD sprites: " + e.Message); }
        }

        public static Texture2D Texture(string name)
        {
            if (arts == null) Load();
            Art a;
            return arts.TryGetValue(name, out a) ? a.Texture : null;
        }

        public static void Draw(Rect r, string name, Color tint)
        {
            var t = Texture(name);
            if (t == null) return;
            var old = GUI.color; GUI.color = old * tint;
            GuiBatch.DrawTexture(r, t, ScaleMode.StretchToFill);
            GUI.color = old;
        }

        public static void Draw(Rect r, string name) { Draw(r, name, Color.white); }

        public static void Sliced(Rect r, string name, Color tint)
        {
            if (arts == null) Load();
            Art a;
            if (!arts.TryGetValue(name, out a)) return;
            var t = a.Texture;
            float sx = Mathf.Min(1f, r.width / Mathf.Max(0.001f, a.Left + a.Right)), sy = Mathf.Min(1f, r.height / Mathf.Max(0.001f, a.Top + a.Bottom));
            float l = a.Left * sx, rr = a.Right * sx, top = a.Top * sy, bot = a.Bottom * sy;
            var old = GUI.color; GUI.color = old * tint;
            float[] xs = sliceXs, ys = sliceYs, us = sliceUs, vs = sliceVs;
            xs[0] = r.x; xs[1] = r.x + l; xs[2] = r.xMax - rr; xs[3] = r.xMax;
            ys[0] = r.y; ys[1] = r.y + top; ys[2] = r.yMax - bot; ys[3] = r.yMax;
            SnapEdges(xs, ys);
            us[0] = 0f; us[1] = a.U0; us[2] = 1f - a.U1; us[3] = 1f;
            vs[0] = 1f; vs[1] = 1f - a.V1; vs[2] = a.V0; vs[3] = 0f;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    var dest = new Rect(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]);
                    if (dest.width <= 0f || dest.height <= 0f) continue;
                    GuiBatch.DrawTextureWithTexCoords(dest, t, new Rect(us[i], vs[j + 1], us[i + 1] - us[i], vs[j] - vs[j + 1]));
                }
            GUI.color = old;
        }

        public static void Sliced(Rect r, string name) { Sliced(r, name, Color.white); }
        private static readonly float[] sliceXs = new float[4], sliceYs = new float[4], sliceUs = new float[4], sliceVs = new float[4], snapXs = new float[2], snapYs = new float[2];

        internal static void SnapEdges(float[] xs, float[] ys)
        {
            Vector2 o = GUIUtility.GUIToScreenPoint(Vector2.zero), s = GUIUtility.GUIToScreenPoint(Vector2.one) - o;
            if (s.x <= 0.0001f || s.y <= 0.0001f) return;
            for (int i = 0; i < xs.Length; i++) xs[i] = (Mathf.Round(o.x + xs[i] * s.x) - o.x) / s.x;
            for (int i = 0; i < ys.Length; i++) ys[i] = (Mathf.Round(o.y + ys[i] * s.y) - o.y) / s.y;
        }

        internal static Rect Snap(Rect r)
        {
            float[] xs = snapXs, ys = snapYs;
            xs[0] = r.x; xs[1] = r.xMax; ys[0] = r.y; ys[1] = r.yMax;
            SnapEdges(xs, ys);
            return Rect.MinMaxRect(xs[0], ys[0], xs[1], ys[1]);
        }

        public static void FilledHorizontal(Rect r, string name, float fraction, Color tint)
        {
            var t = Texture(name);
            fraction = Mathf.Clamp01(fraction);
            if (t == null || fraction <= 0f) return;
            var old = GUI.color; GUI.color = old * tint;
            GuiBatch.DrawTextureWithTexCoords(new Rect(r.x, r.y, r.width * fraction, r.height), t, new Rect(0f, 0f, fraction, 1f));
            GUI.color = old;
        }

        public enum Look
        {
            Plain,
            Numbers,
            Shadows,
            Outline
        }

        private static Font font;
        private static GUIStyle style;

        private static GUIStyle Style(int pixels, TextAnchor anchor, FontStyle fontStyle)
        {
            if (font == null) font = Resources.Load<Font>("ChronoType");
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { font = font, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0), richText = true };
                style.normal.textColor = Color.white;
            }
            style.fontSize = Mathf.Max(1, pixels);
            style.alignment = anchor;
            style.fontStyle = fontStyle;
            return style;
        }

        public static float Height(string text, float size, float width)
        {
            float k = Mathf.Max(0.01f, GUI.matrix.m00);
            float line = TmpGui.LineHeight(Style(Mathf.RoundToInt(size * k), TextAnchor.UpperCenter, FontStyle.Normal)) / k;
            int lines = 0;
            foreach (var paragraph in text.Split('\n'))
            {
                string current = "";
                foreach (var word in paragraph.Split(' '))
                {
                    string tried = current.Length == 0 ? word : current + " " + word;
                    if (current.Length > 0 && Width(tried, size) > width) { lines++; current = word; }
                    else current = tried;
                }
                lines++;
            }
            return Mathf.Max(1, lines) * line;
        }

        public static float Width(string text, float size)
        {
            float k = Mathf.Max(0.01f, GUI.matrix.m00);
            FrameLog.TextBegin();
            float w = TmpGui.CalcSize(Style(Mathf.RoundToInt(size * k), TextAnchor.MiddleLeft, FontStyle.Normal), text).x / k;
            FrameLog.TextEnd();
            return w;
        }

        public static void Text(Rect r, string text, float size, Color color, TextAnchor anchor, Look look, float minSize = 0f, FontStyle fontStyle = FontStyle.Normal, bool wrap = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            var m = GUI.matrix;
            float k = Mathf.Max(0.01f, m.m00);
            if (minSize > 0f && minSize < size)
                while (size > minSize && Width(text, size) > r.width) size -= 1f;
            var p = m.MultiplyPoint3x4(new Vector3(r.x, r.y, 0f));
            var pr = new Rect(Mathf.Round(p.x), Mathf.Round(p.y), r.width * k, r.height * k);
            int pixels = Mathf.RoundToInt(size * k);
            var s = Style(pixels, anchor, fontStyle);
            s.wordWrap = wrap;
            GUI.matrix = Matrix4x4.identity;
            var old = GUI.color;
            if (TmpGui.Enabled)
            {
                GUI.color = color;
                FrameLog.TextBegin();
                TmpGui.Label(pr, text, s, look == Look.Numbers ? UiText.GuiNumbers : look == Look.Shadows ? UiText.GuiShadows : look == Look.Outline ? UiText.DamageOutline : null);
                FrameLog.TextEnd();
                GUI.color = old; GUI.matrix = m;
                return;
            }
            string bare = look == Look.Plain ? null : StripColours(text);
            switch (look)
            {
                case Look.Numbers:
                    Ring(pr, bare, s, Mathf.Max(1.5f, 0.045f * pixels), new Color(0f, 0f, 0f, 0.16f * color.a), 12);
                    Ring(pr, bare, s, Mathf.Max(1f, OutlineEdge(UiText.GuiNumbers) * pixels), new Color(0f, 0f, 0f, color.a), 8);
                    break;
                case Look.Shadows:
                    Ring(pr, bare, s, Mathf.Max(1f, 0.03f * pixels), new Color(0f, 0f, 0f, 0.22f * color.a), 12);
                    break;
                case Look.Outline:
                    Ring(pr, bare, s, Mathf.Max(1.5f, OutlineEdge(UiText.DamageOutline) * pixels), new Color(0f, 0f, 0f, color.a), 12);
                    break;
            }
            GUI.color = color;
            GuiBatch.Flush();
            GUI.Label(pr, text, s);
            GUI.color = old;
            GUI.matrix = m;
        }

        private static float OutlineEdge(UiText.Material m) { return m.FaceEm + m.OutlineEm; }

        private static void Ring(Rect r, string text, GUIStyle s, float radius, Color c, int steps)
        {
            GUI.color = c;
            for (int i = 0; i < steps; i++)
            {
                float a = i * Mathf.PI * 2f / steps;
                GuiBatch.Flush();
                GUI.Label(new Rect(r.x + Mathf.Cos(a) * radius, r.y + Mathf.Sin(a) * radius, r.width, r.height), text, s);
            }
        }

        private static string StripColours(string text)
        {
            if (text.IndexOf('<') < 0) return text;
            return System.Text.RegularExpressions.Regex.Replace(text, "</?color[^>]*>", "");
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
