using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class MapEditor
    {
        private sealed class Clip { public int W, H; public string[] Ground, Object, Name, Region; }

        private bool hasSelection, pasting;
        private int selX, selY, selW, selH;
        private Clip clip;

        internal static readonly string[] NameKeys = { "name", "size", "mtype", "mcount", "mtime", "mcost", "mcur", "stars" };
        private readonly string[] propFields = Enumerable.Repeat("", NameKeys.Length).ToArray();
        private string propOther = "";
        private int propIndex = -1;

        internal bool HasSelection { get { return hasSelection; } }
        internal bool Pasting { get { return pasting; } }

        internal void SelectArea(int x0, int y0, int x1, int y1)
        {
            int ax = Mathf.Clamp(Mathf.Min(x0, x1), 0, map.Width - 1), bx = Mathf.Clamp(Mathf.Max(x0, x1), 0, map.Width - 1);
            int ay = Mathf.Clamp(Mathf.Min(y0, y1), 0, map.Height - 1), by = Mathf.Clamp(Mathf.Max(y0, y1), 0, map.Height - 1);
            selX = ax; selY = ay; selW = bx - ax + 1; selH = by - ay + 1;
            hasSelection = true; pasting = false;
        }

        internal void SelectAll() { SelectArea(0, 0, map.Width - 1, map.Height - 1); }

        internal void ClearSelection() { hasSelection = false; pasting = false; }

        private IEnumerable<int> SelectedTiles()
        {
            for (int y = selY; y < selY + selH; y++)
                for (int x = selX; x < selX + selW; x++)
                    if (map.Contains(x, y)) yield return map.Index(x, y);
        }

        internal bool CopySelection()
        {
            if (!hasSelection) { Say("Select an area first (M, then drag).", Warn); return false; }
            int n = selW * selH;
            var c = new Clip { W = selW, H = selH, Ground = new string[n], Object = new string[n], Name = new string[n], Region = new string[n] };
            for (int y = 0; y < selH; y++)
                for (int x = 0; x < selW; x++)
                {
                    int i = map.Index(selX + x, selY + y), k = x + y * selW;
                    c.Ground[k] = map.Ground[i]; c.Object[k] = map.Object[i]; c.Name[k] = map.ObjectName[i]; c.Region[k] = map.Region[i];
                }
            clip = c;
            Say("Copied " + selW + " x " + selH + ". Ctrl+V, then click where its top-left corner goes.", Good);
            return true;
        }

        internal void CutSelection() { if (CopySelection()) EraseSelection(); }

        internal void EraseSelection()
        {
            if (!hasSelection) return;
            EndStroke();
            foreach (int i in SelectedTiles()) EraseTile(i);
            EndStroke();
        }

        internal void StartPaste()
        {
            if (clip == null) { Say("Copy an area first (Ctrl+C).", Warn); return; }
            pasting = true;
            Say("Click to paste the " + clip.W + " x " + clip.H + " copy (its top-left corner goes on the tile). Esc stops.", Good);
        }

        internal void PasteAt(int x, int y)
        {
            if (clip == null) return;
            EndStroke();
            for (int cy = 0; cy < clip.H; cy++)
                for (int cx = 0; cx < clip.W; cx++)
                {
                    if (!map.Contains(x + cx, y + cy)) continue;
                    int i = map.Index(x + cx, y + cy), k = cx + cy * clip.W;
                    if (shown[Ground]) Set(i, Ground, clip.Ground[k]);
                    if (shown[Objects]) { Set(i, Objects, clip.Object[k]); Set(i, NameLayer, clip.Name[k]); }
                    if (shown[Regions]) Set(i, Regions, clip.Region[k]);
                }
            EndStroke();
            SelectArea(x, y, x + clip.W - 1, y + clip.H - 1);
        }

        internal void ClearMap()
        {
            EndStroke();
            for (int i = 0; i < map.Ground.Length; i++) EraseTile(i);
            bool any = stroke.Count > 0;
            EndStroke();
            Say(any ? "Cleared the map. Ctrl+Z brings it back." : "Nothing to clear on the shown layers.", any ? Good : Warn);
        }

        internal bool EditAt(int x, int y)
        {
            if (!map.Contains(x, y)) return false;
            int i = map.Index(x, y);
            if (map.Object[i] == null) { Say("Edit (I) names an object: click a tile that has one.", Warn); return false; }
            propIndex = i;
            SplitName(map.ObjectName[i], propFields, out propOther);
            popup = Popup.Props; focus = "p0";
            return true;
        }

        internal void SetObjectName(int i, string value)
        {
            if (map.Object[i] == null) return;
            EndStroke();
            Set(i, NameLayer, string.IsNullOrEmpty(value) ? null : value);
            EndStroke();
        }

        private void ApplyProps()
        {
            if (propIndex < 0 || propIndex >= map.Object.Length) { popup = Popup.None; return; }
            string value = JoinName(propFields, propOther);
            SetObjectName(propIndex, value);
            popup = Popup.None; focus = null;
            Say(value.Length > 0 ? map.Object[propIndex] + ": " + value : map.Object[propIndex] + " has no name keys now.", Good);
        }

        internal static void SplitName(string text, string[] fields, out string other)
        {
            for (int f = 0; f < fields.Length; f++) fields[f] = "";
            var rest = new List<string>();
            foreach (var part in (text ?? "").Split(';'))
            {
                if (part.Length == 0) continue;
                int colon = part.IndexOf(':');
                int f = colon > 0 ? Array.IndexOf(NameKeys, part.Substring(0, colon)) : -1;
                if (f >= 0 && fields[f].Length == 0) fields[f] = part.Substring(colon + 1);
                else rest.Add(part);
            }
            other = string.Join(";", rest.ToArray());
        }

        internal static string JoinName(string[] fields, string other)
        {
            var parts = new List<string>();
            for (int f = 0; f < NameKeys.Length; f++) if (fields[f].Trim().Length > 0) parts.Add(NameKeys[f] + ":" + fields[f].Trim());
            foreach (var p in (other ?? "").Split(';')) if (p.Trim().Length > 0) parts.Add(p.Trim());
            return string.Join(";", parts.ToArray());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
