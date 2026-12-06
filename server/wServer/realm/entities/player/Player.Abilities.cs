using db;
using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    partial class Player
    {
        private ushort abilityItem;
        private int abilityIndex;
        private long abilityBackAt;
        private long abilitySwitchedAt = long.MinValue;

        public AbilityDesc CurrentAbility(Item item)
        {
            if (item == null || item.Abilities.Length == 0) return null;
            if (item.ObjectType != abilityItem)
            {
                abilityItem = item.ObjectType;
                abilityIndex = 0;
                abilityBackAt = 0;
            }
            return item.Abilities[abilityIndex % item.Abilities.Length];
        }

        private IEnumerable<ActivateEffect> ActivatesOf(Item item, int slot)
        {
            var block = slot == 1 ? CurrentAbility(item) : null;
            return block != null ? block.ActivateEffects : item.ActivateEffects;
        }

        private IEnumerable<ProcEffect> ProcsOf(Item item, int slot)
        {
            var block = slot == 1 ? CurrentAbility(item) : null;
            return block != null ? item.Procs.Concat(block.Procs) : item.Procs;
        }

        private float ScalingStatValue(ActivateEffect eff)
        {
            if (eff.Scaling == null) return 0;
            int value = ProcStatValue(eff.Scaling.Stat);
            float over = value - eff.Scaling.Min;
            return over > 0 ? eff.Scaling.Min + over * EnchantStatMod : value;
        }

        public void SwitchAbility(RealmTime time, Position aim)
        {
            Item item = Inventory[1];
            var block = CurrentAbility(item);
            if (block == null || item.Abilities.Length < 2) return;
            if (HasConditionEffect(ConditionEffects.Silenced)) return;
            if (abilitySwitchedAt != long.MinValue && time.tickTimes - abilitySwitchedAt < block.SwitchTimeMS) return;
            if (block.NoChange)
            {
                SendError("This ability only switches automatically");
                return;
            }
            if (block.FullChange && (item.MeterMax <= 0 || MeterOf(1) < item.MeterMax))
            {
                SendError("Requires full meter to switch");
                return;
            }
            procAim = aim;
            try { EnterAbility(time, item, (abilityIndex + 1) % item.Abilities.Length); }
            finally { procAim = null; }
        }

        private void AbilityTick(RealmTime time)
        {
            if (abilityBackAt == 0 || time.tickTimes < abilityBackAt) return;
            abilityBackAt = 0;
            Item item = Inventory[1];
            if (CurrentAbility(item) == null) return;
            EnterAbility(time, item, (abilityIndex + 1) % item.Abilities.Length);
        }

        private void EnterAbility(RealmTime time, Item item, int index)
        {
            abilityIndex = index;
            abilitySwitchedAt = time.tickTimes;
            var block = item.Abilities[index];
            abilityBackAt = block.AbilityTimeMS > 0 ? time.tickTimes + block.AbilityTimeMS : 0;
            var at = new Position { X = X, Y = Y };
            foreach (var eff in block.Procs)
            {
                if (eff.Family != "OnSwitchAbilityActivate" || !eff.Runs) continue;
                if (eff.MinimumMeter > 0 && MeterOf(1) < eff.MinimumMeter) continue;
                if (eff.Proc < 1 && procRandom.NextDouble() >= eff.Proc) continue;
                if (eff.MeterCost > 0) SpendMeter(1, eff.MeterCost);
                RunProc(time, item, eff, at, 0, null);
            }
            BroadcastSync(new NotificationPacket
            {
                Color = new ARGB(0xffffffff),
                ObjectId = Id,
                Text = block.Name
            }, p => this.Dist(p) < 25);
            UpdateCount++;
        }

        private int MeterOf(int slot)
        {
            return Inventory.Data[slot]?.Meter ?? 0;
        }

        private void SpendMeter(int slot, int amount)
        {
            if (Inventory.Data[slot] == null) return;
            Inventory.Data[slot].Meter = Math.Max(0, Inventory.Data[slot].Meter - amount);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
