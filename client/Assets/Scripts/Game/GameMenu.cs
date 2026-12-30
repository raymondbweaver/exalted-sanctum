using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public enum Act
    {
        MoveUp, MoveDown, MoveLeft, MoveRight, RotateLeft, RotateRight, ResetCamera, Autofire, Attack, Ability, Interact, EscapeNexus,
        QuickSlot1, QuickSlot2, QuickSlot3, MiniZoomIn, MiniZoomOut, CamZoomIn, CamZoomOut,
        Slot1, Slot2, Slot3, Slot4, Slot5, Slot6, Slot7, Slot8,
        ToggleCentering, OptionsMenu, SwitchTabs, GiveItem, Market, Fullscreen,
        Chat, ChatCommand, Tell, GuildChat, PartyChat, ScrollChatUp, ScrollChatDown,
        SwitchAbility,
        EmoteWheel,
        BackpackSlot1, BackpackSlot2, BackpackSlot3, BackpackSlot4, BackpackSlot5, BackpackSlot6, BackpackSlot7, BackpackSlot8,
        ControlSummons, SummonAutoControl,
        ShowFriendList,
        ContextualInteraction, ToggleHpBars, ToggleLog, ShowServers, ShowLegends, ShowPetInfo, PeekMissions, PartyFinder, JourneyLog
    }

    public static class Options
    {
        private static readonly Dictionary<string, float> cache = new Dictionary<string, float>();
        private static readonly KeyCode[] defaults =
        {
            KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.Q, KeyCode.E, KeyCode.Z, KeyCode.I, KeyCode.Mouse0, KeyCode.Mouse1, KeyCode.Space, KeyCode.R,
            KeyCode.F, KeyCode.V, KeyCode.C, KeyCode.Equals, KeyCode.Minus, KeyCode.P, KeyCode.O,
            KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8,
            KeyCode.X, KeyCode.None, KeyCode.B, KeyCode.None, KeyCode.None, KeyCode.F11,
            KeyCode.Return, KeyCode.Slash, KeyCode.Tab, KeyCode.G, KeyCode.U, KeyCode.PageUp, KeyCode.PageDown,
            KeyCode.LeftShift,
            KeyCode.T,
            KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None,
            KeyCode.Mouse2, KeyCode.N,
            KeyCode.J,
            KeyCode.LeftControl, KeyCode.H, KeyCode.K, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.M, KeyCode.L, KeyCode.None
        };

        public const string EmoteWheelOption = "emoteWheel";

        public static float Float(string name, float def)
        {
            float v;
            if (cache.TryGetValue(name, out v)) return v;
            try { v = PlayerPrefs.GetFloat("opt_" + name, def); } catch { v = def; }
            cache[name] = v;
            return v;
        }

        internal static void SetForSession(string name, float v) { cache[name] = v; }

        public static void SetFloat(string name, float v)
        {
            cache[name] = v;
            try { PlayerPrefs.SetFloat("opt_" + name, v); } catch { }
        }

        public static int Int(string name, int def) { return Mathf.RoundToInt(Float(name, def)); }
        public static bool Bool(string name, bool def) { return Float(name, def ? 1f : 0f) > 0.5f; }
        public static void SetInt(string name, int v) { SetFloat(name, v); }
        public static void SetBool(string name, bool v) { SetFloat(name, v ? 1f : 0f); }

        public static KeyCode Key(Act a) { return (KeyCode)Int(KeyOption(a), (int)defaults[(int)a]); }

        private static string[] keyOptions;
        private static string KeyOption(Act a)
        {
            int i = (int)a;
            if (keyOptions == null) keyOptions = new string[defaults.Length];
            if (i < 0 || i >= keyOptions.Length) return "key" + a;
            return keyOptions[i] ?? (keyOptions[i] = "key" + a);
        }

        public static void SetKey(Act a, KeyCode k)
        {
            if (k != KeyCode.None)
                foreach (Act other in Enum.GetValues(typeof(Act)))
                    if (other != a && Key(other) == k) SetInt("key" + other, (int)KeyCode.None);
            SetInt("key" + a, (int)k);
        }

        public static bool Held(Act a) { var k = Key(a); return k != KeyCode.None && Input.GetKey(k); }
        public static bool Down(Act a) { var k = Key(a); return k != KeyCode.None && Input.GetKeyDown(k); }

        public static float DefaultYaw { get { return Int("camPreset", 0) == 0 ? 0f : 45f; } }

        private static readonly float[] RotationSpeeds = { 120f, 120f, 120f };
        public static float RotationSpeed { get { return RotationSpeeds[Mathf.Clamp(Int("camSpeed", 1), 0, RotationSpeeds.Length - 1)]; } }

        public static readonly float[] ZoomLevels = { 1f / 1.7f, 1f / 1.4f, 1f / 1.2f, 1f / 1.05f, 1f / 0.9f, 1f / 0.75f, 1f / 0.6f, 1f / 0.45f };
        public const int ZoomStart = 4;
        public const float ZoomTilesHigh = 17.6f;
        public static int ZoomIndex { get { return Mathf.Clamp(Int("zoomIdx", ZoomStart), 0, ZoomLevels.Length - 1); } }
        public static float ZoomFactor(int index) { return ZoomLevels[Mathf.Clamp(index, 0, ZoomLevels.Length - 1)] * UnityEngine.Screen.height / (ZoomTilesHigh * 48f); }

        private static readonly int[] ChatStarValues = { 0, 1, 2, 3, 5, 10 };
        public static readonly string[] ChatStarNames = { "Off", "1", "2", "3", "5", "10" };
        public const int ChatStarDefault = 1;
        public static int ChatStars { get { return ChatStarValues[Mathf.Clamp(Int("chatStars", ChatStarDefault), 0, ChatStarValues.Length - 1)]; } }

        public static void Clear(string name)
        {
            cache.Remove(name);
            try { PlayerPrefs.DeleteKey("opt_" + name); } catch { }
        }

        public static string KeyName(KeyCode k)
        {
            if (k == KeyCode.None) return "None";
            if (k >= KeyCode.Mouse0 && k <= KeyCode.Mouse6) return "Mouse" + ((int)k - (int)KeyCode.Mouse0 + 1);
            if (k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9) return ((int)k - (int)KeyCode.Alpha0).ToString();
            switch (k)
            {
                case KeyCode.Equals: return "=";
                case KeyCode.Minus: return "-";
                case KeyCode.LeftBracket: return "[";
                case KeyCode.RightBracket: return "]";
                case KeyCode.LeftShift: return "Left Shift";
                case KeyCode.RightShift: return "Right Shift";
                case KeyCode.LeftControl: return "Left Control";
                case KeyCode.RightControl: return "Right Control";
                case KeyCode.LeftAlt: return "Left Alt";
                case KeyCode.RightAlt: return "Right Alt";
                case KeyCode.UpArrow: return "Up Arrow";
                case KeyCode.DownArrow: return "Down Arrow";
                case KeyCode.LeftArrow: return "Left Arrow";
                case KeyCode.RightArrow: return "Right Arrow";
                case KeyCode.PageUp: return "Page Up";
                case KeyCode.PageDown: return "Page Down";
                case KeyCode.Return: return "Enter";
                case KeyCode.Slash: return "/";
            }
            return k.ToString();
        }
    }

    public sealed partial class GameMenu
    {
        private enum Mode { Closed, Menu, Options, Journal }
        private Mode mode;
        public bool Open { get { return mode != Mode.Closed || ExaltedSanctum.UI.CanvasUi.BlocksGame; } }
        public bool Paused { get { return mode == Mode.Menu; } }

        public Action<string> Notify;
        public Action OpenAccount, OpenLegends, LeaveWorld;
        public TutorialPrompts Tutorial;

        private static readonly string[] TabNames = { "Controls", "Gameplay", "Video", "Sound" };
        private readonly List<OptionRow>[] tabs;
        private int tab;
        private float scroll;
        private bool listening; private Act listenAct;
        private string dragSlider;
        private OptionRow openRow;
        private Rect openRect;
        private Vector2 viewOrigin;

        public GameMenu()
        {
            tabs = OptionRows.Build(() => CanGiveItems != null && CanGiveItems());
            AudioListener.volume = Options.Float("master", AudioManager.DefaultMaster) / 100f;
        }

        public void OpenMenu() { mode = Mode.Menu; listening = false; if (Tutorial != null) Tutorial.MenuOpened(Time.time); }
        public void OpenOptions()
        {
            if (ExaltedSanctum.UI.CanvasUi.Enabled) { mode = Mode.Closed; ExaltedSanctum.UI.OptionsPopup.CanGiveItems = CanGiveItems; ExaltedSanctum.UI.OptionsPopup.Open(); return; }
            mode = Mode.Options; scroll = 0f; listening = false; }
        public void Close() { mode = Mode.Closed; listening = false; dragSlider = null; openRow = null; PlayerPrefs.Save(); }

        public Func<bool> CanGiveItems;

        public static void ApplyQuality() { GraphicsPreset.Apply(); }

        public static Texture2D LoadGui(string file)
        {
            try
            {
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                t.LoadImage(AssetFiles.ReadBytes("Gui/" + file));
                return t;
            }
            catch (Exception) { return null; }
        }

        private static readonly Texture2D[] cursorTextures = new Texture2D[OptionRows.CursorCount];
        private static Texture2D cursorSheet;

        public static Texture2D CursorTexture(int style)
        {
            style = Mathf.Clamp(style, 0, cursorTextures.Length - 1);
            if (cursorTextures[style] != null) return cursorTextures[style];
            if (cursorSheet == null) cursorSheet = LoadGui("cursors.png");
            var c = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            if (cursorSheet == null) { for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) c.SetPixel(x, y, Color.clear); }
            else
            {
                int columns = cursorSheet.width / 32, rows = cursorSheet.height / 32;
                c.SetPixels(cursorSheet.GetPixels(style % columns * 32, (rows - 1 - style / columns) * 32, 32, 32));
            }
            c.Apply();
            GuiAtlas.Allow(c);
            cursorTextures[style] = c;
            return c;
        }

        private static void Fill(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c; GuiBatch.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old;
        }

        private GUIStyle Chrono(float units, TextAnchor anchor)
        {
            var g = new GUIStyle(GUI.skin.label) { font = UiText.GetFont(UiText.ChronoFont), fontSize = Mathf.RoundToInt(units * PanelH / 600f), alignment = anchor, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0) };
            g.normal.textColor = Color.white;
            return g;
        }

        private static void Plain(Rect r, string text, GUIStyle style, Color color) { UiText.Flat(r, text, style, color); }

        public void Draw()
        {
            if (mode == Mode.Closed) return;
            var e = Event.current;
            float W = UnityEngine.Screen.width, H = UnityEngine.Screen.height;

            if (mode == Mode.Menu) DrawMenu(e, W, H);
            else if (mode == Mode.Journal) DrawJournal(e);
            else DrawOptions(e, W, H);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        internal static readonly string[] PauseButtons = { "Options", "Journal", "Legends", "Account", "Leave World" };
#else
        internal static readonly string[] PauseButtons = { "Options", "Journal", "Legends", "Account", "Quit" };
#endif
        internal static Rect PauseButtonRect(int i, float cw) { return new Rect(cw - 184f, DeathUi.CanvasH / 2f - 24f + i * 36f, 168f, 32f); }
        internal static Rect PauseContinueRect(float cw) { return new Rect(cw - 184f, DeathUi.CanvasH - 46f, 168f, 32f); }

        private void DrawMenu(Event e, float W, float H)
        {
            float k = H / DeathUi.CanvasH, cw = W / k, ch = DeathUi.CanvasH;
            var oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            var mouse = new Vector2(Input.mousePosition.x, H - Input.mousePosition.y) / k;

            DeathUi.Fill(new Rect(0, 0, cw, ch), new Color32(0x22, 0x22, 0x22, 0xCC));
            DeathUi.Draw(new Rect(cw - 200f, 0, 200f, ch), "scrollView_gradient_bottom", new Color32(0x36, 0x36, 0x36, 0xFF));
            var grad = DeathUi.Tex("pause_gradient");
            if (grad != null)
            {
                float gradH = Mathf.Min(148.5f, (cw - 380.75f) * grad.height / grad.width);
                var oldColor = GUI.color; GUI.color = Color.black;
                GuiBatch.DrawTexture(new Rect(90.75f, ch - gradH, cw - 380.75f, gradH), grad, ScaleMode.StretchToFill);
                GuiBatch.DrawTextureWithTexCoords(new Rect(90.75f, 0, cw - 380.75f, gradH), grad, new Rect(0, 1, 1, -1));
                GUI.color = oldColor;
            }
            DeathUi.Sliced(new Rect(8f, 6f - 31.33f, cw - 216f, 31.33f), "fullscreen_deco_rotate", Color.white);
            DeathUi.Sliced(new Rect(8f, ch - 6f - 31.33f, cw - 216f, 31.33f), "fullscreen_deco_rotate", Color.white);

            var logo = new Rect(cw - 195f, 5f, 190f, 190f);
            var tex = MenuUi.Tex("Logo");
            if (tex != null) GuiBatch.DrawTexture(new Rect(logo.center.x - 75f, logo.center.y - 68f, 150f, 136f), tex, ScaleMode.ScaleToFit);

            for (int i = 0; i < PauseButtons.Length; i++)
            {
                bool quit = i == PauseButtons.Length - 1;
                if (!DeathUi.Button(PauseButtonRect(i, cw), PauseButtons[i], quit ? "button_red" : "button_secondary", mouse)) continue;
                if (i == 0) { mode = Mode.Options; scroll = 0f; }
                else if (i == 1) OpenJournal();
                else if (i == 2 && OpenLegends != null) { Close(); OpenLegends(); }
                else if (i == 3 && OpenAccount != null) { Close(); OpenAccount(); }
#if UNITY_WEBGL && !UNITY_EDITOR
                else if (quit && LeaveWorld != null) { Close(); LeaveWorld(); }
#else
                else if (quit) Application.Quit();
#endif
            }
            var journalDeco = PauseButtonRect(1, cw);
            DeathUi.Draw(new Rect(journalDeco.x + 14.25f - 8.625f, journalDeco.center.y - 0.86f - 8.625f, 17.25f, 17.25f), "gui_deco_custom", Color.white);
            DeathUi.Draw(new Rect(journalDeco.xMax - 13.36f - 8.625f, journalDeco.center.y - 2.56f - 8.625f, 17.25f, 17.25f), "gui_deco_custom", Color.white);
            if (DeathUi.Button(PauseContinueRect(cw), "Continue", "button_primary", mouse)) Close();
            DrawJournalClick(cw);

            DeathUi.Label(new Rect(48f, ch - 48.8f - 12f, cw - 296f, 24f), "v " + Application.version, 24, Color.white);
            GUI.matrix = oldMatrix;

            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { Close(); e.Use(); }
        }

        private const float PanelH = 1000f, ViewX = 133f, ViewY = 170f, ViewH = 750f;
        private const float RowH = 66f, RowPitch = 70f, LabelX = 17f;
        private static float PanelW = 1600f, ViewW = 1334f, RowW = 1273f, LabelW = 725f, ControlX = 749f, ControlW = 541f;
        private static void FitPanel(float aspect)
        {
            PanelW = PanelH * aspect; ViewW = PanelW - 266f; RowW = ViewW - 61f;
            LabelW = RowW * 0.57f; ControlX = LabelX + LabelW + 7f; ControlW = LabelX + RowW - ControlX;
        }
        private static readonly Color32 PanelGrey = new Color32(0x23, 0x23, 0x23, 255), CellGrey = new Color32(0x35, 0x35, 0x35, 255), ControlGrey = new Color32(0x55, 0x55, 0x55, 255);

        private static void PanelButton(Rect r, string label, Vector2 mouse)
        {
            var m = GUI.matrix; GUI.matrix = Matrix4x4.identity;
            var u = new Rect(r.x * 0.6f, r.y * 0.6f, r.width * 0.6f, r.height * 0.6f);
            MenuUi.Sliced(u, "button_red");
            if (r.Contains(mouse)) MenuUi.Sliced(u, "button_hover");
            MenuUi.Text(u, label, 18f, Color.white, TextAnchor.MiddleCenter);
            GUI.matrix = m;
        }

        private void DrawOptions(Event e, float W, float H)
        {
            float s = H / PanelH;
            FitPanel(W / H);
            FullScreenPanel.Background(new Rect(0, 0, W, H));
            var oldMatrix = GUI.matrix;
            MenuUi.Sliced(new Rect(24f - 16f, 10f, 32f, MenuUi.H - 20f), "fullscreen_deco");
            MenuUi.Sliced(new Rect(MenuUi.W - 24f - 16f, 10f, 32f, MenuUi.H - 20f), "fullscreen_deco", null, true);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            var mouse = new Vector2(Input.mousePosition.x / s, (H - Input.mousePosition.y) / s);

            Plain(new Rect(131, 33, 330, 70), "Options", Chrono(40, TextAnchor.MiddleLeft), Color.white);
            var reset = new Rect((80f + MenuUi.TextWidth("Options", 40f) + 8f) / 0.6f, 24f / 0.6f, 160f / 0.6f, 34f / 0.6f);
            PanelButton(reset, "reset to defaults", mouse);
            if (e.type == EventType.MouseDown && e.button == 0 && reset.Contains(mouse)) { ResetTab(); listening = false; e.Use(); AudioManager.Click(); }
            var close = new Rect(PanelW - 180f / 0.6f, 24f / 0.6f, 100f / 0.6f, 34f / 0.6f);
            PanelButton(close, "Close", mouse);
            if (e.type == EventType.MouseDown && e.button == 0 && close.Contains(mouse)) { Close(); e.Use(); AudioManager.Click(); }

            for (int i = 0; i < tabs.Length; i++) DrawTab(i, mouse, e);

            var view = new Rect(ViewX, ViewY, ViewW, ViewH);
            Fill(view, PanelGrey);
            var rows = tabs[tab];
            float contentH = 8f;
            foreach (var r in rows) contentH += RowHeight(r);
            float maxScroll = Mathf.Max(0f, contentH - view.height);
            viewOrigin = new Vector2(view.x, view.y);
            if (e.type == EventType.ScrollWheel && view.Contains(mouse) && openRow == null) { scroll = Mathf.Clamp(scroll + e.delta.y * 70f, 0f, maxScroll); e.Use(); }
            scroll = Mathf.Clamp(scroll, 0f, maxScroll);

            GUI.BeginGroup(view);
            var local = new Vector2(mouse.x - view.x, mouse.y - view.y);
            bool inView = view.Contains(mouse) && openRow == null && !ScrollDrag.Busy("options");
            float y = 8f - scroll;
            foreach (var r in rows)
            {
                float h = RowHeight(r);
                if (h > 0f && y + h > 0 && y < view.height) DrawRow(r, new Rect(0, y, ViewW, h), local, inView, e);
                y += h;
            }
            GUI.EndGroup();

            var up = new Rect(ViewX + ViewW - 35f, 182, 26, 26); var down = new Rect(up.x, 882, 26, 26);
            var track = new Rect(up.x, 212, 26, 666);
            Fill(track, new Color32(0x2D, 0x2D, 0x2D, 255));
            Arrow(up, true, mouse); Arrow(down, false, mouse);
            if (e.type == EventType.MouseDown && e.button == 0 && openRow == null)
            {
                if (up.Contains(mouse)) { scroll = Mathf.Clamp(scroll - RowPitch, 0f, maxScroll); e.Use(); }
                else if (down.Contains(mouse)) { scroll = Mathf.Clamp(scroll + RowPitch, 0f, maxScroll); e.Use(); }
            }
            if (maxScroll > 0f)
            {
                float th = Mathf.Max(60f, track.height * view.height / contentH);
                if (openRow == null) scroll = ScrollDrag.Update("options", track, ScrollDrag.Handle(track, th, scroll, maxScroll, true), scroll, maxScroll, view.height, true, mouse);
                var thumb = ScrollDrag.Handle(track, th, scroll, maxScroll, true);
                Fill(thumb, thumb.Contains(mouse) || ScrollDrag.Busy("options") ? new Color32(0x5A, 0x5A, 0x5A, 255) : new Color32(0x48, 0x48, 0x48, 255));
            }
            if (e.type == EventType.MouseUp && e.button == 0) dragSlider = null;

            if (openRow != null) DrawDropDown(mouse, e);
            if (listening)
            {
                Fill(new Rect(0, 0, PanelW, PanelH), new Color(0f, 0f, 0f, 0.63f));
                float barTop = PanelH / 2f - 55f / 0.6f;
                DeathUi.Draw(new Rect(0, barTop, PanelW, 110f / 0.6f), "options_bindBar", Color.white);
                Plain(new Rect(0, PanelH / 2f - 50f, PanelW, 34f / 0.6f), Label(listenAct), Chrono(40, TextAnchor.MiddleCenter), Color.white);
                Plain(new Rect(0, PanelH / 2f, PanelW, 34f / 0.6f), "Press any key now", Chrono(30, TextAnchor.MiddleCenter), new Color32(0x7B, 0x7C, 0x7D, 255));
            }
            else if (tab == 0) Plain(new Rect(ViewX, 930, ViewW, 30), "Click a key to change it, right-click to clear it", Chrono(18, TextAnchor.MiddleCenter), new Color(0.6f, 0.6f, 0.6f));

            if (listening)
            {
                if (e.type == EventType.KeyDown && e.keyCode != KeyCode.None)
                {
                    if (e.keyCode != KeyCode.Escape) Options.SetKey(listenAct, e.keyCode);
                    listening = false; e.Use();
                }
                else if (e.type == EventType.MouseDown && !close.Contains(mouse))
                {
                    Options.SetKey(listenAct, KeyCode.Mouse0 + Mathf.Clamp(e.button, 0, 6));
                    listening = false; e.Use();
                }
            }
            else if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Escape || (e.keyCode != KeyCode.None && e.keyCode == Options.Key(Act.OptionsMenu)))) { Close(); e.Use(); }

            GUI.matrix = oldMatrix;
        }

        private void DrawDropDown(Vector2 mouse, Event e)
        {
            int n = openRow.Choices.Length;
            const float itemH = 50f;
            float top = openRect.yMax + 2f;
            if (top + n * itemH > PanelH - 10f) top = Mathf.Max(10f, openRect.y - 2f - n * itemH);
            var list = new Rect(openRect.x, top, openRect.width, n * itemH);
            Fill(new Rect(list.x - 2, list.y - 2, list.width + 4, list.height + 4), new Color32(0x8A, 0x8A, 0x8A, 255));
            Fill(list, new Color32(0x2C, 0x2C, 0x2C, 255));
            int current = openRow.IndexOf(Options.Int(openRow.Name, (int)openRow.Def));
            for (int i = 0; i < n; i++)
            {
                var item = new Rect(list.x, list.y + i * itemH, list.width, itemH);
                bool hot = item.Contains(mouse);
                if (hot) Fill(item, new Color32(0x5B, 0x86, 0x8C, 255));
                else if (i == current) Fill(item, new Color32(0x44, 0x44, 0x44, 255));
                Plain(new Rect(item.x + 24, item.y, item.width - 30, item.height), openRow.Choices[i], Chrono(24, TextAnchor.MiddleLeft), Color.white);
                if (hot && e.type == EventType.MouseDown && e.button == 0)
                {
                    Options.SetInt(openRow.Name, openRow.StoredFor(i)); Apply(openRow.Name); openRow = null; e.Use(); break;
                }
            }
            if (openRow != null && e.type == EventType.MouseDown) { openRow = null; e.Use(); }
            else if (openRow != null && e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { openRow = null; e.Use(); }
        }

        private void DrawTab(int i, Vector2 mouse, Event e)
        {
            var r = new Rect(ViewX + i * (ViewW + 5.3f) / tabs.Length, 118, (ViewW + 5.3f) / tabs.Length - 5.3f, 52);
            bool on = i == tab;
            Fill(r, on ? new Color32(0x5C, 0x5C, 0x5C, 255) : new Color32(0x2A, 0x2A, 0x2A, 255));
            if (on) Fill(new Rect(r.x, r.y, r.width, 4), new Color32(0x86, 0x86, 0x86, 255));
            else Fill(new Rect(r.x, r.yMax - 4, r.width, 4), new Color32(0x1E, 0x1E, 0x1E, 255));
            Plain(new Rect(r.x, r.y, r.width, r.height - 4), TabNames[i], Chrono(18, TextAnchor.MiddleCenter), on ? Color.white : new Color(0.58f, 0.58f, 0.58f));
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(mouse)) { tab = i; scroll = 0f; listening = false; openRow = null; e.Use(); }
        }

        private static void Arrow(Rect r, bool up, Vector2 mouse)
        {
            Fill(r, r.Contains(mouse) ? new Color32(0x5A, 0x5A, 0x5A, 255) : new Color32(0x48, 0x48, 0x48, 255));
            for (int k = 0; k < 5; k++)
            {
                float w = 2f + 2f * (up ? k : 4 - k);
                Fill(new Rect(r.center.x - w / 2f, r.y + 9f + k * 2f, w, 2f), Color.white);
            }
        }

        private void ResetTab()
        {
            foreach (var r in tabs[tab])
            {
                if (r.Kind == RowKind.Key) Options.Clear("key" + r.Act);
                else if (r.Kind == RowKind.Cursors) Options.Clear("cursor");
                else if (r.Name != null) Options.Clear(r.Name);
            }
            foreach (var r in tabs[tab]) if (r.Name != null) Apply(r.Name);
        }

        private string Label(Act a)
        {
            foreach (var t in tabs) foreach (var r in t) if (r.Kind == RowKind.Key && r.Act == a) return r.Label;
            return a.ToString();
        }

        private static float RowHeight(OptionRow r)
        {
            if (r.Hidden != null && r.Hidden()) return 0f;
            switch (r.Kind)
            {
                case RowKind.Header: return 76f;
                case RowKind.Cursors: return 98f;
                default: return RowPitch;
            }
        }

        private void DrawRow(OptionRow r, Rect rect, Vector2 mouse, bool inView, Event e)
        {
            if (r.Kind == RowKind.Header)
            {
                Plain(new Rect(LabelX, rect.y + 13, 800, 60), r.Label, Chrono(28, TextAnchor.MiddleLeft), Color.white);
                return;
            }
            if (r.Kind == RowKind.Cursors)
            {
                Fill(new Rect(LabelX, rect.y, RowW - 3f, 92), CellGrey);
                int selected = Options.Int("cursor", 0);
                for (int i = 0; i < cursorTextures.Length; i++)
                {
                    var box = new Rect(LabelX + 40 + i * 92, rect.y + 14, 64, 64);
                    if (i == selected) Fill(box, new Color(1f, 1f, 1f, 0.15f));
                    GuiBatch.DrawTexture(new Rect(box.x + 8, box.y + 8, 48, 48), CursorTexture(i));
                    if (inView && e.type == EventType.MouseDown && e.button == 0 && box.Contains(mouse)) { Options.SetInt("cursor", i); e.Use(); }
                }
                return;
            }

            bool greyed = r.Greyed != null && r.Greyed();
            if (greyed) inView = false;
            var label = new Rect(LabelX, rect.y, LabelW, RowH);
            var control = new Rect(ControlX, rect.y, ControlW, RowH);
            Fill(label, CellGrey);
            Fill(new Rect(label.x, label.yMax - 3, label.width, 3), new Color32(0x2A, 0x2A, 0x2A, 255));
            Plain(new Rect(label.x + 24, label.y, label.width - 30, label.height), r.Label, Chrono(24, TextAnchor.MiddleLeft), new Color32(0xA0, 0xA0, 0xA0, 255));
            bool click = inView && e.type == EventType.MouseDown && control.Contains(mouse);

            switch (r.Kind)
            {
                case RowKind.Key:
                {
                    bool mine = listening && listenAct == r.Act;
                    bool hot = control.Contains(mouse);
                    Fill(control, mine ? new Color32(0x7A, 0x7A, 0x2A, 255) : hot ? new Color32(0x66, 0x66, 0x66, 255) : ControlGrey);
                    Fill(new Rect(control.x, control.yMax - 3, control.width, 3), new Color32(0x44, 0x44, 0x44, 255));
                    Plain(control, mine ? "..." : Options.KeyName(Options.Key(r.Act)), Chrono(24, TextAnchor.MiddleCenter), Color.white);
                    if (click && !listening)
                    {
                        if (e.button == 1) Options.SetKey(r.Act, KeyCode.None);
                        else { listening = true; listenAct = r.Act; }
                        e.Use();
                    }
                    break;
                }
                case RowKind.Toggle:
                {
                    bool stored = Options.Bool(r.Name, r.Def > 0.5f);
                    bool on = stored != r.Invert;
                    Fill(control, ControlGrey);
                    var track = new Rect(control.center.x - 94.5f, control.y + 9, 188, 48);
                    Fill(track, new Color32(0x2B, 0x2B, 0x2B, 255));
                    var half = new Rect(on ? track.x + 92 : track.x + 2, track.y + 2, 94, track.height - 4);
                    Fill(new Rect(half.x - 2, half.y - 2, half.width + 4, half.height + 4), on ? new Color32(0x8A, 0xCB, 0x3C, 255) : new Color32(0xE0, 0x50, 0x6A, 255));
                    Fill(half, on ? new Color32(0x5F, 0xA8, 0x24, 255) : new Color32(0xC0, 0x1E, 0x3A, 255));
                    Plain(half, on ? "ON" : "OFF", Chrono(24, TextAnchor.MiddleCenter), on ? Color.white : (Color)new Color32(0x52, 0x15, 0x15, 255));
                    if (click) { Options.SetBool(r.Name, !stored); Apply(r.Name); e.Use(); }
                    break;
                }
                case RowKind.Slider:
                {
                    float v = Options.Float(r.Name, r.Def);
                    string shown = r.Step < 1f ? v.ToString("0.0") : Mathf.RoundToInt(v).ToString();
                    var bar = new Rect(control.x + 15, control.y + 17, control.width - 106f, 32);
                    Fill(bar, new Color32(0x2E, 0x2E, 0x2E, 255));
                    float t = Mathf.InverseLerp(r.Min, r.Max, v);
                    if (r.Green) Fill(new Rect(bar.x, bar.y, bar.width * t, bar.height), new Color32(0x5F, 0xA8, 0x24, 255));
                    Fill(new Rect(bar.x + (bar.width - 36) * t, control.y + 15, 36, 36), Color.white);
                    Plain(new Rect(control.xMax - 79f, control.y, 78, RowH), shown + r.Suffix, Chrono(24, TextAnchor.MiddleLeft), Color.white);
                    var grab = new Rect(bar.x - 18, control.y, bar.width + 36, RowH);
                    if (inView && e.type == EventType.MouseDown && e.button == 0 && grab.Contains(mouse)) { dragSlider = r.Name; }
                    if (dragSlider == r.Name && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
                    {
                        float nv = Mathf.Round(Mathf.Lerp(r.Min, r.Max, Mathf.Clamp01((mouse.x - bar.x - 18f) / (bar.width - 36f))) / r.Step) * r.Step;
                        if (!Mathf.Approximately(nv, v)) { Options.SetFloat(r.Name, nv); Apply(r.Name); }
                        e.Use();
                    }
                    break;
                }
                case RowKind.Choice:
                {
                    int i = r.IndexOf(Options.Int(r.Name, (int)r.Def));
                    Fill(control, ControlGrey);
                    Fill(new Rect(control.x, control.yMax - 3, control.width, 3), new Color32(0x44, 0x44, 0x44, 255));
                    Plain(new Rect(control.x + 24, control.y, control.width - 101f, RowH), r.Choices[i], Chrono(24, TextAnchor.MiddleLeft), Color.white);
                    for (int k = 0; k < 10; k++) Fill(new Rect(control.x + control.width - 48 + k, control.y + 26 + k, 24 - 2 * k, 2), Color.white);
                    if (click && e.button == 0) { openRow = r; openRect = new Rect(viewOrigin.x + control.x, viewOrigin.y + control.y, control.width, RowH); e.Use(); }
                    break;
                }
            }
            if (greyed) Fill(rect, new Color(0.11f, 0.11f, 0.11f, 0.7f));
        }

        private static void Apply(string name) { OptionRows.Apply(name); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
