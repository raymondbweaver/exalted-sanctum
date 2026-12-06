using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class UiText
    {

        public const string ChronoFont = "ChronoType", UbuntuFont = "UbuntuMedium";
        private static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        public static Font GetFont(string name)
        {
            Font f;
            if (!fonts.TryGetValue(name, out f) || f == null) fonts[name] = f = Resources.Load<Font>(name);
            return f;
        }

        private static float Gradient(string font) { return font == UbuntuFont ? 10f : 16f; }

        private static float Em(float alpha, float point, float gradient) { return alpha * 2f * gradient / point; }

        public sealed class Material
        {
            public string Name; public string Font; public float Point;
            public float FaceEm, OutlineEm, WeightEm, ShadowDilateEm, ShadowSoftness; public Vector2 ShadowOffsetEm;
            public Color OutlineColor, ShadowColor;
            public float FaceDilate, OutlineWidth, UnderlayDilate, UnderlaySoftness, RatioA, RatioB, RatioC; public Vector2 UnderlayOffset;
            public Color UnderlayColor; public bool UnderlayOn;

            public Material(string name, string font, float point, float faceDilate, float outlineWidth, Color outline,
                            float underlayDilate, float offX, float offY, float underlaySoftness, Color underlay,
                            float a, float b, float c, bool underlayOn)
            {
                Name = name; Font = font; Point = point;
                float g = Gradient(font);
                FaceEm = Em(Mathf.Max(0f, faceDilate - outlineWidth) * a * 0.5f, point, g);
                OutlineEm = Em((faceDilate + outlineWidth) * a * 0.5f, point, g) - FaceEm;
                WeightEm = Em(faceDilate * a * 0.5f, point, g);
                OutlineColor = outline;
                ShadowColor = underlayOn ? underlay : new Color(0, 0, 0, 0);
                ShadowDilateEm = Em(underlayDilate * c * 0.5f, point, g);
                ShadowOffsetEm = new Vector2(offX * c * g / point, offY * c * g / point);
                ShadowSoftness = underlaySoftness;
                FaceDilate = faceDilate; OutlineWidth = outlineWidth; UnderlayDilate = underlayDilate; UnderlaySoftness = underlaySoftness;
                RatioA = a; RatioB = b; RatioC = c; UnderlayOffset = new Vector2(offX, offY); UnderlayColor = underlay; UnderlayOn = underlayOn;
            }
        }

        private static readonly Color Black = Color.black;
        private static Color Blk(float a) { return new Color(0, 0, 0, a); }

        public static readonly Material Plain = new Material("ChronoType SDF Material", ChronoFont, 162f, 0, 0, Black, 0, 0, 0, 0, Blk(.5f), .938f, .762f, .762f, false);
        public static readonly Material DamageOutline = new Material("ChronoType Damage Text Outline", ChronoFont, 162f, .2f, .2f, Black, .3f, .3f, -.5f, 0, Blk(1f), .938f, .574f, .574f, false);
        public static readonly Material GuiNumbers = new Material("ChronoType GUI Numbers", ChronoFont, 162f, .19f, .17f, Black, .69f, 0, 0, .32f, Blk(.4f), .938f, .588f, .582f, true);
        public static readonly Material GuiShadows = new Material("ChronoType GUI Shadows", ChronoFont, 162f, 0, 0, Black, .28f, 0, 0, 1f, Blk(.6f), .938f, .762f, .597f, true);
        public static readonly Material GuiEmbed = new Material("ChronoType GUI Embed", ChronoFont, 162f, 0, 0, Black, -.01f, 0, -.5f, 0, new Color(1, 1, 1, .47f), .938f, .762f, .762f, true);
        public static readonly Material PlayernameOutline = new Material("ChronoType Playername Outline", ChronoFont, 162f, .5f, .35f, Blk(.8f), .3f, .3f, -.5f, 1f, Blk(1f), .904f, .293f, .163f, false);
        public static readonly Material UbuntuUnderlay = new Material("Ubuntu-Medium Underlay Material", UbuntuFont, 139f, .33f, .33f, Black, 1f, 1f, -1f, 0, Blk(.5f), .9f, .434f, .217f, true);
        public static readonly Material UbuntuPlain = new Material("Ubuntu-Medium Atlas Material", UbuntuFont, 139f, 0, 0, Black, 0, 0, 0, 0, Blk(.5f), .9f, .731f, .731f, false);

        public sealed class Style
        {
            public readonly string Name;
            public readonly Material Mat;
            public readonly float Size;
            public readonly float SizeTile;
            public readonly Color Color;
            public readonly TextAnchor Anchor;
            public readonly float Spacing;
            public readonly float FitMin;

            public Style(string name, Material mat, float size, float sizeTile, Color color, TextAnchor anchor, float spacing = 0f, float fitMin = 0f)
            { Name = name; Mat = mat; Size = size; SizeTile = sizeTile; Color = color; Anchor = anchor; Spacing = spacing; FitMin = fitMin; }

            public float SpacingEm { get { return Spacing * 0.01f; } }
            internal readonly Dictionary<int, GUIStyle> Styles = new Dictionary<int, GUIStyle>();
        }

        private static Color Hex(int rgb) { return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); }
        private static readonly Color White = Color.white;
        private static readonly Color Grey7B = new Color(0.482f, 0.486f, 0.49f, 1f);

        public static readonly Style HudNumber = new Style("HudNumber", GuiNumbers, 18, 0, White, TextAnchor.MiddleCenter, 0, 14);
        public static readonly Style CurrencyNumber = new Style("CurrencyNumber", GuiNumbers, 26, 0, White, TextAnchor.MiddleRight);
        public static readonly Style SlotTier = new Style("SlotTier", GuiNumbers, 20, 0, White, TextAnchor.MiddleRight);
        public static readonly Style SlotQuantity = new Style("SlotQuantity", GuiNumbers, 16, 0, White, TextAnchor.MiddleLeft);
        public static readonly Style SlotIndex = new Style("SlotIndex", Plain, 36, 0, new Color(0.274f, 0.274f, 0.274f), TextAnchor.MiddleCenter);
        public static readonly Style RealmTimer = new Style("RealmTimer", GuiNumbers, 24, 0, new Color(1f, 0.753f, 0f), TextAnchor.MiddleCenter);
        public static readonly Style CooldownNumber = new Style("CooldownNumber", DamageOutline, 32, 0, White, TextAnchor.MiddleLeft);

        public static readonly Style TooltipTitle = new Style("TooltipTitle", Plain, 22, 0, White, TextAnchor.MiddleLeft, 0, 12);
        public static readonly Style TooltipTier = new Style("TooltipTier", Plain, 24, 0, White, TextAnchor.MiddleCenter, 0, 18);
        public static readonly Style TooltipClass = new Style("TooltipClass", Plain, 18, 0, new Color(0.573f, 0.573f, 0.573f), TextAnchor.MiddleLeft, 0, 14);
        public static readonly Style TooltipBody = new Style("TooltipBody", Plain, 16, 0, Grey7B, TextAnchor.UpperLeft);
        public static readonly Style TooltipLine = new Style("TooltipLine", Plain, 16, 0, White, TextAnchor.MiddleLeft);
        public static readonly Style TooltipLabel = new Style("TooltipLabel", Plain, 18, 0, new Color(0.849f, 0.849f, 0.849f), TextAnchor.UpperLeft);
        public static readonly Style TooltipDamageLabel = new Style("TooltipDamageLabel", Plain, 19, 0, Grey7B, TextAnchor.UpperLeft);
        public static readonly Style TooltipDamageBig = new Style("TooltipDamageBig", Plain, 40, 0, White, TextAnchor.MiddleLeft);

        public static readonly Style Chat = new Style("Chat", UbuntuUnderlay, 12, 0, White, TextAnchor.MiddleLeft);
        public static readonly Style SpeechBalloon = new Style("SpeechBalloon", UbuntuPlain, 0, 0.285f, new Color(0.329f, 0.329f, 0.329f), TextAnchor.MiddleCenter);

        public static readonly Style Button = new Style("Button", Plain, 18, 0, White, TextAnchor.MiddleCenter, 0, 18);
        public static readonly Style Label = new Style("Label", GuiShadows, 16, 0, White, TextAnchor.MiddleLeft);
        public static readonly Style PanelTitle = new Style("PanelTitle", Plain, 28, 0, White, TextAnchor.MiddleCenter);

        public static readonly Style DamageNumber = new Style("DamageNumber", DamageOutline, 0, 0.48f, new Color(0.858f, 0.152f, 0f), TextAnchor.MiddleCenter);
        public static readonly Style NameTag = new Style("NameTag", PlayernameOutline, 0, 0.42f, White, TextAnchor.UpperLeft, 2f);

        public static readonly Style[] All =
        {
            HudNumber, CurrencyNumber, SlotTier, SlotQuantity, SlotIndex, RealmTimer, CooldownNumber,
            TooltipTitle, TooltipTier, TooltipClass, TooltipBody, TooltipLine, TooltipLabel, TooltipDamageLabel, TooltipDamageBig,
            Chat, SpeechBalloon, Button, Label, PanelTitle, DamageNumber, NameTag,
        };

        public static float Scale { get { return UnityEngine.Screen.height / 600f; } }

        private static GUIStyle GetStyle(Style s, int px, TextAnchor anchor)
        {
            int key = px * 16 + (int)anchor;
            var cache = s.Styles;
            GUIStyle g;
            if (!cache.TryGetValue(key, out g) || g == null)
            {
                g = new GUIStyle(GUI.skin.label)
                {
                    font = GetFont(s.Mat.Font), fontSize = px, alignment = anchor, wordWrap = false, clipping = TextClipping.Overflow,
                    padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0), richText = false, fontStyle = FontStyle.Normal,
                };
                g.normal.textColor = Color.white;
                cache[key] = g;
            }
            return g;
        }

        public static float Px(Style s, float tilePixels = 0f) { return s.Size > 0f ? s.Size * Scale : Mathf.Max(9f, s.SizeTile * tilePixels); }

        public static Vector2 Measure(string text, Style s, float px = 0f)
        {
            if (px <= 0f) px = Px(s);
            var g = GetStyle(s, Mathf.Max(1, Mathf.RoundToInt(px)), TextAnchor.UpperLeft);
            if (TmpGui.Enabled) { FrameLog.TextBegin(); var measured = TmpGui.CalcSize(g, text, s.Spacing); FrameLog.TextEnd(); return measured; }
            var size = g.CalcSize(new GUIContent(text));
            if (s.Spacing != 0f && text.Length > 1) size.x += s.SpacingEm * px * (text.Length - 1);
            return size;
        }

        public static void Draw(Rect r, string text, Style s, Color? tint = null, float px = 0f, TextAnchor? anchor = null)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (px <= 0f) px = Px(s);
            int size = Mathf.Max(1, Mathf.RoundToInt(px));
            var g = GetStyle(s, size, anchor ?? s.Anchor);
            Color face = tint ?? s.Color;
            float a = face.a;
            var old = GUI.color;
            if (TmpGui.Enabled)
            {
                FrameLog.TextBegin();
                GUI.color = face; TmpGui.Label(r, text, g, s.Mat, s.Spacing);
                GUI.color = old;
                FrameLog.TextEnd();
                return;
            }
            var m = s.Mat;
            float faceR = m.FaceEm * px, outR = faceR + m.OutlineEm * px;

            if (m.ShadowColor.a > 0f)
            {
                var c = m.ShadowColor; c.a *= a * (m.ShadowSoftness > 0.2f ? 0.7f : 1f);
                Ring(Offset(r, m.ShadowOffsetEm.x * px, -m.ShadowOffsetEm.y * px), text, s, g, c, (m.WeightEm + m.ShadowDilateEm) * px, px);
            }
            if (m.OutlineEm * px > 0.1f)
            {
                var c = m.OutlineColor; c.a *= a;
                Ring(r, text, s, g, c, outR, px);
            }
            if (faceR >= 0.5f) Ring(r, text, s, g, face, faceR, px);
            GUI.color = face; Put(r, text, s, g, px);
            GUI.color = old;
        }

        public static Rect Box(float x, float y, string text, Style s, float px = 0f)
        {
            var size = Measure(text, s, px);
            return new Rect(x, y, size.x + 4f, size.y);
        }

        public static void Flat(Rect r, string text, GUIStyle style, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            FrameLog.TextBegin();
            TmpGui.Label(r, text, style);
            FrameLog.TextEnd();
            GUI.color = old;
        }

        public static void Outlined(Rect r, string text, GUIStyle style, Color color, Color outline, float radius)
        {
            var old = GUI.color;
            GUI.color = outline;
            RingCopies(r, radius, delegate (Rect rr) { TmpGui.Label(rr, text, style); });
            GUI.color = color;
            TmpGui.Label(r, text, style);
            GUI.color = old;
        }

        private static Rect Offset(Rect r, float dx, float dy) { return new Rect(r.x + dx, r.y + dy, r.width, r.height); }

        private static void Ring(Rect r, string text, Style s, GUIStyle g, Color c, float radius, float px)
        {
            GUI.color = c;
            if (radius < 0.5f) { Put(r, text, s, g, px); return; }
            RingCopies(r, radius, delegate (Rect rr) { Put(rr, text, s, g, px); });
        }

        private static void RingCopies(Rect r, float radius, System.Action<Rect> put)
        {
            if (radius < 0.5f) { put(r); return; }
            int n = Mathf.Clamp(Mathf.CeilToInt(radius * 7f), 8, 28);
            for (int i = 0; i < n; i++)
            {
                float t = i * Mathf.PI * 2f / n;
                put(Offset(r, Mathf.Cos(t) * radius, Mathf.Sin(t) * radius));
            }
            if (radius > 1.6f)
            {
                int m = n / 2;
                for (int i = 0; i < m; i++)
                {
                    float t = (i + 0.5f) * Mathf.PI * 2f / m;
                    put(Offset(r, Mathf.Cos(t) * radius * 0.5f, Mathf.Sin(t) * radius * 0.5f));
                }
            }
        }

        private static void Put(Rect r, string text, Style s, GUIStyle g, float px)
        {
            GuiBatch.Flush();
            if (s.Spacing == 0f || text.Length < 2) { GUI.Label(r, text, g); return; }
            float gap = s.SpacingEm * px, total = gap * (text.Length - 1);
            var widths = new float[text.Length];
            for (int i = 0; i < text.Length; i++) { widths[i] = g.CalcSize(new GUIContent(text[i].ToString())).x; total += widths[i]; }
            float x = r.x;
            if (g.alignment == TextAnchor.UpperCenter || g.alignment == TextAnchor.MiddleCenter || g.alignment == TextAnchor.LowerCenter) x = r.x + (r.width - total) / 2f;
            else if (g.alignment == TextAnchor.UpperRight || g.alignment == TextAnchor.MiddleRight || g.alignment == TextAnchor.LowerRight) x = r.xMax - total;
            var left = new GUIStyle(g);
            left.alignment = g.alignment == TextAnchor.UpperCenter || g.alignment == TextAnchor.UpperRight ? TextAnchor.UpperLeft
                : g.alignment == TextAnchor.LowerCenter || g.alignment == TextAnchor.LowerRight ? TextAnchor.LowerLeft
                : g.alignment == TextAnchor.MiddleCenter || g.alignment == TextAnchor.MiddleRight ? TextAnchor.MiddleLeft : g.alignment;
            for (int i = 0; i < text.Length; i++)
            {
                GUI.Label(new Rect(x, r.y, widths[i] + 2f, r.height), text[i].ToString(), left);
                x += widths[i] + gap;
            }
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
