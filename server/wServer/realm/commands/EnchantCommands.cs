using System;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.realm.entities;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{

    internal class DustCommand : Command
    {
        public DustCommand() : base("dust", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string[] w = args.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int kind = w.Length > 0 ? Array.IndexOf(EnchantRules.DustKeys, w[0].ToLowerInvariant()) : -1;
            int amount;
            if (w.Length != 2 || kind < 0 || !int.TryParse(w[1], out amount) || amount < 0)
            {
                player.SendHelp("Usage: /dust <green|red|purple> <amount>");
                return false;
            }
            if (!player.DustKnown) { player.SendError("Your dust is still being read. Try again in a moment."); return false; }
            player.AddDust(kind, amount - player.DustAmount(kind));
            player.SendInfo(EnchantRules.Dusts[kind] + ": " + player.DustAmount(kind));
            return true;
        }
    }

    internal class EnchantCommand : Command
    {
        public EnchantCommand() : base("enchant", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string[] w = args.Trim().Split(new[] { ' ' }, 3, StringSplitOptions.RemoveEmptyEntries);
            int slot, rarity;
            if (w.Length < 2 || !int.TryParse(w[0], out slot) || !int.TryParse(w[1], out rarity) || rarity < 0 || rarity > EnchantRules.MaxSlots)
            {
                player.SendHelp("Usage: /enchant <slot> <rarity 0-4> [Enchantment level, Enchantment level ...]");
                return false;
            }
            if (slot < 0 || slot >= player.Inventory.Length || player.Inventory[slot] == null)
            {
                player.SendError("That slot is empty.");
                return false;
            }
            var data = player.Manager.GameData;
            var item = player.Inventory[slot];
            var itemData = Player.Enchanted(data, item, player.Inventory.Data[slot], rarity);
            if (itemData == null)
            {
                player.SendError(item.ObjectId + " cannot be enchanted.");
                return false;
            }
            if (w.Length > 2 && rarity > 0)
            {
                var named = new int[rarity];
                int n = 0;
                foreach (var part in w[2].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string p = part.Trim();
                    int cut = p.LastIndexOf(' '), level = 1;
                    if (cut > 0 && int.TryParse(p.Substring(cut + 1), out level)) p = p.Substring(0, cut).Trim();
                    else level = 1;
                    var def = data.Enchant.ByType.Values.FirstOrDefault(d => string.Equals(d.Name, p, StringComparison.OrdinalIgnoreCase))
                        ?? data.Enchant.ByType.Values.FirstOrDefault(d => string.Equals(d.ExaltId, p, StringComparison.OrdinalIgnoreCase));
                    if (def == null)
                    {
                        player.SendError("Unknown enchantment: " + p);
                        return false;
                    }
                    if (n < rarity) named[n++] = EnchantRules.Pack(def.Type, Math.Max(1, Math.Min(def.Levels, level)));
                }
                itemData.Enchantments = EnchantRules.Roll(data.Enchant, item.Labels ?? new string[0], rarity, named, (1 << n) - 1, wServer.logic.Behavior.Random.NextDouble,
                    data.Enchant.Slots[item.ObjectType].List, item.ObjectId);
            }
            player.Inventory.Data[slot] = itemData;
            if (slot < 4) player.CalculateBoost();
            player.UpdateCount++;
            player.SendInfo(item.ObjectId + ": " + EnchantRules.Rarities[itemData.Rarity] +
                            (itemData.Enchantments == null ? "" : ", " + string.Join(", ", itemData.Enchantments.Select(c =>
                            {
                                var d = data.Enchant.Get(c);
                                return d == null ? "?" : EnchantRules.Title(d, EnchantRules.LevelOf(c));
                            }))));
            return true;
        }
    }

    internal class EnchantedCommand : Command
    {
        public EnchantedCommand() : base("enchanted", 7) { }

        private static int RarityOf(string word)
        {
            int r;
            if (int.TryParse(word, out r)) return r >= 0 && r <= EnchantRules.MaxSlots ? r : -1;
            return Array.FindIndex(EnchantRules.Rarities, x => string.Equals(x, word, StringComparison.OrdinalIgnoreCase));
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var data = player.Manager.GameData;
            string name = (args ?? "").Trim();
            int rarity = -1;
            ushort type;
            int cut = name.LastIndexOf(' ');
            if (!data.IdToObjectType.TryGetValue(name, out type) && cut > 0 && RarityOf(name.Substring(cut + 1)) >= 0)
            {
                rarity = RarityOf(name.Substring(cut + 1));
                name = name.Substring(0, cut).Trim();
            }
            Item item;
            if (!data.IdToObjectType.TryGetValue(name, out type) || !data.Items.TryGetValue(type, out item))
                item = data.Items.Values.FirstOrDefault(i => !i.Sealed && string.Equals(i.DisplayId, name, StringComparison.OrdinalIgnoreCase));
            if (name.Length == 0 || item == null)
            {
                player.SendHelp("Usage: /enchanted <item> [Uncommon|Rare|Legendary|Divine|0-4]");
                return false;
            }
            var itemData = rarity < 0 ? Player.RollDrop(data, item) ?? Player.Enchanted(data, item, null, 0) : Player.Enchanted(data, item, null, rarity);
            if (itemData == null)
            {
                player.SendError(item.ObjectId + " cannot be enchanted.");
                return false;
            }
            int slot = Enumerable.Range(4, player.Inventory.Length - 4).Where(s => player.Inventory[s] == null).DefaultIfEmpty(-1).First();
            if (slot < 0)
            {
                player.SendError("Not enough space in inventory!");
                return false;
            }
            itemData.Soulbound = true;
            player.Inventory[slot] = item;
            player.Inventory.Data[slot] = itemData;
            player.UpdateCount++;
            player.SendInfo(item.ObjectId + ": " + EnchantRules.Rarities[itemData.Rarity] +
                            (itemData.Enchantments == null ? "" : ", " + string.Join(", ", itemData.Enchantments.Select(c =>
                            {
                                var d = data.Enchant.Get(c);
                                return d == null ? "?" : EnchantRules.Title(d, EnchantRules.LevelOf(c));
                            }))));
            return true;
        }
    }

}
#endif
// Last modified by raymond at 3:22 AM EST December 30th, 2026
