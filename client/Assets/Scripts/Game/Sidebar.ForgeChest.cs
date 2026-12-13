using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static Rect ForgeChestList => new Rect(VaultWindow.x + 8f, VaultWindow.y + 80f, VaultWindow.width - 16f, VaultWindow.height - 90f);
        private const float ForgeChestInset = 23f;
        private const string ForgeChestTitle = "Materials Storage";
        private const string ForgeChestInfo = "Store forge materials here for safekeeping, including Marks, Ores, Tokens, Shards, and Artifacts. Items in your Forge Storage Chest are not lost if your character dies.";
        private const string ForgeStoreLabel = "FORGESTORE";

        private int forgeChestId = -1;
        private int[] forgeChestItems = new int[0];
        private ItemDataInfo[] forgeChestData = new ItemDataInfo[0];
        private int forgeChestDrag = -1;
        private int forgeChestCost = -1;
        private bool forgeUpgradeOpen;
        private int matSort;
        private bool matSearching;
        private string matSearch = "";
        private float matScroll;
        private readonly List<VaultLine> matLines = new List<VaultLine>();

        public void SetForgeChest(ForgeChestContentPacket p)
        {
            forgeChestId = p.ObjectId;
            forgeChestItems = p.Items ?? new int[0];
            forgeChestData = new ItemDataInfo[forgeChestItems.Length];
            for (int i = 0; i < forgeChestItems.Length; i++) forgeChestData[i] = p.Datas != null && i < p.Datas.Length ? ItemDataInfo.Parse(p.Datas[i]) : null;
            if (forgeChestDrag >= forgeChestItems.Length) forgeChestDrag = -1;
            forgeChestCost = p.UpgradeCost;
            if (forgeChestCost < 0) forgeUpgradeOpen = false;
        }

        public bool ForgeChestOpen { get { return interactive != null && interactive.Id == forgeChestId && interactive.Info != null && interactive.Info.Class == "VaultForgeContainer"; } }

        private int ForgeChestUsed() { int used = 0; foreach (int t in forgeChestItems) if (!Empty(t)) used++; return used; }

        private bool ForgeStorable(int item) { ObjectInfo o; return data.Objects.TryGetValue(item, out o) && HasLabel(o, ForgeStoreLabel); }

        private void DrawForgeChestPanel(float y, Vector2 mouse, Event e)
        {
            HudArt.Text(new Rect(6, y + 4, 188, 26), ForgeChestTitle, 22f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            HudArt.Text(new Rect(6, y + 30, 188, 20), ForgeChestUsed() + "/" + forgeChestItems.Length, 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            if (forgeChestCost < 0) return;
            var b = new Rect(12f, y + 56f, 176f, 30f);
            HudArt.Sliced(b, "button_buy", b.Contains(mouse) ? new Color(0.85f, 0.85f, 0.85f) : Color.white);
            string label = "Upgrade " + forgeChestCost;
            float tw = HudArt.Width(label, 18f), x = b.center.x - (tw + 26f) / 2f;
            HudArt.Text(new Rect(x, b.y, tw + 2f, b.height - 2f), label, 18f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            HudArt.Draw(new Rect(x + tw + 4f, b.center.y - 11f, 22f, 22f), "gold_icon");
            if (TakePanelKey()) { forgeUpgradeOpen = true; AudioManager.Play("button_click"); }
            else if (e.type == EventType.MouseDown && e.button == 0 && b.Contains(mouse)) { forgeUpgradeOpen = true; AudioManager.Play("button_click"); e.Use(); }
        }

        private void DrawForgeUpgradePopup(Vector2 mouse, Event e)
        {
            var p = UpgradePopup;
            HudArt.Sliced(new Rect(p.x + 2f, p.y + 2f, p.width - 4f, 42f), "popup_back_top");
            HudArt.Sliced(new Rect(p.x, p.y + 43f, p.width, p.height - 43f), "popup_back_bottom");
            HudArt.Text(new Rect(p.x, p.y + 8f, p.width, 32f), "Upgrade Storage", 32f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 20f);
            HudArt.Text(new Rect(p.x + 20f, p.y + 100f, p.width - 40f, 40f), "Upgrade your Material Storage to store more items", 18f, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
            var row = new Rect(p.x + 20f, p.y + p.height / 2f + 9.2f - 16f + 40f, p.width - 40f, 32f);
            HudArt.Sliced(row, "attributes_stats_list");
            int now = forgeChestItems.Length, after = Mathf.Min(data.ForgeSettings.ChestSlotsMax, now + data.ForgeSettings.ChestUpgradeSlots);
            HudArt.Text(new Rect(row.center.x - 12f - 90f, row.y + 3f, 90f, 25f), now.ToString(), 24f, new Color32(0xB4, 0xB4, 0xB4, 255), TextAnchor.MiddleRight, HudArt.Look.Plain);
            HudArt.Text(new Rect(row.center.x - 6f, row.y + 13f, 12f, 6f), ">", 16f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            HudArt.Text(new Rect(row.center.x + 12f, row.y + 3f, 90f, 25f), after.ToString(), 20f, new Color32(0x80, 0xFF, 0x00, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain);

            var buy = new Rect(p.center.x - 60f, p.yMax - 35f - 16f, 120f, 32f);
            HudArt.Sliced(buy, "button_buy", buy.Contains(mouse) ? new Color(0.85f, 0.85f, 0.85f) : Color.white);
            HudArt.Text(new Rect(buy.x - 10f, buy.y, buy.width, buy.height), forgeChestCost.ToString(), 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            HudArt.Draw(new Rect(buy.center.x + 14f, buy.y + 4f, 24f, 24f), "gold_icon");
            var close = new Rect(p.xMax - 22f - 14f, p.y + 22f - 15f, 27.33f, 30f);
            HudArt.Sliced(close, "button_red");
            HudArt.Text(close, "X", 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);

            if (e.type != EventType.MouseDown || e.button != 0 || !p.Contains(mouse)) return;
            if (buy.Contains(mouse)) { host.Send(new BuyPacket { ObjectId = forgeChestId }); forgeUpgradeOpen = false; AudioManager.Play("button_click"); }
            else if (close.Contains(mouse)) { forgeUpgradeOpen = false; AudioManager.Click(); }
            e.Use();
        }

        private Rect[] forgeChestRects = new Rect[0];

        private int ForgeChestAt(Vector2 mouse)
        {
            if (!ForgeChestList.Contains(mouse) || forgeUpgradeOpen) return -1;
            for (int n = 0; n < forgeChestRects.Length; n++) if (forgeChestRects[n].Contains(mouse)) return n;
            return -1;
        }

        private int FreeForgeChestSlot() { for (int n = 0; n < forgeChestItems.Length; n++) if (Empty(forgeChestItems[n])) return n; return -1; }

        private ObjectSlot ForgeChestRef(int n) { return new ObjectSlot { ObjectId = forgeChestId, SlotId = (byte)n, ObjectType = (short)forgeChestItems[n] }; }

        private void SwapForgeChest(Vector2 myPos, int n, int slot, bool intoChest)
        {
            if (!SwapAllowed()) return;
            var chest = ForgeChestRef(n);
            host.Send(new InvSwapPacket { Time = host.NowMs, Position = new Position(myPos.x, myPos.y), From = intoChest ? MakeSlot(slot) : chest, To = intoChest ? chest : MakeSlot(slot) });
            ForgetUse(slot, -1);
            int carried = ItemAt(slot);
            SetSlotItem(slot, forgeChestItems[n]);
            forgeChestItems[n] = Empty(carried) ? -1 : carried;
            AudioManager.Play("inventory_move_item");
        }

        private bool DropOnForgeChest(WorldObject me, Vector2 myPos, Vector2 mouse, int dragged)
        {
            if (!ForgeChestOpen || !VaultWindow.Contains(mouse)) return false;
            int over = ForgeChestAt(mouse), to = over >= 0 && Empty(forgeChestItems[over]) ? over : FreeForgeChestSlot();
            if (IsCarried(dragged) && ForgeStorable(ItemAt(dragged)) && to >= 0) SwapForgeChest(myPos, to, dragged, true);
            else AudioManager.Play("error");
            return true;
        }

        private void DrawForgeChest(WorldObject me, Vector2 myPos, Vector2 mouse, Event e, GUIStyle text)
        {
            if (!ForgeChestOpen) { forgeChestDrag = -1; forgeUpgradeOpen = matSearching = false; matSearch = ""; matScroll = 0f; return; }
            var w = VaultWindow;
            Fill(new Rect(w.x + 4f, w.y + 4f, w.width - 8f, w.height - 8f), new Color32(0x33, 0x33, 0x33, 255));
            HudArt.Sliced(w, "side_back");
            HudArt.Text(VaultTitle, ForgeChestTitle, 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            var info = VaultInfoButton;
            HudArt.Draw(info, "icon_info");
            if (e.type != EventType.Repaint && !forgeUpgradeOpen && forgeChestDrag < 0) HandleChestTopBar(mouse, e, ref matSearching, ref matSearch, ref matSort, ref matScroll);
            DrawChestTopBar(mouse, matSearching, matSearch, matSort);

            var list = ForgeChestList;
            HudArt.Sliced(list, "gui_container");
            float age = WindowFade.Age("materials");
            bool filling = WindowFade.Filling(age);
            BuildChestLines(matLines, forgeChestItems, forgeChestItems.Length, matSort, matSearch, null, forgeChestCost >= 0);
            float room = list.height - 2f * VaultPad + 3f, below = 0f;
            int last = matLines.Count;
            for (int i = matLines.Count - 1; i >= 0 && below + VaultLineStep(matLines[i]) <= room; i--) { below += VaultLineStep(matLines[i]); last = i; }
            if (list.Contains(mouse) && e.type == EventType.ScrollWheel && !forgeUpgradeOpen) { matScroll += e.delta.y > 0 ? 1f : -1f; e.Use(); }
            matScroll = Mathf.Clamp(matScroll, 0f, last);
            var barTrack = new Rect(list.xMax - 10f, list.y + 6f, 5f, list.height - 12f);
            float barH = last > 0 ? barTrack.height * (matLines.Count - last) / matLines.Count : 0f;
            if (!forgeUpgradeOpen) { matScroll = Mathf.Round(ScrollDrag.Update("forgechest", barTrack, ScrollDrag.Handle(barTrack, barH, Mathf.Floor(matScroll), last, true), matScroll, last, matLines.Count - last, true, mouse)); }
            int first = (int)matScroll;
            if (forgeChestRects.Length != forgeChestItems.Length) forgeChestRects = new Rect[forgeChestItems.Length];
            for (int n = 0; n < forgeChestRects.Length; n++) forgeChestRects[n] = new Rect(-1000, -1000, 0, 0);
            float content = list.x + 3f, left = content + ForgeChestInset, y = list.y + VaultPad;
            for (int i = filling ? matLines.Count : first; i < matLines.Count; i++)
            {
                var line = matLines[i];
                float step = VaultLineStep(line);
                if (y + step > list.y + VaultPad + room) break;
                if (line.Header != null)
                {
                    HudArt.Sliced(new Rect(content + 5f, y, 409f, 16f), "divider");
                    HudArt.Text(new Rect(content + 5f, y - 1f, 409f, 16f), line.Header, 14f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                }
                else if (line.Note != null)
                    HudArt.Text(new Rect(content + 5f, y - 2f, 409f, 32f), line.Note, 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
                else
                    for (int c = 0; c < VaultRow; c++)
                    {
                        var slot = new Rect(left + c * VaultCell, y, VaultSlotSize, VaultSlotSize);
                        if (line.Locked)
                        {
                            HudArt.Sliced(slot, "slot_off", new Color(1f, 1f, 1f, 0.2f));
                            HudArt.Draw(new Rect(slot.center.x - 12f, slot.center.y - 12f, 24f, 24f), "icon_lock", new Color32(0x66, 0x66, 0x66, 255));
                            if (Clicked(slot, mouse, e) && !forgeUpgradeOpen) { forgeUpgradeOpen = true; e.Use(); }
                            continue;
                        }
                        if (c >= line.Slots.Count) break;
                        int n = line.Slots[c];
                        forgeChestRects[n] = slot;
                        HudArt.Sliced(slot, "slot_rarity_1");
                        if (n == forgeChestDrag || Empty(forgeChestItems[n])) continue;
                        DrawSlotItem(slot, forgeChestItems[n], forgeChestData[n], -1, false);
                    }
                y += step;
            }
            ChestFill(list, age);
            HudArt.Draw(new Rect(list.x + 1f, list.yMax - 17f, list.width - 2f, 16f), "scrollView_gradient_bottom");
            if (last > 0)
            {
                float track = list.height - 12f, handle = track * (matLines.Count - last) / matLines.Count;
                Fill(new Rect(list.xMax - 10f, list.y + 6f + (track - handle) * first / last, 5f, handle), new Color32(0x7B, 0x7B, 0x7B, 255));
            }

            int over = filling ? -1 : ForgeChestAt(mouse);
            bool full = over >= 0 && !Empty(forgeChestItems[over]);
            if (e.type == EventType.MouseDown && e.button == 0 && full && dragSlot < 0 && dragQuick < 0)
            {
                bool shift = e.shift || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if ((e.clickCount >= 2 && Options.Bool("contextualClick", true)) || shift)
                {
                    int to = FreeCarriedSlot(me);
                    if (to >= 0) SwapForgeChest(myPos, over, to, false);
                    else AudioManager.Play("error");
                    forgeChestDrag = -1;
                }
                else { forgeChestDrag = over; AudioManager.QuietClick = true; }
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && forgeChestDrag >= 0)
            {
                int target = SlotAt(mouse), into = ForgeChestAt(mouse);
                if (IsCarried(target) && (Empty(ItemAt(target)) || ForgeStorable(ItemAt(target)))) SwapForgeChest(myPos, forgeChestDrag, target, false);
                else if (target < 0 && InventoryBox.Contains(mouse) && FreeCarriedSlot(me) >= 0) SwapForgeChest(myPos, forgeChestDrag, FreeCarriedSlot(me), false);
                else if (into >= 0 && into != forgeChestDrag)
                {
                    host.Send(new InvSwapPacket { Time = host.NowMs, Position = new Position(myPos.x, myPos.y), From = ForgeChestRef(forgeChestDrag), To = ForgeChestRef(into) });
                    int t = forgeChestItems[into]; forgeChestItems[into] = forgeChestItems[forgeChestDrag]; forgeChestItems[forgeChestDrag] = t;
                    AudioManager.Play("inventory_move_item");
                }
                else if (into < 0 && (target >= 0 || mouse.x >= 0)) AudioManager.Play("error");
                forgeChestDrag = -1;
                e.Use();
            }

            if (forgeUpgradeOpen) { DrawForgeUpgradePopup(mouse, e); KeyboardMouseInput.Dragging = true; return; }
            if (forgeChestDrag >= 0) Icon(new Rect(mouse.x - 24, mouse.y - 24, 48, 48), forgeChestItems[forgeChestDrag], forgeChestData[forgeChestDrag], -1, false);
            else if (full) DrawItemTooltip(forgeChestItems[over], forgeChestData[over], mouse, text);
            else if (over >= 0) DrawVaultTip("Empty item Slot", mouse);
            else if (info.Contains(mouse)) DrawVaultTip(ForgeChestInfo, mouse, 260f);
            if (forgeChestDrag >= 0 || w.Contains(mouse)) KeyboardMouseInput.Dragging = true;
        }

    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
