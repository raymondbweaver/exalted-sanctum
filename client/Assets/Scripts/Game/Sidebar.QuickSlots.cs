using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const int QuickSlotBase = 252;

        private static ObjectSlot QuickRef(WorldObject me, int k)
        {
            return new ObjectSlot { ObjectId = me.Id, SlotId = (byte)(QuickSlotBase + k), ObjectType = (short)QuickType(me, k) };
        }

        private bool QuickFits(WorldObject me, int itemType, int k)
        {
            ObjectInfo item;
            if (itemType <= 0 || itemType == 0xffff || !data.Objects.TryGetValue(itemType, out item) || !item.Consumable || item.QuickslotMax <= 0) return false;
            int held = QuickType(me, k);
            return held <= 0 || me.QuickCounts[k] <= 0 || held == itemType && me.QuickCounts[k] < item.QuickslotMax;
        }

        private int StackingQuickSlot(WorldObject me, int slot)
        {
            ObjectInfo item;
            int itemType = ItemAt(slot);
            if (!data.Objects.TryGetValue(itemType, out item) || !item.Consumable || item.QuickslotMax <= 0) return -1;
            var d = DataAt(slot);
            if (d != null && (d.Soulbound || d.MultiUse || d.Doses > 0)) return -1;
            for (int k = 0; k < QuickOpen(me); k++)
                if (QuickType(me, k) == itemType && me.QuickCounts[k] > 0 && me.QuickCounts[k] < item.QuickslotMax) return k;
            return -1;
        }

        public void UseQuickSlot(int k, Vector2 myPos)
        {
            var me = host.Me;
            ObjectInfo item;
            if (me == null || trading != null || k < 0 || k >= QuickOpen(me)) return;
            int type = QuickType(me, k);
            if (type <= 0 || me.QuickCounts[k] <= 0 || !data.Objects.TryGetValue(type, out item)) return;
            if (item.ForbidMaxHp && Stat(me, StatsType.HP) >= Stat(me, StatsType.MaximumHP)) return;
            if (item.ForbidMaxMp && Stat(me, StatsType.MP) >= Stat(me, StatsType.MaximumMP)) return;
            if (RefusesSickHeal(type)) return;
            host.Send(new UseItemPacket { Time = host.NowMs, Slot = QuickRef(me, k), Position = new Position(myPos.x, myPos.y) });
            if (StatsAllMaxed(me, item)) return;
            if (--me.QuickCounts[k] <= 0) { me.QuickCounts[k] = 0; me.Stats[(StatsType)((int)StatsType.QuickSlot0 + k)] = -1; }
            NoteUsed(item);
        }

        private void FillQuickSlot(WorldObject me, Vector2 myPos, int slot, int k)
        {
            if (!SwapAllowed()) return;
            int item = ItemAt(slot);
            host.Send(new InvSwapPacket { Time = host.NowMs, Position = new Position(myPos.x, myPos.y), From = MakeSlot(slot), To = QuickRef(me, k) });
            ForgetUse(slot, -1);
            SetSlotItem(slot, -1);
            if (QuickType(me, k) != item) me.QuickCounts[k] = 0;
            me.Stats[(StatsType)((int)StatsType.QuickSlot0 + k)] = item;
            me.QuickCounts[k]++;
            AudioManager.Play("inventory_move_item");
        }

        private bool OverChestWindow(Vector2 mouse)
        {
            return (VaultOpen || ForgeChestOpen) && VaultWindow.Contains(mouse) || PotionOpen && PotionWindow.Contains(mouse) ||
                   petOverview && PetOverviewRect.Contains(mouse) || VaultDropShown && VaultDropPanelRect.Contains(mouse);
        }

        private void MoveQuickStack(WorldObject me, Vector2 myPos, int a, int b)
        {
            if (!SwapAllowed() || trading != null) return;
            host.Send(new InvSwapPacket { Time = host.NowMs, Position = new Position(myPos.x, myPos.y), From = QuickRef(me, a), To = QuickRef(me, b) });
            int typeA = QuickType(me, a), countA = me.QuickCounts[a], typeB = QuickType(me, b), countB = me.QuickCounts[b];
            me.Stats[(StatsType)((int)StatsType.QuickSlot0 + a)] = countB > 0 ? typeB : -1;
            me.QuickCounts[a] = countB > 0 ? countB : 0;
            me.Stats[(StatsType)((int)StatsType.QuickSlot0 + b)] = typeA;
            me.QuickCounts[b] = countA;
            AudioManager.Play("inventory_move_item");
        }

        private void DropQuickSlot(WorldObject me, int k)
        {
            if (trading != null) return;
            host.Send(new InvDropPacket { Slot = QuickRef(me, k) });
            if (--me.QuickCounts[k] <= 0) { me.QuickCounts[k] = 0; me.Stats[(StatsType)((int)StatsType.QuickSlot0 + k)] = -1; }
            AudioManager.Play("inventory_move_item");
        }

        private void EmptyQuickSlot(WorldObject me, Vector2 myPos, int k, int slot)
        {
            if (!SwapAllowed()) return;
            int item = QuickType(me, k);
            host.Send(new InvSwapPacket { Time = host.NowMs, Position = new Position(myPos.x, myPos.y), From = QuickRef(me, k), To = MakeSlot(slot) });
            me.Stats[SlotStat(IndexIn(slot))] = item;
            if (--me.QuickCounts[k] <= 0) { me.QuickCounts[k] = 0; me.Stats[(StatsType)((int)StatsType.QuickSlot0 + k)] = -1; }
            AudioManager.Play("inventory_move_item");
        }

        private int QuickDropSlot(WorldObject me, int target)
        {
            if (IsCarried(target) && Empty(ItemAt(target))) return target;
            return FreeCarriedSlot(me);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
