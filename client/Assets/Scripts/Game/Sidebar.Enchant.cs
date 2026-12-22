using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        public const string EnchanterObject = "New Enchanter Vault";
        private static readonly string[] DustSprites = { "greenDust", "redDust", "purpleDust" };
        private static readonly string[] EnchantFilters = { "All", "UT/ST", "Tiered" };
        private static readonly string[] EnchantSections = { "Equipped", "Inventory", "Backpack" };
        private static readonly Color EnchantRow = new Color32(0x39, 0x39, 0x39, 255), EnchantRowPicked = new Color32(0x07, 0x51, 0x91, 255);
        private static readonly Color EnchantSectionBack = new Color32(0x3C, 0x3C, 0x3C, 255), EnchantSectionText = new Color32(0xF4, 0xDD, 0xD2, 255);
        private static readonly Color EnchantPipEmpty = new Color32(0x4E, 0x4E, 0x4E, 255), EnchantPipEdge = new Color32(0x16, 0x16, 0x16, 255);
        private static readonly Color EnchantSlotFrame = new Color32(0x07, 0x52, 0x8F, 255), EnchantSlotBack = new Color32(0x4E, 0x4E, 0x4E, 255);
        private static readonly Color EnchantPressed = new Color32(0xD8, 0xD8, 0xD8, 255);
        private static readonly Color EnchantEmpty = new Color32(0x59, 0x59, 0x59, 255);
        private static readonly Color EnchantLockOpen = new Color32(0xB0, 0xCA, 0x3A, 255);
        private const float EnchantVideoListW = 540f;
        private const float EnchantBlockSeconds = 1f, EnchantUnlockAllSeconds = 0.3f;

        private bool enchantOpen;
        private int enchantPick = -1;
        private int enchantLocks;
        private int enchantFilter;
        private int enchantSortPresses;
        private float enchantScroll;
        private bool enchantSearching;
        private string enchantSearch = "";
        private bool enchantPressing;
        private float enchantSentAt = -100f;
        private EnchantStatePacket enchantState;
        private string enchantError;
        private float enchantAllLockedAt = -1f;
        private string enchantTip;

        private static bool AtEnchanter(WorldObject o) { return o != null && o.Info != null && o.Info.Id == EnchanterObject; }

        public bool EnchantOpen { get { return enchantOpen; } }
        private bool EnchantSearching { get { return enchantOpen && enchantSearching; } }
        private bool EnchantWaiting { get { return Time.realtimeSinceStartup - enchantSentAt < 5f; } }
        private float enchantSentTime = -100f;
        private bool EnchantBlocked { get { return EnchantWaiting || Time.realtimeSinceStartup - enchantSentTime < EnchantBlockSeconds; } }

        public void SetEnchantState(EnchantStatePacket p) { enchantState = p; MaybeStartEnchantTutorial(p); }

        public void SetEnchantResult(EnchantResultPacket p)
        {
            enchantSentAt = -100f;
            enchantError = p.Success ? null : p.Message;
            if (p.Success && enchantTut == 3 && p.Message != "Tutorial") enchantTut = 4;
            AudioManager.Play(p.Success ? "button_click" : "error");
        }

        private void DrawEnchanterPanel(float y, GUIStyle centered, GUIStyle text, Vector2 mouse, Event e)
        {
            if (AccountLocked(AccountLevels.Enchanter, AccountLevels.EnchanterLocked, "The Enchanter")) return;
            if (InteractionPanel("The Enchanter", null, Color.white, mouse, e, "Open") == 0) OpenEnchanter();
        }

        private void OpenEnchanter()
        {
            host.Send(new EnchantRequestPacket { Mode = EnchantRules.Open });
            enchantOpen = true;
            Hud.JourneyDone(Hud.Journey.OpenEnchanter);
            enchantLocks = 0;
            enchantError = null; enchantIncompatOpen = false; enchantAllLockedAt = -1f;
            enchantTut = 0; enchantTutRow = enchantTutButton = new Rect();
            enchantSearching = false; enchantSearch = "";
            enchantSortPresses = 0;
            enchantPressing = false; enchantSentAt = -100f;
            enchantArtifact = -1; enchantArtifactsOpen = false;
            if (enchantPick >= 0 && !Enchantable(host.Me, enchantPick)) enchantPick = -1;
        }

        private void CloseEnchanter() { enchantTut = 0; enchantOpen = false; enchantSearching = false; enchantSearch = ""; enchantPressing = false; enchantArtifactsOpen = false; }

        private static ItemDataInfo DataAt(WorldObject me, int slot)
        {
            return me != null && me.ItemData != null && slot >= 0 && slot < me.ItemData.Length ? me.ItemData[slot] : null;
        }

        private bool Enchantable(WorldObject me, int slot)
        {
            int type = SlotItem(me, slot);
            var d = DataAt(me, slot);
            return !Empty(type) && data.Enchant.Slots.ContainsKey(type) && d != null && d.Rarity > 0;
        }

        private List<int> EnchantItems(WorldObject me)
        {
            var list = new List<int>();
            string find = enchantSearch.Trim();
            for (int s = 0; s < 12 + BackpackSize(me); s++)
            {
                if (!Enchantable(me, s)) continue;
                ObjectInfo info;
                bool tiered = data.Objects.TryGetValue(SlotItem(me, s), out info) && info.Labels != null && info.Labels.Contains("TIERED");
                if (enchantFilter == 1 && tiered || enchantFilter == 2 && !tiered) continue;
                if (find.Length > 0 && EnchantItemName(SlotItem(me, s)).IndexOf(find, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                list.Add(s);
            }
            if (enchantSortPresses > 0)
            {
                list = list.OrderByDescending(s => EnchantItemName(SlotItem(me, s))).OrderBy(EnchantSectionOf).ToList();
                if (enchantSortPresses % 2 == 0) list.Reverse();
            }
            return list;
        }

        private static int EnchantSectionOf(int slot) { return slot < 4 ? 0 : slot < 12 ? 1 : 2; }

        private static Color RarityColor(int rarity)
        {
            uint c = EnchantRules.RarityColors[Mathf.Clamp(rarity, 0, EnchantRules.RarityColors.Length - 1)];
            return new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        }

        private string EnchantItemName(int type)
        {
            ObjectInfo info;
            if (!data.Objects.TryGetValue(type, out info)) return "0x" + type.ToString("x");
            return string.IsNullOrEmpty(info.DisplayId) ? info.Id : info.DisplayId;
        }

        public void DrawEnchantPopup(WorldObject me)
        {
            if (!enchantOpen) return;
            if (me == null || !AtEnchanter(interactive)) { CloseEnchanter(); return; }
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                if (enchantError != null) enchantError = null;
                else if (enchantIncompatOpen) enchantIncompatOpen = false;
                else if (enchantArtifactsOpen) enchantArtifactsOpen = false;
                else if (enchantSearching) { enchantSearching = false; enchantSearch = ""; enchantScroll = 0f; }
                else CloseEnchanter();
                e.Use();
                return;
            }
            if (enchantSearching && e.type == EventType.KeyDown)
            {
                string was = enchantSearch;
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) e.Use();
                else TypeInto(e, ref enchantSearch, 30, null, false);
                if (enchantSearch != was) enchantScroll = 0f;
            }
            KeyboardMouseInput.Dragging = true;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            float W = MenuUi.W, H = MenuUi.H;
            var mouse = MenuUi.Mouse;
            enchantTip = null;
            if (enchantPick >= 0 && !Enchantable(me, enchantPick)) { enchantPick = -1; enchantLocks = 0; }
            bool blocked = EnchantBlocked;
            if (blocked && e.type == EventType.MouseDown) e.Use();
            if ((enchantError != null || enchantIncompatOpen) && (e.type == EventType.MouseDown || e.type == EventType.MouseUp || e.type == EventType.ScrollWheel))
            {
                DrawEnchantModals(me, W, H, mouse);
                if (e.type != EventType.Used) e.Use();
                GUI.matrix = saved;
                return;
            }
            if (EnchantTutorialInput(me, W, H, mouse)) { GUI.matrix = saved; return; }

            FullScreenPanel.Menu(new Rect(0, 0, W, H));
            ForgeSliced(new Rect(24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco");
            ForgeSliced(new Rect(W - 24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco", null, true);
            MenuUi.Text(new Rect(80f, 41f - 17f, 400f, 34f), "Enchantments", 34f, Color.white);
            var info = new Rect(80f + MenuUi.TextWidth("Enchantments", 34f) + 14f, 41f - 15f, 30f, 30f);
            ForgeSliced(info, "button_secondary");
            MenuUi.Text(info, "?", 24f, Color.white, TextAnchor.MiddleCenter);
            if (info.Contains(mouse))
                enchantTip = "The Enchanter\n\nThe Enchanter can add and remove effects from weapons which have Enchantment Slots.\n\nIf an item you have in your " +
                             "inventory or backpack can be Enchanted, then it will appear in the list on the left.";
            if (MenuUi.Button(new Rect(W - 130f - 50f, 41f - 17f, 100f, 34f), "Close", "button_red")) CloseEnchanter();
            float dx = W - 180f - 32f;
            for (int k = EnchantRules.Dusts.Length - 1; k >= 0; k--)
            {
                string n = enchantState == null || k >= enchantState.Dust.Length ? "..."
                    : enchantState.Dust[k] + "/" + (k < enchantState.Caps.Length ? enchantState.Caps[k] : data.Enchant.Settings.DustCap);
                ForgeImage(new Rect(dx - 16f, 40f - 8f, 16f, 16f), DustSprites[k]);
                float tw = MenuUi.TextWidth(n, 18f);
                MenuUi.Text(new Rect(dx - 20f - tw, 40f - 10f, tw + 2f, 20f), n, 18f, Color.white, TextAnchor.MiddleRight);
                if (new Rect(dx - 20f - tw, 30f, tw + 20f, 20f).Contains(mouse)) enchantTip = EnchantRules.Dusts[k];
                dx -= 20f + tw + 30f;
            }

            float ch = 0.88f * H - 50f;
            var content = new Rect(80f, H - (0.44f * H + 25f) - ch / 2f, W - 160f, ch);
            var left = new Rect(content.x, content.y, 0.4f * content.width, content.height);
            var right = new Rect(content.x + 0.41f * content.width, content.y, 0.59f * content.width, content.height);
            if (!blocked) DrawArtifactList(me, right, mouse, false);
            DrawEnchantItems(me, left, mouse);
            DrawEnchantRight(me, right, mouse);
            DrawArtifactList(me, right, mouse, true);

            if (EnchantWaiting)
            {
                MenuUi.Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.55f));
                MenuUi.Loader(new Rect(W / 2f - 32f, H / 2f - 32f, 64f, 64f));
            }
            DrawEnchantTutorial(me, W, H);
            DrawEnchantModals(me, W, H, mouse);
            if (enchantTip != null && e.type == EventType.Repaint && !blocked && enchantError == null && !enchantIncompatOpen && enchantTut == 0) DrawEnchantTip(enchantTip, mouse, W, H);
            if ((e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) && new Rect(0, 0, W, H).Contains(mouse)) e.Use();
            GUI.matrix = saved;
        }

        private void DrawEnchantItems(WorldObject me, Rect left, Vector2 mouse)
        {
            float k = left.width / EnchantVideoListW;
            float headH = 0.07f * left.height;
            var head = new Rect(left.x, left.y, left.width, headH);
            ForgeSliced(head, "pet_collectionsHead");
            var sort = new Rect(head.x + 6f, head.center.y - 14f, head.width - 12f, 28f);
            ForgeSliced(sort, "options_field_02", new Color32(0xBF, 0xBF, 0xBF, 255));
            var sortButton = new Rect(head.x + 0.878f * head.width - 11f, head.center.y - 11f, 22f, 22f);
            var searchButton = new Rect(head.x + 0.944f * head.width - 11f, head.center.y - 11f, 22f, 22f);
            if (enchantSearching)
            {
                var f = new Rect(sort.x + 2f, sort.y + 2f, sortButton.x - 6f - sort.x, 24f);
                ForgeSliced(f, "options_field_02", new Color32(0x66, 0x66, 0x66, 255));
                bool none = enchantSearch.Length == 0;
                MenuUi.Text(new Rect(f.x + 10f, f.y, f.width - 40f, f.height), none ? "Search Item" : WithCaret(enchantSearch), 16f,
                    none ? new Color32(0x9D, 0x9D, 0x9D, 255) : Color.white);
                var cancel = new Rect(f.xMax - 22f, f.y + 2f, 20f, 20f);
                ForgeImage(cancel, "icon_decline");
                if (MenuUi.Clicked(cancel)) { enchantSearching = false; enchantSearch = ""; enchantScroll = 0f; }
            }
            else
            {
                MenuUi.Text(new Rect(head.x + 0.041f * head.width, sort.y, 0.18f * head.width, sort.height), "Enchant", 18f, Color.white);
                float x0 = head.x + 0.218f * head.width, fw = (0.829f - 0.218f) * head.width / EnchantFilters.Length;
                string[] backs = { "options_field_02_left", "options_field_02_center", "options_field_02_right" };
                for (int i = 0; i < EnchantFilters.Length; i++)
                {
                    var r = new Rect(x0 + i * fw, sort.y, fw, 28f);
                    ForgeSliced(new Rect(r.x, r.y + 2f, r.width, r.height - 4f), backs[i], new Color32(0x66, 0x66, 0x66, 255));
                    if (enchantFilter == i) ForgeSliced(new Rect(r.x + 1.5f, r.y + 4f, r.width - 3f, r.height - 8f), "options_field_02");
                    MenuUi.Text(r, EnchantFilters[i], 16f, Color.white, TextAnchor.MiddleCenter);
                    if (MenuUi.Clicked(r)) { enchantFilter = i; enchantScroll = 0f; }
                }
            }
            ForgeImage(new Rect(sortButton.x + 1f, sortButton.y + 1f, 20f, 20f), "icon_sort");
            if (sortButton.Contains(mouse)) enchantTip = "Sort Item";
            if (MenuUi.Clicked(sortButton)) { enchantSortPresses++; enchantScroll = 0f; }
            ForgeImage(new Rect(searchButton.x + 1f, searchButton.y + 1f, 20f, 20f), "icon_search");
            if (searchButton.Contains(mouse)) enchantTip = "Search Item";
            if (MenuUi.Clicked(searchButton))
            {
                enchantSearching = !enchantSearching;
                if (!enchantSearching) enchantSearch = "";
                enchantScroll = 0f;
                AudioManager.Play("button_click");
            }

            var view = new Rect(left.x, head.yMax, left.width, left.height - headH);
            ForgeSliced(view, "pet_collections_container");
            var items = EnchantItems(me);
            var track = new Rect(view.xMax - 5f - 16f, view.y + 24f, 16f, view.height - 48f);
            float sectionH = 35f * k, rowH = 58f * k, gap = 8f * k;
            float total = 8f;
            for (int n = 0; n < items.Count; n++)
                total += (n == 0 || EnchantSectionOf(items[n]) != EnchantSectionOf(items[n - 1]) ? sectionH + gap : 0f) + rowH + gap;
            float viewH = view.height - 16f;
            if (view.Contains(mouse) && Event.current.type == EventType.ScrollWheel) enchantScroll += Event.current.delta.y * 20f;
            enchantScroll = EnchantScrollbar(track, enchantScroll, total, viewH, rowH + gap);
            if (items.Count == 0)
            {
                string none = enchantSearch.Trim().Length > 0 || enchantFilter != 0
                    ? "No Enchantable Items of the selected type:\n\nItems you have which can be Enchanted will appear in this list if you have them in your backpack or Inventory. You have no items of the selected category which can be enchanted - select another filter or view all.\n\nMany Tiered and Untiered items available in Exaltation dungeons can drop with these slots"
                    : "No Enchantable Items:\n\nItems you have which can be Enchanted will appear in this list if you have them in your backpack or Inventory.\n\nMany Tiered and Untiered items available in Exaltation dungeons can drop with these slots.";
                MenuUi.Text(new Rect(view.x + 20f, view.y + 16f, view.width - 40f - 20f, view.height - 32f), none, 18f, Color.white, TextAnchor.UpperCenter, true);
                return;
            }
            var clip = new Rect(view.x + 8f, view.y + 8f, track.x - 4f - (view.x + 8f), viewH);
            BeginViewport(clip);
            float y = clip.y - enchantScroll;
            for (int n = 0; n < items.Count; n++)
            {
                int s = items[n];
                if (n == 0 || EnchantSectionOf(s) != EnchantSectionOf(items[n - 1]))
                {
                    var sec = new Rect(clip.x + 4f * k, y, clip.width - 8f * k, sectionH);
                    if (sec.yMax >= clip.y && sec.y <= clip.yMax)
                    {
                        MenuUi.Fill(sec, EnchantSectionBack);
                        MenuUi.Text(sec, EnchantSections[EnchantSectionOf(s)], 18f, EnchantSectionText, TextAnchor.MiddleCenter);
                    }
                    y += sectionH + gap;
                }
                var row = new Rect(clip.x + 4f * k, y, clip.width - 8f * k, rowH);
                y += rowH + gap;
                if (row.yMax < clip.y || row.y > clip.yMax) continue;
                DrawEnchantRow(me, s, row, k, clip.Contains(mouse) && row.Contains(mouse));
            }
            GUI.EndClip();
        }

        private void DrawEnchantRow(WorldObject me, int s, Rect row, float k, bool hover)
        {
            int type = SlotItem(me, s);
            var d = DataAt(me, s);
            bool picked = s == enchantPick;
            if (enchantTut == 2 && s == EnchantTutorialSlot(me)) enchantTutRow = row;
            MenuUi.Fill(row, picked ? EnchantRowPicked : EnchantRow);
            Icon(MenuUi.Px(new Rect(row.x + 8f * k, row.center.y - 22f * k, 44f * k, 44f * k)), type, d);
            float pip = 23f * k, step = 27f * k, pipsX = row.xMax - 18f * k - 3f * step - pip;
            float tx = row.x + 73f * k, tw = pipsX - 8f * k - tx;
            string name = EnchantItemName(type);
            float size = MenuUi.TextWidth(name, 18f) > tw ? 15f : 18f;
            var colour = RarityColor(d.Rarity);
            MenuUi.Text(new Rect(tx, row.y + 6f * k, tw, row.height / 2f - 6f * k), name, size, colour);
            MenuUi.Text(new Rect(tx, row.center.y, tw, row.height / 2f - 6f * k), "(" + EnchantRules.Rarities[Mathf.Clamp(d.Rarity, 0, 4)] + ")", 18f, colour);
            for (int i = 0; i < EnchantRules.MaxSlots; i++)
            {
                var p = new Rect(pipsX + i * step, row.center.y - pip / 2f, pip, pip);
                int code = i < d.Rarity && d.Enchantments != null && i < d.Enchantments.Length ? d.Enchantments[i] : 0;
                var def = data.Enchant.Get(code);
                if (def != null) EnchantIcon(MenuUi.Px(p), def, EnchantRules.LevelOf(code));
                else
                {
                    MenuUi.Fill(p, EnchantPipEdge);
                    MenuUi.Fill(new Rect(p.x + 1f, p.y + 1f, p.width - 2f, p.height - 2f), EnchantPipEmpty);
                }
            }
            if (hover && MenuUi.Clicked(row))
            {
                if (enchantPick != s) enchantLocks = 0;
                enchantPick = s;
            }
        }

        private float EnchantScrollbar(Rect track, float scroll, float total, float view, float stepSize)
        {
            float max = Mathf.Max(0f, total - view);
            ForgeSliced(track, "attributes_stats_list_dynamic", new Color32(0x32, 0x32, 0x32, 255));
            var up = new Rect(track.center.x - 8f, track.y - 10f - 8f, 16f, 16f);
            var down = new Rect(track.center.x - 8f, track.yMax + 10f - 8f, 16f, 16f);
            ForgeImage(up, "scroll_up");
            ForgeImage(down, "scroll_down");
            float hh = Mathf.Max(20f, track.height * Mathf.Min(1f, view / Mathf.Max(1f, total)));
            var handle = new Rect(track.x, track.y + (track.height - hh) * (max > 0f ? Mathf.Clamp01(scroll / max) : 0f), track.width, hh);
            if (max > 0f) ForgeSliced(handle, "attributes_stats_list_dynamic", new Color32(0xB3, 0xB3, 0xB3, 255));
            if (MenuUi.Clicked(up)) scroll -= stepSize;
            else if (MenuUi.Clicked(down)) scroll += stepSize;
            else scroll = ScrollDrag.Update("enchant", track, handle, Mathf.Clamp(scroll, 0f, max), max, view, true, MenuUi.Mouse);
            return Mathf.Clamp(scroll, 0f, max);
        }

        private void DrawEnchantRight(WorldObject me, Rect right, Vector2 mouse)
        {
            int type = enchantPick >= 0 ? SlotItem(me, enchantPick) : -1;
            var d = enchantPick >= 0 ? DataAt(me, enchantPick) : null;
            EnchantSlotsDef slots = null;
            if (type >= 0) data.Enchant.Slots.TryGetValue(type, out slots);
            int rarity = d == null ? 0 : Mathf.Clamp(d.Rarity, 0, EnchantRules.MaxSlots);

            var title = new Rect(right.x, right.y, right.width, 35f);
            ForgeSliced(title, "pet_collectionsHead");
            MenuUi.Text(new Rect(title.x + 15f, title.y, 0.6f * title.width - 15f, 34f), "Enchantments", 24f, Color.white);
            var box = new Rect(right.x, title.yMax, right.width, 110.02f);
            ForgeSliced(box, "pet_collections_container");
            if (d != null)
            {
                float colW = box.width / 2f;
                for (int i = 0; i < rarity; i++)
                {
                    int col = i / 2, row = i % 2;
                    var slot = new Rect(box.x + col * colW + 15f, box.y + 8.5f + row * 50f, 0.47f * box.width, 42f);
                    DrawEnchantSlot(d, i, slot, mouse);
                }
            }

            var methodHead = new Rect(right.x, right.y + 181.6f - 29.42f - 7f, right.width, 36.67f);
            ForgeSliced(methodHead, "options_field_02");
            MenuUi.Text(new Rect(methodHead.x + 14.9f, methodHead.y, methodHead.width - 30f, methodHead.height), "Enchanting method", 24f, Color.white);
            var selector = ArtifactSelectorRect(right);
            ForgeSliced(selector, "options_field_02", new Color32(0x66, 0x66, 0x66, 0x8B));
            DrawArtifactSelector(me, selector, mouse);
            var arrow = new Rect(selector.xMax - 36.1f - 21f, selector.center.y - 21f, 42f, 42f);
            var turned = GUI.matrix;
            GUIUtility.RotateAroundPivot(180f, MenuUi.Px(arrow).center);
            ForgeImage(arrow, "icon_arrow");
            GUI.matrix = turned;
            var infoLine = new Rect(right.x, selector.yMax - 7.66f, right.width, 18.66f);
            ForgeSliced(infoLine, "options_field_02");
            MenuUi.Text(new Rect(infoLine.x + 14.9f, infoLine.y, infoLine.width - 30f, infoLine.height), ArtifactInfoLine(me, d, rarity), 14f, new Color32(0xC3, 0xC3, 0xC3, 255), TextAnchor.MiddleCenter, false, true);

            int locked = d == null ? 0 : EnchantRules.LockedCount(enchantLocks, rarity);
            if (d == null || rarity < 1 || locked < rarity) enchantAllLockedAt = -1f;
            else if (enchantAllLockedAt < 0f) enchantAllLockedAt = Time.realtimeSinceStartup;
            else if (Time.realtimeSinceStartup - enchantAllLockedAt >= EnchantUnlockAllSeconds) { enchantLocks = 0; enchantAllLockedAt = -1f; }
            int itemCost = slots == null || rarity < 1 ? 0 : EnchantRules.RerollCost(slots, data.Enchant.Settings, 1, 0);
            int rarityCost = slots == null || rarity < 2 ? 0 : EnchantRules.RerollCost(slots, data.Enchant.Settings, rarity, 0) - itemCost;
            int dust, have, artDust;
            bool can, allLocked;
            int cost = RerollCostOf(me, out dust, out have, out can, out allLocked);
            int artBase = ArtifactRerollCost(me, 0, out artDust), artCost = ArtifactRerollCost(me, locked, out artDust);
            var costHead = new Rect(right.x, right.y + 276.4f - 35.12f, right.width, 35.12f);
            ForgeSliced(costHead, "pet_collectionsHead");
            MenuUi.Text(new Rect(costHead.x + 15f, costHead.y, costHead.width - 30f, 34f), "Cost breakdown", 24f, Color.white);
            var costs = new Rect(right.x, right.y + 276.4f, right.width, 128.73f);
            ForgeSliced(costs, "pet_collections_container");
            EnchantScrollbar(new Rect(costs.xMax - 5f - 16f, costs.y + 24f, 16f, costs.height - 48f), 0f, 1f, 1f, 0f);
            bool rows = d != null && !allLocked;
            if (rows)
            {
                float rw = costs.width - 9f - 70f, cy = costs.y + 8f;
                int n = 1 + (rarity >= 2 ? 1 : 0) + (artDust >= 0 ? 1 : 0) + (locked > 0 ? 1 : 0);
                float rh = Mathf.Min(26f, (costs.height - 8f - 40f) / n);
                CostRow(new Rect(costs.x + 9f, cy, rw, rh), "Item", itemCost.ToString(), dust, 18f); cy += rh;
                if (rarity >= 2) { CostRow(new Rect(costs.x + 9f, cy, rw, rh), "Item rarity", rarityCost.ToString(), dust, 18f); cy += rh; }
                if (artDust >= 0) { CostRow(new Rect(costs.x + 9f, cy, rw, rh), "Artifact", artBase.ToString(), artDust, 18f); cy += rh; }
                if (locked > 0)
                {
                    var mult = new Rect(costs.x + 9f, cy, rw, rh);
                    MenuUi.Text(mult, "Locked slots multiplier", 18f, Color.white);
                    MenuUi.Text(new Rect(costs.x + 9f + (costs.width - 9f - 20f) - 227.4f, cy, 215.09f, rh),
                        "x" + (int)Mathf.Pow(data.Enchant.Settings.LockMult, locked), 18f, Color.white);
                    cy += rh;
                }
                MenuUi.Fill(new Rect(costs.x + 9f, cy + 2f, rw + 10f, 2f), Color.white);
                if (artDust < 0 || artDust == dust) CostRow(new Rect(costs.x + 9f, cy + 8f, rw, 30f), "Sum", (cost + artCost).ToString(), dust, 24f);
                else
                {
                    CostRow(new Rect(costs.x + 9f, cy + 8f, rw, 30f), "Sum", artCost.ToString(), artDust, 24f);
                    CostRow(new Rect(costs.x + 9f, cy + 8f, rw - 28f - MenuUi.TextWidth(artCost.ToString(), 24f) - 12f, 30f), "", cost.ToString(), dust, 24f);
                }
            }

            var reroll = new Rect(right.x, right.y + 412.14f, right.width, 67.86f);
            ForgeSliced(reroll, "gui_container");
            if (d != null && allLocked) MenuUi.Text(reroll, "All slots are marked as locked, no reroll will happen", 16f, ForgeError, TextAnchor.MiddleCenter);
            if (!rows) { enchantPressing = false; return; }
            var button = new Rect(reroll.center.x - 0.22f * reroll.width, reroll.center.y - 22f, 0.44f * reroll.width, 44f);
            DrawEnchantButton(button, artDust == dust ? cost + artCost : cost, dust, have, can, mouse, artDust >= 0);
        }

        private void DrawEnchantButton(Rect button, int cost, int dust, int have, bool can, Vector2 mouse, bool artifact = false)
        {
            var e = Event.current;
            enchantTutButton = button;
            bool waiting = EnchantBlocked;
            if (!can || waiting) enchantPressing = false;
            if (can && !waiting && e.type == EventType.MouseDown && e.button == 0 && button.Contains(mouse)) { enchantPressing = true; e.Use(); }
            if (enchantPressing && e.rawType == EventType.MouseUp)
            {
                enchantPressing = false;
                if (button.Contains(mouse)) SendEnchantReroll();
            }
            Color text = Color.white;
            if (enchantPressing)
            {
                ForgeSliced(button, "attributes_stats_list_dynamic", EnchantPressed);
                MenuUi.Fill(new Rect(button.x + 2f, button.yMax - 4f, button.width - 4f, 2f), new Color32(0xA8, 0xA8, 0xA8, 255));
            }
            else if (waiting)
            {
                ForgeSliced(button, artifact ? "button_forge" : "button_buy", new Color(0.42f, 0.42f, 0.42f, 1f));
                text = new Color(1f, 1f, 1f, 0.3f);
            }
            else
            {
                ForgeSliced(button, artifact ? "button_forge" : "button_buy");
                if (can && button.Contains(mouse)) ForgeSliced(button, "button_hover");
            }
            MenuUi.Text(new Rect(button.x + 22f, button.y - 1f, 120f, button.height), "ENCHANT", 18f, text);
            string c = cost.ToString();
            float tw = MenuUi.TextWidth(c, 18f);
            ForgeImage(new Rect(button.xMax - 16f - 20f, button.center.y - 10f, 20f, 20f), DustSprites[dust], waiting ? new Color(1f, 1f, 1f, 0.3f) : (Color?)null);
            MenuUi.Text(new Rect(button.xMax - 44f - tw, button.y - 1f, tw + 2f, button.height), c, 18f, text, TextAnchor.MiddleRight);
        }

        private void SendEnchantReroll(bool confirmed = false)
        {
            var me = host.Me;
            if (me == null || enchantPick < 0) return;
            var a = EnchantArtifactOf(me);
            var d = DataAt(me, enchantPick);
            if (!confirmed && a != null && ArtifactIncompatible(me, a, d, d == null ? 0 : Mathf.Clamp(d.Rarity, 0, EnchantRules.MaxSlots)).Count > 0)
            {
                enchantIncompatOpen = true;
                return;
            }
            int art = a != null ? enchantArtifact : -1;
            host.Send(new EnchantRequestPacket { Mode = EnchantRules.Reroll, Slot = enchantPick, ObjectType = SlotItem(me, enchantPick), LockMask = enchantLocks,
                ArtifactSlot = art < 0 ? -1 : art % ArtifactStorage, ArtifactType = ArtifactTypeAt(me, art),
                ArtifactFrom = art >= ArtifactStorage ? EnchantRules.FromForgeStorage : EnchantRules.FromPlayer });
            enchantSentAt = enchantSentTime = Time.realtimeSinceStartup;
            enchantError = null;
        }

        private void DrawEnchantModals(WorldObject me, float W, float H, Vector2 mouse)
        {
            DrawIncompatiblePopup(me, W, H, mouse);
            if (enchantError == null) return;
            MenuUi.Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.55f));
            var box = new Rect(W / 2f - 220f, H / 2f - 90f, 440f, 180f);
            ForgeSliced(box, "pet_collections_container");
            var head = new Rect(box.x, box.y, box.width, 40f);
            ForgeSliced(head, "pet_collectionsHead");
            MenuUi.Text(new Rect(head.x + 15f, head.y, head.width - 30f, head.height), "Enchanting error", 22f, Color.white);
            MenuUi.Text(new Rect(box.x + 20f, head.yMax + 8f, box.width - 40f, 70f), enchantError, 18f, Color.white, TextAnchor.MiddleCenter, true);
            if (MenuUi.Button(new Rect(box.center.x - 60f, box.yMax - 52f, 120f, 40f), "OK")) enchantError = null;
        }

        private int RerollCostOf(WorldObject me, out int dust, out int have, out bool can, out bool allLocked)
        {
            dust = have = 0; can = allLocked = false;
            var d = enchantPick >= 0 ? DataAt(me, enchantPick) : null;
            EnchantSlotsDef slots;
            if (d == null || !data.Enchant.Slots.TryGetValue(SlotItem(me, enchantPick), out slots)) return 0;
            int rarity = Mathf.Clamp(d.Rarity, 0, EnchantRules.MaxSlots);
            int locked = EnchantRules.LockedCount(enchantLocks, rarity);
            int cost = EnchantRules.RerollCost(slots, data.Enchant.Settings, rarity, locked);
            dust = slots.Dust;
            have = enchantState == null || dust >= enchantState.Dust.Length ? 0 : enchantState.Dust[dust];
            allLocked = locked >= rarity;
            can = !allLocked && rarity > 0;
            return cost;
        }

        private void CostRow(Rect r, string title, string amount, int dust, float size)
        {
            MenuUi.Text(r, title, size, Color.white);
            if (amount == "") return;
            float right = r.xMax;
            if (dust >= 0) { ForgeImage(new Rect(right - 20f, r.center.y - 10f, 20f, 20f), DustSprites[dust]); right -= 28f; }
            MenuUi.Text(new Rect(right - 200f, r.y, 200f, r.height), amount, size, Color.white, TextAnchor.MiddleRight);
        }

        private void DrawEnchantSlot(ItemDataInfo d, int i, Rect slot, Vector2 mouse)
        {
            MenuUi.Fill(slot, EnchantSlotFrame);
            var inner = new Rect(slot.x + 4f, slot.y + 4f, slot.width - 8f, slot.height - 8f);
            MenuUi.Fill(inner, new Color32(0x1E, 0x1E, 0x1E, 255));
            int code = d.Enchantments != null && i < d.Enchantments.Length ? d.Enchantments[i] : 0;
            var def = data.Enchant.Get(code);
            var lockR = new Rect(inner.xMax - inner.height, inner.y, inner.height, inner.height);
            var body = new Rect(inner.x + 2f, inner.y + 2f, lockR.x - 2f - (inner.x + 2f), inner.height - 4f);
            MenuUi.Fill(body, def != null && def.Unique ? new Color32(0x6A, 0x58, 0x2E, 255) : EnchantSlotBack);
            if (def == null)
            {
                MenuUi.Text(body, "<empty>", 18f, EnchantEmpty, TextAnchor.MiddleCenter);
            }
            else
            {
                var iconR = new Rect(body.x + 4f, body.center.y - 13f, 26f, 26f);
                ForgeImage(iconR, "slot_enchantment_bg");
                EnchantIcon(MenuUi.Px(new Rect(iconR.x + 2f, iconR.y + 2f, 22f, 22f)), def, EnchantRules.LevelOf(code));
                string name = EnchantRules.Title(def, EnchantRules.LevelOf(code));
                float room = body.width - 40f;
                float size = MenuUi.TextWidth(name, 18f) > room ? 14f : 18f;
                MenuUi.Text(new Rect(body.x + 38f, body.y - 1f, room, body.height), name, size, Color.white);
                if (body.Contains(mouse))
                    enchantTip = name + "\n" + EnchantRules.Sentence(def, EnchantRules.LevelOf(code)) + (def.Effects.All(f => EnchantRules.Works(f)) ? "" : "\n(not in this game yet)");
            }

            bool on = (enchantLocks & (1 << i)) != 0, over = lockR.Contains(mouse);
            MenuUi.Fill(lockR, over ? new Color32(0x6E, 0x6E, 0x6E, 255) : EnchantSlotBack);
            ForgeImage(new Rect(lockR.center.x - 9f, lockR.center.y - 9f, 18f, 18f), on ? "icon_lock" : "icon_unlock", on ? Color.white : EnchantLockOpen);
            if (over) enchantTip = on ? "Locked: this enchantment stays on a reroll" : "Lock this enchantment so a reroll keeps it (doubles the cost)";
            if (MenuUi.Clicked(lockR)) enchantLocks ^= 1 << i;
        }

        private static void DrawEnchantTip(string tip, Vector2 mouse, float W, float H)
        {
            float w = 300f, h = MenuUi.TextHeight(tip, 15f, w - 16f) + 14f;
            var r = new Rect(Mathf.Min(mouse.x + 14f, W - w - 4f), Mathf.Min(mouse.y + 14f, H - h - 4f), w, h);
            MenuUi.Fill(r, new Color32(0x1E, 0x1E, 0x1E, 0xF0));
            MenuUi.Fill(new Rect(r.x, r.y, r.width, 1f), new Color32(0x6E, 0x6E, 0x6E, 255));
            MenuUi.Fill(new Rect(r.x, r.yMax - 1f, r.width, 1f), new Color32(0x6E, 0x6E, 0x6E, 255));
            MenuUi.Text(new Rect(r.x + 8f, r.y + 7f, w - 16f, h - 14f), tip, 15f, Color.white, TextAnchor.UpperLeft, true);
        }

        private static readonly Color EnchantTeal = new Color32(0xA6, 0xE3, 0xD8, 255), EnchantCyan = new Color32(0x4F, 0xD9, 0xE8, 255);
        private static readonly int[] BoostStat = { 0, 3, 20, 21, 22, 26, 27, 28 };

        private int TipRarity(ObjectInfo info, ItemDataInfo custom)
        {
            return custom == null || !data.Enchant.Slots.ContainsKey(info.Type) ? 0 : Mathf.Clamp(custom.Rarity, 0, EnchantRules.MaxSlots);
        }

        private List<int> TipEnchants(ObjectInfo info, ItemDataInfo custom)
        {
            int rarity = TipRarity(info, custom);
            if (rarity < 1 || custom.Enchantments == null) return null;
            var codes = custom.Enchantments.Take(rarity).Where(c => data.Enchant.Get(c) != null).ToList();
            return codes.Count > 0 ? codes : null;
        }

        private int TipPowerLevel(ObjectInfo info, int rarity, List<int> codes)
        {
            return rarity < 1 || info.PowerLevel <= 0f ? 0 : EnchantRules.PowerLevel(data.Enchant, info.PowerLevel, codes);
        }

        private float TipDamageMult(List<int> codes) { return codes == null ? 1f : Mathf.Max(0f, 1f + EnchantRules.Sum(data.Enchant, codes).WeaponDamage / 100f); }
        private float TipFireMult(List<int> codes) { return codes == null ? 1f : Mathf.Max(0.1f, 1f + EnchantRules.Sum(data.Enchant, codes).FireRate / 100f); }

        private void AddEnchantBonuses(ObjectInfo info, List<int> codes, List<TipLine> bonuses)
        {
            if (codes == null) return;
            var t = EnchantRules.Sum(data.Enchant, codes);
            var own = new float[8];
            foreach (var b in info.EquipBonuses)
            {
                int k = System.Array.IndexOf(BoostStat, b.Key);
                if (k >= 0) own[k] += b.Value;
            }
            for (int i = 0; i < 8; i++)
                if (t.Flat[i] != 0f) bonuses.Add(new TipLine((t.Flat[i] > 0 ? "+" : "-") + Decimals(Mathf.Abs(t.Flat[i])) + " " + BonusName(BoostStat[i]), t.Flat[i] < 0 ? Worse : Same));
            for (int i = 0; i < 8; i++)
            {
                float a = t.Relative[i] / 100f * (own[i] + t.Flat[i]);
                for (int j = 0; j < 8; j++) a += t.Conversion[i, j] / 100f * (own[j] + t.Flat[j]);
                a = Mathf.Round(a * 100f) / 100f;
                if (a != 0f) bonuses.Add(new TipLine((a > 0 ? "+" : "-") + Decimals(Mathf.Abs(a)) + " " + BonusName(BoostStat[i]), a < 0 ? Worse : EnchantCyan));
            }
        }

        private readonly Dictionary<int, string> enchantTipTexts = new Dictionary<int, string>();
        private GUIStyle enchantHeadStyle, enchantHeadFor;

        private string EnchantTipText(int code)
        {
            string kept;
            if (enchantTipTexts.TryGetValue(code, out kept)) return kept;
            var d = data.Enchant.Get(code);
            int level = EnchantRules.LevelOf(code);
            bool works = d.Effects.All(f => EnchantRules.Works(f));
            return enchantTipTexts[code] = Tag(Color.white, EnchantRules.Title(d, level) + ": ") + Tag(EnchantTeal, EnchantRules.Sentence(d, level)) + (works ? "" : Tag(Faint, " (not in this game yet)"));
        }

        private float EnchantSectionHeight(List<int> codes, GUIStyle line, float inner)
        {
            if (codes == null) return 0f;
            float h = 9f + TmpGui.LineHeight(line) + 8f;
            foreach (int c in codes) h += Mathf.Max(24f, TmpGui.CalcHeight(line, EnchantTipText(c), inner - TipIconW)) + 8f;
            return h;
        }

        private float DrawEnchantSection(float x, float ly, float inner, GUIStyle line, int rarity, List<int> codes)
        {
            Fill(new Rect(x, ly + 3f, inner, 2f), RarityColor(rarity) * new Color(0.6f, 0.6f, 0.6f, 1f));
            ly += 9f;
            if (enchantHeadFor != line) { enchantHeadStyle = new GUIStyle(line) { fontSize = line.fontSize + 2 }; enchantHeadFor = line; }
            UiText.Flat(new Rect(x, ly, inner, TmpGui.LineHeight(line) + 4f), "Enchantments", enchantHeadStyle, new Color32(0xD8, 0xD8, 0xD8, 255));
            ly += TmpGui.LineHeight(line) + 8f;
            foreach (int c in codes)
            {
                string text = EnchantTipText(c);
                float rowH = Mathf.Max(24f, TmpGui.CalcHeight(line, text, inner - TipIconW));
                EnchantIcon(new Rect(x + 2f, ly, 24f, 24f), data.Enchant.Get(c), EnchantRules.LevelOf(c));
                RichLabel(new Rect(x + TipIconW, ly, inner - TipIconW, rowH), text, line, Color.white);
                ly += rowH + 8f;
            }
            return ly;
        }

        private const float TipIconW = 32f;

        private void EnchantIcon(Rect r, EnchantDef d, int level)
        {
            int cell = d == null ? -1 : EnchantRules.IconOf(d, level);
            var sp = cell >= 0 && !string.IsNullOrEmpty(d.IconSheet) ? sheets.Get(d.IconSheet, cell) : null;
            if (sp != null) GuiBatch.DrawTexture(r, sp.texture, ScaleMode.ScaleToFit);
        }

        private void SwapSlotData(int slotA, int slotB)
        {
            ItemDataInfo a = DataAt(slotA), b = DataAt(slotB);
            string rawA = DataRawAt(slotA), rawB = DataRawAt(slotB);
            SetSlotData(slotA, b, rawB);
            SetSlotData(slotB, a, rawA);
        }

        private string DataRawAt(int slot)
        {
            if (IsVault(slot)) return null;
            var o = OwnerOf(slot);
            int n = IndexIn(slot);
            return o == null || o.ItemDataRaw == null || n >= o.ItemDataRaw.Length ? null : o.ItemDataRaw[n];
        }

        private void SetSlotData(int slot, ItemDataInfo d, string raw)
        {
            if (IsVault(slot)) { int v = slot - VaultFirst; if (v >= 0 && v < vaultData.Length) vaultData[v] = d; return; }
            var o = OwnerOf(slot);
            int n = IndexIn(slot);
            if (o == null) return;
            if (o.ItemData == null || o.ItemDataRaw == null)
            {
                if (d == null) return;
                o.ItemData = new ItemDataInfo[12 + PackMax]; o.ItemDataRaw = new string[12 + PackMax];
            }
            if (n >= o.ItemData.Length) return;
            o.ItemData[n] = d;
            o.ItemDataRaw[n] = raw;
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
