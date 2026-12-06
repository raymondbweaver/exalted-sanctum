using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm.entities;

namespace wServer.realm.commands
{
    internal class EmoteCommand : Command
    {
        public EmoteCommand() : base("emote", 6) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = (args ?? "").Trim().Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
            if (w.Length < 2)
            {
                player.SendHelp("Usage: /emote <player> <emote>, e.g. /emote Bob Christmas Tree, or /emote <player> all");
                return false;
            }
            string name = w[0], wanted = w[1].Trim();
            var data = player.Manager.GameData;
            var emotes = data.ObjectsOfClass("Emote")
                .Select(e => new { Type = (int)e.Key, Id = (string)e.Value.Attribute("id"), Name = Player.EmoteName(e.Value),
                                   Secret = e.Value.Element("SecretEmote") != null })
                .ToList();
            bool all = wanted.Equals("all", StringComparison.OrdinalIgnoreCase);
            var named = emotes.Where(s => all ? s.Secret : s.Id.Equals(wanted, StringComparison.OrdinalIgnoreCase) || s.Name.Equals(wanted, StringComparison.OrdinalIgnoreCase)
                                                          || s.Id.Equals(wanted + " Emote", StringComparison.OrdinalIgnoreCase)).ToList();
            if (named.Count == 0) { player.SendError("Unknown emote: " + wanted); return false; }
            var pick = named.Where(s => s.Secret).ToList();
            if (pick.Count == 0) { player.SendError(named[0].Name + " is every account's already."); return false; }
            var target = player.Manager.FindPlayer(name);
            var types = pick.Select(p => p.Type).ToList();
            player.DatabaseStep(db =>
            {
                int accId = target != null ? target.AccountId : db.AccountIdByName(name);
                if (accId == 0) return null;
                var before = db.ReadOwnedEmotes(accId);
                return Tuple.Create(before, db.AddOwnedEmotes(accId, types));
            }, (result, error) =>
            {
                if (error != null) { player.SendError("The emote could not be saved."); return; }
                if (result == null) { player.SendError("No player named " + name + "."); return; }
                var added = pick.Where(p => !result.Item1.Contains(p.Type)).Select(p => p.Name).ToList();
                string who = target != null ? target.Name : name;
                if (target != null && target.Owner != null) target.EmotesUnlocked(result.Item2, added.Count <= 3 ? added : new List<string> { added.Count + " emotes" });
                if (added.Count == 0) player.SendInfo(who + " has " + (pick.Count == 1 ? pick[0].Name : "every emote") + " already.");
                else player.SendInfo((added.Count == 1 ? added[0] + " unlocked" : added.Count + " emotes unlocked") + " for " + who + ".");
            });
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
