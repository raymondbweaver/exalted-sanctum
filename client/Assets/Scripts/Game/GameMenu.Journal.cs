using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameMenu
    {
        internal sealed class JournalPage { public string Picture, Title, Text; }

        private static List<JournalPage> journalPages;
        private static readonly Dictionary<string, Texture2D> journalPictures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private int journalPage;

        private static readonly Color32 JournalBack = new Color32(0x1E, 0x1E, 0x1E, 255), JournalTitle = new Color32(0x34, 0x8A, 0xF7, 255),
            JournalPageNo = new Color32(0x48, 0x48, 0x48, 255), ToggleOn = new Color32(0x78, 0x78, 0x78, 255), ToggleOff = new Color32(0x22, 0x22, 0x22, 255),
            ToggleOnText = new Color32(0xF3, 0xF3, 0xF3, 255), StripHandle = new Color32(0x65, 0x65, 0x65, 255);
        private const float JournalTitleSize = 22f, JournalTextSize = 14f, ToggleTextSize = 12f;
        private const float ToggleW = 150f, TogglePitch = 154f;

        internal static List<JournalPage> JournalPages
        {
            get
            {
                if (journalPages != null) return journalPages;
                journalPages = new List<JournalPage>();
                const string path = "UI/Journal/journal.txt";
                if (!AssetFiles.Exists(path)) { Debug.LogWarning("Journal: no " + path); return journalPages; }
                foreach (var raw in AssetFiles.ReadText(path).Split('\n'))
                {
                    var line = raw.TrimEnd('\r');
                    if (line.Length == 0 || line[0] == '#') continue;
                    var f = line.Split('|');
                    if (f.Length < 3) continue;
                    journalPages.Add(new JournalPage { Picture = f[0], Title = f[1], Text = f[2].Replace("\\n", "\n") });
                }
                return journalPages;
            }
        }

        private static Texture2D JournalPicture(string name)
        {
            if (string.IsNullOrEmpty(name)) return MenuUi.Tex("Logo");
            Texture2D t;
            if (journalPictures.TryGetValue(name, out t)) return t;
            string path = "UI/Journal/" + name + ".png";
            if (AssetFiles.Exists(path))
            {
                t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = name };
                t.LoadImage(AssetFiles.ReadBytes(path));
            }
            else Debug.LogWarning("Journal: no picture " + path);
            journalPictures[name] = t;
            return t;
        }

        public void OpenJournal() { mode = Mode.Journal; listening = false; }
        internal bool JournalOpen { get { return mode == Mode.Journal; } }
        internal int JournalPageIndex { get { return journalPage; } set { journalPage = Mathf.Clamp(value, 0, Mathf.Max(0, JournalPages.Count - 1)); } }

        internal static Rect JournalContent(float W) { return new Rect(80f, 70f, W - 160f, 450f); }
        internal static Rect JournalClose(float W) { return new Rect(W - 130f - 50f, 41f - 17f, 100f, 34f); }
        internal static Rect JournalPrev(float W) { var c = JournalContent(W); return new Rect(c.x - 32f - 12f, c.center.y - 30f, 24f, 60f); }
        internal static Rect JournalNext(float W) { var c = JournalContent(W); return new Rect(c.xMax + 32f - 12f, c.center.y - 30f, 24f, 60f); }
        internal static Rect JournalStrip(float W) { var c = JournalContent(W); return new Rect(c.x, c.yMax + 10f, c.width, 40f); }
        internal static float JournalStripScroll(int i, int count, float viewW) { return Mathf.Clamp(TogglePitch * i - 77f, 0f, Mathf.Max(0f, TogglePitch * count - 4f - viewW)); }

        private void DrawJournal(Event e)
        {
            var pages = JournalPages;
            float W = MenuUi.W, H = MenuUi.H;
            journalPage = Mathf.Clamp(journalPage, 0, Mathf.Max(0, pages.Count - 1));

            FullScreenPanel.Menu(new Rect(0, 0, W, H));
            MenuUi.Sliced(new Rect(24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco");
            MenuUi.Sliced(new Rect(W - 24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco", null, true);
            MenuUi.Text(new Rect(80f, 41f - 17f, 600f, 34f), "Journal", 40f, Color.white);
            if (MenuUi.Button(JournalClose(W), "Close", "button_red")) { Close(); return; }
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { e.Use(); Close(); return; }
            if (pages.Count == 0) return;
            var page = pages[journalPage];

            var c = JournalContent(W);
            MenuUi.Fill(c, JournalBack);
            float lw = c.width * 0.48f;
            var box = new Rect(c.x + 32f, c.y + 16f, lw - 48f, c.height - 32f);
            var pic = JournalPicture(page.Picture);
            if (pic != null)
            {
                float s = Mathf.Min(box.width / pic.width, box.height / pic.height);
                if (string.IsNullOrEmpty(page.Picture)) s = Mathf.Min(s, 1f);
                float pw = pic.width * s, ph = pic.height * s;
                MenuUi.Picture(new Rect(box.center.x - pw / 2f, box.center.y - ph / 2f, pw, ph), pic);
            }

            var r = new Rect(c.x + lw, c.y, c.width - lw, c.height);
            MenuUi.Text(new Rect(r.x, r.y + 16f, r.width - 32f, 28f), page.Title, JournalTitleSize, JournalTitle, TextAnchor.MiddleCenter);
            float mid = r.x + r.width / 2f;
            MenuUi.Image(new Rect(r.x, r.y + 48.6f - 5f, r.width / 2f - 36f, 10f), "line");
            MenuUi.Image(new Rect(mid + 4f, r.y + 48.6f - 5f, r.width / 2f - 36f, 10f), "line");
            MenuUi.Image(new Rect(mid - 16f - 15.33f, r.y + 48f - 4.33f, 30.67f, 8.67f), "line_detail");
            var text = new Rect(r.x + 16f, r.y + 60f, r.width - 64f, r.height - 92f);
            float size = JournalTextSize;
            while (size > 10f && MenuUi.TextHeight(page.Text, size, text.width, true) > text.height) size -= 0.5f;
            MenuUi.Text(text, page.Text, size, Color.white, TextAnchor.UpperLeft, true, true);
            MenuUi.Text(new Rect(r.xMax - 32f, r.yMax - 32f, 32f, 32f), journalPage.ToString(), 14f, JournalPageNo, TextAnchor.MiddleCenter);

            if (journalPage > 0 && MenuUi.Button(JournalPrev(W), "", "button_secondary")) journalPage--;
            if (journalPage > 0) { var p = JournalPrev(W); MenuUi.Image(new Rect(p.center.x - 4f, p.center.y - 7f, 8f, 14f), "options_arrow", Color.white, true); }
            if (journalPage < pages.Count - 1 && MenuUi.Button(JournalNext(W), "", "button_secondary")) journalPage++;
            if (journalPage < pages.Count - 1) { var n = JournalNext(W); MenuUi.Image(new Rect(n.center.x - 4f, n.center.y - 7f, 8f, 14f), "options_arrow", Color.white, true, true); }
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.LeftArrow || e.keyCode == KeyCode.RightArrow))
            {
                journalPage = Mathf.Clamp(journalPage + (e.keyCode == KeyCode.LeftArrow ? -1 : 1), 0, pages.Count - 1);
                e.Use();
            }
            DrawJournalStrip(W, pages);
        }

        private void DrawJournalClick(float cw)
        {
            if (Tutorial == null || Tutorial.Current != TutorialPrompts.Target.JournalClick || Event.current.type != EventType.Repaint) return;
            float t = Time.time - Tutorial.PhaseStart;
            var from = new Vector2(cw - 35f, 217f);
            var head = JournalClickHead(cw);
            float h, tl;
            if (TutorialPrompts.Arrow(t, out h, out tl)) Sidebar.DrawTutorialArrow(Vector2.Lerp(from, head, tl), Vector2.Lerp(from, head, h));
            float a = TutorialPrompts.Highlight(t);
            if (a > 0f) HudArt.Sliced(JournalClickFrame(cw), "highlight", new Color(1f, 1f, 1f, a));
        }

        internal static Vector2 JournalClickHead(float cw) { return new Vector2(cw - 160f, 324f); }
        internal static Rect JournalClickFrame(float cw) { var b = PauseButtonRect(1, cw); return new Rect(b.x - 6f, b.y - 4f, b.width + 12f, b.height + 8f); }

        private void DrawJournalStrip(float W, List<JournalPage> pages)
        {
            var strip = JournalStrip(W);
            float contentW = TogglePitch * pages.Count - 4f;
            float off = JournalStripScroll(journalPage, pages.Count, strip.width);
            if (contentW > strip.width)
            {
                float hw = strip.width * strip.width / contentW;
                MenuUi.Fill(new Rect(strip.x + off / contentW * strip.width, strip.y, hw, 5f), StripHandle);
            }
            var mouse = MenuUi.Mouse;
            var e = Event.current;
            for (int i = 0; i < pages.Count; i++)
            {
                var t = new Rect(strip.x + i * TogglePitch - off, strip.y + 10f, ToggleW, 32f);
                if (t.xMax <= strip.x || t.x >= strip.xMax) continue;
                if (GUI.enabled && e.type == EventType.MouseDown && e.button == 0 && t.Contains(mouse) && mouse.x >= strip.x && mouse.x < strip.xMax) { journalPage = i; e.Use(); }
                var shown = Rect.MinMaxRect(Mathf.Max(t.x, strip.x), t.y, Mathf.Min(t.xMax, strip.xMax), t.yMax);
                bool on = i == journalPage;
                MenuUi.Fill(shown, on ? ToggleOn : ToggleOff);
                if (shown.width >= t.width - 0.5f) MenuUi.Text(t, pages[i].Title, ToggleTextSize, on ? (Color)ToggleOnText : Color.white, TextAnchor.MiddleCenter);
            }
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
