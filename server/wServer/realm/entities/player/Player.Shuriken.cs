using System;
using db;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private Item shurikenItem;
        private AbilityDesc shurikenBlock;
        private ActivateEffect shurikenEff;
        private ConditionEffectIndex shurikenCondition;
        private float shurikenDrain;
        private const string ShurikenBoostChannel = "shurikenHeld";

        private bool ShurikenStopsRegen { get { return usingShuriken && shurikenEff != null && !shurikenEff.ManaRegenWhileHeld; } }

        internal bool ShurikenStopsPetMana { get { return usingShuriken && shurikenEff != null && !shurikenEff.PetManaHealWhileHeld; } }

        internal bool ShurikenStopsGenericMana { get { return usingShuriken && shurikenEff != null && !shurikenEff.GenericManaHealWhileHeld; } }

        private void ShurikenPress(Item item, int itemSlot, AbilityDesc block, ActivateEffect baseEff, ActivateEffect eff)
        {
            if (itemSlot != 1 || usingShuriken) return;
            usingShuriken = true;
            shurikenItem = item;
            shurikenBlock = block;
            shurikenEff = baseEff;
            shurikenDrain = 0;
            shurikenCondition = eff.HeldEffectNamed && eff.ConditionEffect.HasValue ? eff.ConditionEffect.Value : ConditionEffectIndex.Speedy;
            HoldConditionEffect(shurikenCondition, true);
            int idx = eff.Amount != 0 ? BoostIndex(eff.Stats) : -1;
            if (idx >= 0) AddTimedBoost(item.ObjectType, ShurikenBoostChannel, idx, eff.Amount, 24 * 3600 * 1000);
        }

        private float ShurikenMpPerSecond()
        {
            if (shurikenItem == null) return 0;
            return shurikenBlock != null && shurikenBlock.MpCostPerSecond >= 0 ? shurikenBlock.MpCostPerSecond : shurikenItem.MpCostPerSecond;
        }

        private void ShurikenTick(RealmTime time)
        {
            if (!usingShuriken) return;
            if (Inventory[1] != shurikenItem || HP <= 0)
            {
                ShurikenEnd();
                return;
            }
            shurikenDrain += ShurikenMpPerSecond() * time.thisTickTimes / 1000f;
            int drain = (int)shurikenDrain;
            if (drain > 0)
            {
                MP = Math.Max(0, MP - drain);
                shurikenDrain -= drain;
                UpdateCount++;
            }
            if (MP <= 0) ShurikenEnd();
        }

        public void ShurikenRelease(RealmTime time, Position target)
        {
            if (!usingShuriken) return;
            Item item = shurikenItem;
            AbilityDesc block = shurikenBlock;
            ActivateEffect baseEff = shurikenEff;
            ShurikenEnd();
            if (Inventory[1] != item || HasConditionEffect(ConditionEffects.Silenced)) return;
            RunAbilityProcs(time, target);
            int endCost = block != null && block.MpEndCost >= 0 ? block.MpEndCost : item.MpEndCost;
            bool thrown = item.NumProjectiles > 0 && item.Projectiles.Length > 0 && MP >= endCost;
            if (thrown)
            {
                MP -= endCost;
                UpdateCount++;
                ActivateEffect eff = baseEff.ScaledFor(ScalingStatValue(baseEff));
                ActivateShoot(time, item, target, eff.DamageBonus, block != null ? block.AttackIndex : 0);
            }
        }

        private void ShurikenEnd()
        {
            if (!usingShuriken) return;
            usingShuriken = false;
            HoldConditionEffect(shurikenCondition, false);
            if (timedBoosts.RemoveAll(b => b.Channel == ShurikenBoostChannel) > 0)
            {
                CalculateBoost();
                UpdateStatStateBits();
                UpdateCount++;
            }
            shurikenItem = null;
            shurikenBlock = null;
            shurikenEff = null;
            shurikenDrain = 0;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
