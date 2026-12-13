using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const string GiftInfo = "This chest is where you'll find gifts that are given to you in-game.";
        private const string SpoilsInfo = "Items earned during Seasons are stored here once the Season ends. You can withdraw them at any time, but cannot deposit items.";
        private const string GiftClass = "VaultGiftContainer", SpoilsClass = "TemporaryGiftContainer";
        private const int GiftMax = 252;

        private sealed class GiftChest
        {
            public int[] Items = new int[0];
            public ItemDataInfo[] Datas = new ItemDataInfo[0];
            public float[] Ends = new float[0];
            public int Sort;
            public readonly bool[] Filter = { true, false, false, false, false, false, false, false, false };
            public bool Searching;
            public string Search = "";
            public float Scroll;
            public readonly List<VaultLine> Lines = new List<VaultLine>();
            public readonly Dictionary<int, Rect> Slots = new Dictionary<int, Rect>();
        }

        private readonly Dictionary<int, GiftChest> giftChests = new Dictionary<int, GiftChest>();
        private int giftDrag = -1;
        private bool tipInGiftChest;
        private string tipGiftEnds;

        public void SetGifts(GiftContentPacket p)
        {
            GiftChest c;
            if (!giftChests.TryGetValue(p.ObjectId, out c)) giftChests[p.ObjectId] = c = new GiftChest();
            c.Items = p.Items ?? new int[0];
            c.Datas = new ItemDataInfo[c.Items.Length];
            c.Ends = new float[c.Items.Length];
            for (int i = 0; i < c.Items.Length; i++)
            {
                c.Datas[i] = p.Datas != null && i < p.Datas.Length ? ItemDataInfo.Parse(p.Datas[i]) : null;
                int left = p.SecondsLeft != null && i < p.SecondsLeft.Length ? p.SecondsLeft[i] : -1;
                c.Ends[i] = left < 0 ? -1f : Time.realtimeSinceStartup + left;
            }
            if (giftDrag >= c.Items.Length) giftDrag = -1;
        }

        private static bool IsGiftChest(ObjectInfo i) { return i != null && (i.Class == GiftClass || i.Class == SpoilsClass); }

        private GiftChest OpenGifts
        {
            get { GiftChest c; return interactive != null && IsGiftChest(interactive.Info) && giftChests.TryGetValue(interactive.Id, out c) ? c : null; }
        }

        public bool GiftOpen { get { return OpenGifts != null; } }
        private bool SpoilsOpen { get { return GiftOpen && interactive.Info.Class == SpoilsClass; } }
        public bool GiftSearching { get { var c = OpenGifts; return c != null && c.Searching; } }

        private static string EndsIn(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            if (s >= 86400) return "ends in " + s / 86400 + " DAYS";
            if (s >= 3600) return "ends in " + s / 3600 + " HOURS";
            if (s >= 60) return "ends in " + s / 60 + " MINUTES";
            return "ends in " + s + " SECONDS";
        }

        private static float SoonestEnd(GiftChest c)
        {
            float soonest = -1f;
            foreach (float end in c.Ends)
                if (end >= 0f && (soonest < 0f || end < soonest)) soonest = end;
            return soonest < 0f ? -1f : Mathf.Max(0f, soonest - Time.realtimeSinceStartup);
        }

        private void DrawGiftPanel(float y)
        {
            GiftChest c;
            if (!giftChests.TryGetValue(interactive.Id, out c)) c = null;
            bool spoils = interactive.Info.Class == SpoilsClass;
            HudArt.Text(new Rect(6, y + 4, 188, 26), spoils ? "Seasonal Spoils" : "Gifts", 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            HudArt.Text(new Rect(6, y + 30, 188, 20), (c != null ? c.Items.Length : 0).ToString(), 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            float left = c != null ? SoonestEnd(c) : -1f;
            if (left >= 0f) HudArt.Text(new Rect(6, y + 52, 188, 20), EndsIn(left), 16f, new Color32(0xFF, 0xC0, 0x00, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain);
        }

        private void WithGiftView(GiftChest c, System.Action view)
        {
            SwapGiftView(c);
            int cost = vaultCost;
            vaultCost = -1;
            try { view(); }
            finally { vaultCost = cost; SwapGiftView(c); }
        }

        private void SwapGiftView(GiftChest c)
        {
            var items = vaultItems; vaultItems = c.Items; c.Items = items;
            var datas = vaultData; vaultData = c.Datas; c.Datas = datas;
            int sort = vaultSort; vaultSort = c.Sort; c.Sort = sort;
            bool searching = vaultSearching; vaultSearching = c.Searching; c.Searching = searching;
            string search = vaultSearch; vaultSearch = c.Search; c.Search = search;
            float scroll = vaultScroll; vaultScroll = c.Scroll; c.Scroll = scroll;
            for (int k = 0; k < vaultFilter.Length; k++) { bool f = vaultFilter[k]; vaultFilter[k] = c.Filter[k]; c.Filter[k] = f; }
        }

        private void ClaimGift(Vector2 myPos, GiftChest c, int n, int slot)
        {
            if (!SwapAllowed()) return;
            var from = new ObjectSlot { ObjectId = interactive.Id, SlotId = (byte)n, ObjectType = (short)c.Items[n] };
            host.Send(new InvSwapPacket { Time = host.NowMs, Position = new Position(myPos.x, myPos.y), From = from, To = MakeSlot(slot) });
            SetSlotItem(slot, c.Items[n]);
            var items = new List<int>(c.Items); items.RemoveAt(n); c.Items = items.ToArray();
            var datas = new List<ItemDataInfo>(c.Datas); datas.RemoveAt(n); c.Datas = datas.ToArray();
            var ends = new List<float>(c.Ends); ends.RemoveAt(n); c.Ends = ends.ToArray();
            AudioManager.Play("inventory_move_item");
        }

        private bool GiftFits(WorldObject me, int item, int slot)
        {
            return slot >= 0 && (slot < 4 || IsCarried(slot)) && Empty(ItemAt(slot)) && FitsSlot(me, item, slot);
        }

        private void DrawGiftChest(WorldObject me, Vector2 myPos, Vector2 mouse, Event e, GUIStyle text)
        {
            var c = OpenGifts;
            if (c == null) { giftDrag = -1; DrawGiftChestHover(me, mouse); return; }
            DrawGiftChestOpen(c, me, myPos, mouse, e, text);
        }

        private void DrawGiftChestOpen(GiftChest c, WorldObject me, Vector2 myPos, Vector2 mouse, Event e, GUIStyle text)
        {
            bool spoils = SpoilsOpen;
            var w = VaultWindow;
            Fill(new Rect(w.x + 4f, w.y + 4f, w.width - 8f, w.height - 8f), new Color32(0x33, 0x33, 0x33, 255));
            HudArt.Sliced(w, "side_back");
            HudArt.Text(VaultTitle, spoils ? "Seasonal Spoils" : "Gifts", 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            var info = VaultInfoButton;
            HudArt.Draw(info, "icon_info");
            WithGiftView(c, () =>
            {
                if (e.type != EventType.Repaint) HandleVaultTopBar(mouse, e);
                DrawVaultTopBar(mouse);
                DrawVaultFilters(mouse, e);
                BuildVaultLines();
                c.Lines.Clear();
                if (vaultItems.Length > 0) c.Lines.AddRange(vaultLines);
            });

            var list = VaultList;
            HudArt.Sliced(list, "gui_container");
            float age = WindowFade.Age(spoils ? "spoils" : "gifts");
            bool filling = WindowFade.Filling(age);
            float room = list.height - 2f * VaultPad + 3f, below = 0f;
            int last = c.Lines.Count;
            for (int i = c.Lines.Count - 1; i >= 0 && below + VaultLineStep(c.Lines[i]) <= room; i--) { below += VaultLineStep(c.Lines[i]); last = i; }
            if (list.Contains(mouse) && e.type == EventType.ScrollWheel) { c.Scroll += e.delta.y > 0 ? 1f : -1f; e.Use(); }
            c.Scroll = Mathf.Clamp(c.Scroll, 0f, last);
            var barTrack = new Rect(list.xMax - 10f, list.y + 6f, 5f, list.height - 12f);
            float barH = last > 0 ? barTrack.height * (c.Lines.Count - last) / c.Lines.Count : 0f;
            if (!filling) { c.Scroll = Mathf.Round(ScrollDrag.Update("gifts", barTrack, ScrollDrag.Handle(barTrack, barH, Mathf.Floor(c.Scroll), last, true), c.Scroll, last, c.Lines.Count - last, true, mouse)); }
            int first = filling ? c.Lines.Count : (int)c.Scroll;
            float left = list.x + 3f + VaultPad, y = list.y + VaultPad;
            c.Slots.Clear();
            if (c.Items.Length == 0 && !filling && !spoils)
                HudArt.Text(new Rect(left, y - 2f, 374f, 32f), "Gift Chest Is Empty", 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            for (int i = first; i < c.Lines.Count; i++)
            {
                var line = c.Lines[i];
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
                    for (int col = 0; col < line.Slots.Count; col++)
                    {
                        int n = line.Slots[col];
                        if (n >= GiftMax) continue;
                        var slot = new Rect(left + col * VaultCell, y, VaultSlotSize, VaultSlotSize);
                        c.Slots[n] = slot;
                        HudArt.Sliced(slot, "slot_rarity_1");
                        if (n == giftDrag) continue;
                        if (Unusable(c.Items[n])) Fill(new Rect(slot.x + 2, slot.y + 2, slot.width - 4, slot.height - 4), UnusableTint);
                        DrawSlotItem(slot, c.Items[n], c.Datas[n], -1, false);
                    }
                y += step;
            }
            ChestFill(list, age);
            HudArt.Draw(new Rect(list.x + 1f, list.yMax - 17f, list.width - 2f, 16f), "scrollView_gradient_bottom");
            if (last > 0 && !filling)
            {
                float track = list.height - 12f, handle = track * (c.Lines.Count - last) / c.Lines.Count;
                Fill(new Rect(list.xMax - 10f, list.y + 6f + (track - handle) * first / last, 5f, handle), new Color32(0x7B, 0x7B, 0x7B, 255));
            }

            int over = -1;
            if (list.Contains(mouse))
                foreach (var kv in c.Slots) if (kv.Value.Contains(mouse)) over = kv.Key;
            if (e.type == EventType.MouseDown && e.button == 0 && over >= 0 && dragSlot < 0 && dragQuick < 0)
            {
                bool shift = e.shift || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if ((e.clickCount >= 2 && Options.Bool("contextualClick", true)) || shift)
                {
                    int to = FreeCarriedSlot(me);
                    if (to >= 0) ClaimGift(myPos, c, over, to);
                    else AudioManager.Play("error");
                    giftDrag = -1;
                }
                else { giftDrag = over; AudioManager.QuietClick = true; }
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && giftDrag >= 0)
            {
                int target = SlotAt(mouse), item = c.Items[giftDrag];
                if (GiftFits(me, item, target)) ClaimGift(myPos, c, giftDrag, target);
                else if (target < 0 && InventoryBox.Contains(mouse) && FreeCarriedSlot(me) >= 0) ClaimGift(myPos, c, giftDrag, FreeCarriedSlot(me));
                else if (target >= 0 || mouse.x >= 0) AudioManager.Play("error");
                giftDrag = -1;
                e.Use();
            }

            if (giftDrag >= 0) Icon(new Rect(mouse.x - 24, mouse.y - 24, 48, 48), c.Items[giftDrag], c.Datas[giftDrag], -1, false);
            else if (over >= 0)
            {
                tipInGiftChest = true;
                tipGiftEnds = c.Ends[over] >= 0f ? EndsIn(c.Ends[over] - Time.realtimeSinceStartup) : null;
                DrawItemTooltip(c.Items[over], c.Datas[over], mouse, text);
                tipInGiftChest = false;
                tipGiftEnds = null;
            }
            else if (info.Contains(mouse)) DrawVaultTip(spoils ? SpoilsInfo : GiftInfo, mouse, 260f);
            if (giftDrag >= 0 || w.Contains(mouse)) KeyboardMouseInput.Dragging = true;
        }

        private static Camera worldCamera;
        private static Camera WorldCamera()
        {
            if (worldCamera != null) return worldCamera;
            foreach (var cam in Camera.allCameras) if (cam.name == "Camera") return worldCamera = cam;
            return null;
        }

        private void DrawGiftChestHover(WorldObject me, Vector2 mouse)
        {
            if (ModalOpen || VaultOpen || PotionOpen) return;
            var cam = WorldCamera();
            if (cam == null) return;
            float s = Scale, x0 = UnityEngine.Screen.width - Width * s, h = UnityEngine.Screen.height;
            foreach (var o in world.Objects)
            {
                if (!IsGiftChest(o.Info)) continue;
                var ground = WorldView.ToWorld(o.Position);
                var foot = DrunkBlur.Project(cam, ground);
                var top = DrunkBlur.Project(cam, ground + WorldView.Up * WorldView.SpriteHeight(o));
                float tile = Vector2.Distance(foot, DrunkBlur.Project(cam, ground + WorldView.Up)) / s;
                var a = new Vector2((foot.x - x0) / s, (h - foot.y) / s);
                var b = new Vector2((top.x - x0) / s, (h - top.y) / s);
                var box = Rect.MinMaxRect(Mathf.Min(a.x, b.x) - tile / 2f, Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x) + tile / 2f, Mathf.Max(a.y, b.y));
                if (mouse.x >= 0f || !box.Contains(mouse)) continue;
                string title = !string.IsNullOrEmpty(o.Info.DisplayId) ? o.Info.DisplayId : o.Info.Id, line = null;
                GiftChest c;
                if (o.Info.Class == GiftClass) line = Stat(me, StatsType.GiftsWaiting) > 0 ? Hud.GiftText : "Gift Chest Is Empty";
                else if (giftChests.TryGetValue(o.Id, out c) && SoonestEnd(c) >= 0f) line = EndsIn(SoonestEnd(c));
                Hud.InfoTip(new Vector2(mouse.x + 14f, mouse.y + 8f), title, line);
                return;
            }
        }

    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
