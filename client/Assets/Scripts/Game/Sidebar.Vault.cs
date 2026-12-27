using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const int VaultFirst = PackFirst + PackMax, VaultMax = 248, VaultRow = 8;
        private static readonly Rect VaultWindow = new Rect(-452f, 38f, 448f, Height - 40f);
        private static readonly Rect VaultList = new Rect(VaultWindow.x + 43.3f, VaultWindow.y + 80f, 396.7f, VaultWindow.height - 90f);
        private const float VaultCell = 47f, VaultSlotSize = 44f, VaultPad = 5f;
        private const float VaultHeaderStep = 19f, VaultNoteStep = 35f;
        private static readonly Rect UpgradePopup = new Rect(VaultWindow.x + (VaultWindow.width - 330f) / 2f, 170f, 330f, 260f);

        private static readonly string[] VaultSorts = { "Custom", "A-Z", "Feed Power", "Type" };
        private static readonly string[] VaultFilterIcons = { null, "icon_filter_weapons", "icon_filter_abilities", "icon_filter_armor",
            "icon_filter_accessory", "icon_filter_consumables", "icon_filter_token", "icon_pet", "white_shiny_item_icon_0" };
        private static readonly string[] VaultKinds = { "Weapon", "Ability", "Armor", "Accessory", "Consumable", "Marks", "Pet", "Shiny", "Other" };
        private static readonly int[] FeedPowerSteps = { 20000, 10000, 5000, 3000, 2500, 1500, 1000, 800, 700, 600, 500, 400, 350, 300, 250,
            200, 150, 100, 75, 50, 25, 20, 15, 10, 5 };
        private const string VaultInfo = "Store any item here for safekeeping. Items kept in your Vault are safe, even if your character dies.";

        private int vaultId = -1, vaultCost = -1, vaultCurrency;
        private int[] vaultItems = new int[0];
        private ItemDataInfo[] vaultData = new ItemDataInfo[0];
        private float vaultScroll;
        private bool upgradeOpen;
        private int vaultSort;
        private readonly bool[] vaultFilter = new bool[9] { true, false, false, false, false, false, false, false, false };
        private bool vaultSearching;
        private string vaultSearch = "";

        private sealed class VaultLine { public string Header, Note; public List<int> Slots; public bool Locked; }
        private readonly List<VaultLine> vaultLines = new List<VaultLine>();

        public void SetVault(VaultContentPacket p)
        {
            vaultId = p.ObjectId;
            vaultItems = p.Items ?? new int[0];
            vaultData = new ItemDataInfo[vaultItems.Length];
            for (int i = 0; i < vaultItems.Length; i++) vaultData[i] = p.Datas != null && i < p.Datas.Length ? ItemDataInfo.Parse(p.Datas[i]) : null;
            vaultCost = p.UpgradeCost;
            vaultCurrency = p.UpgradeCurrency;
        }

        private static bool IsVault(int slot) { return slot >= VaultFirst; }
        public bool VaultOpen { get { return interactive != null && interactive.Id == vaultId && interactive.Info != null && interactive.Info.Class == "VaultContainer"; } }
        private int VaultItem(int n) { return n >= 0 && n < vaultItems.Length ? vaultItems[n] : 0; }
        private ItemDataInfo VaultData(int n) { return n >= 0 && n < vaultData.Length ? vaultData[n] : null; }
        private int VaultUsed() { int used = 0; foreach (int t in vaultItems) if (!Empty(t)) used++; return used; }

        private int FreeVaultSlot()
        {
            for (int n = 0; n < vaultItems.Length && n < VaultMax; n++) if (Empty(vaultItems[n])) return VaultFirst + n;
            return -1;
        }

        public ObjectSlot VaultForgeSlot(int n) { return new ObjectSlot { ObjectId = vaultId, SlotId = (byte)n, ObjectType = (short)VaultItem(n) }; }

        public int VaultSlotCount { get { return vaultItems.Length; } }
        public int VaultItemAt(int n) { return VaultItem(n); }

        private void SetSlotItem(int slot, int item)
        {
            if (IsVault(slot)) { int n = slot - VaultFirst; if (n < vaultItems.Length) vaultItems[n] = item; return; }
            OwnerOf(slot).Stats[SlotStat(IndexIn(slot))] = item;
        }

        private string VaultName(int n) { return ItemNameOf(vaultItems[n]); }
        private ObjectInfo ItemInfoOf(int type) { ObjectInfo o; return data.Objects.TryGetValue(type, out o) ? o : null; }
        private string ItemNameOf(int type) { var o = ItemInfoOf(type); return o == null ? "" : !string.IsNullOrEmpty(o.DisplayId) ? o.DisplayId : o.Id; }
        private static bool HasLabel(ObjectInfo o, string label) { return Array.IndexOf(o.Labels, label) >= 0; }

        private HashSet<int>[] classSlots;

        private int VaultKind(ObjectInfo o)
        {
            if (o == null) return 8;
            if (classSlots == null)
            {
                classSlots = new[] { new HashSet<int>(), new HashSet<int>(), new HashSet<int>(), new HashSet<int>() };
                foreach (var c in data.PlayableClasses())
                    for (int k = 0; k < 4 && k < c.SlotTypes.Length; k++) classSlots[k].Add(c.SlotTypes[k]);
            }
            if (classSlots[1].Contains(o.SlotType)) return 1;
            if (classSlots[3].Contains(o.SlotType)) return 3;
            if (classSlots[2].Contains(o.SlotType)) return 2;
            if (o.Consumable) return 4;
            if (IsPetItem(o)) return 6;
            if (HasLabel(o, "MARK")) return 5;
            if (classSlots[0].Contains(o.SlotType)) return 0;
            return o.IsShiny ? 7 : 8;
        }

        private static bool IsPetItem(ObjectInfo o) { return o.SlotType == 26 || o.PetFood || HasLabel(o, "PETFOOD"); }

        private int FeedPower(int n) { return FeedPowerOf(vaultItems[n]); }
        private int FeedPowerOf(int type) { ItemExtraInfo x; return data.ItemExtras.TryGetValue(type, out x) ? x.FeedPower : 0; }

        private static int FeedGroup(int power)
        {
            int g = 0;
            for (int i = 0; i < FeedPowerSteps.Length; i++) if (power < FeedPowerSteps[i]) g = i;
            return g;
        }

        private bool ChestShows(int type, string search, bool[] filter)
        {
            if (Empty(type)) return false;
            string find = search.Trim();
            if (find.Length > 0 && ItemNameOf(type).IndexOf(find, StringComparison.OrdinalIgnoreCase) < 0) return false;
            return filter == null || FilterTakes(filter, ItemInfoOf(type));
        }

        private bool FilterTakes(bool[] filter, ObjectInfo o)
        {
            if (filter[0]) return true;
            if (o == null) return false;
            int kind = VaultKind(o);
            for (int k = 1; k <= 5; k++) if (filter[k] && kind == k - 1) return true;
            return (filter[6] && kind == 5) || (filter[7] && IsPetItem(o)) || (filter[8] && o.IsShiny);
        }

        private void ClickVaultFilter(int k) { ClickFilter(vaultFilter, k); vaultScroll = 0f; }

        private static void ClickFilter(bool[] filter, int k)
        {
            if (k == 0) { for (int i = 1; i < filter.Length; i++) filter[i] = false; filter[0] = true; }
            else
            {
                filter[k] = !filter[k];
                bool any = false;
                for (int i = 1; i < filter.Length; i++) any |= filter[i];
                filter[0] = !any;
            }
        }

        private static void AddVaultSlots(List<VaultLine> lines, List<int> slots)
        {
            for (int i = 0; i < slots.Count; i += VaultRow)
                lines.Add(new VaultLine { Slots = slots.GetRange(i, Mathf.Min(VaultRow, slots.Count - i)) });
        }

        private void BuildVaultLines()
        {
            BuildChestLines(vaultLines, vaultItems, Mathf.Min(vaultItems.Length, VaultMax), vaultSort, vaultSearch, vaultFilter, vaultCost >= 0);
        }

        private void BuildChestLines(List<VaultLine> lines, int[] items, int count, int sort, string search, bool[] filter, bool locked)
        {
            lines.Clear();
            var shown = new List<int>();
            bool all = filter == null || filter[0];
            bool whole = sort == 0 && all && search.Trim().Length == 0;
            for (int n = 0; n < count; n++) if (whole || ChestShows(items[n], search, filter)) shown.Add(n);
            if (shown.Count == 0 && !whole)
                lines.Add(new VaultLine { Note = search.Trim().Length > 0 ? "No Items with \"" + search.Trim() + "\" found" : "No Items Found" });
            else if (sort == 0)
            {
                if (!all) shown.Reverse();
                AddVaultSlots(lines, shown);
            }
            else
            {
                var names = new Dictionary<int, string>();
                foreach (int n in shown) names[n] = ItemNameOf(items[n]).ToLowerInvariant();
                Func<int, int> order; Func<int, string> header;
                if (sort == 1)
                {
                    order = n => 0;
                    header = n => names[n].Length > 0 ? char.ToUpperInvariant(names[n][0]).ToString() : "?";
                }
                else if (sort == 2)
                {
                    order = n => -FeedPowerOf(items[n]);
                    header = n => "< " + FeedPowerSteps[FeedGroup(FeedPowerOf(items[n]))];
                }
                else
                {
                    order = n => VaultKind(ItemInfoOf(items[n]));
                    header = n => VaultKinds[VaultKind(ItemInfoOf(items[n]))];
                }
                shown.Sort((a, b) =>
                {
                    int c = order(a).CompareTo(order(b));
                    if (c == 0) c = string.Compare(names[a], names[b], StringComparison.InvariantCulture);
                    return c != 0 ? c : a.CompareTo(b);
                });
                var group = new List<int>();
                string current = null;
                foreach (int n in shown)
                {
                    string h = header(n);
                    if (h != current) { AddVaultSlots(lines, group); group.Clear(); lines.Add(new VaultLine { Header = h }); current = h; }
                    group.Add(n);
                }
                AddVaultSlots(lines, group);
            }
            if (locked)
            {
                lines.Add(new VaultLine { Header = "Locked" });
                lines.Add(new VaultLine { Locked = true });
            }
        }

        private static float VaultLineStep(VaultLine l) { return l.Header != null ? VaultHeaderStep : l.Note != null ? VaultNoteStep : VaultCell; }

        private void DrawVaultPanel(float y, GUIStyle text, Vector2 mouse, Event e)
        {
            HudArt.Text(new Rect(6, y + 4, 188, 26), "Vault", 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            HudArt.Text(new Rect(6, y + 30, 188, 20), VaultUsed() + "/" + vaultItems.Length, 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            if (vaultCost < 0) return;
            var b = new Rect(12f, y + 56f, 176f, 30f);
            HudArt.Sliced(b, "button_buy", b.Contains(mouse) ? new Color(0.85f, 0.85f, 0.85f) : Color.white);
            string label = "Upgrade " + vaultCost;
            float tw = HudArt.Width(label, 18f), x = b.center.x - (tw + 26f) / 2f;
            HudArt.Text(new Rect(x, b.y, tw + 2f, b.height - 2f), label, 18f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            HudArt.Draw(new Rect(x + tw + 4f, b.center.y - 11f, 22f, 22f), vaultCurrency == 1 ? "fame_icon" : "gold_icon");
            if (TakePanelKey()) { upgradeOpen = true; AudioManager.Play("button_click"); }
            else if (e.type == EventType.MouseDown && e.button == 0 && b.Contains(mouse)) { upgradeOpen = true; AudioManager.Play("button_click"); e.Use(); }
        }

        private static bool Clicked(Rect r, Vector2 mouse, Event e) { return e.type == EventType.MouseDown && e.button == 0 && r.Contains(mouse); }

        private void DrawVaultWindow(Vector2 mouse, Event e, GUIStyle text)
        {
            var w = VaultWindow;
            Fill(new Rect(w.x + 4f, w.y + 4f, w.width - 8f, w.height - 8f), new Color32(0x33, 0x33, 0x33, 255));
            HudArt.Sliced(w, "side_back");
            HudArt.Text(VaultTitle, "Vault", 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            var info = VaultInfoButton;
            HudArt.Draw(info, "icon_info");
            if (e.type != EventType.Repaint && !upgradeOpen) HandleVaultTopBar(mouse, e);
            DrawVaultTopBar(mouse);
            DrawVaultFilters(mouse, e);

            var list = VaultList;
            HudArt.Sliced(list, "gui_container");
            BuildVaultLines();
            float age = WindowFade.Age("vault");
            bool filling = WindowFade.Filling(age);
            float room = list.height - 2f * VaultPad + 3f, below = 0f;
            int last = vaultLines.Count;
            for (int i = vaultLines.Count - 1; i >= 0 && below + VaultLineStep(vaultLines[i]) <= room; i--) { below += VaultLineStep(vaultLines[i]); last = i; }
            if (list.Contains(mouse) && e.type == EventType.ScrollWheel) { vaultScroll += e.delta.y > 0 ? 1f : -1f; e.Use(); }
            vaultScroll = Mathf.Clamp(vaultScroll, 0f, last);
            var barTrack = new Rect(list.xMax - 10f, list.y + 6f, 5f, list.height - 12f);
            float barH = last > 0 ? barTrack.height * (vaultLines.Count - last) / vaultLines.Count : 0f;
            if (!filling) { vaultScroll = Mathf.Round(ScrollDrag.Update("vault", barTrack, ScrollDrag.Handle(barTrack, barH, Mathf.Floor(vaultScroll), last, true), vaultScroll, last, vaultLines.Count - last, true, mouse)); }
            int first = filling ? vaultLines.Count : (int)vaultScroll;
            float left = list.x + 3f + VaultPad, y = list.y + VaultPad;
            for (int n = 0; n < VaultMax; n++) slotRects[VaultFirst + n] = new Rect(-1000, -1000, 0, 0);
            for (int i = first; i < vaultLines.Count; i++)
            {
                var line = vaultLines[i];
                float step = VaultLineStep(line);
                if (y + step > list.y + VaultPad + room) break;
                if (line.Header != null)
                {
                    HudArt.Sliced(new Rect(left, y, 374f, 16f), "divider");
                    HudArt.Text(new Rect(left, y - 1f, 374f, 16f), line.Header, 14f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                }
                else if (line.Note != null)
                    HudArt.Text(new Rect(left, y - 2f, 374f, 32f), line.Note, 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
                else
                    for (int c = 0; c < VaultRow; c++)
                    {
                        var slot = new Rect(left + c * VaultCell, y, VaultSlotSize, VaultSlotSize);
                        if (line.Locked)
                        {
                            HudArt.Sliced(slot, "slot_off", new Color(1f, 1f, 1f, 0.2f));
                            HudArt.Draw(new Rect(slot.center.x - 12f, slot.center.y - 12f, 24f, 24f), "icon_lock", new Color32(0x66, 0x66, 0x66, 255));
                            if (Clicked(slot, mouse, e) && !upgradeOpen) { upgradeOpen = true; e.Use(); }
                            continue;
                        }
                        if (c >= line.Slots.Count) break;
                        int n = line.Slots[c];
                        slotRects[VaultFirst + n] = slot;
                        HudArt.Sliced(slot, "slot_rarity_1");
                        int item = vaultItems[n];
                        if (Empty(item) || VaultFirst + n == dragSlot) continue;
                        if (Unusable(item)) Fill(new Rect(slot.x + 2, slot.y + 2, slot.width - 4, slot.height - 4), UnusableTint);
                        DrawSlotItem(slot, item, VaultData(n), -1, false);
                    }
                y += step;
            }
            ChestFill(list, age);
            HudArt.Draw(new Rect(list.x + 1f, list.yMax - 17f, list.width - 2f, 16f), "scrollView_gradient_bottom");
            if (last > 0 && !filling)
            {
                float track = list.height - 12f, handle = track * (vaultLines.Count - last) / vaultLines.Count;
                Fill(new Rect(list.xMax - 10f, list.y + 6f + (track - handle) * first / last, 5f, handle), new Color32(0x7B, 0x7B, 0x7B, 255));
            }
            if (upgradeOpen) DrawUpgradePopup(mouse, e);
            else if (info.Contains(mouse)) DrawVaultTip(VaultInfo, mouse, 260f);
        }

        private static readonly Rect VaultTitle = new Rect(VaultWindow.x + (VaultWindow.width - 240f) / 2f, VaultWindow.y + 7f, 240f, 36f);
        private static readonly Rect VaultInfoButton = new Rect(VaultTitle.x + 297.2f - 15.4f, VaultTitle.center.y - 2.61f - 15.4f, 30.79f, 30.79f);

        private static readonly Rect VaultSortBar = new Rect(VaultWindow.x + 8f, VaultWindow.y + 48f, VaultWindow.width - 16f, 28f);
        private static Rect VaultTab(int i) { return VaultTab(i, VaultSortBar.y); }
        private static Rect VaultTab(int i, float barY) { float tw = 402f / VaultSorts.Length; return new Rect(VaultSortBar.x + 2f + i * tw, barY + 2f, tw, 24f); }
        private static readonly Rect VaultSearchButton = new Rect(VaultWindow.x + 0.89f * VaultWindow.width + 10f + 1f, VaultSortBar.y + 3f, 22f, 22f);
        private static readonly Rect VaultSearchField = new Rect(VaultSortBar.x + 2f, VaultSortBar.y + 2f, 402f, 24f);
        private static Rect VaultSearchCancel { get { return new Rect(VaultSearchField.xMax - 22f, VaultSearchField.y + 2f, 20f, 20f); } }

        private void HandleVaultTopBar(Vector2 mouse, Event e) { HandleChestTopBar(mouse, e, ref vaultSearching, ref vaultSearch, ref vaultSort, ref vaultScroll); }

        private void HandleChestTopBar(Vector2 mouse, Event e, ref bool searching, ref string search, ref int sort, ref float scroll)
        {
            if (Clicked(VaultSearchButton, mouse, e))
            {
                searching = !searching;
                if (!searching) search = "";
                scroll = 0f; AudioManager.Play("button_click"); e.Use();
                return;
            }
            if (searching)
            {
                if (Clicked(VaultSearchCancel, mouse, e)) { searching = false; search = ""; scroll = 0f; e.Use(); return; }
                string was = search;
                TypeInto(e, ref search, 30, null, false);
                if (search != was) scroll = 0f;
                return;
            }
            for (int i = 0; i < VaultSorts.Length; i++)
                if (Clicked(VaultTab(i), mouse, e)) { sort = i; scroll = 0f; e.Use(); }
        }

        private void DrawVaultTopBar(Vector2 mouse) { DrawChestTopBar(mouse, vaultSearching, vaultSearch, vaultSort); }

        private void DrawChestTopBar(Vector2 mouse, bool searching, string search, int sort)
        {
            HudArt.Sliced(VaultSortBar, "options_field_02", new Color32(0xBF, 0xBF, 0xBF, 255));
            if (searching)
            {
                var f = VaultSearchField;
                HudArt.Sliced(f, "options_field_02", new Color32(0x66, 0x66, 0x66, 255));
                bool none = search.Length == 0;
                HudArt.Text(new Rect(f.x + 10f, f.y, f.width - 40f, f.height), none ? "Search Item" : WithCaret(search), 16f,
                    none ? new Color32(0x9D, 0x9D, 0x9D, 255) : Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                HudArt.Draw(VaultSearchCancel, "icon_decline");
            }
            else DrawSortTabs(VaultSortBar.y, sort, mouse);
            var s = VaultSearchButton;
            HudArt.Draw(new Rect(s.x + 1f, s.y + 1f, 20f, 20f), "icon_search");
        }

        private static void DrawSortTabs(float y, int sort, Vector2 mouse)
        {
            for (int i = 0; i < VaultSorts.Length; i++)
            {
                var t = VaultTab(i, y);
                HudArt.Sliced(t, i == 0 ? "options_field_02_left" : i == VaultSorts.Length - 1 ? "options_field_02_right" : "options_field_02_center", new Color32(0x66, 0x66, 0x66, 255));
                var inner = new Rect(t.x + 1.5f, t.y + 2f, t.width - 3f, t.height - 4f);
                if (i == sort) HudArt.Sliced(inner, "options_field_02");
                else if (t.Contains(mouse)) HudArt.Sliced(inner, "options_field_02", new Color(1f, 1f, 1f, 0.4f));
                HudArt.Text(t, VaultSorts[i], 16f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            }
        }

        private void DrawVaultFilters(Vector2 mouse, Event e)
        {
            if (DrawFilterColumn(VaultWindow.y + 80f, vaultFilter, mouse, upgradeOpen ? IdleEvent : e, out int k)) ClickVaultFilter(k);
        }

        private static bool DrawFilterColumn(float y, bool[] filter, Vector2 mouse, Event e, out int clicked)
        {
            var w = VaultWindow;
            clicked = -1;
            HudArt.Sliced(new Rect(w.x + 8f, y, 38f, 288.73f), "side_sidebar", new Color32(0x24, 0x22, 0x22, 255));
            for (int k = 0; k < VaultFilterIcons.Length; k++)
            {
                var r = k == 0 ? new Rect(w.x + 14f, y + 4.5f, 26f, 18f) : new Rect(w.x + 13f, y + 28f + (k - 1) * 31.7f, 28f, 28f);
                bool on = filter[k];
                HudArt.Sliced(r, "options_field_02", on ? Color.white : r.Contains(mouse) ? new Color(0.75f, 0.75f, 0.75f) : new Color(0.55f, 0.55f, 0.55f));
                Color ink = on ? Color.white : new Color32(0xB4, 0xB4, 0xB4, 255);
                if (k == 0) HudArt.Text(r, "All", 16f, ink, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
                else
                {
                    float size = k == 8 ? 15f : 20f;
                    HudArt.Draw(new Rect(r.center.x - size / 2f, r.center.y - size / 2f, size, size), VaultFilterIcons[k], ink);
                }
                if (Clicked(r, mouse, e)) { clicked = k; e.Use(); }
            }
            return clicked >= 0;
        }

        private void DrawVaultTip(string label, Vector2 mouse, float wrap = 0f)
        {
            var lines = new List<string>();
            if (wrap <= 0f) lines.Add(label);
            else
            {
                string line = "";
                foreach (var word in label.Split(' '))
                {
                    string next = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && HudArt.Width(next, 18f) > wrap) { lines.Add(line); line = word; }
                    else line = next;
                }
                lines.Add(line);
            }
            float tw = 0f;
            foreach (var l in lines) tw = Mathf.Max(tw, HudArt.Width(l, 18f));
            var r = new Rect(mouse.x + 14f, mouse.y - 17f, tw + 32f, 12f + lines.Count * 22f);
            float minX = -(UnityEngine.Screen.width - Width * Scale) / Scale + 8f;
            if (r.xMax > Width - 8f) r.x = mouse.x - 14f - r.width;
            r.x =Mathf.Clamp(r.x, minX, Mathf.Max(minX, Width - r.width - 8f));
            r.y = Mathf.Clamp(r.y, 8f, Height - r.height - 8f);
            Fill(r, new Color32(0x1F, 0x1F, 0x21, 255));
            for (int i = 0; i < lines.Count; i++)
                HudArt.Text(new Rect(r.x + 16f, r.y + 6f + i * 22f, tw + 4f, 22f), lines[i], 18f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            TooltipFrame(r);
        }

        private static void DrawAddStorage(Rect p, string title, string text, int now, int after, int price, bool fame, Vector2 mouse, out Rect buy, out Rect close)
        {
            PopupBase(p, title);
            HudArt.Text(new Rect(p.x + 20f, p.y + 43f + 109.2f, p.width - 40f, 60f), text, 18f, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
            var row = new Rect(p.x + 20f, p.y + p.height / 2f + 9.2f - 16f, p.width - 40f, 32f);
            HudArt.Sliced(row, "attributes_stats_list");
            HudArt.Text(new Rect(row.center.x - 12f - 90f, row.y + 3f, 90f, 25f), now.ToString(), 24f, new Color32(0xB4, 0xB4, 0xB4, 255), TextAnchor.MiddleRight, HudArt.Look.Plain);
            var arrow = HudArt.Texture("button_arrow_on");
            if (arrow != null) GuiBatch.DrawTextureRotated(new Rect(row.center.x - 6f, row.center.y - 3f, 12f, 6f), arrow, 90f, GUI.matrix.MultiplyPoint3x4(row.center));
            HudArt.Text(new Rect(row.center.x + 12f, row.y + 3f, 90f, 25f), after.ToString(), 20f, new Color32(0x80, 0xFF, 0x00, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain);

            buy = new Rect(p.center.x - 60f, p.yMax - 35f - 16f, 120f, 32f);
            HudArt.Sliced(buy, "button_buy", buy.Contains(mouse) ? new Color(0.85f, 0.85f, 0.85f) : Color.white);
            HudArt.Text(new Rect(buy.x - 10f, buy.y, buy.width, buy.height), price.ToString(), 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            HudArt.Draw(new Rect(buy.center.x + 14f, buy.y + 4f, 24f, 24f), fame ? "fame_icon" : "gold_icon");
            close = new Rect(p.xMax - 22f - 14f, p.y + 22f - 15f, 27.33f, 30f);
            HudArt.Sliced(close, "button_red");
            HudArt.Text(close, "X", 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
        }

        private void DrawUpgradePopup(Vector2 mouse, Event e)
        {
            var p = UpgradePopup;
            Rect buy, close;
            DrawAddStorage(p, "Upgrade Vault", "Upgrade your Vault Storage to store more items", vaultItems.Length, vaultItems.Length + VaultRow, vaultCost, vaultCurrency == 1, mouse, out buy, out close);

            if (e.type != EventType.MouseDown || e.button != 0 || !p.Contains(mouse)) return;
            if (buy.Contains(mouse)) { host.Send(new BuyPacket { ObjectId = vaultId }); upgradeOpen = false; AudioManager.Play("button_click"); }
            else if (close.Contains(mouse)) { upgradeOpen = false; AudioManager.Click(); }
            e.Use();
        }

    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
