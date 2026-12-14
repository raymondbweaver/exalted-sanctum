using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const int ArtifactStorage = 1000;
        private static readonly string[] ArtifactSections = { "Equipped", "Inventory", "Backpack", "Backpack Extension", "Material Storage" };

        private int enchantArtifact = -1;
        private bool enchantArtifactsOpen;
        private float enchantArtifactScroll;
        private bool enchantIncompatOpen;

        private int ArtifactTypeAt(WorldObject me, int code)
        {
            if (code < 0) return -1;
            if (code < ArtifactStorage) return SlotItem(me, code);
            int n = code - ArtifactStorage;
            return n < forgeChestItems.Length ? forgeChestItems[n] : -1;
        }

        private ItemDataInfo ArtifactDataAt(WorldObject me, int code)
        {
            if (code < ArtifactStorage) return DataAt(me, code);
            int n = code - ArtifactStorage;
            return forgeChestData != null && n < forgeChestData.Length ? forgeChestData[n] : null;
        }

        private static int ArtifactSectionOf(int code)
        {
            return code >= ArtifactStorage ? 4 : code < 4 ? 0 : code < 12 ? 1 : code < 20 ? 2 : 3;
        }

        private EnchantArtifactDef EnchantArtifactOf(WorldObject me)
        {
            if (enchantArtifact < 0) return null;
            EnchantArtifactDef a;
            int type = ArtifactTypeAt(me, enchantArtifact);
            if (Empty(type) || !data.Enchant.Artifacts.TryGetValue(type, out a)) { enchantArtifact = -1; return null; }
            return a;
        }

        private List<int> EnchantArtifactSlots(WorldObject me)
        {
            var list = new List<int>();
            for (int s = 0; s < 12 + BackpackSize(me); s++) if (UsableArtifact(SlotItem(me, s))) list.Add(s);
            for (int n = 0; n < forgeChestItems.Length; n++) if (UsableArtifact(forgeChestItems[n])) list.Add(ArtifactStorage + n);
            return list;
        }

        private bool UsableArtifact(int type)
        {
            EnchantArtifactDef a;
            return !Empty(type) && data.Enchant.Artifacts.TryGetValue(type, out a) && data.Enchant.Lists.ContainsKey(a.List);
        }

        private string ArtifactName(int type)
        {
            ObjectInfo info;
            if (!data.Objects.TryGetValue(type, out info)) return "0x" + type.ToString("x");
            return string.IsNullOrEmpty(info.DisplayId) ? info.Id : info.DisplayId;
        }

        private string ArtifactExtraDescription(int type)
        {
            ObjectInfo info;
            string text = "";
            if (data.Objects.TryGetValue(type, out info))
                foreach (var tip in info.ExtraTips) if (tip.Key == "Additional Effect") text = tip.Value;
            return text;
        }

        private void DrawArtifactSelector(WorldObject me, Rect selector, Vector2 mouse)
        {
            var art = EnchantArtifactOf(me);
            if (art == null)
                MenuUi.Text(new Rect(selector.x + 48f, selector.y, selector.width - 100f, selector.height), "No Artifact", 28f, Color.white);
            else
            {
                int type = ArtifactTypeAt(me, enchantArtifact);
                var icon = new Rect(selector.x + 6f, selector.center.y - 17f, 34f, 34f);
                Icon(MenuUi.Px(icon), type, ArtifactDataAt(me, enchantArtifact));
                if (enchantArtifact >= ArtifactStorage) ForgeImage(new Rect(icon.xMax - 13f, icon.yMax - 13f, 14f, 14f), "icon_chest");
                float w = selector.width - 100f;
                string extra = ArtifactExtraDescription(type);
                float extraH = Mathf.Max(14f, MenuUi.TextHeight(extra, 12f, w)), top = selector.center.y - (26f + extraH) / 2f;
                MenuUi.Text(new Rect(selector.x + 48f, top, w, 26f), ArtifactName(type), 24f, Color.white);
                MenuUi.Text(new Rect(selector.x + 48f, top + 26f, w, extraH), extra, 12f, new Color32(0xCC, 0xCC, 0xCC, 0xFF), TextAnchor.UpperLeft, true);
            }
            if (selector.Contains(mouse) && Event.current.type == EventType.MouseDown && Event.current.button == 0 && !enchantArtifactsOpen)
            {
                enchantArtifactsOpen = true;
                enchantArtifactScroll = 0f;
                Event.current.Use();
            }
        }

        private static Rect ArtifactSelectorRect(Rect right) { return new Rect(right.x, right.y + 181.6f, right.width, 42f); }

        private struct ArtifactCell { public int Code; public bool Head; public int Section; public Rect R; }
        private const float ArtifactRowStep = 44f + 4f;

        private List<ArtifactCell> ArtifactCells(WorldObject me, float width, out float height)
        {
            const float rowH = 44f, headH = 30f, gap = 4f;
            var cells = new List<ArtifactCell> { new ArtifactCell { Code = -1, R = new Rect(0f, 0f, width, rowH) } };
            float y = rowH + gap;
            int section = -1, col = 0;
            foreach (int code in EnchantArtifactSlots(me))
            {
                if (ArtifactSectionOf(code) != section)
                {
                    if (col == 1) y += rowH + gap;
                    section = ArtifactSectionOf(code);
                    cells.Add(new ArtifactCell { Code = -1, Head = true, Section = section, R = new Rect(0f, y, width, headH) });
                    y += headH + gap;
                    col = 0;
                }
                float w = (width - gap) / 2f;
                cells.Add(new ArtifactCell { Code = code, Section = section, R = new Rect(col * (w + gap), y, w, rowH) });
                if (col == 1) { y += rowH + gap; col = 0; } else col = 1;
            }
            if (col == 1) y += rowH + gap;
            height = y;
            return cells;
        }

        private void DrawArtifactList(WorldObject me, Rect right, Vector2 mouse, bool draw)
        {
            if (!enchantArtifactsOpen) return;
            var e = Event.current;
            if (draw && e.type != EventType.Repaint) return;
            var selector = ArtifactSelectorRect(right);
            var box = new Rect(selector.x + 13.26f, selector.yMax, selector.width - 28.36f, Mathf.Min(229.4f, right.yMax - selector.yMax));
            float total;
            var cells = ArtifactCells(me, box.width - 48f, out total);
            total += 16f;
            float max = Mathf.Max(0f, total - box.height);
            var track = new Rect(box.xMax - 5f - 16f, box.y + 24f, 16f, box.height - 48f);
            var up = new Rect(track.center.x - 8f, track.y - 10f - 8f, 16f, 16f);
            var down = new Rect(track.center.x - 8f, track.yMax + 10f - 8f, 16f, 16f);
            float hh = Mathf.Max(20f, track.height * Mathf.Min(1f, box.height / Mathf.Max(1f, total)));
            enchantArtifactScroll = Mathf.Clamp(enchantArtifactScroll, 0f, max);
            var clip = new Rect(box.x + 8f, box.y, box.width - 48f, box.height);
            if (!draw)
            {
                if (e.type == EventType.MouseDown && e.button == 0 && (up.Contains(mouse) || down.Contains(mouse)))
                {
                    enchantArtifactScroll = Mathf.Clamp(enchantArtifactScroll + (up.Contains(mouse) ? -ArtifactRowStep : ArtifactRowStep), 0f, max);
                    e.Use(); return;
                }
                enchantArtifactScroll = ScrollDrag.Update("enchant.artifacts", track, ScrollDrag.Handle(track, hh, enchantArtifactScroll, max, true), enchantArtifactScroll, max, box.height, true, mouse);
                if (e.type == EventType.Used) return;
                if (box.Contains(mouse) && e.type == EventType.ScrollWheel) { enchantArtifactScroll += e.delta.y * 20f; e.Use(); return; }
                if (e.type != EventType.MouseDown) return;
                if (box.Contains(mouse))
                {
                    var at = new Vector2(mouse.x - clip.x, mouse.y - clip.y - 8f + enchantArtifactScroll);
                    var hit = cells.Where(c => !c.Head && c.R.Contains(at)).ToList();
                    if (hit.Count == 0 || !clip.Contains(mouse)) { e.Use(); return; }
                    enchantArtifact = hit[0].Code;
                }
                enchantArtifactsOpen = false;
                e.Use();
                return;
            }
            ForgeSliced(box, "pet_collections_container", new Color32(0xCC, 0xCC, 0xCC, 255));
            ForgeSliced(track, "attributes_stats_list_dynamic", new Color32(0x32, 0x32, 0x32, 255));
            ForgeImage(up, "scroll_up");
            ForgeImage(down, "scroll_down");
            if (max > 0f) ForgeSliced(ScrollDrag.Handle(track, hh, enchantArtifactScroll, max, true), "attributes_stats_list_dynamic", new Color32(0xB3, 0xB3, 0xB3, 255));
            BeginViewport(clip);
            foreach (var c in cells)
            {
                var r = new Rect(clip.x + c.R.x, clip.y + 8f + c.R.y - enchantArtifactScroll, c.R.width, c.R.height);
                if (r.yMax < clip.y || r.y > clip.yMax) continue;
                if (c.Head)
                {
                    MenuUi.Fill(r, EnchantSectionBack);
                    MenuUi.Text(r, ArtifactSections[c.Section], 18f, EnchantSectionText, TextAnchor.MiddleCenter);
                    continue;
                }
                bool over = clip.Contains(mouse) && r.Contains(mouse);
                MenuUi.Fill(r, c.Code == enchantArtifact ? EnchantRowPicked : over ? new Color32(0x4A, 0x4A, 0x4A, 255) : EnchantRow);
                if (c.Code < 0) { MenuUi.Text(new Rect(r.x + 48f, r.y, r.width - 56f, r.height), "No Artifact", 20f, Color.white); continue; }
                int type = ArtifactTypeAt(me, c.Code);
                var icon = new Rect(r.x + 4f, r.center.y - 16f, 32f, 32f);
                Icon(MenuUi.Px(icon), type, ArtifactDataAt(me, c.Code));
                if (c.Code >= ArtifactStorage) ForgeImage(new Rect(icon.xMax - 12f, icon.yMax - 12f, 13f, 13f), "icon_chest");
                string name = ArtifactName(type);
                MenuUi.Text(new Rect(r.x + 40f, r.y, r.width - 44f, r.height), name, MenuUi.TextWidth(name, 16f) > r.width - 44f ? 12f : 16f, Color.white, TextAnchor.MiddleLeft, true);
            }
            GUI.EndClip();
        }

        private string ArtifactInfoLine(WorldObject me, ItemDataInfo d, int rarity)
        {
            var a = EnchantArtifactOf(me);
            if (a == null) return "If an artifact is selected, it might get consumed after use!";
            return ArtifactIncompatible(me, a, d, rarity).Count > 0
                ? "<color=#FFB000>!</color> Incompatible enchantments are locked. Some artifact effects may be lost."
                : "Artifact Selected";
        }

        private List<int> ArtifactIncompatible(WorldObject me, EnchantArtifactDef a, ItemDataInfo d, int rarity)
        {
            var slots = new List<int>();
            EnchantList pool;
            ObjectInfo info;
            if (a == null || d == null || d.Enchantments == null || !data.Enchant.Lists.TryGetValue(a.List, out pool)
                || !data.Objects.TryGetValue(SlotItem(me, enchantPick), out info)) return slots;
            var itemLabels = info.Labels ?? new string[0];
            var poolLabels = pool.Rules.Where(r => r.Kind == "EnchantmentEntryLabel").SelectMany(r => r.Include).Where(l => l != "ROLLABLE").ToList();
            var own = data.Enchant.ByType.Values.Where(x => x.Labels.Any(poolLabels.Contains) && x.Items.Any(itemLabels.Contains)).ToList();
            for (int i = 0; i < rarity && i < d.Enchantments.Length; i++)
            {
                var held = data.Enchant.Get(d.Enchantments[i]);
                if ((enchantLocks & (1 << i)) != 0 && held != null && own.Any(o => o.Incompatible.Any(held.Incompatible.Contains))) slots.Add(i);
            }
            return slots;
        }

        private int ArtifactRerollCost(WorldObject me, int locked, out int dust)
        {
            var a = EnchantArtifactOf(me);
            dust = a == null ? -1 : a.Dust;
            return EnchantRules.ArtifactCost(a, data.Enchant.Settings, locked);
        }

        private void DrawIncompatiblePopup(WorldObject me, float W, float H, Vector2 mouse)
        {
            if (!enchantIncompatOpen) return;
            var a = EnchantArtifactOf(me);
            var d = enchantPick >= 0 ? DataAt(me, enchantPick) : null;
            int rarity = d == null ? 0 : Mathf.Clamp(d.Rarity, 0, EnchantRules.MaxSlots);
            var clash = ArtifactIncompatible(me, a, d, rarity);
            if (a == null || clash.Count == 0) { enchantIncompatOpen = false; return; }
            MenuUi.Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.55f));
            var box = new Rect(W / 2f - 260f, H / 2f - 70f - clash.Count * 25f, 520f, 160f + clash.Count * 50f);
            ForgeSliced(box, "pet_collections_container");
            var head = new Rect(box.x, box.y, box.width, 40f);
            ForgeSliced(head, "pet_collectionsHead");
            MenuUi.Text(new Rect(head.x + 15f, head.y, head.width - 60f, head.height), "Current Incompatible Enchants With " + ArtifactName(ArtifactTypeAt(me, enchantArtifact)), 20f, Color.white);
            var close = new Rect(head.xMax - 34f, head.y + 8f, 24f, 24f);
            ForgeImage(close, "icon_decline");
            float y = head.yMax + 10f;
            foreach (int i in clash)
            {
                int code = d.Enchantments[i];
                var def = data.Enchant.Get(code);
                var slot = new Rect(box.x + 20f, y, box.width - 40f, 42f);
                MenuUi.Fill(slot, EnchantSlotFrame);
                MenuUi.Fill(new Rect(slot.x + 4f, slot.y + 4f, slot.width - 8f, slot.height - 8f), EnchantSlotBack);
                EnchantIcon(MenuUi.Px(new Rect(slot.x + 10f, slot.center.y - 11f, 22f, 22f)), def, EnchantRules.LevelOf(code));
                MenuUi.Text(new Rect(slot.x + 42f, slot.y, slot.width - 50f, slot.height), EnchantRules.Title(def, EnchantRules.LevelOf(code)), 18f, Color.white);
                y += 50f;
            }
            int dust, have, artDust;
            bool can, allLocked;
            int locked = EnchantRules.LockedCount(enchantLocks, rarity);
            int cost = RerollCostOf(me, out dust, out have, out can, out allLocked), art = ArtifactRerollCost(me, locked, out artDust);
            CostRow(new Rect(box.x + 20f, y, box.width - 40f, 30f), "Sum", (artDust == dust ? cost + art : cost).ToString(), dust, 22f);
            if (artDust != dust) CostRow(new Rect(box.x + 20f, y, box.width - 40f - 40f - MenuUi.TextWidth(cost.ToString(), 22f), 30f), "", art.ToString(), artDust, 22f);
            var reroll = new Rect(box.center.x - 90f, box.yMax - 54f, 180f, 42f);
            ForgeSliced(reroll, "button_forge");
            if (reroll.Contains(mouse)) ForgeSliced(reroll, "button_hover");
            MenuUi.Text(reroll, "Reroll", 20f, Color.white, TextAnchor.MiddleCenter);
            if (MenuUi.Clicked(reroll)) { enchantIncompatOpen = false; SendEnchantReroll(true); }
            else if (MenuUi.Clicked(close)) enchantIncompatOpen = false;
        }

    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
