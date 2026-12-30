using db;
using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.loot
{
    public struct LootDef
    {
        public readonly Item Item;
        public readonly double Probabilty;

        public LootDef(Item item, double probabilty)
        {
            Item = item;
            Probabilty = probabilty;
        }
    }

    public class Loot : List<ILootDef>
    {
        private static Random rand => wServer.logic.Behavior.Random;

        public Loot()
        {
        }

        public Loot(params ILootDef[] lootDefs)
        {
            AddRange(lootDefs);
        }

        public IEnumerable<Item> GetLoots(RealmManager manager, int min, int max)
        {
            var consideration = new List<LootDef>();
            foreach (ILootDef i in this)
                i.Populate(manager, null, null, rand, consideration);

            int retCount = rand.Next(min, max);
            foreach (LootDef i in consideration)
            {
                if (rand.NextDouble() < i.Probabilty)
                {
                    yield return i.Item;
                    retCount--;
                }
                if (retCount == 0)
                    yield break;
            }
        }

        public static void Fill(Container container, IList<Item> items, float slotMod = 1f, int minRarity = 0, bool seasonal = false)
        {
            for (int j = 0; j < items.Count && j < container.Inventory.Length; j++)
            {
                container.Inventory[j] = items[j];
                container.Inventory.Data[j] = Player.RollDrop(container.Manager.GameData, items[j], slotMod, minRarity, seasonal);
            }
        }

        public void Handle(Enemy enemy, RealmTime time)
        {
            var consideration = new List<LootDef>();

            Tuple<Player, int>[] dats = enemy.DamageCounter.GetPlayerData();
            var modFx = enemy.Owner != null ? enemy.Owner.Modifiers.Effects : null;
            bool minion = modFx != null && enemy.ObjectDesc != null && enemy.Manager.GameData.ModifierMinions.Contains(enemy.ObjectDesc.ObjectId);
            Dictionary<Player, IList<Item>> loots = dats.ToDictionary(
                d => d.Item1, d => (IList<Item>) new List<Item>());

            foreach (var dat in dats)
            {
                consideration.Clear();
                foreach (ILootDef i in this)
                {
                    i.Populate(enemy.Manager, enemy, null, rand, consideration);
                    i.Populate(enemy.Manager, enemy, dat, rand, consideration);
                }

                if (enemy.Owner != null) enemy.Owner.ChangeLoot(consideration);
                IList<Item> playerLoot = loots[dat.Item1];
                foreach (LootDef i in consideration)
                {
                    double odds = dat.Item1.RitualLoot * dat.Item1.ExaltationLoot * dat.Item1.EnchantLoot * dat.Item1.LootAccelerator(i.Item);
                    if (modFx != null) odds *= modFx.DropMult(i.Item.ObjectId, minion, enemy.ObjectDesc);
                    if (rand.NextDouble() < i.Probabilty * odds)
                        playerLoot.Add(dat.Item1.FitClass(dat.Item1.BoostTier(i.Item, MaxTier(i.Item.SlotType), rand), rand));
                }
            }

            AddBagsToWorld(enemy, loots);
        }

        private int MaxTier(int slotType)
        {
            int max = 0;
            foreach (ILootDef d in this)
            {
                var t = d as TierLoot;
                var o = d as OneTierLoot;
                max = Math.Max(max, t != null ? t.TierFor(slotType) : o != null ? o.TierFor(slotType) : 0);
            }
            return max;
        }

        private static bool IsPrivate(Item item)
        {
            return LootBagPolicy.IsPrivate(item.BagType, item.Soulbound);
        }

        private void AddBagsToWorld(Enemy enemy, IDictionary<Player, IList<Item>> personal)
        {
            var open = new List<Item>();
            foreach (var i in personal)
            {
                open.AddRange(i.Value.Where(item => !IsPrivate(item)));
                ShowBags(enemy, i.Value.Where(IsPrivate).ToList(), i.Key);
            }
            if (personal.Count > 0)
                ShowBags(enemy, open, personal.Keys.ToArray());
        }

        private void ShowBags(Enemy enemy, IList<Item> loots, params Player[] owners)
        {
            if (loots.Count == 0) return;
            int[] ownerIds = owners.Select(x => x.AccountId).ToArray();
            int bagType = LootBagPolicy.Choose(loots.Select(i => i.BagType).ToArray(), loots.Any(i => i.Soulbound));
            float slotMod = owners.Length == 0 ? 1f : owners.Max(o => o.SlotAccelerator);
            bool boost = owners.Any(o => o.LootBoostRuns);
            bool seasonal = owners.Any(o => o.Seasonal);
            foreach (var group in LootBagPolicy.Split(loots))
            {
                var items = new Item[8];
                group.CopyTo(items);
                ShowBag(enemy, ownerIds, items, bagType, slotMod, boost, seasonal);
            }
        }

        public static void DropAt(World world, float x, float y, Player owner, Item item)
        {
            int bagType = LootBagPolicy.Choose(new[] { item.BagType }, item.Soulbound);
            var container = new Container(world.Manager, LootBagPolicy.ObjectFor(bagType, owner.LootBoostRuns), LootBagPolicy.LifetimeMs(bagType), true);
            Fill(container, new[] { item }, owner.SlotAccelerator, world.Advanced ? 1 : 0, owner.Seasonal);
            container.BagOwners = new[] { owner.AccountId };
            container.Move(x, y);
            container.Size = 80;
            world.EnterWorld(container);
        }

        private static void ShowBag(Enemy enemy, int[] owners, Item[] items, int bagType, float slotMod, bool boost, bool seasonal)
        {
            ushort bag = LootBagPolicy.ObjectFor(bagType, boost);
            var container = new Container(enemy.Manager, bag, LootBagPolicy.LifetimeMs(bagType), true);
            Fill(container, items, slotMod, enemy.Owner != null && enemy.Owner.Advanced ? 1 : 0, seasonal);
            container.BagOwners = owners;
            container.Move(
                enemy.X + (float) ((rand.NextDouble()*2 - 1)*0.5),
                enemy.Y + (float) ((rand.NextDouble()*2 - 1)*0.5));
            container.Size = 80;
            enemy.Owner.EnterWorld(container);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
