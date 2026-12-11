using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static partial class Notices
    {
        public enum Kind { Default, Error, Death, LevelUp, Good, Fame, Plain, RealmThreshold, Behavior, Blueprint }

        private struct Notice { public string Text; public Kind Kind; public float Born, Until; public Sprite Icon; public Color Tint; }

        public const int MaxSlots = 8;
        public const float Width = 220f, Gap = 3f;
        public const float ShowSeconds = 6f, PortalSeconds = 12f, HoverSeconds = 10f, FadeSeconds = 0.167f, SlideSeconds = 0.25f;
        public static float Top = 102f, Left = 9f;
        public const float BelowHeader = 4f;
        public const float TextSize = 16f, LineHeight = 12.9f, PadLeft = 8f, PadIconLeft = 32f, PadRight = 4f, PadTop = 6f, PadBottom = 4f, MinHeight = 25f;
        public const float RealmSlotHeight = 35.18f, RealmLabelX = 104f, RealmLabelWidth = 88f;

        private static readonly float[] RealmSteps = { 0.25f, 0.5f, 0.75f, 1f };
        private static int realmStep = -1;
        private static object realmWorld;

        public static void RealmScore(object world, int score, int goal)
        {
            if (goal <= 0) return;
            bool entering = !ReferenceEquals(world, realmWorld);
            if (entering) { realmWorld = world; realmStep = -1; }
            float frac = (float)score / goal;
            bool crossed = false;
            for (int i = 0; i < RealmSteps.Length; i++)
                if (i > realmStep && (frac > RealmSteps[i] || (i == RealmSteps.Length - 1 && score >= goal))) { realmStep = i; crossed = true; }
            if (crossed && !entering)
                Add("Reached " + (RealmSteps[realmStep] * 100f).ToString("F0") + "%\nof Realm Score", Kind.RealmThreshold);
        }

        private static readonly List<Notice> list = new List<Notice>();
        public static readonly List<Rect> Drawn = new List<Rect>();

        public static void Add(string text, Kind kind, float seconds = ShowSeconds, Sprite icon = null, Color tint = default(Color))
        {
            if (string.IsNullOrEmpty(text)) return;
            for (int i = 0; i < list.Count; i++)
                if (list[i].Text == text && list[i].Kind == kind) { var n = list[i]; n.Until = Time.time + seconds; list[i] = n; return; }
            list.Insert(0, new Notice { Text = text, Kind = kind, Born = Time.time, Until = Time.time + seconds, Icon = icon, Tint = tint });
            if (list.Count > MaxSlots) list.RemoveAt(list.Count - 1);
            Remember(list[0]);
        }

        public static void OnTyped(TypedNotificationPacket n)
        {
            switch (n.Type)
            {
                case NoticeType.Player: case NoticeType.RealmQueue: case NoticeType.PlayerCallout: case NoticeType.WithIcon: case NoticeType.BloodRitualDataRefresh:
                    Add(NoticeKeys.Resolve(n.Text), Kind.Default); break;
                case NoticeType.System: Add(NoticeKeys.Resolve(n.Text), Kind.Plain); break;
                case NoticeType.Sticky: Add(n.Text, Kind.Default, 30f); break;
                case NoticeType.Error: case NoticeType.TeleportationError: Add(n.Text, Kind.Error); break;
                case NoticeType.Global: if (!DavyKeys.OnNotice(n.Text, n.Flag)) Banner(n.Text); break;
                case NoticeType.PlayerDeath: Add(n.Text + " died at level " + n.A + ", killed by " + n.Extra, Kind.Death, 8f, DeathIcon != null ? DeathIcon(n.B) : null); break;
                case NoticeType.PortalOpened: Add(n.Extra + " opened " + n.Text, Kind.Default); break;
                case NoticeType.FameBonus: Add(n.Text, Kind.Fame); break;
                case NoticeType.ProgressBar: DungeonProgress.OnNotice(n); break;
                case NoticeType.Behavior:
                    Add(n.Text, Kind.Behavior, ShowSeconds, null, new Color32((byte)(n.B >> 16), (byte)(n.B >> 8), (byte)n.B, 255)); break;
            }
        }

        private static string bannerText = ""; private static float bannerBorn, bannerUntil;
        public const float BannerSeconds = 5f;

        public static void Banner(string text, float seconds = BannerSeconds)
        {
            if (string.IsNullOrEmpty(text)) return;
            bannerText = text; bannerBorn = Time.time; bannerUntil = Time.time + seconds;
        }

        private static void DrawBanner()
        {
            if (Time.time > bannerUntil + FadeSeconds) return;
            float a = Mathf.Clamp01((Time.time - bannerBorn) / SlideSeconds) * (Time.time > bannerUntil ? Mathf.Clamp01(1f - (Time.time - bannerUntil) / FadeSeconds) : 1f);
            float cx = 600f * Screen.width / Screen.height * 0.5f;
            var r = new Rect(cx - 210f, 96f, 420f, 32f);
            Fill(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), new Color(0.1f, 0.12f, 0.08f, 0.9f * a));
            Fill(r, new Color(0.07f, 0.09f, 0.05f, 0.82f * a));
            if (bannerStyle == null || bannerStyle.font == null)
                bannerStyle = new GUIStyle(GUI.skin.label) { font = UiText.GetFont(UiText.ChronoFont), fontSize = 16, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip, padding = new RectOffset(0, 0, 0, 0) };
            UiText.Flat(r, bannerText, bannerStyle, new Color(1f, 1f, 1f, a));
        }
        private static GUIStyle bannerStyle;

        private static readonly Dictionary<string, List<string>> wrapped = new Dictionary<string, List<string>>();

        private static List<string> LinesOf(string text, bool realm, float width)
        {
            List<string> lines;
            if (wrapped.TryGetValue(text, out lines)) return lines;
            lines = realm ? new List<string>(text.Split('\n')) : Wrap(text, width);
            wrapped[text] = lines;
            return lines;
        }

        public static Kind KindOf(Color c)
        {
            if (c.r > 0.7f && c.g < 0.45f) return Kind.Error;
            if (c.g > 0.7f && c.r < 0.6f) return Kind.Good;
            return Kind.Default;
        }

        public static void Clear() { list.Clear(); history.Clear(); bannerUntil = 0f; }
        public static int Count { get { return list.Count; } }

        private static void Colours(Kind k, Color tint, out Color back, out Color edge, out Color ink, out bool outline)
        {
            outline = true;
            switch (k)
            {
                case Kind.Behavior: edge = tint; back = new Color(tint.r * BehaviorInside, tint.g * BehaviorInside, tint.b * BehaviorInside, tint.a); ink = Color.white; break;
                case Kind.Error: back = edge = Color.clear; ink = ExaltRed; break;
                case Kind.Death: back = new Color(0.089f, 0.088f, 0.087f, 0.8f); edge = new Color(0.104f, 0.104f, 0.104f, 0.8f); ink = ExaltRed; break;
                case Kind.Blueprint: back = new Color(0f, 0.312f, 0.686f, 0.8f); edge = new Color(0f, 0.365f, 0.802f, 0.8f); ink = Color.white; break;
                case Kind.LevelUp: back = new Color32(0xE8, 0xC0, 0x28, 255); edge = new Color32(0xB8, 0x90, 0x10, 255); ink = new Color(0.1f, 0.07f, 0f); outline = false; break;
                case Kind.Good: back = new Color32(0x3E, 0x7A, 0x2A, 235); edge = new Color32(0x2C, 0x5A, 0x1C, 255); ink = Color.white; break;
                case Kind.Fame: back = new Color32(0x90, 0x80, 0x68, 235); edge = new Color32(0x80, 0x68, 0x48, 255); ink = new Color32(0xFF, 0xA0, 0x20, 255); break;
                case Kind.Plain: back = edge = Color.clear; ink = ExaltGold; break;
                default: back = new Color32(0x90, 0x80, 0x68, 240); edge = new Color32(0x80, 0x68, 0x48, 255); ink = Color.white; break;
            }
        }

        private static void Fill(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c; GuiBatch.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old;
        }

        private static List<string> Wrap(string text, float width)
        {
            var lines = new List<string>();
            string line = "";
            foreach (var word in text.Split(' '))
            {
                string next = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && HudArt.Width(next, TextSize) > width) { lines.Add(line); line = word; }
                else line = next;
            }
            lines.Add(line);
            return lines;
        }

        public static void Draw(float top, Rect cover)
        {
            Top = top;
            if (Event.current.type == EventType.Repaint) Drawn.Clear();
            DrawBanner();
            if (list.Count == 0) { wrapped.Clear(); return; }
            list.RemoveAll(n => Time.time > n.Until + FadeSeconds);
            float y = Top;
            foreach (var n in list)
            {
                bool bare = n.Kind == Kind.Plain || n.Kind == Kind.Error;
                float age = Time.time - n.Born;
                var arrive = Arrival(n.Kind, age);
                float outT = Time.time > n.Until ? Mathf.Clamp01(1f - (Time.time - n.Until) / (n.Kind == Kind.Plain ? 0.1f : FadeSeconds)) : 1f;
                float a = arrive.Alpha * outT;
                Color back, edge, ink; bool outline;
                Colours(n.Kind, n.Tint, out back, out edge, out ink, out outline);
                bool icon = n.Icon != null;
                bool realm = n.Kind == Kind.RealmThreshold, blueprint = n.Kind == Kind.Blueprint;
                float pad = blueprint ? BlueprintLabelX : icon ? PadIconLeft : PadLeft;
                var lines = blueprint ? BlueprintLines(n.Text) : LinesOf(n.Text, realm, Width - pad - PadRight);
                float full = blueprint ? BlueprintHeight : realm ? RealmSlotHeight : n.Kind == Kind.Behavior ? BehaviorHeight : Mathf.Max(MinHeight, PadTop + PadBottom + lines.Count * LineHeight);
                float h = full * arrive.Height;
                var r = new Rect(Left, y, Width, h);
                y += h + Gap;
                if (cover.width > 0f && cover.Overlaps(r)) continue;
                if (Event.current.type == EventType.Repaint) Drawn.Add(r);
                if (h < 0.5f || arrive.Scale < 0.05f) continue;
                var view = new Slot { Centre = r.center, Scale = arrive.Scale, Top = r.y + (h - full) / 2f };
                var box = view.Map(0f, 0f, Width, full);
                if (!bare)
                {
                    Fill(box, new Color(edge.r, edge.g, edge.b, edge.a * a));
                    Fill(view.Map(1f, 1f, Width - 2f, full - 2f), new Color(back.r, back.g, back.b, back.a * a));
                }
                if (blueprint) BlueprintGrid(view, full, a);
                if (n.Kind == Kind.Behavior) BehaviorTriangles(view, full, back, n.Born, a);
                bool iconOver = n.Kind == Kind.Death;
                if (!iconOver) DrawIcon(n, view, full, blueprint, a);
                float textTop = Mathf.Max(PadTop - 1f, (full - lines.Count * LineHeight) / 2f);
                float labelScale = arrive.Scale * arrive.LabelWidth;
                if (labelScale > 0.05f)
                {
                    if (realm)
                    {
                        HudArt.Draw(view.Map(30.5f - 25.03f, 14.45f - 18.48f, 50.05f, 36.95f), "oryxHeader", new Color(1f, 1f, 1f, a));
                        var colourR = new Color(ink.r, ink.g, ink.b, a);
                        for (int i = 0; i < lines.Count; i++)
                            HudArt.Text(view.Map(RealmLabelX - RealmLabelWidth / 2f, textTop + i * LineHeight, RealmLabelWidth, LineHeight), lines[i], TextSize * arrive.Scale, colourR, TextAnchor.MiddleCenter, HudArt.Look.Shadows);
                    }
                    else
                        for (int i = 0; i < lines.Count; i++)
                        {
                            Color lineInk = blueprint && i == 0 ? ExaltGold : ink;
                            float ly = blueprint ? BlueprintLineY[i] - LineHeight / 2f : textTop + i * LineHeight;
                            HudArt.Text(view.Map(pad, ly, (Width - pad - PadRight) * arrive.LabelWidth, LineHeight), lines[i], TextSize * labelScale,
                                new Color(lineInk.r, lineInk.g, lineInk.b, a), TextAnchor.MiddleLeft, outline ? HudArt.Look.Shadows : HudArt.Look.Plain);
                        }
                }
                if (n.Kind == Kind.Death) DeathSweep(view, full, age, a);
                if (blueprint) BlueprintRim(view, full, a);
                if (arrive.Flash > 0f) Fill(box, new Color(arrive.FlashColour.r, arrive.FlashColour.g, arrive.FlashColour.b, arrive.Flash * outT));
                if (iconOver) DrawIcon(n, view, full, blueprint, a);
            }
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
