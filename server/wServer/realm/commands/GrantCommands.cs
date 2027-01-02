using System;
using System.Collections.Generic;
using db;
using wServer.realm.entities;
using System.Linq;

namespace wServer.realm.commands
{
    internal class SkinCommand : Command
    {
        public SkinCommand() : base("skin", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var skins = player.Manager.GameData.Skins.Values.Where(s => !s.SetSkin);
            var wanted = args.Trim().Equals("class", StringComparison.OrdinalIgnoreCase)
                ? skins.Where(s => s.PlayerClassType == player.ObjectType).ToList()
                : skins.Where(s => string.Equals(s.ObjectId, args.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            if (wanted.Count == 0)
            {
                player.SendError("Unknown skin! /skin NAME or /skin class");
                return false;
            }
            int accId = player.AccountId, added = 0;
            var acc = player.Client.Account;
            player.DatabaseStep(db => { foreach (var s in wanted) if (db.AddOwnedSkin(accId, s.ObjectType)) added++; db.ReadOwnedSkins(acc); return added; }, (n, error) =>
                player.SendInfo(error != null ? "Could not unlock: the database failed." : wanted.Count == 1 ? "Skin unlocked: " + wanted[0].ObjectId : n + " skins unlocked"));
            return true;
        }
    }

    internal class TitleCommand : Command
    {
        public TitleCommand() : base("title", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var parts = (args ?? "").Trim().Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
            var titles = parts.Length == 2 ? Player.TitlesNamed(player.Manager, parts[1].Trim()) : null;
            if (titles == null || titles.Count == 0)
            {
                player.SendHelp("Usage: /title <player> <title>, e.g. /title " + player.Name + " the Mad, or /title <player> all");
                return false;
            }
            string name = parts[0];
            var types = titles.Select(t => t.Type).ToList();
            player.Client.DatabaseThen(db => db.AddOwnedTitles(name, types), (accId, err) =>
            {
                if (err != null || accId < 0) { player.SendError(err != null ? "The title could not be saved." : "No player is named " + name + "."); return; }
                player.SendInfo(titles.Count == 1 ? name + " owns the title " + titles[0].Name + (titles[0].Free ? " (every account's already)" : "")
                                                  : name + " owns every title (" + titles.Count + ")");
            });
            return true;
        }
    }

#if EXALTEDSANCTUM_TEST
    internal class ExaltCommand : Command
    {
        public ExaltCommand() : base("exalt", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var parts = (args ?? "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int level, stat = parts.Length == 3 ? ExaltedSanctum.Protocol.Exaltation.StatIndex(parts[1]) : -1;
            var cls = parts.Length == 3 ? player.Manager.GameData.ObjectDescs.Values.FirstOrDefault(d => d.Player && string.Equals(d.ObjectId, parts[0], StringComparison.OrdinalIgnoreCase)) : null;
            if (cls == null || stat < 0 || !int.TryParse(parts[2], out level) || level < 0 || level > ExaltedSanctum.Protocol.Exaltation.MaxLevel)
            {
                player.SendHelp("Usage: /exalt <class> <stat> <level 0-5>, e.g. /exalt Wizard Dexterity 2");
                return false;
            }
            player.SetExaltation(cls.ObjectType, stat, level);
            player.SendInfo(cls.ObjectId + " " + ExaltedSanctum.Protocol.Exaltation.Names[stat] + " Exaltation: level " + level +
                            " (+" + player.Manager.GameData.Exaltations.Bonus(stat, level) + ")");
            return true;
        }
    }
#endif

    internal class GiveCommand : Command
    {
        public GiveCommand() : base("give", 0) { }
        public override bool LogsText { get { return true; } }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string item = args;
            string data = "";
            if (args.IndexOf("{") >= 0 && args.EndsWith('}'))
            {
                item = args.Remove(args.IndexOf("{")).TrimEnd();
                data = args.Substring(args.IndexOf("{"));
                if (player.Client.Account.Rank < 7) { player.SendError("Item data is for admins: /give <item>"); return false; }
            }
            ushort objType;
            if (!player.Manager.GameData.IdToObjectType.TryGetValue(item, out objType))
            {
                var shown = player.Manager.GameData.Items.Values.FirstOrDefault(i => !i.Sealed && string.Equals(i.DisplayId, item, StringComparison.OrdinalIgnoreCase));
                if (shown == null)
                {
                    player.SendError("Unknown item type!");
                    return false;
                }
                objType = shown.ObjectType;
            }
            if (!player.Manager.GameData.Items.ContainsKey(objType))
            {
                player.SendError("Not an item!");
                return false;
            }
            for (int i = 4; i < player.Inventory.Length; i++)
                if (player.Inventory[i] == null) 
                { 
                    player.Inventory[i] = player.Manager.GameData.Items[objType];
                    if (data != "")
                    {
                        try
                        {
                            player.Inventory.Data[i] = ItemData.CreateData(data);
                        }
                        catch
                        {
                            player.Inventory.Data[i] = new ItemData { Soulbound = true };
                        }
                    }
                    if (player.Inventory.Data[i] != null)
                        player.Inventory.Data[i].Soulbound = true;
                    else
                        player.Inventory.Data[i] = new ItemData { Soulbound = true };
                    player.UpdateCount++; 
                    return true; 
                }
            player.SendError("Not enough space in inventory!");
            return false;

        }
    }

    internal class GiftCommand : ConsoleCommand
    {
        public const int MaxCount = 64;

        public GiftCommand() : base("gift", 7) { }
        public override string Usage { get { return "[player] <item> [count]"; } }
        public override string About { get { return "Puts items in an account's Gift Chest; without a player, in your own"; } }
        public override bool OneServer { get { return true; } }

        private static bool FindItem(CommandCaller by, string itemName, out ushort objType)
        {
            if (by.Manager.GameData.IdToObjectType.TryGetValue(itemName, out objType) && by.Manager.GameData.Items.ContainsKey(objType)) return true;
            var shown = by.Manager.GameData.Items.Values.FirstOrDefault(i => !i.Sealed && string.Equals(i.DisplayId, itemName, StringComparison.OrdinalIgnoreCase));
            if (shown == null) return false;
            objType = shown.ObjectType;
            return true;
        }

        protected override bool Run(CommandCaller by, RealmTime time, string args)
        {
            string[] words = args.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int count = 1;
            int last = words.Length;
            if (words.Length > 1 && int.TryParse(words[words.Length - 1], out count)) last--;
            else count = 1;
            if (last < 1 || count < 1 || count > MaxCount)
            {
                by.SendHelp("Usage: /gift [player] <item> [count 1 to " + MaxCount + "]; without a player the gift is for you");
                return false;
            }
            string name, itemName;
            ushort objType;
            if (FindItem(by, string.Join(" ", words, 0, last), out objType))
            {
                name = by.Name;
            }
            else
            {
                name = words[0];
                itemName = last > 1 ? string.Join(" ", words, 1, last - 1) : null;
                if (itemName == null || !FindItem(by, itemName, out objType))
                {
                    by.SendError("Unknown item type!");
                    return false;
                }
            }
            Player target = by.Manager.FindPlayer(name);
            string data = new ItemData { Soulbound = true }.GetJson();
            by.DatabaseStep(db =>
            {
                var storage = target != null ? target.Storage : new StorageOwner(db.AccountIdByName(name), 0);
                var gifts = new List<Database.Gift>();
                if (storage.AccountId != 0)
                    for (int i = 0; i < count; i++)
                        gifts.Add(new Database.Gift { Id = db.AddGift(storage, objType, data), Type = objType, Data = data });
                return gifts;
            }, (gifts, error) =>
            {
                if (error != null) { by.SendError("The gift could not be saved: the database failed."); return; }
                if (gifts.Count == 0)
                {
                    by.SendError("No player named " + name + ".");
                    return;
                }
                if (target != null)
                {
                    var vault = target.Owner as worlds.Vault;
                    if (vault != null) foreach (var gift in gifts) vault.GiftArrived(gift);
                    target.SendInfo(gifts.Count > 1 ? "New Gifts in Vault" : "New Gift in Vault");
                }
                by.SendInfo(string.Format("{0} x{1} sent to {2}'s Gift Chest.", by.Manager.GameData.Items[objType].ObjectId, count, target?.Name ?? name));
            });
            return true;
        }
    }

    internal class GoldCommand : Command
    {
        public GoldCommand() : base("gold", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            return CurrencyCommand.Add(player, args, false);
        }
    }

    internal class FameCommand : Command
    {
        public FameCommand() : base("fame", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            return CurrencyCommand.Add(player, args, true);
        }
    }

    internal static class CurrencyCommand
    {
        public static bool Add(Player player, string args, bool fame)
        {
            string name = fame ? "Fame" : "Gold";
            Account acc = player.Client.Account;
            int amount;
            if (!int.TryParse(args.Trim(), out amount) || amount == 0)
            {
                player.SendHelp("Usage: /" + name.ToLower() + " <amount>");
                return false;
            }
            player.DatabaseStep(db =>
            {
                db.ReadStats(acc);
                int held = fame ? acc.Stats.Fame : acc.Credits;
                return fame ? db.UpdateFame(acc, Math.Max(amount, -held)) : db.UpdateCredit(acc, Math.Max(amount, -held));
            }, (left, error) =>
            {
                if (error != null) { player.SendError(name + " could not be changed: the database failed."); return; }
                if (fame) player.CurrentFame = acc.Stats.Fame = left;
                else player.Credits = acc.Credits = left;
                player.UpdateCount++;
                player.SendInfo(name + ": " + left);
            });
            return true;
        }
    }

    internal class StatCommand : Command
    {
        public StatCommand() : base("stats", 7)
        {
        }

        private const string Usage = "Usage: /stats <hp|mp|att|def|spd|vit|wis|dex|lvl|gold|fame|cfame|all> <amount>";

        private static readonly Dictionary<string, string> StatNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "hp", "hp" }, { "health", "hp" }, { "life", "hp" },
            { "mp", "mp" }, { "mana", "mp" }, { "magic", "mp" },
            { "att", "att" }, { "atk", "att" }, { "attack", "att" },
            { "def", "def" }, { "defense", "def" }, { "defence", "def" },
            { "spd", "spd" }, { "speed", "spd" },
            { "vit", "vit" }, { "vitality", "vit" },
            { "wis", "wis" }, { "wisdom", "wis" },
            { "dex", "dex" }, { "dexterity", "dex" },
            { "lvl", "lvl" }, { "level", "lvl" },
            { "gold", "gold" }, { "credits", "gold" },
            { "fame", "fame" }, { "cfame", "cfame" }, { "all", "all" },
        };

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int index = args.Trim().IndexOf(' ');
            int num;
            string stat;
            if (index <= 0 || !int.TryParse(args.Trim().Substring(index).Trim(), out num) || !StatNames.TryGetValue(args.Trim().Substring(0, index), out stat))
            {
                player.SendHelp(Usage);
                return false;
            }

