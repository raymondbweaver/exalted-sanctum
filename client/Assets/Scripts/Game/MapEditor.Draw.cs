using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class MapEditor
    {
        private enum Popup { None, New, Open, Save, Discard, Overwrite, Delete, Props }
        private enum Drag { None, Stroke, Rect, Pan, Select }
        private static readonly string[] ToolNames = { "Paint", "Erase", "Fill", "Pick", "Rect", "Select", "Edit" }, ToolKeys = { "D", "E", "F", "A", "R", "M", "I" };
        private static readonly string[] ToolTips =
        {
            "Paints the chosen thing on its layer, the size of the brush", "Clears every shown layer under the brush",
            "Fills the joined tiles that hold the same thing on the chosen layer", "Picks up what is under the mouse",
            "Drag a rectangle to paint it (Shift-drag does it with any tool; with Erase it clears)",
            "Drag to select an area: Ctrl+C copies, Ctrl+X cuts, Delete clears it, Ctrl+V pastes a copy, Ctrl+A selects all",
            "Click an object to give it a name, a size or a shop's keys",
        };
        private static readonly string[] PropLabels = { "Name", "Size %", "Sells", "Count", "Time", "Price", "Currency", "Stars" };
        private static readonly int[] Brushes = { 1, 2, 3, 5, 7, 9 };
        private static readonly string[] LayerNames = { "Ground", "Objects", "Regions" };
        private static readonly Color Good = new Color32(0x8C, 0xE0, 0x6E, 255), Warn = new Color32(0xF0, 0xC0, 0x40, 255), Bad = new Color32(0xFF, 0x6A, 0x5A, 255);
        private static readonly Color Grey = new Color32(0xB4, 0xB4, 0xB4, 255), Dim = new Color32(0x9D, 0x9D, 0x9D, 255);

        private Popup popup;
        private Drag dragging;
        private string focus;
        private Vector2 lastMouse;
        private int lastX, lastY, rectX, rectY;
        private bool rectErase;
        private string message = "", tip;
        private Color messageColour;
        private float messageAt = -100f;

        private string search = "";
        private Rect lastCancel;
        private float listScroll;
        private bool listDirty = true;
        private readonly List<string> list = new List<string>();
        private List<string> allGrounds, allObjects;

        private string fieldW = "64", fieldH = "64", fieldFolder = "", fieldName = "", openPick, listedFolder;
        private string[] openFiles = new string[0];
        private float openScroll;
        private bool testAfterSave, onThisPc;
        private Action discardThen, overwriteThen;
        private string overwriteName, deleteName;

        private void Say(string text, Color colour) { message = text; messageColour = colour; messageAt = Time.realtimeSinceStartup; }

        private Vector2 Mouse(float k)
        {
            return new Vector2(Input.mousePosition.x, UnityEngine.Screen.height - Input.mousePosition.y) / k;
        }

        private float CanvasW { get { return UnityEngine.Screen.width / K; } }
        private static Rect Band(float w) { return new Rect(4f, 4f, w - 8f, 42f); }
        private static Rect ToolColumn(float h) { return new Rect(4f, 52f, 72f, h - 52f - 46f); }
        private static Rect ChooserWindow(float w, float h) { return new Rect(w - 284f, 52f, 280f, h - 52f - 46f); }
        private static Rect MapArea(float w, float h) { return new Rect(86f, 56f, w - 86f - 292f, h - 56f - 50f); }

        public void Draw()
        {
            float k = K, w = CanvasW, h = DeathUi.CanvasH;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            var e = Event.current;
            var mouse = Mouse(k);
            bool live = popup == Popup.None;
            tip = null;
            canvas = MapArea(w, h);
            if (fitPending && canvas.width > 1f) { FitView(); fitPending = false; }

            Fill(new Rect(0f, 0f, w, h), new Color(0.07f, 0.07f, 0.08f, 1f));
            if (live && e.type == EventType.KeyDown) HandleKeys(e);
            DrawBand(w, mouse, live);
            DrawTools(h, mouse, live);
            DrawCanvas(mouse, live, e);
            DrawChooser(w, h, mouse, live, e);
            DrawStatus(w, h, mouse);
            if (popup != Popup.None) DrawPopup(w, h, mouse, e);
            else if (tip != null) DrawTip(mouse, w, h);
            if (e.type == EventType.MouseDown) focus = null;
            GUI.matrix = saved;
        }

        private void HandleKeys(Event e)
        {
            if (focus != null)
            {
                if (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { focus = null; e.Use(); }
                return;
            }
            bool ctrl = (e.modifiers & (EventModifiers.Control | EventModifiers.Command)) != 0, shift = (e.modifiers & EventModifiers.Shift) != 0;
            int b = Array.IndexOf(Brushes, brush);
            switch (e.keyCode)
            {
                case KeyCode.Z: if (!ctrl) return; if (shift) Redo(); else Undo(); break;
                case KeyCode.Y: if (!ctrl) return; Redo(); break;
                case KeyCode.U: if (shift) Redo(); else Undo(); break;
                case KeyCode.S: if (ctrl) OpenSave(false); else return; break;
                case KeyCode.O: if (ctrl) OpenOpen(); else return; break;
                case KeyCode.N: if (ctrl) OpenNew(); else return; break;
                case KeyCode.C: if (ctrl) CopySelection(); else ClearMap(); break;
                case KeyCode.X: if (!ctrl) return; CutSelection(); break;
                case KeyCode.V: if (!ctrl) return; StartPaste(); break;
                case KeyCode.Delete: case KeyCode.Backspace: EraseSelection(); break;
                case KeyCode.D: tool = Tool.Paint; break;
                case KeyCode.E: tool = Tool.Erase; break;
                case KeyCode.F: tool = Tool.Fill; break;
                case KeyCode.A: if (ctrl) { SelectAll(); tool = Tool.Select; } else tool = Tool.Pick; break;
                case KeyCode.R: tool = Tool.Rect; break;
                case KeyCode.M: tool = Tool.Select; break;
                case KeyCode.I: tool = Tool.Edit; break;
                case KeyCode.G: grid = !grid; break;
                case KeyCode.T: Test(); break;
                case KeyCode.LeftBracket: brush = Brushes[Mathf.Max(0, b - 1)]; break;
                case KeyCode.RightBracket: brush = Brushes[Mathf.Min(Brushes.Length - 1, b + 1)]; break;
                case KeyCode.Equals: case KeyCode.KeypadPlus: ZoomAt(canvas.size / 2f, 1); break;
                case KeyCode.Minus: case KeyCode.KeypadMinus: ZoomAt(canvas.size / 2f, -1); break;
                case KeyCode.LeftArrow: view.x -= PanStep; break;
                case KeyCode.RightArrow: view.x += PanStep; break;
                case KeyCode.UpArrow: view.y -= PanStep; break;
                case KeyCode.DownArrow: view.y += PanStep; break;
                case KeyCode.Home: FitView(); break;
                case KeyCode.Escape: if (pasting || hasSelection) ClearSelection(); else Close(); break;
                default: return;
            }
            e.Use();
        }

        private float PanStep { get { return Mathf.Max(1f, Mathf.Round(16f / zoom)); } }

        private bool Clicked(Rect r, Vector2 mouse, bool live)
        {
            var e = Event.current;
            if (!live || e.type != EventType.MouseDown || e.button != 0 || !r.Contains(mouse)) return false;
            e.Use();
            AudioManager.Play("button_click");
            return true;
        }

        private bool Button(Rect r, string label, string sprite, Vector2 mouse, bool live)
        {
            bool over = live && r.Contains(mouse);
            DeathUi.Sliced(r, over ? "button_hover" : sprite, Color.white);
            HudArt.Text(r, label, 16f, over ? new Color(0.12f, 0.12f, 0.12f) : Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 11f);
            return Clicked(r, mouse, live);
        }

        private bool Toggle(Rect r, string label, bool on, Vector2 mouse, bool live, string hint = null, bool enabled = true)
        {
            bool over = live && r.Contains(mouse);
            HudArt.Sliced(r, "options_field_02", on ? Color.white : over && enabled ? new Color(0.75f, 0.75f, 0.75f) : new Color(0.55f, 0.55f, 0.55f));
            HudArt.Text(r, label, 14f, !enabled ? new Color(1f, 1f, 1f, 0.35f) : on ? Color.white : Grey, TextAnchor.MiddleCenter, HudArt.Look.Plain, 10f);
            if (over && hint != null) tip = hint;
            return enabled && Clicked(r, mouse, live);
        }

        private static string Tail(string text, float width, float size)
        {
            if (HudArt.Width(text, size) <= width) return text;
            while (text.Length > 1 && HudArt.Width("..." + text, size) > width) text = text.Substring(1);
            return "..." + text;
        }

        private bool Field(Rect r, string id, ref string value, int max, Func<char, bool> allow, string placeholder, Vector2 mouse, bool live, float indent = 8f)
        {
            bool on = focus == id;
            HudArt.Sliced(r, "options_field_02", on ? new Color32(0x8A, 0x8A, 0x8A, 255) : new Color32(0x66, 0x66, 0x66, 255));
            bool none = value.Length == 0 && !on;
            float room = r.width - indent - 26f;
            string shown = none ? placeholder : Tail(value, room, 15f);
            HudArt.Text(new Rect(r.x + indent, r.y, room, r.height), shown, 15f, none ? Dim : Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            if (on && (int)(Time.realtimeSinceStartup * 2f) % 2 == 0) Fill(new Rect(r.x + indent + HudArt.Width(shown, 15f) + 1f, r.y + 6f, 1.5f, r.height - 12f), Color.white);
            var e = Event.current;
            if (live && e.type == EventType.MouseDown && e.button == 0 && r.Contains(mouse)) { focus = id; e.Use(); return false; }
            if (!on || e.type != EventType.KeyDown) return false;
            string was = value;
            bool ctrl = (e.modifiers & (EventModifiers.Control | EventModifiers.Command)) != 0;
            if (e.keyCode == KeyCode.Backspace) { if (value.Length > 0) value = value.Substring(0, value.Length - 1); e.Use(); }
            else if (ctrl && e.keyCode == KeyCode.V)
            {
                foreach (char c in GUIUtility.systemCopyBuffer ?? "") if (value.Length < max && c >= ' ' && (allow == null || allow(c))) value += c;
                e.Use();
            }
            else if (!ctrl && e.character >= ' ' && e.character != 127)
            {
                if (value.Length < max && (allow == null || allow(e.character))) value += e.character;
                e.Use();
            }
            return value != was;
        }

        private static bool NameChar(char c) { return char.IsLetterOrDigit(c) && c < 128 || c == '-' || c == '_'; }
        private static bool Digit(char c) { return c >= '0' && c <= '9'; }

        private void DrawBand(float w, Vector2 mouse, bool live)
        {
            var band = Band(w);
            Fill(new Rect(band.x + 4f, band.y + 4f, band.width - 8f, band.height - 8f), new Color32(0x33, 0x33, 0x33, 255));
            HudArt.Sliced(band, "side_back");
            HudArt.Text(new Rect(band.x + 14f, band.y, 160f, band.height), "Map Editor", 24f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            float bx = band.xMax - 8f;
            var close = new Rect(bx -= 76f, band.y + 7f, 76f, 28f);
            var test = new Rect(bx -= 76f, close.y, 70f, 28f);
            var save = new Rect(bx -= 76f, close.y, 70f, 28f);
            var open = new Rect(bx -= 76f, close.y, 70f, 28f);
            var make = new Rect(bx -= 76f, close.y, 70f, 28f);
            string name = (mapName.Length > 0 ? mapName : "Unnamed map") + (unsaved || stroke.Count > 0 ? " *" : "");
            HudArt.Text(new Rect(band.x + 170f, band.y, make.x - band.x - 178f, band.height), name + "   " + map.Width + " x " + map.Height, 16f, Grey, TextAnchor.MiddleLeft, HudArt.Look.Plain, 11f);
            if (Button(make, "New", "button_primary", mouse, live)) OpenNew();
            if (Button(open, "Open", "button_primary", mouse, live)) OpenOpen();
            if (Button(save, "Save", "button_primary", mouse, live)) OpenSave(false);
            if (Button(test, "Test", "button_primary", mouse, live)) Test();
            if (Button(close, "Close", "button_red", mouse, live)) Close();
            if (live && test.Contains(mouse)) tip = "Test (T): save on the server if changed, then play it there (/testmap).\nLeaving the test world brings you back here";
            else if (live && open.Contains(mouse)) tip = "Open (Ctrl+O) a map from the server, or a file on this PC";
            else if (live && save.Contains(mouse)) tip = "Save (Ctrl+S) on the server, or export a file to this PC";
            if (busy != null) HudArt.Text(new Rect(make.x - 330f, band.y, 320f, band.height), BusyText + "...", 14f, Warn, TextAnchor.MiddleRight, HudArt.Look.Plain, 10f);
        }

        private void Heading(float x, ref float y, string text)
        {
            HudArt.Text(new Rect(x, y, 62f, 16f), text, 12f, Dim, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            y += 17f;
        }

        private void DrawTools(float h, Vector2 mouse, bool live)
        {
            var col = ToolColumn(h);
            HudArt.Sliced(col, "side_sidebar", new Color32(0x24, 0x22, 0x22, 255));
            float x = col.x + 5f, y = col.y + 6f, bw = 62f;
            Heading(x, ref y, "Tools");
            for (int i = 0; i < ToolNames.Length; i++)
            {
                if (Toggle(new Rect(x, y, bw, 22f), ToolNames[i], tool == (Tool)i, mouse, live, ToolNames[i] + " (" + ToolKeys[i] + "): " + ToolTips[i])) { tool = (Tool)i; pasting = false; }
                y += 24f;
            }
            y += 4f;
            Heading(x, ref y, "Map");
            if (Toggle(new Rect(x, y, bw, 22f), "Undo", false, mouse, live, "Undo (Ctrl+Z or U)", undo.Count > 0 || stroke.Count > 0)) Undo();
            y += 24f;
            if (Toggle(new Rect(x, y, bw, 22f), "Redo", false, mouse, live, "Redo (Ctrl+Y or Shift+U)", redo.Count > 0)) Redo();
            y += 24f;
            if (Toggle(new Rect(x, y, bw, 22f), "Clear", false, mouse, live, "Clear (C): erase every shown layer of the whole map. Ctrl+Z brings it back")) ClearMap();
            y += 28f;
            Heading(x, ref y, "Brush");
            for (int i = 0; i < Brushes.Length; i++)
            {
                var r = new Rect(x + (i % 3) * 21f, y + (i / 3) * 24f, 20f, 22f);
                if (Toggle(r, Brushes[i].ToString(), brush == Brushes[i], mouse, live, "Brush " + Brushes[i] + " x " + Brushes[i] + " ([ and ])")) brush = Brushes[i];
            }
            y += 52f;
            Heading(x, ref y, "View");
            if (Toggle(new Rect(x, y, bw, 22f), "Grid", grid, mouse, live, "Grid (G)")) grid = !grid;
            y += 28f;
            Heading(x, ref y, "Layers");
            for (int l = Ground; l <= Regions; l++)
            {
                if (Toggle(new Rect(x, y, bw, 22f), LayerNames[l], shown[l], mouse, live, "Show or hide the " + LayerNames[l].ToLowerInvariant() + ". Erase, Clear and Paste leave a hidden layer alone"))
                {
                    shown[l] = !shown[l];
                    Rebake();
                }
                y += 24f;
            }
        }

        private void DrawCanvas(Vector2 mouse, bool live, Event e)
        {
            HudArt.Sliced(new Rect(canvas.x - 4f, canvas.y - 4f, canvas.width + 8f, canvas.height + 8f), "gui_container");
            Fill(canvas, Color.black);
            var t = TileAt(mouse);
            int tx = Mathf.FloorToInt(t.x), ty = Mathf.FloorToInt(t.y);
            bool inside = canvas.Contains(mouse);
            GUI.BeginGroup(canvas);
            DrawMapPicture();
            float line = 1.5f / K;
            if (hasSelection && dragging != Drag.Select)
            {
                var r = TileRect(selX, selY, selW, selH);
                Fill(r, new Color(1f, 1f, 1f, 0.08f));
                Outline(r, Color.white, line);
            }
            if (dragging == Drag.Rect || dragging == Drag.Select)
            {
                int cx = Mathf.Clamp(tx, 0, map.Width - 1), cy = Mathf.Clamp(ty, 0, map.Height - 1);
                var r = TileRect(Mathf.Min(rectX, cx), Mathf.Min(rectY, cy), Mathf.Abs(cx - rectX) + 1, Mathf.Abs(cy - rectY) + 1);
                Fill(r, new Color(1f, 1f, 1f, dragging == Drag.Select ? 0.08f : 0.15f));
                Outline(r, Color.white, line);
            }
            else if (pasting && inside && live && clip != null) DrawPastePreview(tx, ty, line);
            else if (inside && live && dragging != Drag.Pan && map.Contains(tx, ty))
            {
                int n = tool == Tool.Paint || tool == Tool.Erase ? brush : 1, x0 = tx - (n - 1) / 2, y0 = ty - (n - 1) / 2;
                Outline(TileRect(x0, y0, n, n), tool == Tool.Erase ? new Color(1f, 0.45f, 0.4f) : new Color(1f, 0.85f, 0.3f), line);
            }
            GUI.EndGroup();
            if (live) HandleCanvasMouse(e, mouse, tx, ty, inside);
        }

        private void DrawPastePreview(int tx, int ty, float line)
        {
            var r = TileRect(tx, ty, clip.W, clip.H);
            if (clip.W * clip.H <= 1024 && zoom >= 8f)
                for (int y = 0; y < clip.H; y++)
                    for (int x = 0; x < clip.W; x++)
                    {
                        int k = x + y * clip.W;
                        var cell = TileRect(tx + x, ty + y, 1, 1);
                        if (shown[Ground] && clip.Ground[k] != null) DrawThing(cell, Ground, clip.Ground[k]);
                        if (shown[Objects] && clip.Object[k] != null) DrawThing(cell, Objects, clip.Object[k]);
                        if (shown[Regions] && clip.Region[k] != null) { var c = (Color)RegionColour(clip.Region[k]); Fill(cell, new Color(c.r, c.g, c.b, RegionAlpha)); }
                    }
            Fill(r, new Color(0.4f, 0.8f, 1f, 0.12f));
            Outline(r, new Color(0.4f, 0.8f, 1f), line);
        }

        private void ApplyTool(int x, int y)
        {
            switch (tool)
            {
                case Tool.Paint: PaintAt(x, y); break;
                case Tool.Erase: EraseAt(x, y); break;
                case Tool.Fill: FillAt(x, y); break;
                case Tool.Pick: PickAt(x, y); break;
            }
        }

        private void HandleCanvasMouse(Event e, Vector2 mouse, int tx, int ty, bool inside)
        {
            bool ctrl = (e.modifiers & (EventModifiers.Control | EventModifiers.Command)) != 0, shift = (e.modifiers & EventModifiers.Shift) != 0;
            if (e.type == EventType.ScrollWheel && inside) { ZoomAt(mouse - canvas.position, e.delta.y > 0 ? -1 : 1); e.Use(); }
            else if (e.type == EventType.MouseDown && inside)
            {
                EndStroke();
                focus = null;
                if (e.button == 1 || e.button == 2 || (e.button == 0 && ctrl)) dragging = Drag.Pan;
                else if (e.button == 0 && pasting) PasteAt(tx, ty);
                else if (e.button == 0 && tool == Tool.Edit) EditAt(tx, ty);
                else if (e.button == 0 && tool == Tool.Select)
                {
                    dragging = Drag.Select; hasSelection = false;
                    rectX = Mathf.Clamp(tx, 0, map.Width - 1); rectY = Mathf.Clamp(ty, 0, map.Height - 1);
                }
                else if (e.button == 0 && (shift || tool == Tool.Rect))
                {
                    dragging = Drag.Rect; rectErase = tool == Tool.Erase;
                    rectX = Mathf.Clamp(tx, 0, map.Width - 1); rectY = Mathf.Clamp(ty, 0, map.Height - 1);
                }
                else if (e.button == 0)
                {
                    ApplyTool(tx, ty);
                    lastX = tx; lastY = ty;
                    if (tool == Tool.Fill || tool == Tool.Pick) EndStroke();
                    else dragging = Drag.Stroke;
                }
                lastMouse = mouse;
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && dragging != Drag.None)
            {
                if (dragging == Drag.Pan) view -= (mouse - lastMouse) / zoom;
                else if (dragging == Drag.Stroke && (tx != lastX || ty != lastY))
                {
                    int steps = Mathf.Max(Mathf.Abs(tx - lastX), Mathf.Abs(ty - lastY));
                    for (int s = 1; s <= steps; s++) ApplyTool(lastX + Mathf.RoundToInt((tx - lastX) * s / (float)steps), lastY + Mathf.RoundToInt((ty - lastY) * s / (float)steps));
                    lastX = tx; lastY = ty;
                }
                lastMouse = mouse;
                e.Use();
            }
            else if ((e.type == EventType.MouseUp || e.rawType == EventType.MouseUp) && dragging != Drag.None)
            {
                if (dragging == Drag.Rect) RectAt(rectX, rectY, tx, ty, rectErase);
                else if (dragging == Drag.Select) SelectArea(rectX, rectY, tx, ty);
                EndStroke();
                dragging = Drag.None;
                e.Use();
            }
        }

        private bool HasPicture(string id) { ObjectInfo o; return data.ObjectsById.TryGetValue(id, out o) && SpriteOf(o.Texture) != null; }

        private List<string> Everything(int l)
        {
            if (l == Ground)
                return allGrounds ?? (allGrounds = groundsById.Keys.OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList());
            if (l == Objects)
                return allObjects ?? (allObjects = catalog.Objects.Values.Where(o => o.Listed && HasPicture(o.Id)).Select(o => o.Id).OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList());
            return JmCatalog.Regions.ToList();
        }

        private void BuildList()
        {
            listDirty = false;
            list.Clear();
            string find = search.Trim();
            foreach (var id in Everything(layer)) if (find.Length == 0 || id.IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0) list.Add(id);
        }

        private const float Cell = 47f, CellSize = 44f;
        private Rect ChooserList { get { var w = ChooserWindow(CanvasW, DeathUi.CanvasH); return new Rect(w.x + 8f, w.y + 76f, w.width - 16f, w.height - 76f - 46f); } }
        private int Columns { get { return Mathf.Max(1, (int)((ChooserList.width - 14f) / Cell)); } }
        private int VisibleRows { get { return Mathf.Max(1, (int)((ChooserList.height - 8f) / Cell)); } }
        private Rect ChooserCell(int n)
        {
            var l = ChooserList;
            int row = n / Columns - (int)listScroll;
            float left = l.x + Mathf.Round((l.width - 10f - Columns * Cell + 3f) / 2f);
            return new Rect(left + (n % Columns) * Cell, l.y + 5f + row * Cell, CellSize, CellSize);
        }

        private void DrawChooser(float w, float h, Vector2 mouse, bool live, Event e)
        {
            var win = ChooserWindow(w, h);
            Fill(new Rect(win.x + 4f, win.y + 4f, win.width - 8f, win.height - 8f), new Color32(0x33, 0x33, 0x33, 255));
            HudArt.Sliced(win, "side_back");
            var bar = new Rect(win.x + 8f, win.y + 8f, win.width - 16f, 28f);
            HudArt.Sliced(bar, "options_field_02", new Color32(0xBF, 0xBF, 0xBF, 255));
            float tw = (bar.width - 4f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var t = new Rect(bar.x + 2f + i * tw, bar.y + 2f, tw, 24f);
                HudArt.Sliced(t, i == 0 ? "options_field_02_left" : i == 2 ? "options_field_02_right" : "options_field_02_center", new Color32(0x66, 0x66, 0x66, 255));
                var inner = new Rect(t.x + 1.5f, t.y + 2f, t.width - 3f, t.height - 4f);
                if (i == layer) HudArt.Sliced(inner, "options_field_02");
                else if (live && t.Contains(mouse)) HudArt.Sliced(inner, "options_field_02", new Color(1f, 1f, 1f, 0.4f));
                HudArt.Text(t, LayerNames[i], 15f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                if (Clicked(t, mouse, live)) { layer = i; listScroll = 0f; listDirty = true; }
            }
            var s = new Rect(win.x + 8f, bar.yMax + 6f, win.width - 16f, 28f);
            var cancel = new Rect(s.xMax - 23f, s.y + 4f, 20f, 20f);
            lastCancel = cancel;
            if (search.Length > 0 && Clicked(cancel, mouse, live)) { search = ""; listDirty = true; listScroll = 0f; }
            if (Field(s, "search", ref search, 30, null, "Search", mouse, live, 30f)) { listDirty = true; listScroll = 0f; }
            HudArt.Draw(new Rect(s.x + 5f, s.y + 4f, 20f, 20f), "icon_search");
            if (search.Length > 0) HudArt.Draw(cancel, "icon_decline");

            if (listDirty) BuildList();
            var l = ChooserList;
            HudArt.Sliced(l, "gui_container");
            int cols = Columns, rows = (list.Count + cols - 1) / cols, visible = VisibleRows, last = Mathf.Max(0, rows - visible);
            if (live && l.Contains(mouse) && e.type == EventType.ScrollWheel) { listScroll += e.delta.y > 0 ? 1f : -1f; e.Use(); }
            listScroll = Mathf.Clamp(listScroll, 0f, last);
            var chooserBar = new Rect(l.xMax - 10f, l.y + 6f, 5f, l.height - 12f);
            float barH = rows > 0 ? Mathf.Max(12f, chooserBar.height * visible / rows) : 0f;
            if (live) listScroll = Mathf.Round(ScrollDrag.Update("editor.chooser", chooserBar, ScrollDrag.Handle(chooserBar, barH, Mathf.Floor(listScroll), last, true), listScroll, last, visible, true, mouse));
            int first = (int)listScroll * cols;
            for (int n = first; n < list.Count && n < first + visible * cols; n++)
            {
                var c = ChooserCell(n);
                string id = list[n];
                HudArt.Sliced(c, "slot_rarity_1");
                DrawThing(new Rect(c.x + 4f, c.y + 4f, c.width - 8f, c.height - 8f), layer, id);
                if (id == selected[layer]) Outline(new Rect(c.x + 1f, c.y + 1f, c.width - 2f, c.height - 2f), new Color(1f, 0.85f, 0.3f), 2f);
                if (live && c.Contains(mouse))
                {
                    tip = Describe(layer, id);
                    if (Clicked(c, mouse, live)) { selected[layer] = id; if (tool == Tool.Erase || tool == Tool.Pick) tool = Tool.Paint; }
                }
            }
            if (list.Count == 0) HudArt.Text(new Rect(l.x, l.y + 10f, l.width, 30f), "Nothing called \"" + search.Trim() + "\"", 15f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 10f);
            HudArt.Draw(new Rect(l.x + 1f, l.yMax - 17f, l.width - 2f, 16f), "scrollView_gradient_bottom");
            if (last > 0)
            {
                Fill(ScrollDrag.Handle(chooserBar, barH, listScroll, last, true), new Color32(0x7B, 0x7B, 0x7B, 255));
            }
            string chosen = selected[layer];
            HudArt.Text(new Rect(win.x + 12f, win.yMax - 44f, win.width - 24f, 20f), chosen ?? "Choose a " + (layer == Ground ? "ground" : layer == Objects ? "object" : "region"),
                16f, chosen == null ? Dim : Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 11f);
            HudArt.Text(new Rect(win.x + 12f, win.yMax - 24f, win.width - 24f, 16f), list.Count + " of " + Everything(layer).Count, 12f, Dim, TextAnchor.MiddleLeft, HudArt.Look.Plain);
        }

        private void DrawThing(Rect r, int l, string id)
        {
            if (l == Regions)
            {
                var c = (Color)RegionColour(id);
                Fill(r, new Color(c.r, c.g, c.b, 0.75f));
                HudArt.Text(new Rect(r.x - 2f, r.y, r.width + 4f, r.height), id.Replace("Hallway", "Hall").Replace("Setpiece", "Set "), 11f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Outline, 7f);
                return;
            }
            Sprite sp = null;
            if (l == Ground) { GroundInfo g; if (groundsById.TryGetValue(id, out g)) sp = SpriteOf(g.Texture); }
            else { ObjectInfo o; if (data.ObjectsById.TryGetValue(id, out o)) sp = SpriteOf(o.Texture); }
            if (sp != null) GuiBatch.DrawTexture(r, sp.texture, ScaleMode.ScaleToFit);
            else HudArt.Text(r, "?", 20f, Unknown, TextAnchor.MiddleCenter, HudArt.Look.Outline);
        }

        private string Describe(int l, string id)
        {
            var lines = new List<string> { id };
            if (l == Ground)
            {
                GroundInfo g;
                if (!groundsById.TryGetValue(id, out g)) return id;
                if (g.NoWalk) lines.Add("Cannot be walked on");
                if (Math.Abs(g.Speed - 1f) > 0.001f) lines.Add("Speed " + g.Speed.ToString("0.##"));
                if (g.Sink) lines.Add("Sink");
                if (g.Sinking) lines.Add("Sinking");
                if (g.Push) lines.Add("Pushes");
                if (g.MaxDamage > 0) lines.Add("Hurts " + g.MinDamage + "-" + g.MaxDamage);
                if (g.AnimateKind != 0) lines.Add("Animated");
                if (g.Textures.Count > 1) lines.Add("Randomized");
            }
            else if (l == Objects)
            {
                ObjectInfo o;
                if (!data.ObjectsById.TryGetValue(id, out o)) return id;
                if (o.DisplayId.Length > 0 && o.DisplayId != id) lines.Add("\"" + o.DisplayId + "\"");
                if (o.Class.Length > 0) lines.Add("Class " + o.Class);
                if (o.BlocksMove) lines.Add("Blocks its square");
                if (o.IsEnemy) lines.Add("Enemy");
                if (o.Static) lines.Add("Static");
                if (!o.Texture.IsValid) lines.Add("No picture");
            }
            else if (id == "Spawn") lines.Add("Players arrive here");
            else lines.Add("Region (only world code reads it)");
            return string.Join("\n", lines.ToArray());
        }

        private void DrawStatus(float w, float h, Vector2 mouse)
        {
            var r = new Rect(4f, h - 42f, w - 8f, 38f);
            Fill(r, new Color32(0x1F, 0x1F, 0x21, 255));
            var t = TileAt(mouse);
            int tx = Mathf.FloorToInt(t.x), ty = Mathf.FloorToInt(t.y);
            string where = "";
            if (canvas.Contains(mouse) && map.Contains(tx, ty))
            {
                int i = map.Index(tx, ty);
                where = "Position " + tx + ", " + ty;
                if (dragging == Drag.Rect || dragging == Drag.Select) where += "    Rect " + (Mathf.Abs(Mathf.Clamp(tx, 0, map.Width - 1) - rectX) + 1) + " x " + (Mathf.Abs(Mathf.Clamp(ty, 0, map.Height - 1) - rectY) + 1);
                else if (hasSelection) where += "    Selected " + selW + " x " + selH;
                where += "    Ground: " + (map.Ground[i] ?? "-") + "    Object: " + (map.Object[i] ?? "-") + (map.ObjectName[i] != null ? " (" + map.ObjectName[i] + ")" : "") + "    Region: " + (map.Region[i] ?? "-");
            }
            HudArt.Text(new Rect(r.x + 10f, r.y + 1f, r.width - 140f, 18f), where, 14f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f);
            HudArt.Text(new Rect(r.xMax - 130f, r.y + 1f, 120f, 18f), "Zoom " + zoom.ToString("0.##"), 13f, Dim, TextAnchor.MiddleRight, HudArt.Look.Plain);
            bool fresh = Time.realtimeSinceStartup - messageAt < 10f;
            HudArt.Text(new Rect(r.x + 10f, r.y + 19f, r.width - 20f, 18f),
                fresh ? message : "Wheel: zoom    Right-drag or Ctrl-drag: pan    Shift-drag: rectangle    Ctrl+Z, Ctrl+Y: undo, redo    Ctrl+C, Ctrl+V: copy, paste    Home: whole map    Esc: close",
                14f, fresh ? messageColour : Dim, TextAnchor.MiddleLeft, HudArt.Look.Plain, 9f);
        }

        private void DrawTip(Vector2 mouse, float w, float h)
        {
            var lines = tip.Split('\n');
            float tw = 0f;
            foreach (var line in lines) tw = Mathf.Max(tw, HudArt.Width(line, 15f));
            var r = new Rect(mouse.x + 16f, mouse.y + 12f, tw + 24f, 8f + lines.Length * 19f);
            if (r.xMax > w - 8f) r.x = mouse.x - 16f - r.width;
            r.x = Mathf.Max(8f, r.x);
            r.y = Mathf.Clamp(r.y, 8f, h - r.height - 8f);
            Fill(r, new Color32(0x1F, 0x1F, 0x21, 255));
            for (int i = 0; i < lines.Length; i++)
                HudArt.Text(new Rect(r.x + 12f, r.y + 4f + i * 19f, tw + 4f, 19f), lines[i], 15f, i == 0 ? Color.white : Grey, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            HudArt.Sliced(new Rect(r.x - 9f, r.y - 6f, r.width + 19f, r.height + 19f), "tooltip_shadow");
            HudArt.Sliced(new Rect(r.x - 5f, r.y - 5f, r.width + 10f, r.height + 10f), "tooltip_normal");
        }

        private void OpenNew() { popup = Popup.New; fieldW = map.Width.ToString(); fieldH = map.Height.ToString(); focus = "w"; }
        private void OpenOpen() { popup = Popup.Open; fieldFolder = folder; openPick = null; openScroll = 0f; listedFolder = null; focus = null; onThisPc = false; ListServer(); }
        private void OpenSave(bool thenTest) { popup = Popup.Save; fieldFolder = folder; fieldName = mapName; testAfterSave = thenTest; focus = "name"; onThisPc = false; }

        private void AskDiscard(Action then)
        {
            popup = Popup.None; focus = null;
            if (!unsaved && stroke.Count == 0) { then(); return; }
            discardThen = then;
            popup = Popup.Discard;
        }

        private void ListFolder()
        {
            listedFolder = fieldFolder;
            try { openFiles = Directory.Exists(fieldFolder) ? Directory.GetFiles(fieldFolder, "*.jm").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray() : new string[0]; }
            catch (Exception) { openFiles = new string[0]; }
        }

        private void PlaceTabs(Rect bar, Vector2 mouse)
        {
            HudArt.Sliced(bar, "options_field_02", new Color32(0xBF, 0xBF, 0xBF, 255));
            float tw = (bar.width - 4f) / 2f;
            for (int i = 0; i < 2; i++)
            {
                var t = new Rect(bar.x + 2f + i * tw, bar.y + 2f, tw, 24f);
                HudArt.Sliced(t, i == 0 ? "options_field_02_left" : "options_field_02_right", new Color32(0x66, 0x66, 0x66, 255));
                var inner = new Rect(t.x + 1.5f, t.y + 2f, t.width - 3f, t.height - 4f);
                bool on = (i == 1) == onThisPc;
                if (on) HudArt.Sliced(inner, "options_field_02");
                else if (t.Contains(mouse)) HudArt.Sliced(inner, "options_field_02", new Color(1f, 1f, 1f, 0.4f));
                HudArt.Text(t, i == 0 ? "Server" : "This PC", 15f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                if (!on && Clicked(t, mouse, true))
                {
                    onThisPc = i == 1; openPick = null; openScroll = 0f; focus = null;
                    if (popup == Popup.Open && !onThisPc) ListServer();
                }
            }
        }

        private static string Kb(long bytes) { return bytes < 1024 ? bytes + " B" : (bytes + 1023) / 1024 + " KB"; }
        private static string When(long unix) { return unix <= 0 ? "" : DateTimeOffset.FromUnixTimeSeconds(unix).LocalDateTime.ToString("d MMM HH:mm", System.Globalization.CultureInfo.InvariantCulture); }

        private void DrawPopup(float w, float h, Vector2 mouse, Event e)
        {
            Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.5f));
            bool question = popup == Popup.Discard || popup == Popup.Overwrite || popup == Popup.Delete;
            float pw = popup == Popup.Props ? 440f : 400f;
            float ph = popup == Popup.Open ? 430f : question ? 170f : popup == Popup.Save ? 290f : popup == Popup.Props ? 380f : 270f;
            var p = new Rect(Mathf.Round((w - pw) / 2f), Mathf.Round((h - ph) / 2f), pw, ph);
            string title = popup == Popup.New ? "New Map" : popup == Popup.Open ? "Open Map" : popup == Popup.Save ? (testAfterSave ? "Save Map to Test" : "Save Map")
                : popup == Popup.Overwrite ? "Replace Map" : popup == Popup.Delete ? "Delete Map" : popup == Popup.Props ? "Tile Properties" : "Unsaved Changes";
            HudArt.Sliced(new Rect(p.x + 2f, p.y + 2f, p.width - 4f, 42f), "popup_back_top");
            HudArt.Sliced(new Rect(p.x, p.y + 43f, p.width, p.height - 43f), "popup_back_bottom");
            HudArt.Text(new Rect(p.x + 10f, p.y + 6f, p.width - 20f, 34f), title, 22f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 16f);
            bool enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            bool escape = e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape;
            if (enter || escape) e.Use();
            float x = p.x + 24f, y = p.y + 60f, fw = p.width - 48f;
            var ok = new Rect(p.x + p.width / 2f - 150f, p.yMax - 46f, 90f, 30f);
            var mid = new Rect(p.x + p.width / 2f - 45f, ok.y, 90f, 30f);
            var cancel = new Rect(p.x + p.width / 2f + 60f, ok.y, 90f, 30f);
            if (popup == Popup.New)
            {
                Label(x, y, "Width"); Field(new Rect(x + 70f, y, 90f, 28f), "w", ref fieldW, 4, Digit, "", mouse, true);
                Label(x + 180f, y, "Height"); Field(new Rect(x + 250f, y, 90f, 28f), "h", ref fieldH, 4, Digit, "", mouse, true);
                y += 40f;
                HudArt.Text(new Rect(x, y, fw, 20f), "Filled with: " + (selected[Ground] ?? "nothing (choose a ground first)"), 15f, Grey, TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f);
                HudArt.Text(new Rect(x, y + 24f, fw, 40f), "1 to " + JmMap.MaxSize + " tiles a side. Resize keeps this map's top-left corner.", 14f, Dim, TextAnchor.UpperLeft, HudArt.Look.Plain, 10f);
                int nw, nh;
                bool parsedW = int.TryParse(fieldW, out nw), parsedH = int.TryParse(fieldH, out nh);
                bool parsed = parsedW && parsedH;
                bool sized = parsed && nw >= 1 && nh >= 1 && nw <= JmMap.MaxSize && nh <= JmMap.MaxSize;
                if (Button(ok, "Create", "button_primary", mouse, true) || enter)
                {
                    if (!sized) Say("A map is 1 to " + JmMap.MaxSize + " tiles a side.", Bad);
                    else { string fill = selected[Ground]; AskDiscard(() => { NewMap(nw, nh, fill); Say("New map, " + nw + " x " + nh + ".", Good); }); }
                }
                else if (Button(mid, "Resize", "button_primary", mouse, true))
                {
                    if (!sized) Say("A map is 1 to " + JmMap.MaxSize + " tiles a side.", Bad);
                    else { popup = Popup.None; ClearSelection(); Resize(nw, nh); Say("Resized to " + nw + " x " + nh + ". Undo starts again.", Good); }
                }
                else if (Button(cancel, "Cancel", "button_red", mouse, true) || escape) popup = Popup.None;
            }
            else if (popup == Popup.Save)
            {
                if (!testAfterSave) { PlaceTabs(new Rect(x, y, fw, 28f), mouse); y += 40f; }
                if (onThisPc)
                {
                    Label(x, y, "Folder"); Field(new Rect(x + 70f, y, fw - 70f, 28f), "folder", ref fieldFolder, 260, null, DefaultFolder, mouse, true);
                    y += 38f;
                }
                Label(x, y, "Name"); Field(new Rect(x + 70f, y, fw - 70f, 28f), "name", ref fieldName, 40, NameChar, "letters, digits, - and _", mouse, true);
                y += 38f;
                HudArt.Text(new Rect(x, y, fw, 40f), onThisPc ? "Exported as name.jm on this PC. The server does not see it: Save on the Server tab to test it."
                    : "Saved on the server as name.jm, where Test and /testmap find it.", 14f, Dim, TextAnchor.UpperLeft, HudArt.Look.Plain, 10f);
                if (Button(ok, onThisPc ? "Export" : "Save", "button_primary", mouse, true) || enter) SaveFromPopup();
                else if (Button(cancel, "Cancel", "button_red", mouse, true) || escape) { popup = Popup.None; testAfterSave = false; }
            }
            else if (popup == Popup.Open)
            {
                PlaceTabs(new Rect(x, y, fw, 28f), mouse);
                y += 40f;
                string[] names;
                if (onThisPc)
                {
                    Label(x, y, "Folder"); Field(new Rect(x + 70f, y, fw - 70f, 28f), "folder", ref fieldFolder, 260, null, DefaultFolder, mouse, true);
                    if (listedFolder != fieldFolder) ListFolder();
                    y += 38f;
                    names = openFiles;
                }
                else names = serverMaps == null ? new string[0] : serverMaps.Select(m => m.Name).ToArray();
                var box = new Rect(x, y, fw, ok.y - 12f - y);
                HudArt.Sliced(box, "gui_container");
                int rowsShown = (int)((box.height - 8f) / 24f), lastRow = Mathf.Max(0, names.Length - rowsShown);
                if (box.Contains(mouse) && e.type == EventType.ScrollWheel) { openScroll += e.delta.y > 0 ? 1f : -1f; e.Use(); }
                openScroll = Mathf.Clamp(openScroll, 0f, lastRow);
                string empty = onThisPc ? (Directory.Exists(fieldFolder) ? "No .jm maps in this folder" : "No such folder")
                    : serverError != null ? serverError : serverMaps == null ? "Asking the server..." : "No maps on the server";
                if (names.Length == 0) HudArt.Text(new Rect(box.x + 8f, box.y + 8f, box.width - 16f, 24f), empty, 15f, serverError != null && !onThisPc ? Bad : Dim, TextAnchor.MiddleCenter, HudArt.Look.Plain, 10f);
                for (int n = (int)openScroll; n < names.Length && n < (int)openScroll + rowsShown; n++)
                {
                    var row = new Rect(box.x + 5f, box.y + 4f + (n - (int)openScroll) * 24f, box.width - 18f, 22f);
                    if (names[n] == openPick) Fill(row, new Color(1f, 1f, 1f, 0.22f));
                    else if (row.Contains(mouse)) Fill(row, new Color(1f, 1f, 1f, 0.08f));
                    HudArt.Text(new Rect(row.x + 8f, row.y, row.width - 150f, row.height), names[n], 15f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f);
                    if (!onThisPc) HudArt.Text(new Rect(row.xMax - 150f, row.y, 142f, row.height), Kb(serverMaps[n].Bytes) + "   " + When(serverMaps[n].Time), 13f, Dim, TextAnchor.MiddleRight, HudArt.Look.Plain, 9f);
                    if (Clicked(row, mouse, true)) { if (openPick == names[n] && e.clickCount > 1) enter = true; openPick = names[n]; }
                }
                if (Button(ok, "Open", "button_primary", mouse, true) || enter)
                {
                    if (openPick == null) Say("Choose a map to open.", Warn);
                    else if (onThisPc)
                    {
                        string path = Path.Combine(fieldFolder, openPick + ".jm");
                        AskDiscard(() =>
                        {
                            try { OpenFile(path); Say("Opened " + path + ". Save it on the Server tab to test it.", Good); }
                            catch (Exception ex) when (ex is JmFormatException || ex is IOException || ex is UnauthorizedAccessException) { Say("Could not open " + path + ": " + ex.Message, Bad); }
                        });
                    }
                    else { string name = openPick; AskDiscard(() => OpenFromServer(name)); }
                }
                else if (!onThisPc && Button(mid, "Delete", "button_red", mouse, true))
                {
                    if (openPick == null) Say("Choose a map to delete.", Warn);
                    else { deleteName = openPick; popup = Popup.Delete; }
                }
                else if (Button(cancel, "Cancel", "button_red", mouse, true) || escape) popup = Popup.None;
            }
            else if (popup == Popup.Discard)
            {
                HudArt.Text(new Rect(x, y, fw, 40f), "This map has changes that are not saved. Lose them?", 16f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 11f);
                if (Button(ok, "Lose them", "button_red", mouse, true)) { popup = Popup.None; var then = discardThen; discardThen = null; if (then != null) then(); }
                else if (Button(cancel, "Cancel", "button_primary", mouse, true) || escape) { popup = Popup.None; discardThen = null; }
            }
            else if (popup == Popup.Overwrite)
            {
                HudArt.Text(new Rect(x, y, fw, 40f), "A map called " + overwriteName + " is already on the server. Replace it?", 16f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 11f);
                if (Button(ok, "Replace", "button_red", mouse, true)) SaveToServer(overwriteName, true, overwriteThen);
                else if (Button(cancel, "Cancel", "button_primary", mouse, true) || escape) { popup = Popup.None; overwriteThen = null; Say("Not saved.", Warn); }
            }
            else if (popup == Popup.Delete)
            {
                HudArt.Text(new Rect(x, y, fw, 40f), "Delete " + deleteName + " from the server? This cannot be undone.", 16f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 11f);
                if (Button(ok, "Delete", "button_red", mouse, true)) DeleteOnServer(deleteName);
                else if (Button(cancel, "Cancel", "button_primary", mouse, true) || escape) popup = Popup.Open;
            }
            else if (popup == Popup.Props) DrawProps(p, x, y, fw, ok, cancel, mouse, enter, escape);
        }

        private static bool NumberChar(char c) { return Digit(c) || "xXabcdefABCDEF".IndexOf(c) >= 0; }

        private void DrawProps(Rect p, float x, float y, float fw, Rect ok, Rect cancel, Vector2 mouse, bool enter, bool escape)
        {
            int px = propIndex % map.Width, py = propIndex / map.Width;
            HudArt.Text(new Rect(x, y, fw, 20f), map.Object[propIndex] + " at " + px + ", " + py, 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 11f);
            y += 30f;
            float col = (fw - 12f) / 2f;
            for (int f = 0; f < NameKeys.Length; f++)
            {
                float fx = x + (f % 2) * (col + 12f), fy = y + (f / 2) * 36f;
                HudArt.Text(new Rect(fx, fy, 70f, 28f), PropLabels[f], 14f, Grey, TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f);
                Func<char, bool> allow = f == 0 ? (Func<char, bool>)(c => c != ';') : f == 1 ? (Func<char, bool>)Digit : NumberChar;
                Field(new Rect(fx + 72f, fy, col - 72f, 28f), "p" + f, ref propFields[f], f == 0 ? 60 : 12, allow, "", mouse, true);
            }
            y += 4 * 36f;
            HudArt.Text(new Rect(x, y, 70f, 28f), "Other", 14f, Grey, TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f);
            Field(new Rect(x + 72f, y, fw - 72f, 28f), "pother", ref propOther, 120, null, "key:value;key:value", mouse, true);
            y += 34f;
            HudArt.Text(new Rect(x, y, fw, 36f), "Sells is an item's type (0xa1f), Currency 0 gold, 1 fame, 2 guild fame. A new object painted here drops these.", 13f, Dim, TextAnchor.UpperLeft, HudArt.Look.Plain, 9f);
            if (Button(ok, "Set", "button_primary", mouse, true) || enter) ApplyProps();
            else if (Button(cancel, "Cancel", "button_red", mouse, true) || escape) { popup = Popup.None; focus = null; }
        }

        private static void Label(float x, float y, string text) { HudArt.Text(new Rect(x, y, 66f, 28f), text, 15f, Grey, TextAnchor.MiddleLeft, HudArt.Look.Plain); }

        private void SaveFromPopup()
        {
            string name = fieldName.Trim();
            if (!onThisPc)
            {
                bool then = testAfterSave;
                testAfterSave = false;
                SaveToServer(name, serverName == name, then ? (Action)Test : null);
                return;
            }
            string dir = fieldFolder.Trim().Length > 0 ? fieldFolder.Trim() : DefaultFolder;
            try
            {
                string path = SaveTo(dir, name);
                popup = Popup.None;
                var issues = Check();
                var error = issues.FirstOrDefault(i => i.IsError);
                if (error != null) Say("Exported " + path + ", but the server would refuse it: " + error, Warn);
                else Say("Exported " + path, Good);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException)
            {
                Say("Could not export: " + ex.Message, Bad);
            }
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
