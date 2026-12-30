using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private bool Dismantlable(int item, ForgeRecipe recipe)
        {
            ForgeRecipe r;
            if (Empty(item) || !data.Forge.TryGetValue(item, out r) || !r.CanDismantle) return false;
            return recipe == null || recipe.Hide.Length == 0 || !LabelsOf(item).Any(l => Array.IndexOf(recipe.Hide, l) >= 0);
        }

        private List<int> DismantleSlots(WorldObject me, ForgeRecipe recipe)
        {
            var slots = new List<int>();
            for (int s = 4; s < 12 + BackpackSize(me); s++) if (Dismantlable(SlotItem(me, s), recipe)) slots.Add(s);
            return slots;
        }

        private List<int> DismantleVaultKeys(ForgeRecipe recipe)
        {
            var keys = new List<int>();
            for (int n = 0; n < VaultSlotCount; n++) if (Dismantlable(VaultItemAt(n), recipe)) keys.Add(ForgeVaultKey + n);
            return keys;
        }

        private int DismantleGroup(int item)
        {
            ForgeRecipe r;
            if (data.Forge.TryGetValue(item, out r))
                for (int m = ForgeRules.Materials - 1; m >= 0; m--) if (r.Gives[m] > 0) return ForgeRules.Materials - 1 - m;
            return DismantleGroups.Length - 1;
        }

        private ObjectSlot[] Picked(WorldObject me)
        {
            return forgePicked.Where(k => !Empty(ForgeKeyItem(me, k))).OrderBy(k => k)
                .Select(k => k >= ForgeVaultKey ? VaultForgeSlot(k - ForgeVaultKey)
                    : new ObjectSlot { ObjectId = me.Id, SlotId = (byte)k, ObjectType = unchecked((short)SlotItem(me, k)) }).ToArray();
        }

        private sealed class DismantleLine { public bool Divider; public int Group = -1; public List<int> Keys; public float Gap, H; }

        private List<DismantleLine> DismantleLines(WorldObject me, ForgeRecipe recipe, int perRow)
        {
            var lines = new List<DismantleLine>();
            Action<List<int>> rows = keys =>
            {
                for (int i = 0; i < keys.Count; i += perRow)
                {
                    var row = keys.Skip(i).Take(perRow).ToList();
                    lines.Add(new DismantleLine { Keys = row, Gap = 3f, H = row.Max(k => DismantleCellH(me, k)) });
                }
            };
            var carried = DismantleSlots(me, recipe);
            lines.Add(new DismantleLine { Divider = true, H = 16f });
            if (!forgeInventoryShut) rows(carried);
            var all = carried.Concat(DismantleVaultKeys(recipe)).ToList();
            for (int g = 0; g < DismantleGroups.Length; g++)
            {
                var keys = all.Where(k => DismantleGroup(ForgeKeyItem(me, k)) == g).ToList();
                if (keys.Count == 0) continue;
                lines.Add(new DismantleLine { Group = g, Gap = 9f, H = 16f });
                rows(keys);
            }
            return lines;
        }

        private int[] DismantleCounts(int item)
        {
            ForgeRecipe r;
            if (!data.Forge.TryGetValue(item, out r)) return new int[0];
            return Enumerable.Range(0, ForgeRules.Materials).Reverse().Where(m => r.Gives[m] > 0).Take(2).ToArray();
        }

        private float DismantleCellH(WorldObject me, int key)
        {
            int n = DismantleCounts(ForgeKeyItem(me, key)).Length;
            return ForgeSlot + (n > 0 ? 4f + n * ForgeCountLine : 0f);
        }

        private void DrawDismantle(WorldObject me, ForgeRecipe recipe, Rect head, Rect view, Rect info, Vector2 mouse, Event e)
        {
            ForgeSliced(head, "pet_collectionsHead");
            MenuUi.Text(new Rect(head.x + 12f, head.y, head.width - 24f, head.height), "Dismantle", 24f, Color.white);
            var infoIcon = new Rect(head.x + 12f + MenuUi.TextWidth("Dismantle", 24f) + 9f, head.center.y - 11f, 22f, 22f);
            ForgeImage(infoIcon, "icon_info");
            if (ForgeTakesInput && infoIcon.Contains(mouse)) forgeTip = DismantleInfo;

            ForgeSliced(view, "pet_collections_container");
            var vp = new Rect(view.x, view.y, view.width - 10f, view.height);
            var bar = new Rect(view.xMax - 5f - 16f, view.y + 24f, 16f, view.height - 48f);
            float gx = vp.x + 5f, gw = bar.x - 4f - gx;
            int perRow = Mathf.Max(1, Mathf.FloorToInt((gw + ForgeCell - ForgeSlot) / ForgeCell));
            var lines = DismantleLines(me, recipe, perRow);
            float total = 5f + lines.Sum(l => l.Gap + l.H) + 6f;
            if (ForgeTakesInput && e.type == EventType.ScrollWheel && vp.Contains(mouse)) { dismantleScroll += e.delta.y * 20f; e.Use(); }
            dismantleScroll = ForgeScrollbar(bar, dismantleScroll, total, vp.height, 2, mouse, e);
            bool live = ForgeTakesInput && vp.Contains(mouse);
            BeginViewport(vp);
            float y = vp.y + 5f - dismantleScroll;
            var divider = new Rect(gx, y, gw, 16f);
            bool any = false;
            foreach (var l in lines)
            {
                y += l.Gap;
                var r = new Rect(gx, y, gw, l.H);
                bool seen = r.yMax >= vp.y && r.y <= vp.yMax;
                if (l.Divider)
                {
                    divider = r;
                    ForgeSliced(r, "divider");
                    MenuUi.Text(new Rect(r.x, r.y - 1f, r.width, r.height), "In Inventory", 14f, Color.white, TextAnchor.MiddleCenter);
                    if (live && MenuUi.Clicked(r)) forgeInventoryShut = !forgeInventoryShut;
                }
                else if (l.Group >= 0)
                {
                    any = true;
                    if (seen)
                    {
                        ForgeSliced(r, DismantleBars[l.Group]);
                        MenuUi.Text(new Rect(r.x, r.y - 1f, r.width, r.height), DismantleGroups[l.Group], 14f, DismantleBarText[l.Group], TextAnchor.MiddleCenter);
                    }
                }
                else if (seen)
                    for (int i = 0; i < l.Keys.Count; i++)
                        DrawDismantleCell(me, l.Keys[i], new Rect(gx + i * ForgeCell, y, ForgeSlot, DismantleCellH(me, l.Keys[i])), live, mouse);
                y += l.H;
            }
            GUI.EndClip();
            var arrow = new Rect(divider.xMax - 14.56f - 14.56f, divider.center.y - 14.56f, 29.11f, 29.11f);
            if (lines.Any(l => l.Divider) && divider.yMin >= vp.y && divider.yMax <= vp.yMax) ForgeTurned(arrow, forgeInventoryShut ? 90f : 180f, () => ForgeImage(arrow, "icon_arrow"));
            if (!any)
            {
                var none = new Rect(view.x + 10f, view.center.y - 18f, view.width - 40f, 36f);
                ForgeSliced(none, "options_field_02", new Color32(0x5B, 0x5B, 0x5B, 255));
                MenuUi.Text(none, ForgeRules.NothingToDismantle, 18f, Color.white, TextAnchor.MiddleCenter);
            }
            ForgeImage(new Rect(vp.x + 2f, vp.yMax - 16f, vp.width - 4f, 16f), "scrollView_gradient_bottom");
            DrawDismantleInfo(info, mouse);
        }

        private void DrawDismantleCell(WorldObject me, int key, Rect r, bool live, Vector2 mouse)
        {
            bool picked = forgePicked.Contains(key);
            ForgeSliced(r, picked ? "slot_rarity_selected" : "slot_rarity_1");
            int item = ForgeKeyItem(me, key);
            Icon(MenuUi.Px(new Rect(r.x, r.y, ForgeSlot, ForgeSlot)), item, ForgeKeyData(me, key), -1, false);
            if (key < ForgeVaultKey) ForgeImage(new Rect(r.x + 32f, r.y + 3.5f, 14f, 14f), "icon_inventory");
            ForgeRecipe f;
            if (data.Forge.TryGetValue(item, out f))
            {
                var counts = DismantleCounts(item);
                for (int i = 0; i < counts.Length; i++)
                {
                    float cy = r.y + ForgeSlot + 10.8f + i * 17.1f;
                    string n = f.Gives[counts[i]].ToString();
                    float w = MenuUi.TextWidth(n, 16f);
                    MenuUi.Text(new Rect(r.x + 4f, cy - 9f, w + 1f, 18f), n, 16f, Color.white);
                    ForgeImage(new Rect(r.x + 4f + w + 1f, cy - 10f, 20f, 20f), MaterialSprites[counts[i]]);
                }
            }
            if (live && r.Contains(mouse)) forgeTipKey = key;
            if (live && MenuUi.Clicked(r))
            {
                if (picked) forgePicked.Remove(key); else forgePicked.Add(key);
                AudioManager.Play("inventory_move_item");
                if (!picked && forgeTutorial == 2) forgeTutorial = 3;
            }
        }

        private void DrawDismantleInfo(Rect info, Vector2 mouse)
        {
            ForgeSliced(info, "slot_off", new Color(1f, 1f, 1f, 0.8f));
            ForgeSliced(new Rect(info.x, info.y + 24f, 24f, 24f), "popup_deco", Color.black, true);
            ForgeSliced(new Rect(info.xMax - 24f, info.y + 24f, 24f, 24f), "popup_deco", Color.black);
            ForgeSliced(new Rect(info.x, info.yMax - 24f, 24f, 24f), "popup_deco", Color.black, true);
            ForgeSliced(new Rect(info.xMax - 24f, info.yMax - 24f, 24f, 24f), "popup_deco", Color.black);
            if (forgeOffers.Length == 0)
            {
                MenuUi.Text(info, "Select items to dismantle", 16f, Color.white, TextAnchor.MiddleCenter);
                return;
            }
            var gives = new Rect(info.x + 32f, info.y + 18f, info.width - 64f, 30f);
            ForgeSliced(gives, "campaign_progress_back");
            float gw = gives.width / ForgeRules.Materials;
            for (int m = ForgeRules.Materials - 1, k = 0; m >= 0; m--, k++)
            {
                int add = forgeOffered.Where(f => f != null).Sum(f => f.Gives[m]);
                var cell = new Rect(gives.x + k * gw, gives.y, gw, gives.height);
                MenuUi.Text(new Rect(cell.x, cell.y, cell.width / 2f, cell.height), "+" + add, 18f, Color.white, TextAnchor.MiddleRight);
                ForgeImage(new Rect(cell.center.x + 11.24f - 12f, cell.center.y - 12f, 24f, 24f), MaterialSprites[m]);
            }
            var dismantle = ForgeRules.Dismantle(forgeOffered, forgeHave, forgeCaps, forgeFire, data.ForgeSettings.DismantleFirePercent);
            bool ok = dismantle.Ok;
            var proceed = new Rect(info.center.x - 87.5f, info.y + 60.4f, 175f, 29f);
            ForgeSliced(proceed, "button_red", ok ? Color.white : new Color(0.78f, 0.78f, 0.78f, 0.5f));
            if (ok && proceed.Contains(mouse)) ForgeSliced(proceed, "button_hover");
            float tw = MenuUi.TextWidth("Dismantle", 18f), tcx = proceed.center.x - 16f;
            MenuUi.Text(new Rect(tcx - tw / 2f, proceed.y - 2f, tw + 2f, proceed.height), "Dismantle", 18f, Color.white);
            ForgeImage(new Rect(tcx - tw / 2f - 10f - 7f, proceed.center.y - 1f - 7f, 14f, 14f), "DangerSmall");
            string c = dismantle.Forgefire.ToString();
            float cw = MenuUi.TextWidth(c, 18f), ccx = proceed.xMax - 50f;
            MenuUi.Text(new Rect(ccx - cw / 2f, proceed.y - 2f, cw + 1f, proceed.height), c, 18f, Color.white);
            ForgeImage(new Rect(ccx + cw / 2f - 8f, proceed.center.y - 16f, 32f, 32f), "fireforge-points");
            if (ok && ForgeTakesInput && MenuUi.Clicked(proceed)) { AudioManager.Click(); AskForge(false); }
            if (forgeRecipe < 0 && forgeOffered.Any(f => f != null && f.Gives.Sum() == 0 && f.DismantleForgefire == 0))
                MenuUi.Text(new Rect(info.center.x - 267f, info.yMax - 17f, 534f, 20f), "Some selected items will be ignored", 16f, Color.white, TextAnchor.MiddleCenter);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
