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
            if (words.Length == 2 && words[0] == "extend" && int.TryParse(words[1], out bxp) && bxp >= 1 && bxp <= 366)
            {
                var data = player.Manager.GameData.Seasons;
                player.DatabaseStep(db =>
                {
                    int id = db.ExtendSeason(bxp, DateTime.UtcNow);
                    SeasonCalendar.Read(db, data);
                    return id;
                }, (extended, error) =>
                {
                    if (error != null) player.SendError("The database failed.");
                    else if (extended == 0) player.SendError("There is no season to extend: /seasonal start <days> [name].");
                    else player.SendInfo(SeasonLine(player));
                });
                return true;
            }
            int days;
            if (words[0] == "start" && words.Length > 1 && int.TryParse(words[1], out days) && days >= 1 && days <= 366)
            {
                string season = words.Length > 2 ? string.Join(" ", words, 2, words.Length - 2) : "Season";
                var listed = player.Manager.GameData.Seasons.ByName(season);
                if (listed != null) season = listed.Name;
                if (season.Length > 64) season = season.Substring(0, 64);
                player.DatabaseStep(db => SeasonClock.Current(db) != null ? 0 : db.StartSeason(season, days, FirstPass(player, season)), (started, error) =>
                {
                    if (error != null) player.SendError("The database failed.");
                    else if (started == 0) player.SendError("A season is running already: /seasonal stop ends it.");
                    else player.SendInfo("Season " + started + ", " + season + ", runs for " + days + " days from now" + (listed == null ? ", without a battle pass: only a season of exalt_seasons.xml has one." : " with its battle pass."));
                    if (error == null) Refresh(player);
                });
                return true;
            }
            if (words[0] == "stop" && words.Length == 1)
            {
                player.DatabaseStep(db => db.StopSeason(), (ended, error) =>
                {
                    if (error != null) player.SendError("The database failed.");
                    else player.SendInfo(ended == 0 ? "No season is running." : "The season is over: seasonal characters online become regular within seconds, the others at their next login.");
                    if (error == null) Refresh(player);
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

        private static string FirstPass(Player player, string season)
        {
            var known = player.Manager.GameData.Seasons.ByName(season);
            return known == null || known.Passes.Count == 0 ? "" : known.Passes[0].Id;
        }

        private static void Refresh(Player player)
        {
            var data = player.Manager.GameData.Seasons;
            player.DatabaseStep(db => { SeasonClock.Forget(); SeasonCalendar.Read(db, data); return true; }, (read, error) => { });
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
// Last modified by raymond at 3:22 AM EST December 30th, 2026
