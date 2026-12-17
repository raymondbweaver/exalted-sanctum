using db;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public int LootDropTimer { get; private set; }
        public int LootTierTimer { get; private set; }
        private int lootBoostTicks;

        public const float LootDropRate = 1.5f;

        private bool LootBoostsRun { get { return Owner is worlds.GameWorld || (Owner != null && Owner.TakesModifiers); } }

        private void LootBoostTick()
        {
            if (LootDropTimer <= 0 && LootTierTimer <= 0) { lootBoostTicks = 0; return; }
            if (Paused || !LootBoostsRun) return;
            if (++lootBoostTicks < Manager.Logic.TicksFor(1000)) return;
            lootBoostTicks = 0;
            if (LootDropTimer > 0) LootDropTimer--;
            if (LootTierTimer > 0) LootTierTimer--;
            UpdateCount++;
        }

        private bool UseLootBoost(Item item)
        {
            if (item.BoostTimer <= 0) return false;
            if (item.LootDropBoosted) LootDropTimer += item.BoostTimer;
            if (item.LootTierBoosted) LootTierTimer += item.BoostTimer;
            UpdateCount++;
            return true;
        }

    }
}
// Last modified by raymond at 6:35 PM EST December 17th, 2026
