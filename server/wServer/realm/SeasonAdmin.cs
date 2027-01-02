using System;
using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using Newtonsoft.Json.Linq;

namespace wServer.realm
{
    internal static class SeasonAdmin
    {
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(SeasonAdmin));

        internal static JToken Read(RealmManager manager)
        {
            var data = manager.GameData.Seasons;
            var utc = DateTime.UtcNow;
            using (var db = AdminChannel.Connect())
            {
                var rows = db.ReadSeasons();
                var people = db.ReadSeasonPeople();
                var now = SeasonCalendar.Now;
                var row = rows.FirstOrDefault(s => s.Id == now.Id);
                Func<int, SeasonPeople> of = id => people.TryGetValue(id, out var p) ? p : new SeasonPeople();
                var last = rows.Where(s => s.Start <= utc).OrderByDescending(s => s.End).ThenByDescending(s => s.Id).FirstOrDefault();
                return new JObject
                {
                    ["at"] = utc,
                    ["locked"] = Locked(),
                    ["mostDays"] = SeasonControl.MostDays,
                    ["running"] = now.Id == 0 ? null : new JObject
                    {
                        ["id"] = now.Id, ["name"] = now.Name, ["start"] = row?.Start, ["end"] = now.End, ["inData"] = data.ByName(now.Name) != null,
                        ["pass"] = Pass(db, now), ["characters"] = of(now.Id).Characters, ["accounts"] = of(now.Id).Accounts,
                        ["online"] = manager.Clients.Values.Count(c => c.Player != null && c.Account != null && c.Account.CharacterSeason == now.Id)
                    },
                    ["last"] = now.Id != 0 || last == null ? null : new JObject { ["id"] = last.Id, ["name"] = last.Name, ["end"] = last.End },
                    ["seasons"] = new JArray(rows.Select(s => new JObject
                    {
                        ["id"] = s.Id, ["name"] = s.Name, ["start"] = s.Start, ["end"] = s.End, ["pass"] = data.Pass(s.Pass)?.Name ?? "", ["passEnd"] = s.PassEnd,
                        ["state"] = s.Id == now.Id ? "running" : s.Start > utc ? "to come" : s.End <= utc ? "over" : "set aside",
                        ["characters"] = of(s.Id).Characters, ["storages"] = of(s.Id).Storages
                    })),
                    ["data"] = new JArray(data.Seasons.Select(s => new JObject
                    {
                        ["id"] = s.Id, ["name"] = s.Name, ["start"] = s.Start == DateTime.MinValue ? (DateTime?)null : s.Start, ["end"] = s.End,
                        ["passes"] = new JArray(s.Passes.Select(p => p.Name)), ["used"] = rows.Any(r => string.Equals(r.Name, s.Name, StringComparison.OrdinalIgnoreCase)),
                        ["missions"] = manager.GameData.Missions.Seasons.Where(m => string.Equals(m.Active, s.Name, StringComparison.OrdinalIgnoreCase)).Sum(m => m.Missions.Count)
                    }))
                };
            }
        }

        private static JToken Pass(Database db, SeasonCalendar.State now)
        {
            var pass = now.Pass;
            if (pass == null) return null;
            var totals = db.ReadPassTotals(now.Id, pass.Id);
            var whole = totals.Bxp.Select(BxpRules.Whole).ToList();
            Func<PassMilestone, int> claimed = m => totals.Claims.TryGetValue(m.Number, out var n) ? n : 0;
            var known = pass.Milestones.Where(m => m.Known).Select(m => new { m.Number, m.Cost, Reached = whole.Count(b => b >= m.Cost), Claimed = claimed(m) }).ToList();
            return new JObject
            {
                ["name"] = pass.Name, ["end"] = now.PassEnd, ["open"] = now.Open != null, ["accounts"] = whole.Count,
                ["average"] = whole.Count == 0 ? 0 : (long)whole.Average(b => (double)b), ["most"] = whole.Count == 0 ? 0 : whole.Max(),
                ["claims"] = known.Sum(m => m.Claimed), ["unclaimed"] = known.Sum(m => Math.Max(0, m.Reached - m.Claimed)),
                ["milestones"] = new JArray(known.Select(m => new JObject { ["n"] = m.Number, ["cost"] = m.Cost, ["reached"] = m.Reached, ["claimed"] = m.Claimed }))
            };
        }

        internal static JToken Start(RealmManager manager, int days, string name, AdminChannel.Asker by)
        {
            Refuse();
            Days(days);
            using (var db = AdminChannel.Connect())
            {
                var started = SeasonControl.Start(db, manager.GameData.Seasons, days, name);
                if (started.Id == 0) throw new ArgumentException("A season is running already. Stop it first.");
                return Done(by, "season " + started.Id + ", " + started.Name + ", runs for " + days + " days" + (started.Pass ? ", with its battle pass" : ", without a battle pass"));
            }
        }

        internal static JToken Extend(RealmManager manager, int days, AdminChannel.Asker by)
        {
            Refuse();
            Days(days);
            using (var db = AdminChannel.Connect())
            {
                int id = SeasonControl.Extend(db, manager.GameData.Seasons, days);
                if (id == 0) throw new ArgumentException("There is no season to extend.");
                var now = SeasonCalendar.Now;
                return Done(by, "season " + id + (now.Id == id ? ", " + now.Name + ", ends " + now.End.ToString("yyyy-MM-dd HH:mm") + " UTC" : "") + ", extended by " + days + " days");
            }
        }

        internal static JToken Stop(RealmManager manager, AdminChannel.Asker by)
        {
            Refuse();
            using (var db = AdminChannel.Connect())
            {
                var was = SeasonCalendar.Now;
                if (SeasonControl.Stop(db, manager.GameData.Seasons) == 0) throw new ArgumentException("No season is running.");
                return Done(by, was.Id == 0 ? "the season is over" : "season " + was.Id + ", " + was.Name + ", is over");
            }
        }

        internal static JToken EndFor(RealmManager manager, string name, AdminChannel.Asker by)
        {
            using (var db = AdminChannel.Connect())
            {
                int accId = db.AccountIdByName(name);
                if (accId == 0) throw new ArgumentException("There is no player of that name.");
                if (db.StoredSeasonOf(accId) == 0) throw new ArgumentException("They have no seasonal character or storage.");
                SeasonEnd.EndFor(manager, accId);
                return Done(by, "the season is over for " + db.AccountNameById(accId) + " (account " + accId + ")");
            }
        }

        private static void Days(int days)
        {
            if (days < 1 || days > SeasonControl.MostDays) throw new ArgumentException("The days must be 1 to " + SeasonControl.MostDays + ".");
        }

        private static JObject Done(AdminChannel.Asker by, string what)
        {
            log.InfoFormat("{0} (account {1}) on the website: {2}", by.Name, by.AccountId, what);
            return new JObject { ["done"] = what };
        }

        private static bool Locked()
        {
            return false;
        }

        private static void Refuse()
        {
            if (Locked()) throw new ArgumentException("This is a test build on the shared calendar: /seasonal table seasons_x first.");
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
