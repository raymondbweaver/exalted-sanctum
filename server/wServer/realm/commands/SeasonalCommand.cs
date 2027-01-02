using System;
using db;
using wServer.realm.entities;

namespace wServer.realm.commands
{
    internal class SeasonalCommand : Command
    {
        public SeasonalCommand() : base("seasonal", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var words = (args ?? "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                int accId = player.AccountId;
                int season = player.SeasonId;
                player.DatabaseStep(db => SeasonEnd.RunningId(db, accId), (running, error) =>
                    player.SendInfo(SeasonLine(player) + "\nSeasonal: character season " + season + ", account season " + player.Client.Account.StoredSeason + ", running season " +
                                    (error != null ? "unknown" : running.ToString())));
                return true;
            }
            int bxp;
            if (words.Length == 2 && words[0] == "bxp" && int.TryParse(words[1], out bxp) && bxp > 0)
            {
                if (SeasonCalendar.Now.Open == null) { player.SendError("No battle pass is running."); return false; }
                player.GainBxp(bxp);
                player.SendInfo("Battle pass: " + player.Bxp + " BXP.");
                return true;
            }
            if (words.Length == 2 && words[0] == "extend" && int.TryParse(words[1], out bxp) && bxp >= 1 && bxp <= SeasonControl.MostDays)
            {
                var data = player.Manager.GameData.Seasons;
                player.DatabaseStep(db => SeasonControl.Extend(db, data, bxp), (extended, error) =>
                {
                    if (error != null) player.SendError("The database failed.");
                    else if (extended == 0) player.SendError("There is no season to extend: /seasonal start <days> [name].");
                    else player.SendInfo(SeasonLine(player));
                });
                return true;
            }
            int days;
            if (words[0] == "start" && words.Length > 1 && int.TryParse(words[1], out days) && days >= 1 && days <= SeasonControl.MostDays)
            {
                string season = words.Length > 2 ? string.Join(" ", words, 2, words.Length - 2) : "Season";
                var data = player.Manager.GameData.Seasons;
                player.DatabaseStep(db => SeasonControl.Start(db, data, days, season), (started, error) =>
                {
                    if (error != null) player.SendError("The database failed.");
                    else if (started.Id == 0) player.SendError("A season is running already: /seasonal stop ends it.");
                    else player.SendInfo("Season " + started.Id + ", " + started.Name + ", runs for " + days + " days from now" + (started.Pass ? " with its battle pass." : ", without a battle pass: only a season of exalt_seasons.xml has one."));
                });
                return true;
            }
            if (words[0] == "stop" && words.Length == 1)
            {
                var data = player.Manager.GameData.Seasons;
                player.DatabaseStep(db => SeasonControl.Stop(db, data), (ended, error) =>
                {
                    if (error != null) player.SendError("The database failed.");
                    else player.SendInfo(ended == 0 ? "No season is running." : "The season is over: seasonal characters online become regular within seconds, the others at their next login.");
                });
                return true;
            }
            if (words[0] != "end" || words.Length > 2) { player.SendHelp("Usage: /seasonal [start <days> [name] | stop | extend <days> | end [player] | bxp <n>]"); return false; }
            string name = words.Length > 1 ? words[1] : player.Name;
            var target = player.Manager.FindPlayer(name);
            int known = target != null ? target.AccountId : 0;
            player.DatabaseStep(db => known != 0 ? known : db.AccountIdByName(name), (accId, error) =>
            {
                if (error != null || accId == 0) { player.SendError(error != null ? "The database failed." : "No player named " + name + "."); return; }
                player.SendInfo("The season is over for " + name + (target != null ? "." : ": settled at the next login."));
                SeasonEnd.EndFor(player.Manager, accId);
            });
            return true;
        }

        private static string SeasonLine(Player player)
        {
            var now = SeasonCalendar.Now;
            if (now.Id == 0) return "No season is running.";
            var pass = now.Open;
            return "Season " + now.Id + ", " + now.Name + ", until " + now.End.ToString("yyyy-MM-dd HH:mm") + " UTC; " +
                   (pass == null ? "no battle pass runs" : "battle pass " + pass.Name + " until " + now.PassEnd.ToString("yyyy-MM-dd HH:mm") + " UTC, " + player.Bxp + " BXP") + ".";
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
