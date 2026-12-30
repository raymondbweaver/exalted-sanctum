using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.realm.entities;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class SpoilsCommand : Command
    {
        public const int MaxCount = 64;

        public SpoilsCommand() : base("spoils", 7) { }

        public static int? Seconds(string word)
        {
            if (string.Equals(word, "never", StringComparison.OrdinalIgnoreCase)) return -1;
            int n;
            if (word.Length < 2 || !int.TryParse(word.Substring(0, word.Length - 1), out n) || n < 1) return null;
            switch (char.ToLowerInvariant(word[word.Length - 1]))
            {
                case 's': return n;
                case 'm': return n * 60;
                case 'h': return n * 3600;
                case 'd': return n <= 3650 ? n * 86400 : (int?)null;
                default: return null;
            }
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string[] words = args.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int count = 1, last = words.Length;
            if (words.Length > 3 && int.TryParse(words[words.Length - 1], out count)) last--;
            else count = 1;
            int? seconds = words.Length > 1 ? Seconds(words[1]) : null;
            if (last < 3 || seconds == null || count < 1 || count > MaxCount)
            {
                player.SendHelp("Usage: /spoils <player> <30s|10m|2h|7d|never> <item> [count 1 to " + MaxCount + "]");
                return false;
            }
            string name = words[0], itemName = string.Join(" ", words, 2, last - 2);
            ushort objType;
            if (!player.Manager.GameData.IdToObjectType.TryGetValue(itemName, out objType) || !player.Manager.GameData.Items.ContainsKey(objType))
            {
                var shown = player.Manager.GameData.Items.Values.FirstOrDefault(i => !i.Sealed && string.Equals(i.DisplayId, itemName, StringComparison.OrdinalIgnoreCase));
                if (shown == null)
                {
                    player.SendError("Unknown item type!");
                    return false;
                }
                objType = shown.ObjectType;
            }
            Player target = player.Manager.FindPlayer(name);
            string data = new ItemData { Soulbound = true }.GetJson();
            player.DatabaseStep(db =>
            {
                int accId = target != null ? target.AccountId : db.AccountIdByName(name);
                var gifts = new List<Database.Gift>();
                if (accId != 0)
                    for (int i = 0; i < count; i++)
                        gifts.Add(new Database.Gift { Id = db.AddSpoils(accId, objType, data, seconds.Value), Type = objType, Data = data, SecondsLeft = seconds.Value });
                return gifts;
            }, (gifts, error) =>
            {
                if (error != null) { player.SendError("The spoils could not be saved: the database failed."); return; }
                if (gifts.Count == 0)
                {
                    player.SendError("No player named " + name + ".");
                    return;
                }
                var vault = target?.Owner as worlds.Vault;
                if (vault != null) foreach (var gift in gifts) vault.SpoilsArrived(gift);
                player.SendInfo(string.Format("{0} x{1} sent to {2}'s Seasonal Spoils{3}.", player.Manager.GameData.Items[objType].ObjectId, count,
                    target?.Name ?? name, seconds.Value < 0 ? "" : ", gone in " + words[1]));
            });
            return true;
        }
    }
}
#endif
// Last modified by raymond at 3:22 AM EST December 30th, 2026
