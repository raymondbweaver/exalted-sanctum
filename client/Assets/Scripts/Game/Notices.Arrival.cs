using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static partial class Notices
    {
        internal static readonly Color ExaltRed = new Color32(0xDB, 0x27, 0x00, 255);
        internal static readonly Color ExaltGold = new Color32(0xFF, 0xC0, 0x00, 255);
        private static readonly Color DeathEdgeRed = new Color32(0xBB, 0x21, 0x00, 255);

        public static Func<int, Sprite> DeathIcon;

        private static readonly float[] PopScale = { 0f, 0f, 0.067f, 1f, 0.083f, 1.1f, 0.167f, 1f };
        private static readonly float[] DeathScale = { 0f, 0f, 0.067f, 1f, 0.083f, 1.1f, 0.267f, 1f, 0.283f, 1.1f, 0.367f, 1f };
        private static readonly float[] WhiteFlash = { 0f, 0f, 0.083f, 1f, 0.167f, 0f };
        private static readonly float[] RedFlash = { 0f, 0f, 0.15f, 1f, 0.283f, 0f };
        private static readonly float[] ForgeFlash = { 0f, 1f, 0.667f, 0f };
        private static readonly float[] FadeIn = { 0f, 0f, 0.05f, 1f };
        private static readonly float[] GrowY = { 0f, 0f, 0.067f, 1f };
        private static readonly float[] GrowX = { 0f, 0f, 0.083f, 1f };
        private const float SweepStart = 0.283f, SweepEnd = 2f, SweepFrom = -250f, SweepTo = 250f, SweepHalf = 150f, RimWidth = 2f;

        private static float Curve(float[] keys, float t)
        {
            if (t <= keys[0]) return keys[1];
            for (int i = 2; i < keys.Length; i += 2)
                if (t < keys[i]) return Mathf.Lerp(keys[i - 1], keys[i + 1], (t - keys[i - 2]) / (keys[i] - keys[i - 2]));
            return keys[keys.Length - 1];
        }

        private struct Arrive { public float Alpha, Scale, Height, LabelWidth, Flash; public Color FlashColour; }

        private static Arrive Arrival(Kind kind, float t)
        {
            var a = new Arrive { Alpha = Curve(FadeIn, t), Scale = 1f, Height = 1f, LabelWidth = 1f, FlashColour = Color.white };
            switch (kind)
            {
                case Kind.Plain: case Kind.Error: a.LabelWidth = Curve(GrowX, t) * Curve(GrowY, t); break;
                case Kind.Death: a.Scale = Curve(DeathScale, t); a.Flash = Curve(RedFlash, t); a.FlashColour = ExaltRed; break;
                case Kind.Blueprint: a.Scale = Curve(PopScale, t); a.Height = Curve(GrowY, t); a.Flash = Curve(ForgeFlash, t); break;
                default: a.Scale = Curve(PopScale, t); a.Flash = Curve(WhiteFlash, t); break;
            }
            return a;
        }

        private struct Slot
        {
            public Vector2 Centre; public float Scale, Top;
            public Rect Map(float x, float y, float w, float h)
            {
                return new Rect(Centre.x + (Left + x - Centre.x) * Scale, Centre.y + (Top + y - Centre.y) * Scale, w * Scale, h * Scale);
            }
        }

        private static void DrawIcon(Notice n, Slot view, float full, bool blueprint, float a)
        {
            if (n.Icon == null) return;
            float size = blueprint ? BlueprintIcon : 24f, centreX = blueprint ? BlueprintIconX : 16f;
            var old = GUI.color; GUI.color = new Color(1f, 1f, 1f, a);
            GuiBatch.DrawTexture(view.Map(centreX - size / 2f, (full - size) / 2f, size, size), n.Icon.texture, ScaleMode.ScaleToFit);
            GUI.color = old;
        }

        private static void DeathSweep(Slot view, float full, float age, float a)
        {
            float f = (age - SweepStart) / (SweepEnd - SweepStart);
            if (f <= 0f || f >= 1f) return;
            float bandX = Width / 2f + Mathf.Lerp(SweepFrom, SweepTo, f);
            float bandY = full / 2f - Mathf.Lerp(-SweepFrom, -SweepTo, f);
            Rim(view, full, 5f, (x, y) =>
            {
                if (Mathf.Abs(x - bandX) > SweepHalf) return 0f;
                float d = 1f - Mathf.Abs(y - bandY) / SweepHalf;
                return d <= 0f ? 0f : d * d;
            }, DeathEdgeRed, a);
        }

        public const float BlueprintHeight = 40f, BlueprintLabelX = 39f, BlueprintIcon = 28f, BlueprintIconX = 22f;
        private static readonly float[] BlueprintLineY = { 11.2f, 23.7f };
        public const string BlueprintTitle = "Blueprint Unlocked";
        private static readonly Dictionary<string, List<string>> blueprintLines = new Dictionary<string, List<string>>();

        public static void Blueprint(string itemName, Sprite icon) { Add(itemName, Kind.Blueprint, ShowSeconds, icon); }

        private static List<string> BlueprintLines(string name)
        {
            List<string> l;
            if (!blueprintLines.TryGetValue(name, out l)) blueprintLines[name] = l = new List<string> { BlueprintTitle, name };
            return l;
        }

        private static void BlueprintGrid(Slot view, float full, float a)
        {
            var sp = ExaltedSanctum.UI.UiAtlas.Get("blueprint");
            if (sp == null) return;
            var t = sp.texture; var tr = sp.textureRect;
            float tile = tr.width * 100f / sp.pixelsPerUnit;
            var old = GUI.color; GUI.color = new Color(1f, 1f, 1f, 0.102f * a);
            for (float y = 1f; y < full - 1f; y += tile)
                for (float x = 1f; x < Width - 1f; x += tile)
                {
                    float w = Mathf.Min(tile, Width - 1f - x), h = Mathf.Min(tile, full - 1f - y);
                    GuiBatch.DrawTextureWithTexCoords(view.Map(x, y, w, h), t,
                        new Rect(tr.x / t.width, (tr.yMax - tr.height * h / tile) / t.height, tr.width * w / tile / t.width, tr.height * h / tile / t.height));
                }
            GUI.color = old;
        }

        private static void BlueprintRim(Slot view, float full, float a)
        {
            float turn = Time.time / 9f * 360f;
            float cx = Width / 2f, cy = full / 2f;
            Rim(view, full, 8f, (x, y) =>
            {
                float angle = Mathf.Repeat(Mathf.Atan2(cy - y, x - cx) * Mathf.Rad2Deg - turn, 360f);
                return 1f - 0.55f * angle / 360f;
            }, Color.white, 0.8f * a, true);
        }

        private static void Rim(Slot view, float full, float step, Func<float, float, float> light, Color colour, float a, bool shade = false)
        {
            for (int side = 0; side < 4; side++)
            {
                bool across = side < 2;
                float length = across ? Width : full - 2f * RimWidth;
                for (float s = 0f; s < length; s += step)
                {
                    float piece = Mathf.Min(step, length - s);
                    float x, y, w, h;
                    if (across) { x = s; y = side == 0 ? 0f : full - RimWidth; w = piece; h = RimWidth; }
                    else { x = side == 2 ? 0f : Width - RimWidth; y = RimWidth + s; w = RimWidth; h = piece; }
                    float v = light(x + w / 2f, y + h / 2f);
                    if (v <= 0.01f) continue;
                    Fill(view.Map(x, y, w, h), shade ? new Color(colour.r * v, colour.g * v, colour.b * v, a) : new Color(colour.r, colour.g, colour.b, v * a));
                }
            }
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
