using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static Rect GiveList { get { return new Rect(VaultList.x, VaultList.y, VaultList.width, VaultList.height - 22f); } }
        private static Rect GiveSearchField { get { return new Rect(VaultWindow.x + 172f, VaultWindow.y + 11f, 218f, 28f); } }
        private static Rect GiveClose { get { return new Rect(VaultWindow.xMax - 46f, VaultWindow.y + 10f, 27.33f, 30f); } }

        private bool giveOpen;
        private string giveSearch = "", giveShown;
        private int giveSort, giveShownSort = -1;
        private readonly bool[] giveFilter = new bool[9] { true, false, false, false, false, false, false, false, false };
        private string giveShownFilter;
        private List<GiveEntry> giveAll;
        private readonly List<GiveEntry> giveResults = new List<GiveEntry>();
        private readonly List<VaultLine> giveLines = new List<VaultLine>();
        private string giveCount = "";
        private float giveScroll;

        public void OpenGive()
        {
            giveOpen = true; giveSearch = ""; giveShown = null; giveScroll = 0f;
        }

        private static readonly string[] SlotNames =
        {
            "", "Sword", "Dagger", "Bow", "Tome", "Shield", "Leather Armor", "Heavy Armor", "Wand", "Ring", "Item", "Spell", "Seal", "Cloak", "Robe", "Quiver",
            "Helm", "Staff", "Poison", "Skull", "Trap", "Orb", "Prism", "Scepter", "Katana", "Star", "Pet Egg", "Wakizashi", "Lute", "Mace", "Sheath", "Sigil"
        };

        internal static string SlotName(int slot) { return slot > 0 && slot < SlotNames.Length ? SlotNames[slot] : "Slot " + slot; }

        internal static string GiveLabel(ObjectInfo o)
        {
            string kind = o.SlotType > 0 && o.SlotType != 10 ? SlotName(o.SlotType) : o.Consumable ? "Consumable" : "Item";
            return "0x" + o.Type.ToString("x") + " " + kind + (o.SlotType > 0 && o.SlotType != 10 ? " " + TierBadge(o) : "");
        }

        private sealed class GiveEntry
        {
            public ObjectInfo Item;
            public string Shown, Lower, Hex;
            public int FeedPower, Kind;
        }

        private void BuildGiveList()
        {
            giveAll = new List<GiveEntry>();
            foreach (var o in data.Objects.Values)
            {
                if (!o.IsItem) continue;
                string shown = !string.IsNullOrEmpty(o.DisplayId) ? o.DisplayId : o.Id;
                ItemExtraInfo x;
                giveAll.Add(new GiveEntry { Item = o, Shown = shown, Lower = shown.ToLowerInvariant(), Hex = "0x" + o.Type.ToString("x"),
                    FeedPower = data.ItemExtras.TryGetValue(o.Type, out x) ? x.FeedPower : 0, Kind = VaultKind(o) });
            }
            giveAll.Sort((a, b) => string.Compare(a.Lower, b.Lower, StringComparison.InvariantCulture));
        }

        private void SearchGive()
        {
            if (giveAll == null) BuildGiveList();
            giveShown = giveSearch; giveShownSort = giveSort; giveShownFilter = GiveFilterKey();
            giveResults.Clear();
            giveScroll = 0f;
            string find = giveSearch.Trim();
            bool hex = find.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
            if (hex) find = "0x" + find.Substring(2).TrimStart('0');
            foreach (var g in giveAll)
            {
                if (find.Length == 0 || g.Shown.IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0 || g.Item.Id.IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0
                    || (hex && g.Hex.StartsWith(find, StringComparison.OrdinalIgnoreCase)))
                    if (FilterTakes(giveFilter, g.Item)) giveResults.Add(g);
            }
            if (giveSort == 2) StableSort(giveResults, (a, b) => b.FeedPower.CompareTo(a.FeedPower));
            else if (giveSort == 3) StableSort(giveResults, (a, b) => a.Kind.CompareTo(b.Kind));
            if (hex)
            {
                int exact = giveResults.FindIndex(g => string.Equals(g.Hex, find, StringComparison.OrdinalIgnoreCase));
                if (exact > 0) { var g = giveResults[exact]; giveResults.RemoveAt(exact); giveResults.Insert(0, g); }
            }
            giveLines.Clear();
            string current = null;
            var row = new List<int>();
            for (int i = 0; i < giveResults.Count; i++)
            {
                string h = GiveHeader(giveResults[i]);
                if (h != current || row.Count == VaultRow)
                {
                    if (row.Count > 0) giveLines.Add(new VaultLine { Slots = row });
                    row = new List<int>();
                    if (h != current) { giveLines.Add(new VaultLine { Header = h }); current = h; }
                }
                row.Add(i);
            }
            if (row.Count > 0) giveLines.Add(new VaultLine { Slots = row });
            if (giveResults.Count == 0) giveLines.Add(new VaultLine { Note = find.Length > 0 ? "No Items with \"" + find + "\" found" : "No Items Found" });
            giveCount = giveResults.Count.ToString("#,0") + (giveResults.Count == 1 ? " item" : " items");
        }

        private static void StableSort(List<GiveEntry> list, Comparison<GiveEntry> by)
        {
            var order = new Dictionary<GiveEntry, int>(list.Count);
            for (int i = 0; i < list.Count; i++) order[list[i]] = i;
            list.Sort((a, b) => { int c = by(a, b); return c != 0 ? c : order[a].CompareTo(order[b]); });
        }

        private string GiveHeader(GiveEntry g)
        {
            switch (giveSort)
            {
                case 1: return g.Lower.Length > 0 ? char.ToUpperInvariant(g.Lower[0]).ToString() : "?";
                case 2: return g.FeedPower <= 0 ? "No Feed Power" : g.FeedPower >= FeedPowerSteps[0] ? FeedPowerSteps[0] + " or more" : "< " + FeedPowerSteps[FeedGroup(g.FeedPower)];
                case 3: return VaultKinds[g.Kind];
                default: return null;
            }
        }

        private string GiveFilterKey() { var k = new char[giveFilter.Length]; for (int i = 0; i < k.Length; i++) k[i] = giveFilter[i] ? '1' : '0'; return new string(k); }

        private void DrawGive(GUIStyle text, Vector2 mouse, Event e)
        {
            if (giveShown != giveSearch || giveShownSort != giveSort || giveShownFilter != GiveFilterKey()) SearchGive();
            var w = VaultWindow;
            Fill(new Rect(w.x + 4f, w.y + 4f, w.width - 8f, w.height - 8f), new Color32(0x33, 0x33, 0x33, 255));
            HudArt.Sliced(w, "side_back");
            HudArt.Text(new Rect(w.x + 18f, w.y + 7f, 150f, 36f), "Give Item", 25f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            var f = GiveSearchField;
            HudArt.Sliced(f, "options_field_02", new Color32(0x66, 0x66, 0x66, 255));
            bool none = giveSearch.Length == 0;
            HudArt.Text(new Rect(f.x + 10f, f.y, f.width - 36f, f.height), none ? "Search Item" : WithCaret(giveSearch), 16f,
                none ? new Color32(0x9D, 0x9D, 0x9D, 255) : Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            HudArt.Draw(new Rect(f.xMax - 25f, f.y + 4f, 20f, 20f), none ? "icon_search" : "icon_decline");
            if (!none && Clicked(new Rect(f.xMax - 25f, f.y + 4f, 20f, 20f), mouse, e)) { giveSearch = ""; e.Use(); }
            HudArt.Sliced(GiveClose, "button_red");
            HudArt.Text(GiveClose, "X", 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            bool close = Clicked(GiveClose, mouse, e);
            if (close) AudioManager.Click();

            HudArt.Sliced(VaultSortBar, "options_field_02", new Color32(0xBF, 0xBF, 0xBF, 255));
            DrawSortTabs(VaultSortBar.y, giveSort, mouse);
            for (int i = 0; i < VaultSorts.Length; i++)
                if (Clicked(VaultTab(i), mouse, e)) { giveSort = i; e.Use(); }
            if (DrawFilterColumn(w.y + 80f, giveFilter, mouse, e, out int k)) ClickFilter(giveFilter, k);

            var list = GiveList;
            HudArt.Sliced(list, "gui_container");
            float room = list.height - 2f * VaultPad + 3f, below = 0f;
            int last = giveLines.Count;
            for (int i = giveLines.Count - 1; i >= 0 && below + VaultLineStep(giveLines[i]) <= room; i--) { below += VaultLineStep(giveLines[i]); last = i; }
            if (list.Contains(mouse) && e.type == EventType.ScrollWheel) { giveScroll += e.delta.y > 0 ? 3f : -3f; e.Use(); }
            giveScroll = Mathf.Clamp(giveScroll, 0f, last);
            int first = (int)giveScroll;
            float left = list.x + 3f + VaultPad, y = list.y + VaultPad;
            GiveEntry hover = null;
            int shownLines = 0;
            for (int i = first; i < giveLines.Count; i++)
            {
                var line = giveLines[i];
                float step = VaultLineStep(line);
                if (y + step > list.y + VaultPad + room) break;
                shownLines++;
                if (line.Header != null)
                {
                    HudArt.Sliced(new Rect(left, y, 374f, 16f), "divider");
                    HudArt.Text(new Rect(left, y - 1f, 374f, 16f), line.Header, 14f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                }
                else if (line.Note != null)
                    HudArt.Text(new Rect(left, y - 2f, 374f, 32f), line.Note, 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
                else
                    for (int c = 0; c < line.Slots.Count; c++)
                    {
                        var slot = new Rect(left + c * VaultCell, y, VaultSlotSize, VaultSlotSize);
                        var g = giveResults[line.Slots[c]];
                        HudArt.Sliced(slot, "slot_rarity_1", slot.Contains(mouse) ? new Color(1f, 0.85f, 0.4f) : Color.white);
                        DrawSlotItem(slot, g.Item.Type, null, -1, false);
                        if (!slot.Contains(mouse)) continue;
                        hover = g;
                        if (Clicked(slot, mouse, e)) { ChooseGive(g.Item); e.Use(); }
                    }
                y += step;
            }
            HudArt.Draw(new Rect(list.x + 1f, list.yMax - 17f, list.width - 2f, 16f), "scrollView_gradient_bottom");
            if (last > 0)
            {
                var barTrack = new Rect(list.xMax - 10f, list.y + 6f, 5f, list.height - 12f);
                float handle = Mathf.Max(12f, barTrack.height * shownLines / giveLines.Count);
                giveScroll = Mathf.Round(ScrollDrag.Update("give", barTrack, ScrollDrag.Handle(barTrack, handle, first, last, true), giveScroll, last, Mathf.Max(1, shownLines), true, mouse));
                Fill(ScrollDrag.Handle(barTrack, handle, first, last, true), new Color32(0x7B, 0x7B, 0x7B, 255));
            }
            var foot = new Rect(list.x + 4f, list.yMax + 2f, list.width - 8f, 18f);
            HudArt.Text(foot, giveCount, 14f, new Color32(0xB4, 0xB4, 0xB4, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain);
            if (hover != null)
                HudArt.Text(foot, GiveLabel(hover.Item) + (hover.FeedPower > 0 ? "  Feed Power " + hover.FeedPower : ""), 14f,
                    new Color32(0xB4, 0xB4, 0xB4, 255), TextAnchor.MiddleRight, HudArt.Look.Plain);

            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { close = true; e.Use(); }
            else if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.PageUp || e.keyCode == KeyCode.PageDown))
            { giveScroll += (e.keyCode == KeyCode.PageDown ? 1 : -1) * Mathf.Max(1, shownLines - 1); e.Use(); }
            else TypeInto(e, ref giveSearch, 40, null, false);
            if (close) { giveOpen = false; e.Use(); return; }
            if (hover != null) DrawItemTooltip(hover.Item.Type, null, mouse, text);
        }

        private void ChooseGive(ObjectInfo item)
        {
            host.Send(new GiveItemPacket { ItemType = item.Type });
        }

    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
