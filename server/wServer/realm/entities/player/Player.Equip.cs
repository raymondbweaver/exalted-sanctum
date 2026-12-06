using db;
using System;
using System.Linq;

namespace wServer.realm.entities
{
    public partial class Player
    {

        private void AddRelativeBoosts()
        {
            if (Stats == null) return;
            int[] plain = (int[])Boost.Clone();
            float[] add = new float[Boost.Length];
            for (int i = 0; i < 4; i++)
            {
                if (Inventory[i] == null) continue;
                foreach (var r in Inventory[i].RelativeBoosts)
                {
                    int stat = BoostIndex(r.Stat), of = BoostIndex(r.RelativeTo);
                    if (stat < 0 || of < 0) continue;
                    add[stat] += r.Amount / 100f * (r.OfBonus ? plain[of] : Stats[of] + plain[of]);
                }
            }
            for (int i = 0; i < add.Length; i++)
                Boost[i] += (int)(add[i] + (add[i] >= 0 ? 1e-3f : -1e-3f));
        }

        public int AbilityMpCost(Item ability, AbilityDesc block = null)
        {
            float cost = block != null ? block.MpCost : ability.MpCost;
            for (int i = 0; i < 4; i++)
                if (Inventory[i] != null)
                    cost *= Inventory[i].AbilityDiscount;
            cost *= EnchantMpCost;
            return (int)Math.Floor(cost + 1e-3f);
        }

        private void FillMeters(Enemy enemy, int exp)
        {
            string[] labels = enemy.ObjectDesc.Labels ?? new string[0];
            for (int slot = 0; slot < 4; slot++)
            {
                Item item = Inventory[slot];
                if (item == null || item.MeterMax <= 0) continue;
                int gain = item.MeterFills.Where(f => f.Labels.Length == 0 || f.Labels.Any(l => labels.Contains(l))).Sum(f => f.Gain(exp));
                AddMeter(slot, gain);
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
