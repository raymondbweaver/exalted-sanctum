using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private bool petOverview;

        private const float PetOverviewW = 224.55f, PetOverviewTop = 58f, PetOverviewHeader = 59.44f, PetOverviewInfo = 154.04f, PetOverviewGrid = 100f;
        private const float PetBagTop = 7f, PetBagBottom = 24f, PetBagCell = 44f, PetBagGap = 2f;
        private static readonly Color PetDivider = new Color32(0x1F, 0x1F, 0x1F, 255);
        private const float PetLayoutGap = 4f;
        private static int petTrinkets;
        private int dragBag = -1;

        private static int PetTrinketSlots(WorldObject pet)
        {
            return 0;
        }

        private static float PetTrinketRow { get { return petTrinkets > 0 ? PetBagCell + PetLayoutGap : 0f; } }

        private static Rect PetOverviewRect
        {
            get
            {
                float bag = PetBagTop + PetTrinketRow + 2f * PetBagCell + PetBagGap + PetBagBottom;
                return new Rect(-4f - PetOverviewW, PetOverviewTop, PetOverviewW, 2f + PetOverviewHeader + PetOverviewInfo + PetOverviewGrid + bag + 2f);
            }
        }

        internal void TogglePetOverview(WorldObject me)
        {
            if (!petOverview && FollowingPet(me) == null) { AudioManager.Play("error"); return; }
            petOverview = !petOverview;
            if (petOverview) attrWindow = exaltWindow = false;
        }

        private static Rect PetBagSlot(int k)
        {
            var w = PetOverviewRect;
            float top = w.y + 2f + PetOverviewHeader + PetOverviewInfo + PetOverviewGrid + PetBagTop + PetTrinketRow;
            float left = w.x + 2f + 17.28f;
            return new Rect(left + (k % 4) * (PetBagCell + PetBagGap), top + (k / 4) * (PetBagCell + PetBagGap), PetBagCell, PetBagCell);
        }

        private static Rect PetTrinketSlot(int k)
        {
            var w = PetOverviewRect;
            float top = w.y + 2f + PetOverviewHeader + PetOverviewInfo + PetOverviewGrid + PetBagTop;
            return new Rect(w.x + 2f + 17.28f + k * (PetBagCell + PetBagGap), top, PetBagCell, PetBagCell);
        }

        private bool PetBagLocked(WorldObject me, out string why)
        {
            why = AreaName == "Pet Yard" ? "Can't access in Pet Yard" : (Stat(me, StatsType.Effects) & CombatSystem.FxInCombat) != 0 ? "Can't withdraw items in combat" : null;
            return AreaName == "Pet Yard";
        }

        private void DrawPetOverview(WorldObject me, Vector2 mouse, Event e)
        {
            var pet = FollowingPet(me);
            if (pet == null) { petOverview = false; return; }
            petTrinkets = Mathf.Clamp(PetTrinketSlots(pet), 0, 4);
            var w = PetOverviewRect;
            Fill(new Rect(w.x + 4f, w.y + 4f, w.width - 8f, w.height - 8f), new Color32(0x33, 0x33, 0x33, 255));
            HudArt.Sliced(w, "side_back");
            float x = w.x + 2f, iw = w.width - 4f, cx = w.center.x;

            var head = new Rect(x, w.y + 2f, iw, PetOverviewHeader);
            Fill(head, PetHead);
            HudArt.Text(new Rect(x + 6f, head.y + 7f, iw - 12f, 32f), PetName(pet), 26f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 14f);

            float iy = head.yMax;
            var pic = PetPicture(pet);
            if (pic != null) GuiBatch.DrawTexture(new Rect(cx - 44f, iy + 40f - 44f, 88f, 88f), pic, ScaleMode.ScaleToFit);
            int rarity = PetRarityOf(pet), cap = Mathf.Max(1, Stat(pet, StatsType.PetMaxLevel)), open = PetAbilitiesOpen(rarity);
            HudArt.Text(new Rect(x, iy + 84f, iw, 16f), PetRarities[rarity], 16f, PetRarityText, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            var fam = new Rect(cx - 58.67f, iy + 110f - 9.33f, 117.33f, 18.67f);
            Fill(fam, FamilyColour(PetFamilyOf(pet)));
            HudArt.Text(fam, FamilyLabel(PetFamilyOf(pet)), 15f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            Fill(new Rect(cx - 107f, iy + 143f - 1.5f, 214f, 3f), PetDivider);

            var grid = new Rect(x, iy + PetOverviewInfo, iw, PetOverviewGrid);
            Fill(grid, PetPanelBack);
            for (int k = 0; k < 3; k++)
            {
                var row = new Rect(cx - 95f, grid.y + (PetOverviewGrid - 84f) / 2f + k * 28f, 190f, 28f);
                bool on = k < open;
                HudArt.Text(new Rect(row.x, row.y + 2f, 140f, 18f), AbilityName(pet, k), 16f, on ? PetAbilityName : MenuUi.Grey, TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f);
                var bar = new Rect(row.x, row.yMax - 3f - 8f, row.width, 8f);
                Fill(bar, PetBarBack);
                if (!on) continue;
                int level = Stat(pet, (StatsType)((int)StatsType.PetAbilityLevel1 + k)), points = Stat(pet, (StatsType)((int)StatsType.PetAbilityPoints1 + k));
                HudArt.Text(new Rect(row.x, row.y + 2f, row.width, 18f), level >= cap ? "Lvl Max" : "Lvl " + level + "/" + cap, 16f, Color.white, TextAnchor.MiddleRight, HudArt.Look.Plain);
                if (level >= cap) Fill(bar, PetBarMax);
                else Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01((float)PetRules.LevelProgress(level, cap, points)), bar.height), PetBarFill);
            }

            var bag = new Rect(x, grid.yMax, iw, w.yMax - 2f - grid.yMax);
            HudArt.Sliced(bag, "gui_container_bottom");
            int have = PetInvSlots(pet);
            string why;
            bool locked = PetBagLocked(me, out why);
            for (int k = 0; k < petTrinkets; k++)
                HudArt.Draw(PetTrinketSlot(k), k == 0 ? "gui_inventory_cl" : k == 3 ? "gui_inventory_cr" : "gui_inventory");
            for (int k = 0; k < PetRules.MaxInvSlots; k++)
            {
                var r = PetBagSlot(k);
                string sprite = k == 0 ? "gui_inventory_tl" : k == 3 ? "gui_inventory_tr" : k == 4 ? "gui_inventory_bl" : k == 7 ? "gui_inventory_br" : "gui_inventory";
                HudArt.Draw(r, sprite, k < have ? Color.white : new Color(1f, 1f, 1f, 0.3f));
                int item = k < have ? PetBagItem(pet, k) : -1;
                if (!Empty(item) && k != dragBag) DrawSlotItem(r, item, pet.ItemData != null && k < pet.ItemData.Length ? pet.ItemData[k] : null, -1, false);
                if (!Empty(item) && r.Contains(mouse)) hoverItem = item;
                if (k >= have || Empty(item) || locked || e.type != EventType.MouseDown || e.button != 0 || !r.Contains(mouse) || dragSlot >= 0 || dragQuick >= 0) continue;
                bool shift = e.shift || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if ((e.clickCount >= 2 && Options.Bool("contextualClick", true)) || shift)
                {
                    if (why != null) AudioManager.Play("error");
                    else Withdraw(me, pet, k);
                }
                else { dragBag = k; dragItem = item; AudioManager.QuietClick = true; }
                e.Use();
            }
            if (locked) HudArt.Sliced(bag, "gui_container_bottom", new Color32(0xFF, 0xFF, 0xFF, 0x64));
            if (why != null) HudArt.Text(new Rect(cx - 109.5f, bag.yMax - 9.86f - 8.5f, 219f, 17.09f), why, 15f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            PetOverviewForCheck = PetName(pet) + " slots " + have + (petTrinkets > 0 ? " trinkets " + petTrinkets : "") + (why != null ? ", \"" + why + "\"" : "");
        }

        private bool DropOnPetOverview(WorldObject me, Vector2 mouse, int from)
        {
            if (!petOverview || !PetOverviewRect.Contains(mouse)) return false;
            var pet = FollowingPet(me);
            string why;
            if (pet == null || PetBagLocked(me, out why) || from < 4 || from >= BagFirst || PetInvSlots(pet) == 0) { AudioManager.Play("error"); return true; }
            for (int k = 0; k < petTrinkets; k++) if (PetTrinketSlot(k).Contains(mouse)) { AudioManager.Play("error"); return true; }
            int to = -1;
            for (int k = 0; k < PetInvSlots(pet); k++) if (PetBagSlot(k).Contains(mouse) && Empty(PetBagItem(pet, k))) to = k;
            if (to < 0) { Deposit(me, pet, from); return true; }
            SendBagSwap(me, new ObjectSlot { ObjectId = me.Id, SlotId = (byte)from, ObjectType = unchecked((short)SlotItem(me, from)) },
                new ObjectSlot { ObjectId = pet.Id, SlotId = (byte)to, ObjectType = -1 });
            return true;
        }

        private void DropFromBag(WorldObject me, Vector2 mouse)
        {
            int k = dragBag;
            dragBag = -1;
            var pet = FollowingPet(me);
            if (pet == null || k >= PetInvSlots(pet) || Empty(PetBagItem(pet, k))) return;
            string why;
            PetBagLocked(me, out why);
            var from = new ObjectSlot { ObjectId = pet.Id, SlotId = (byte)k, ObjectType = unchecked((short)PetBagItem(pet, k)) };
            if (petOverview && PetOverviewRect.Contains(mouse))
            {
                for (int t = 0; t < PetInvSlots(pet); t++)
                    if (t != k && PetBagSlot(t).Contains(mouse))
                        SendBagSwap(me, from, new ObjectSlot { ObjectId = pet.Id, SlotId = (byte)t, ObjectType = Empty(PetBagItem(pet, t)) ? (short)-1 : unchecked((short)PetBagItem(pet, t)) });
                return;
            }
            int target = SlotAt(mouse);
            if (target >= 0 && !IsCarried(target)) { AudioManager.Play("error"); return; }
            if (why != null && (target >= 0 || InventoryBox.Contains(mouse))) { AudioManager.Play("error"); return; }
            if (target >= 0)
            {
                int there = SlotItem(me, IndexIn(target));
                if (!Empty(there) && !SaddlebagTakes(there)) { AudioManager.Play("error"); return; }
                SendBagSwap(me, from, new ObjectSlot { ObjectId = me.Id, SlotId = (byte)IndexIn(target), ObjectType = Empty(there) ? (short)-1 : unchecked((short)there) });
            }
            else if (InventoryBox.Contains(mouse)) Withdraw(me, pet, k);
        }

        internal string PetOverviewForCheck = "";
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
