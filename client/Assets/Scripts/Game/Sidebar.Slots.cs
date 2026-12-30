using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        internal static StatsType SlotStat(int index) { return index < 12 ? (StatsType)((int)StatsType.Inventory0 + index) : (StatsType)((int)StatsType.Backpack0 + index - 12); }
        private static int SlotItem(WorldObject o, int slot) { return Stat(o, SlotStat(slot)); }
        private static bool Empty(int item) { return item <= 0 || item == 0xffff; }
        internal static int BackpackSize(WorldObject me) { return Mathf.Clamp(Stat(me, StatsType.BackpackSlots), 0, PackMax); }

        private static bool IsBag(int slot) { return slot >= BagFirst && slot < PackFirst; }
        private WorldObject OwnerOf(int slot) { return IsBag(slot) || IsVault(slot) ? interactive : host.Me; }
        private static int IndexIn(int slot) { return IsBag(slot) ? slot - BagFirst : IsVault(slot) ? slot - VaultFirst : slot >= PackFirst ? slot - PackFirst + 12 : slot; }
        private static bool IsCarried(int slot) { return (slot >= 4 && slot < BagFirst) || (slot >= PackFirst && slot < VaultFirst); }
        private int ItemAt(int slot) { if (IsVault(slot)) return VaultItem(slot - VaultFirst); var o = OwnerOf(slot); return o == null ? 0 : SlotItem(o, IndexIn(slot)); }
        private ItemDataInfo DataAt(int slot) { if (IsVault(slot)) return VaultData(slot - VaultFirst); var o = OwnerOf(slot); int n = IndexIn(slot); return o == null || o.ItemData == null || n >= o.ItemData.Length ? null : o.ItemData[n]; }

        private int FreeCarriedSlot(WorldObject me)
        {
            for (int t = 4; t < BagFirst; t++) if (Empty(SlotItem(me, t))) return t;
            for (int k = 0; k < BackpackSize(me); k++) if (Empty(SlotItem(me, 12 + k))) return PackFirst + k;
            return -1;
        }

        private int SlotAt(Vector2 mouse)
        {
            for (int i = 0; i < slotRects.Length; i++) if (slotRects[i].Contains(mouse)) return i;
            return -1;
        }

        private ObjectSlot MakeSlot(int slot) { return new ObjectSlot { ObjectId = OwnerOf(slot).Id, SlotId = (byte)IndexIn(slot), ObjectType = (short)ItemAt(slot) }; }

        public void UseSlot(int slot, Vector2 at)
        {
            var me = host.Me;
            if (me == null || ItemAt(slot) <= 0 || ItemAt(slot) == 0xffff) return;
            if (AsksSkinRecycle(slot, at)) return;
            if (OpensInfoPopup(slot)) return;
            if (trading != null && slot >= 4) return;
            if (slot == 1 && dashItem == ItemAt(1) && Time.time < dashWindowEnd) { TryDash(at); return; }
            if (slot == 1)
            {
                if (Time.time < abilityUntil) { AudioManager.Play("error"); return; }
                if ((Stat(me, StatsType.Effects2) & CombatSystem.Fx2Silenced) != 0) { AudioManager.Play("error"); return; }
                ObjectInfo dash;
                if (((Stat(me, StatsType.Effects) & (1 << 13)) != 0 || (Stat(me, StatsType.Effects2) & CombatSystem.Fx2Petrified) != 0) &&
                    data.Objects.TryGetValue(ItemAt(slot), out dash) && dash.Activates.Any(a => a.Kind == "ChannelDash")) { AudioManager.Play("error"); return; }
                if ((Stat(me, StatsType.Effects) & CombatSystem.FxUnstable) != 0)
                {
                    float reach = Vector2.Distance(me.Position, at), turn = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    at = me.Position + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * reach;
                }
                ObjectInfo ab;
                if (data.Objects.TryGetValue(ItemAt(slot), out ab) && Stat(me, StatsType.MP) < AbilityCost(ab)) { AudioManager.Play("no_mana"); return; }
                if (data.Objects.TryGetValue(ItemAt(slot), out ab) && !CanTeleportTo(ab, ref at)) { AudioManager.Play("error"); return; }
                if (ab != null) at = CastAim(ab, at);
                if (data.Objects.TryGetValue(ItemAt(slot), out ab)) { abilityUntil = Time.time + Mathf.Max(0.3f, ab.Cooldown); abilityLength = Mathf.Max(0.3f, ab.Cooldown); }
            }
            if (slot != 1 && RefusesKey(ItemAt(slot))) return;
            if (slot != 1 && RefusesSickHeal(ItemAt(slot))) return;
            host.SendNow(new UseItemPacket { Time = host.NowMs, Slot = MakeSlot(slot), Position = new Position(at.x, at.y), UseType = slot == 1 ? UseItemPacket.UseStart : (byte)0 });
            chestUsedSlot = OwnerOf(slot) == host.Me ? IndexIn(slot) : -1; chestUsedType = ItemAt(slot);
            ObjectInfo used;
            if (slot == 1 && Combat != null && data.Objects.TryGetValue(ItemAt(slot), out used)) Combat.PredictAbility(ItemAt(slot), used, at);
            data.Objects.TryGetValue(ItemAt(slot), out used);
            if (slot == 1 && used != null && used.AbilityBlocks.Count == 0 && used.MpEndCost <= 0 && AbilityCost(used) > 0)
            {
                OwnMpFor(me);
                me.Stats[StatsType.MP] = ownMp.Spend(Stat(me, StatsType.MP), AbilityCost(used), Time.time);
            }
            if (slot == 1 || !StatsAllMaxed(me, used)) NoteUsed(used, slot, ItemAt(slot));
            NotePress(slot, used);
            if (slot == 1 && used != null && used.Dash != null) StartChannel(used);
        }

        private void SwapSlots(WorldObject me, Vector2 myPos, int slotA, int slotB)
        {
            if ((IsVault(slotA) || IsVault(slotB)) && !VaultOpen) return;
            if (!SwapAllowed()) return;
            ForgetUse(slotA, slotB);
            var from = MakeSlot(slotA);
            var to = MakeSlot(slotB);
            host.Send(new InvSwapPacket { Time = host.NowMs, Position = new Position(myPos.x, myPos.y), From = from, To = to });
            int itemA = ItemAt(slotA), itemB = ItemAt(slotB);
            bool aTakes = SlotTakes(slotA, itemB, DataAt(slotB)), bTakes = SlotTakes(slotB, itemA, DataAt(slotA));
            SetSlotItem(slotA, aTakes ? itemB : -1); SetSlotItem(slotB, bTakes ? itemA : -1);
            SwapSlotData(slotA, slotB);
            AudioManager.Play("inventory_move_item");
        }

        public void ActivateBackpackSlot(int k, Vector2 myPos) { ActivateSlot(PackFirst + k, myPos); }

        public void ActivateTabSlot(int k, Vector2 myPos) { var me = host.Me; ActivateSlot(TabFirst(me != null && inventoryTab < TabCount(me) ? inventoryTab : 0) + k, myPos); }

        public void ActivateSlot(int slot, Vector2 myPos, bool shift = false)
        {
            var me = host.Me;
            if (me == null || trading != null) return;
            int itemType = ItemAt(slot);
            ObjectInfo item;
            if (itemType <= 0 || itemType == 0xffff || !data.Objects.TryGetValue(itemType, out item)) return;
            if (shift && IsBag(slot) && item.Consumable) { UseSlot(slot, myPos); return; }
            if (IsBag(slot) || IsVault(slot))
            {
                int quick = StackingQuickSlot(me, slot);
                if (quick >= 0) { FillQuickSlot(me, myPos, slot, quick); return; }
                int free = FreeCarriedSlot(me);
                if (free >= 0) { SwapSlots(me, myPos, slot, free); return; }
                if (IsBag(slot) && item.Consumable) { UseSlot(slot, myPos); return; }
                AudioManager.Play("error");
                return;
            }
            if (item.Consumable) { UseSlot(slot, myPos); return; }
            if (Unusable(itemType)) { AudioManager.Play("error"); return; }

            if (slot >= 4)
            {
                if (item.LevelReq > Stat(me, StatsType.Level) && item.SlotType > 0) { AudioManager.Play("error"); Hud.AddToast("Level " + item.LevelReq + " required", new Color32(0xE0, 0x30, 0x30, 255)); return; }
                for (int t = 0; t < 4 && me.Info != null && t < me.Info.SlotTypes.Length; t++)
                    if (item.SlotType > 0 && me.Info.SlotTypes[t] == item.SlotType) { SwapSlots(me, myPos, slot, t); return; }
                UseSlot(slot, myPos);
            }
            else
            {
                int free = FreeCarriedSlot(me);
                if (free >= 0) SwapSlots(me, myPos, slot, free);
            }
        }

        private bool SwitchToFromBackpack(WorldObject me, Vector2 myPos, int slot)
        {
            if (!Options.Bool("switchBackpack", false) || BackpackSize(me) == 0 || !IsCarried(slot)) return false;
            int to = -1;
            if (slot >= PackFirst) { for (int t = 4; t < BagFirst && to < 0; t++) if (Empty(SlotItem(me, t))) to = t; }
            else for (int k = 0; k < BackpackSize(me) && to < 0; k++) if (Empty(SlotItem(me, 12 + k))) to = PackFirst + k;
            if (to >= 0) SwapSlots(me, myPos, slot, to);
            else AudioManager.Play("error");
            return true;
        }

        private void HandleDrag(WorldObject me, Vector2 myPos, Event e, Vector2 mouse)
        {
            if (e.type == EventType.MouseUp && e.button == 0 && dragBag >= 0)
            {
                DropFromBag(me, mouse);
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && QuickAt(mouse) >= 0)
            {
                int k = QuickAt(mouse);
                bool shift = e.shift || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if (QuickType(me, k) > 0 && me.QuickCounts[k] > 0)
                {
                    if ((e.clickCount >= 2 && Options.Bool("contextualClick", true)) || shift) UseQuickSlot(k, myPos);
                    else { dragQuick = k; dragItem = QuickType(me, k); AudioManager.QuietClick = true; }
                }
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && dragQuick >= 0)
            {
                int target = SlotAt(mouse), quick = QuickAt(mouse);
                if (quick >= 0)
                {
                    if (quick != dragQuick) MoveQuickStack(me, myPos, dragQuick, quick);
                }
                else if (target < 0 && mouse.x < 0 && !OverChestWindow(mouse))
                {
                    DropQuickSlot(me, dragQuick);
                }
                else if (IsCarried(target) || InventoryBox.Contains(mouse))
                {
                    int to = QuickDropSlot(me, target);
                    if (to >= 0) EmptyQuickSlot(me, myPos, dragQuick, to);
                    else AudioManager.Play("error");
                }
                else if (target >= 0) AudioManager.Play("error");
                dragQuick = -1;
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && TabAt(me, mouse) >= 0)
            {
                inventoryTab = TabAt(me, mouse);
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 0)
            {
                int i = SlotAt(mouse);
                if (i >= 0 && ItemAt(i) > 0 && ItemAt(i) != 0xffff)
                {
                    bool shift = e.shift || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                    bool ctrl = e.control || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
                    if (ctrl && OpenKeyRefine(i)) dragSlot = -1;
                    else if (ctrl && SwitchToFromBackpack(me, myPos, i)) dragSlot = -1;
                    else if ((e.clickCount >= 2 && Options.Bool("contextualClick", true)) || shift) { if (!StorePotionOnClick(myPos, i)) ActivateSlot(i, myPos, shift); dragSlot = -1; }
                    else { dragSlot = i; dragItem = ItemAt(i); AudioManager.QuietClick = true; }
                    e.Use();
                }
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && dragSlot >= 0)
            {
                int target = SlotAt(mouse), quick = QuickAt(mouse);
                if (quick >= 0)
                {
                    if (dragSlot >= 4 && QuickFits(me, ItemAt(dragSlot), quick)) FillQuickSlot(me, myPos, dragSlot, quick);
                    else AudioManager.Play("error");
                }
                else if (target >= 0 && target != dragSlot && FitsSlot(me, ItemAt(dragSlot), target) && FitsSlot(me, ItemAt(target), dragSlot))
                {
                    SwapSlots(me, myPos, dragSlot, target);
                }
                else if (target < 0 && TabAt(me, mouse) >= 0)
                {
                    int to = FreeSlotIn(me, TabAt(me, mouse));
                    if (to >= 0 && to != dragSlot && FitsSlot(me, ItemAt(dragSlot), to)) SwapSlots(me, myPos, dragSlot, to);
                    else AudioManager.Play("error");
                }
                else if (target < 0 && DropOnPotionWindow(me, myPos, mouse, dragSlot))
                {
                }
                else if (target < 0 && DropOnVaultDrop(me, myPos, mouse, dragSlot))
                {
                }
                else if (target < 0 && DropOnForgeChest(me, myPos, mouse, dragSlot))
                {
                }
                else if (target < 0 && DropOnPetOverview(me, mouse, dragSlot))
                {
                }
                else if (target < 0 && VaultOpen && VaultWindow.Contains(mouse))
                {
                    int to = IsVault(dragSlot) ? -1 : FreeVaultSlot();
                    if (to >= 0) SwapSlots(me, myPos, dragSlot, to);
                    else if (!IsVault(dragSlot)) AudioManager.Play("error");
                }
                else if (target < 0 && mouse.x < 0 && !IsBag(dragSlot) && !IsVault(dragSlot))
                {
                    host.Send(new InvDropPacket { Slot = MakeSlot(dragSlot) });
                    ForgetUse(dragSlot, -1);
                    AudioManager.Play("inventory_move_item");
                    me.Stats[SlotStat(IndexIn(dragSlot))] = -1;
                }
                else if (target >= 0 && target != dragSlot) AudioManager.Play("error");
                dragSlot = -1;
                e.Use();
            }
            KeyboardMouseInput.Dragging = dragSlot >= 0 || dragQuick >= 0 || dragBag >= 0;
        }

        private bool FitsSlot(WorldObject me, int itemType, int slot)
        {
            if (itemType <= 0 || itemType == 0xffff) return true;
            if (slot >= 12) return true;
            int slotKind = me.Info != null && slot < me.Info.SlotTypes.Length ? me.Info.SlotTypes[slot] : 10;
            if (slotKind == 10) return true;
            ObjectInfo item;
            if (!data.Objects.TryGetValue(itemType, out item) || item.SlotType != slotKind) return false;
            if (slot < 4 && item.LevelReq > Stat(me, StatsType.Level)) { Hud.AddToast("Level " + item.LevelReq + " required", new Color32(0xE0, 0x30, 0x30, 255)); return false; }
            return true;
        }

        private float nextSwapTime;
        private bool SwapAllowed()
        {
            if (Time.time < nextSwapTime) return false;
            nextSwapTime = Time.time + 0.08f;
            return true;
        }

        private static readonly StatsType[] StatTypes = { StatsType.Attack, StatsType.Defense, StatsType.Speed, StatsType.Dexterity, StatsType.Vitality, StatsType.Wisdom };
        private static readonly StatsType[] StatBonuses = { StatsType.AttackBonus, StatsType.DefenseBonus, StatsType.SpeedBonus, StatsType.DexterityBonus, StatsType.VitalityBonus, StatsType.WisdomBonus };
        private static readonly StatsType[] ExaltedStats = { StatsType.ExaltedAttack, StatsType.ExaltedDefense, StatsType.ExaltedSpeed, StatsType.ExaltedDexterity, StatsType.ExaltedVitality, StatsType.ExaltedWisdom };
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