            if (num <= 0)
            {
                player.SendError("The amount must be above 0.");
                return false;
            }

            switch (stat)
            {
                case "hp":
                    player.Stats[0] = num;
                    player.UpdateCount++;
                    break;
                case "mp":
                    player.Stats[1] = num;
                    player.UpdateCount++;
                    break;
                case "att":
                    player.Stats[2] = num;
                    player.UpdateCount++;
                    break;
                case "def":
                    player.Stats[3] = num;
                    player.UpdateCount++;
                    break;
                case "spd":
                    player.Stats[4] = num;
                    player.UpdateCount++;
                    break;
                case "vit":
                    player.Stats[5] = num;
                    player.UpdateCount++;
                    break;
                case "wis":
                    player.Stats[6] = num;
                    player.UpdateCount++;
                    break;
                case "dex":
                    player.Stats[7] = num;
                    player.UpdateCount++;
                    break;
                case "lvl":
                    player.Level = num;
                    player.UpdateCount++;
                    break;
                case "gold":
                    player.Credits = num;
                    player.UpdateCount++;
                    break;
                case "cfame":
                    player.Fame = num;
                    player.UpdateCount++;
                    break;
                case "fame":
                    player.CurrentFame = num;
                    player.UpdateCount++;
                    break;
                case "all":
                    player.Stats[2] = num;
                    player.Stats[3] = num;
                    player.Stats[4] = num;
                    player.Stats[5] = num;
                    player.Stats[6] = num;
                    player.Stats[7] = num;
                    player.UpdateCount++;
                    break;
                default:
                    player.SendHelp(Usage);
                    return false;
            }
            player.SaveToCharacter();
            player.SendInfo("Successully updated stat!");
            return true;
        }
    }
    
    internal class ClearInv : Command
    {
        public ClearInv() :base("clear", 7)
        {
        }
        protected override bool Process(Player player, RealmTime time, string args)
        {
            for (int i = 4; i < player.Inventory.Length; i++)
            {
                player.Inventory[i] = null;
                player.Inventory.Data[i] = null;
            }
            player.UpdateCount++;
            player.SendInfo("Player Inventory Cleared!");
            return true;
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
