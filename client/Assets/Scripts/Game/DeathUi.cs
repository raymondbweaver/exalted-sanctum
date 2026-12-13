using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class DeathUi
    {
        public const float CanvasH = 600f;
        public static readonly Color Fame = new Color32(0xFC, 0x86, 0x42, 255);
        public static readonly Color Red = new Color32(0xCC, 0x00, 0x00, 255);
        private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Vector4> borders = new Dictionary<string, Vector4>
        {
            { "death_fame_back", new Vector4(4, 5, 4, 5) }, { "button_primary", new Vector4(4, 4, 4, 8) }, { "button_secondary", new Vector4(4, 4, 4, 8) },
            { "button_red", new Vector4(4, 4, 4, 8) }, { "button_hover", new Vector4(4, 4, 4, 8) }, { "tab_on", new Vector4(4, 4, 4, 9) }, { "tab_off", new Vector4(4, 4, 4, 9) },
            { "attributes_stats_list_dynamic", new Vector4(4, 4, 4, 4) }, { "death_deco", new Vector4(48, 0, 48, 0) },
            { "fullscreen_deco_rotate", new Vector4(48, 0, 49, 0) },
            { "slot_mask", new Vector4(4, 4, 4, 4) }, { "slot_inUse", new Vector4(17, 17, 17, 17) },
            { "speech_normal", new Vector4(16, 12, 16, 32) }, { "speech_party", new Vector4(13, 12, 33, 33) }, { "speech_guild", new Vector4(13, 12, 33, 33) },
            { "speech_tell", new Vector4(13, 12, 33, 33) }, { "speech_enemy", new Vector4(13, 12, 33, 33) },
            { "speech_merchant_green", new Vector4(13, 12, 33, 33) }, { "speech_merchant_red", new Vector4(13, 12, 33, 33) },
        };
        private static Font font;

        public static Texture2D Tex(string name)
        {
            Texture2D t;
            if (textures.TryGetValue(name, out t) && t != null) return t;
            try
            {
                t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                t.LoadImage(AssetFiles.ReadBytes("UI/" + name + ".png"));
                t.name = name;
                GuiAtlas.Allow(t);
            }
            catch (Exception) { t = null; }
            textures[name] = t;
            return t;
        }

        public static void Sliced(Rect r, string name, Color color) { Sliced(r, name, color, 100f / 150f); }

        public static void Sliced(Rect r, string name, Color color, float k)
        {
            var t = Tex(name);
            if (t == null) { Fill(r, color); return; }
            Vector4 b; if (!borders.TryGetValue(name, out b)) b = Vector4.zero;
            float tw = t.width, th = t.height;
            float bl = b.x, bt = b.y, br = b.z, bb = b.w;
            float dl = Mathf.Min(bl * k, r.width / 2f), dr = Mathf.Min(br * k, r.width / 2f), dt = Mathf.Min(bt * k, r.height / 2f), db = Mathf.Min(bb * k, r.height / 2f);
            var old = GUI.color; GUI.color = color;
            float[] xs = sliceXs, ys = sliceYs, us = sliceUs, vs = sliceVs;
            xs[0] = r.x; xs[1] = r.x + dl; xs[2] = r.xMax - dr; xs[3] = r.xMax; ys[0] = r.y; ys[1] = r.y + dt; ys[2] = r.yMax - db; ys[3] = r.yMax;
            HudArt.SnapEdges(xs, ys);
            us[0] = 0f; us[1] = bl / tw; us[2] = 1f - br / tw; us[3] = 1f; vs[0] = 1f; vs[1] = 1f - bt / th; vs[2] = bb / th; vs[3] = 0f;
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                {
                    var dst = new Rect(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]);
                    if (dst.width <= 0f || dst.height <= 0f) continue;
                    GuiBatch.DrawTextureWithTexCoords(dst, t, new Rect(us[i], vs[j + 1], us[i + 1] - us[i], vs[j] - vs[j + 1]));
                }
            GUI.color = old;
        }

        private static readonly float[] sliceXs = new float[4], sliceYs = new float[4], sliceUs = new float[4], sliceVs = new float[4];

        public static void Draw(Rect r, string name, Color color)
        {
            var t = Tex(name); if (t == null) return;
            var old = GUI.color; GUI.color = color; GuiBatch.DrawTexture(r, t, ScaleMode.StretchToFill); GUI.color = old;
        }

        public static void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GuiBatch.DrawTexture(HudArt.Snap(r), Texture2D.whiteTexture); GUI.color = old; }

        public static GUIStyle S(int size, TextAnchor a = TextAnchor.MiddleCenter, bool wrap = false)
        {
            if (font == null) font = UiText.GetFont(UiText.ChronoFont);
            var g = new GUIStyle(GUI.skin.label) { font = font, fontSize = size, alignment = a, wordWrap = wrap, clipping = TextClipping.Overflow };
            g.normal.textColor = Color.white;
            return g;
        }

        public static void Label(Rect r, string text, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter) { UiText.Flat(r, text, S(size, a), c); }

        public static bool Button(Rect r, string label, string sprite, Vector2 mouse, float fade = 1f)
        {
            bool over = r.Contains(mouse);
            Sliced(r, over ? "button_hover" : sprite, new Color(1f, 1f, 1f, fade));
            Label(r, label, 18, over ? new Color(0.12f, 0.12f, 0.12f, fade) : new Color(1f, 1f, 1f, fade));
            if (over && Event.current.type == EventType.MouseDown && Event.current.button == 0) { Event.current.Use(); AudioManager.Click(); return true; }
            return false;
        }

        public sealed class View
        {
            public string Title = "You died!", Killed, Info;
            public int Total; public FameDetails Details; public bool Loading;
            public bool Expanded; public Vector2 Scroll;
        }

        public static string KilledLine(DateTime when, string killer) { return "killed on " + when.ToString("MMMM d, yyyy", System.Globalization.CultureInfo.InvariantCulture) + " by " + killer; }

        public static float DrawBody(View v, float cw, bool popup, float[] fade, float shownFame, Vector2 mouse, Action<Rect, float> icon)
        {
            float cx = cw / 2f;
            float yIcon = 300f - 81.5f, yInfo = popup ? 300f : 300f - 16f, yRow = popup ? 350f : 342f, yLine = popup ? 386f : 378f;
            Fill(new Rect(cx - 96, yIcon - 96, 192, 192), new Color(0.04f, 0.04f, 0.06f, 0.5f * fade[0]));
            Label(new Rect(0, 80, cw, 40), v.Title, 60, new Color(Red.r, Red.g, Red.b, fade[0]));
            Label(new Rect(0, 124, cw, 24), v.Killed, 30, new Color(1f, 1f, 1f, fade[1]));
            icon(new Rect(cx - 48, yIcon - 48, 96, 96), fade[0]);
            Label(new Rect(0, yInfo - 9, cw, 18), v.Info, 26, new Color(1f, 1f, 1f, fade[0]));

            var row = new Rect(cx - 200, yRow - 20, 400, 40);
            bool over = row.Contains(mouse);
            Sliced(row, "death_fame_back", new Color(1f, 1f, 1f, fade[2] * (over ? 1f : 0.9f)));
            Label(new Rect(row.x + 16, row.y + 2, 232, 40), "Total Fame Earned", 28, new Color(1f, 1f, 1f, fade[2]), TextAnchor.MiddleLeft);
            Label(new Rect(row.xMax - 56 - 160, row.y + 2, 160, 40), Mathf.RoundToInt(shownFame).ToString(), 28, new Color(Fame.r, Fame.g, Fame.b, fade[2]), TextAnchor.MiddleRight);
            Draw(new Rect(row.xMax - 52, row.y + 7, 24, 24), "fame_icon", new Color(1f, 1f, 1f, fade[2]));
            var arrow = new Rect(row.xMax - 18 - 7, row.y + 16, 14, 8);
            var tex = Tex("death_fame_arrow");
            if (tex != null)
            {
                var old = GUI.color; GUI.color = new Color(1f, 1f, 1f, fade[2]);
                GuiBatch.DrawTextureWithTexCoords(arrow, tex, v.Expanded ? new Rect(0, 1, 1, -1) : new Rect(0, 0, 1, 1)); GUI.color = old;
            }
            if (fade[2] > 0.99f && over && Event.current.type == EventType.MouseDown && Event.current.button == 0) { v.Expanded = !v.Expanded; Event.current.Use(); }

            float shift = 0f;
            if (v.Expanded) shift = DrawStats(v, new Rect(cx - 200, row.yMax + 4, 400, 0), mouse, fade[2], popup ? 100f : 96f);
            var line = new Rect(cx - 215, yLine - 5 + shift, 430, 10);
            Draw(line, "death_line", new Color(1f, 1f, 1f, fade[3]));
            return yLine + shift;
        }

        private static float DrawStats(View v, Rect at, Vector2 mouse, float fade, float maxH)
        {
            var d = v.Details;
            var rows = new List<string[]>();
            if (d == null) rows.Add(new[] { v.Loading ? "Loading..." : "No details", "" });
            else
            {
                rows.Add(new[] { "Base Fame Earned", d.BaseFame.ToString() });
                foreach (var b in d.Bonuses) rows.Add(new[] { b.Id, "+" + b.Amount });
                if (d.SnapshotMissing) rows.Add(new[] { "Stats of this older character were not kept", "" });
            }
            const float rowH = 24f;
            float full = rows.Count * rowH + 8f, h = Mathf.Min(full, maxH);
            var box = new Rect(at.x, at.y, at.width, h);
            Sliced(box, "attributes_stats_list_dynamic", new Color(0.17f, 0.17f, 0.18f, 0.96f * fade));
            if (full > maxH && box.Contains(mouse) && Event.current.type == EventType.ScrollWheel) { v.Scroll.y = Mathf.Clamp(v.Scroll.y + Event.current.delta.y * 12f, 0f, full - maxH); Event.current.Use(); }
            v.Scroll.y = Mathf.Clamp(v.Scroll.y, 0f, Mathf.Max(0f, full - maxH));
            if (full > maxH)
            {
                var track = new Rect(box.xMax - 10f, box.y + 5f, 5f, h - 10f);
                float hl = Mathf.Max(10f, track.height * h / full);
                v.Scroll.y = ScrollDrag.Update("death.stats", track, ScrollDrag.Handle(track, hl, v.Scroll.y, full - maxH, true), v.Scroll.y, full - maxH, h, true, mouse);
                var grip = ScrollDrag.Handle(track, hl, v.Scroll.y, full - maxH, true);
                Color tint = ScrollDrag.Tint("death.stats", grip, true, mouse); tint.a = fade;
                Fill(grip, tint);
            }
            FameBonusInfo hover = null; float hoverY = 0f;
            GUI.BeginGroup(box);
            for (int i = 0; i < rows.Count; i++)
            {
                float y = 4f + i * rowH - v.Scroll.y;
                if (y + rowH < 0 || y > h) continue;
                Label(new Rect(14, y, 270, rowH), rows[i][0], 16, new Color(0.8f, 0.8f, 0.8f, fade), TextAnchor.MiddleLeft);
                Label(new Rect(box.width - 100, y, 86, rowH), rows[i][1], 16, i == 0 ? new Color(0.35f, 1f, 0.35f, fade) : new Color(Fame.r, Fame.g, Fame.b, fade), TextAnchor.MiddleRight);
                if (d != null && i >= 1 && i - 1 < d.Bonuses.Count && new Rect(box.x, box.y + y, box.width, rowH).Contains(mouse) && box.Contains(mouse)) { hover = d.Bonuses[i - 1]; hoverY = box.y + y; }
            }
            GUI.EndGroup();
            if (hover != null) Tip(hover.Id, hover.Description, box.xMax + 8f, hoverY, fade);
            return h + 8f;
        }

        private static void Tip(string name, string text, float x, float y, float fade)
        {
            var desc = S(16, TextAnchor.UpperLeft, true);
            float w = 240f, dh = TmpGui.CalcHeight(desc, text, w - 20f), h = 34f + dh;
            var r = new Rect(x, Mathf.Min(y, CanvasH - h - 4f), w, h);
            Fill(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), new Color(0.5f, 0.5f, 0.5f, fade));
            Fill(r, new Color(0.13f, 0.13f, 0.13f, 0.98f * fade));
            Label(new Rect(r.x + 10, r.y + 6, w - 20, 22), name, 18, new Color(1f, 1f, 1f, fade), TextAnchor.MiddleLeft);
            UiText.Flat(new Rect(r.x + 10, r.y + 30, w - 20, dh), text, desc, new Color(0.75f, 0.75f, 0.75f, fade));
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
