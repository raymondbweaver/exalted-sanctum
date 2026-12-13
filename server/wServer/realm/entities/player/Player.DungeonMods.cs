using System;
using db;

namespace wServer.realm.entities
{
    public partial class Player
    {
        internal ModEffectTotals DungeonEffects { get { return Owner == null ? null : Owner.Modifiers.Effects; } }

        private void TakeDungeonModStats()
        {
            var fx = DungeonEffects;
            if (fx == null || !fx.ChangesStats) return;
            CalculateBoost();
            UpdateCount++;
        }

        private void AddDungeonModBoosts()
        {
            var fx = DungeonEffects;
            if (fx == null || Stats == null || !fx.ChangesStats) return;
            for (int i = 0; i < 8; i++)
            {
                Boost[i] += fx.StatAdd[i];
                double m = fx.StatMult[i];
                if (Math.Abs(m - 1) > 1e-9)
                {
                    double add = (m - 1) * (Stats[i] + Boost[i]);
                    Boost[i] += (int)(add + (add >= 0 ? 1e-3 : -1e-3));
                }
                if (Stats[i] + Boost[i] < 0) Boost[i] = -Stats[i];
            }
        }

        internal int DungeonHeal(int amount, bool fromPet = false)
        {
            var fx = DungeonEffects;
            return fx == null ? amount : ModEffectTotals.Times(amount, fromPet ? fx.PetHealMult : fx.HealMult);
        }

        internal int DungeonMana(int amount, bool fromPet = false)
        {
            var fx = DungeonEffects;
            return fx == null ? amount : ModEffectTotals.Times(amount, fromPet ? fx.PetManaMult : fx.ManaMult);
        }

        private float DungeonRegen(bool hp)
        {
            var fx = DungeonEffects;
            return fx == null ? 1f : (float)(hp ? fx.HealMult : fx.ManaMult);
        }

        private float DungeonCurrentHealthShare(Entity chr)
        {
            var fx = DungeonEffects;
            if (fx == null || fx.CurrentHealthDamage <= 0 || chr == this || chr is Player) return 0f;
            return (float)fx.CurrentHealthDamage;
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
