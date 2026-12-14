using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.logic.loot;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private List<Accelerator> accelerators = new List<Accelerator>();

        private void LoadAccelerators(PlayerPreload pre)
        {
            accelerators = AcceleratorRules.Parse(pre.Accelerators, AcceleratorRules.Now());
        }

        internal float DustAccelerator(int kind)
        {
            return AcceleratorRules.DustMult(accelerators, EnchantRules.DustKeys[kind], AcceleratorRules.Now());
        }

        public float SlotAccelerator { get { return AcceleratorRules.SlotMult(accelerators, AcceleratorRules.Now()); } }

        public float LootAccelerator(Item item)
        {
            return item == null || accelerators.Count == 0 ? 1f : AcceleratorRules.LootMult(accelerators, item.Labels, AcceleratorRules.Now());
        }

        public bool TierPotionRuns { get { return AcceleratorRules.TierBoost(accelerators, AcceleratorRules.Now()); } }

        public bool LootBoostRuns
        {
            get
            {
                long now = AcceleratorRules.Now();
                return accelerators.Any(a => (a.Id == AcceleratorRules.LootDropPotion || a.Id == AcceleratorRules.LootTierPotion) && a.Running(now));
            }
        }

        internal Item BoostTier(Item item, int maxTier, System.Random rand)
        {
            if (item == null || item.Tier <= 0 || accelerators.Count == 0 || !AcceleratorRules.TierBoost(accelerators, AcceleratorRules.Now())) return item;
            int delta = rand.Next(4);
            for (; delta > 0; delta--)
            {
                int want = System.Math.Min(item.Tier + delta, maxTier);
                if (want <= item.Tier) continue;
                var up = Manager.GameData.Items.Values.Where(i => i.Tier == want && i.SlotType == item.SlotType && TierLoot.Drops(i)).ToArray();
                if (up.Length > 0) return up[rand.Next(up.Length)];
            }
            return item;
        }

        private void SendAccelerators()
        {
            long now = AcceleratorRules.Now();
            client.SendPacket(new AcceleratorsPacket { Running = accelerators.Where(a => a.Running(now)).ToList(), Now = now });
        }

        private bool UseAcceleratorItem(Item item, ItemData data, int slot, ActivateEffect eff)
        {
            if (eff.DurationMS < 0)
            {
                SendError(AcceleratorRules.SeasonError);
                return false;
            }
            if (!AcceleratorRules.Runs(eff.AcceleratorId) || eff.DurationMS == 0)
            {
                SendError("This item cannot be used here yet.");
                return false;
            }
            long now = AcceleratorRules.Now();
            var add = new Accelerator { Id = eff.AcceleratorId, Labels = eff.AcceleratorLabels, DustTypes = eff.DustTypes, Mult = eff.Mult, Display = eff.DisplayText };
            if (!eff.TimeStack && accelerators.Any(a => a.Key == add.Key && a.Running(now)))
            {
                SendError("This accelerator is already running.");
                return false;
            }
            int minutes = eff.DurationMS / 1000, accId = AccountId;
            bool stack = eff.TimeStack;
            DatabaseStep(db => db.StartAccelerator(accId, add, minutes, stack, now), (r, error) =>
            {
                if (error != null || r.Item1 == AcceleratorRules.StartResult.AlreadyRunning) GiveOrGift(item, data, slot);
                if (error != null) { SendError("The accelerator could not be started, try again."); return; }
                accelerators = r.Item2;
                if (r.Item1 == AcceleratorRules.StartResult.AlreadyRunning) { SendError("This accelerator is already running."); return; }
                if (Owner == null) return;
                SendAccelerators();
                SendInfo("Accelerator activated");
            });
            return true;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
