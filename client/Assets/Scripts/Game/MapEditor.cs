using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class MapEditor
    {
        public enum Tool { Paint, Erase, Fill, Pick, Rect, Select, Edit }
        public const int Ground = 0, Objects = 1, Regions = 2, NameLayer = 3;
        private const int MaxUndo = 200;

        private struct Change { public int Index; public byte Layer; public string Old, New; }

        public bool Open { get; private set; }
        public Action<string> Command;

        private readonly GameData data;
        private readonly SheetLibrary sheets;
        private readonly Dictionary<string, GroundInfo> groundsById = new Dictionary<string, GroundInfo>(StringComparer.OrdinalIgnoreCase);
        private JmCatalog catalog;
        private JmMap map;
        private string mapName = "", folder;
        private bool unsaved;
        private int edits;

        private Tool tool = Tool.Paint;
        private int layer = Ground, brush = 1;
        private readonly string[] selected = new string[3];
        private readonly bool[] shown = { true, true, true };
        private bool grid = true;

        private List<Change> stroke = new List<Change>();
        private readonly List<List<Change>> undo = new List<List<Change>>(), redo = new List<List<Change>>();

        public MapEditor(GameData data, SheetLibrary sheets)
        {
            this.data = data; this.sheets = sheets;
            foreach (var g in data.Grounds.Values) if (g.Id.Length > 0) groundsById[g.Id] = g;
            folder = DefaultFolder;
        }

        public void Show()
        {
            if (catalog == null) catalog = BuildCatalog();
            if (map == null) NewMap(64, 64, null);
            Open = true; popup = Popup.None; focus = null;
        }

        public void Close() { EndStroke(); Open = false; popup = Popup.None; focus = null; dragging = Drag.None; }

        private JmCatalog BuildCatalog()
        {
            var c = new JmCatalog();
            foreach (var g in data.Grounds.Values) if (g.Id.Length > 0) c.AddGround(g.Id, g.NoWalk);
            foreach (var o in data.Objects.Values) if (o.Id.Length > 0) c.AddObject(o.Id, o.Class, o.IsItem, o.BlocksMove);
            return c;
        }

        private string[] LayerArray(int l) { return l == Ground ? map.Ground : l == Objects ? map.Object : l == Regions ? map.Region : map.ObjectName; }

        private void Set(int i, int l, string value)
        {
            var a = LayerArray(l);
            if (a[i] == value) return;
            stroke.Add(new Change { Index = i, Layer = (byte)l, Old = a[i], New = value });
            a[i] = value;
            if (l == Objects && map.ObjectName[i] != null)
            {
                stroke.Add(new Change { Index = i, Layer = NameLayer, Old = map.ObjectName[i], New = null });
                map.ObjectName[i] = null;
            }
            TileChanged(i);
        }

        private void EndStroke()
        {
            if (stroke.Count == 0) return;
            undo.Add(stroke);
            if (undo.Count > MaxUndo) undo.RemoveAt(0);
            redo.Clear();
            stroke = new List<Change>();
            Changed();
        }

        private void Changed() { unsaved = true; edits++; }

        internal bool Undo()
        {
            EndStroke();
            if (undo.Count == 0) return false;
            var s = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            for (int k = s.Count - 1; k >= 0; k--) { LayerArray(s[k].Layer)[s[k].Index] = s[k].Old; TileChanged(s[k].Index); }
            redo.Add(s);
            Changed();
            return true;
        }

        internal bool Redo()
        {
            EndStroke();
            if (redo.Count == 0) return false;
            var s = redo[redo.Count - 1];
            redo.RemoveAt(redo.Count - 1);
            foreach (var c in s) { LayerArray(c.Layer)[c.Index] = c.New; TileChanged(c.Index); }
            undo.Add(s);
            Changed();
            return true;
        }

        private IEnumerable<int> BrushTiles(int x, int y)
        {
            int x0 = x - (brush - 1) / 2, y0 = y - (brush - 1) / 2;
            for (int yy = y0; yy < y0 + brush; yy++)
                for (int xx = x0; xx < x0 + brush; xx++)
                    if (map.Contains(xx, yy)) yield return map.Index(xx, yy);
        }

        internal void PaintAt(int x, int y)
        {
            string v = selected[layer];
            if (v == null) return;
            foreach (int i in BrushTiles(x, y)) Set(i, layer, v);
        }

        private void EraseTile(int i) { for (int l = Ground; l <= Regions; l++) if (shown[l]) Set(i, l, null); }

        internal void EraseAt(int x, int y) { foreach (int i in BrushTiles(x, y)) EraseTile(i); }

        internal void FillAt(int x, int y)
        {
            string v = selected[layer];
            if (v == null || !map.Contains(x, y)) return;
            var a = LayerArray(layer);
            int start = map.Index(x, y);
            string from = a[start];
            if (from == v) return;
            var seen = new bool[a.Length];
            var todo = new Stack<int>();
            todo.Push(start);
            while (todo.Count > 0)
            {
                int i = todo.Pop();
                if (seen[i] || a[i] != from) continue;
                seen[i] = true;
                Set(i, layer, v);
                int cx = i % map.Width, cy = i / map.Width;
                if (cx > 0) todo.Push(i - 1);
                if (cx < map.Width - 1) todo.Push(i + 1);
                if (cy > 0) todo.Push(i - map.Width);
                if (cy < map.Height - 1) todo.Push(i + map.Width);
            }
        }

        internal void RectAt(int x0, int y0, int x1, int y1, bool erase)
        {
            string v = selected[layer];
            if (!erase && v == null) return;
            int ax = Mathf.Clamp(Mathf.Min(x0, x1), 0, map.Width - 1), bx = Mathf.Clamp(Mathf.Max(x0, x1), 0, map.Width - 1);
            int ay = Mathf.Clamp(Mathf.Min(y0, y1), 0, map.Height - 1), by = Mathf.Clamp(Mathf.Max(y0, y1), 0, map.Height - 1);
            for (int y = ay; y <= by; y++)
                for (int x = ax; x <= bx; x++)
                {
                    int i = map.Index(x, y);
                    if (erase) EraseTile(i); else Set(i, layer, v);
                }
        }

        internal void PickAt(int x, int y)
        {
            if (!map.Contains(x, y)) return;
            int i = map.Index(x, y);
            int from = LayerArray(layer)[i] != null ? layer : -1;
            for (int l = Regions; l >= Ground && from < 0; l--) if (shown[l] && LayerArray(l)[i] != null) from = l;
            if (from < 0) return;
            Select(from, LayerArray(from)[i]);
            tool = Tool.Paint;
        }

        internal void Select(int l, string id) { layer = l; selected[l] = id; listDirty = true; }
        internal void SetTool(Tool t) { tool = t; }
        internal void SetBrush(int n) { brush = Mathf.Clamp(n, 1, 9); }

        internal void NewMap(int width, int height, string fill)
        {
            map = new JmMap(width, height);
            if (fill != null) for (int i = 0; i < map.Ground.Length; i++) map.Ground[i] = fill;
            mapName = ""; unsaved = false; serverName = null; edits++;
            ClearSelection();
            undo.Clear(); redo.Clear(); stroke.Clear();
            MapReplaced();
        }

        internal void Resize(int width, int height)
        {
            EndStroke();
            var old = map;
            map = new JmMap(width, height);
            for (int y = 0; y < Mathf.Min(old.Height, height); y++)
                for (int x = 0; x < Mathf.Min(old.Width, width); x++)
                {
                    int a = old.Index(x, y), b = map.Index(x, y);
                    map.Ground[b] = old.Ground[a]; map.Object[b] = old.Object[a]; map.ObjectName[b] = old.ObjectName[a]; map.Region[b] = old.Region[a];
                }
            undo.Clear(); redo.Clear();
            Changed();
            MapReplaced();
        }

        internal JmMap Map { get { return map; } }
        internal string MapName { get { return mapName; } }

        public static string ExeFolder { get { return Path.GetDirectoryName(Application.dataPath); } }
        public static string DefaultFolder { get { return Path.Combine(ExeFolder, "maps"); } }
        internal static readonly Regex NameRule = new Regex(@"^[A-Za-z0-9_-]{1,40}$");

        internal List<JmIssue> Check() { return JmValidator.Check(map, catalog ?? (catalog = BuildCatalog())); }

        internal string SaveTo(string dir, string name)
        {
            EndStroke();
            if (!NameRule.IsMatch(name ?? "")) throw new ArgumentException("A map name has only letters, digits, - and _ (up to 40).");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name + ".jm");
            File.WriteAllText(path, map.ToJson());
            folder = dir; mapName = name; unsaved = false;
            return path;
        }

        internal void OpenFile(string path)
        {
            Replace(JmMap.Parse(File.ReadAllText(path)), Path.GetFileNameWithoutExtension(path), null);
            folder = Path.GetDirectoryName(path);
        }

        private void Replace(JmMap loaded, string name, string fromServer)
        {
            map = loaded;
            mapName = name;
            unsaved = false; edits++;
            serverName = fromServer; serverEdits = edits;
            undo.Clear(); redo.Clear(); stroke.Clear();
            ClearSelection();
            MapReplaced();
            if (loaded.ExtraLayers > 0) Say("The map stacked " + loaded.ExtraLayers + " extra objects or regions; only the first of each is kept.", Warn);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
