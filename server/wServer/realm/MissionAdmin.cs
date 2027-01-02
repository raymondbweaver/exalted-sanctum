using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using db;
using ExaltedSanctum.Protocol;
using Newtonsoft.Json.Linq;
using wServer.realm.entities;

namespace wServer.realm
{
    internal static class MissionAdmin
    {
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(MissionAdmin));
        private const int PlayerWaitMs = 8000;

        internal static JToken Read(RealmManager manager)
        {
            List<MissionTotal> totals;
            using (var db = AdminChannel.Connect()) totals = db.ReadMissionTotals();
            var set = MissionSwitches.Now;
            return new JObject
            {
                ["at"] = DateTime.UtcNow,
                ["locked"] = !MissionSwitches.Usable,
                ["trees"] = new JArray(manager.GameData.Missions.Seasons.Select(tree => new JObject
                {
                    ["season"] = tree.Id, ["name"] = tree.Tree, ["rule"] = tree.Active, ["open"] = MissionClock.Open(tree), ["set"] = Set(MissionSwitches.Of(set, tree.Id, MissionSwitches.WholeTree)),
                    ["missions"] = new JArray(tree.Missions.Select(m =>
                    {
                        var total = totals.FirstOrDefault(t => t.Season == m.Season && t.Mission == m.Id);
                        var o = Describe(m);
                        o["live"] = MissionClock.Live(tree, m);
                        o["set"] = Set(MissionSwitches.Of(set, m.Season, m.Id));
                        o["progressed"] = total?.Progressed ?? 0;
                        o["claimed"] = total?.Claimed ?? 0;
                        o["claims"] = total?.Claims ?? 0;
                        return o;
                    }))
                }))
            };
        }

        private static JObject Describe(MissionDef m)
        {
            return new JObject
            {
                ["mission"] = m.Id, ["name"] = m.Name, ["goal"] = m.Desc, ["hours"] = m.IntervalHours, ["bxp"] = m.Bxp, ["seasonal"] = m.Seasonal,
                ["needs"] = new JArray(m.Conds.Select(c => new JObject { ["text"] = c.Display.Length > 0 ? c.Display : c.Type + " " + c.Target, ["amount"] = c.Amount })),
                ["rewards"] = new JArray(m.Rewards.Select(r => r.Amount + "x " + r.Item))
            };
        }

        private static JToken Set(MissionSwitch s)
        {
            return s == null ? null : new JObject { ["off"] = s.Off, ["start"] = s.Start, ["end"] = s.End, ["at"] = s.ChangedAt, ["by"] = s.ChangedBy };
        }

        private static MissionDef Find(RealmManager manager, int season, int mission, out string what)
        {
            var tree = manager.GameData.Missions.Season(season);
            var def = mission == MissionSwitches.WholeTree ? null : manager.GameData.Missions.Get(season, mission);
            if (tree == null || mission != MissionSwitches.WholeTree && def == null) throw new ArgumentException("There is no such mission.");
            what = def == null ? "the tree " + season + ", " + tree.Tree : "mission " + season + "," + mission + ", " + def.Name;
            return def;
        }

        internal static JToken Set(RealmManager manager, int season, int mission, bool off, DateTime? start, DateTime? end, AdminChannel.Asker by)
        {
            Refuse();
            string what;
            Find(manager, season, mission, out what);
            if (start != null && end != null && start >= end) throw new ArgumentException("The window must end after it starts.");
            if (!off && start == null && end == null) throw new ArgumentException("Nothing is set: switch it off, or give it a window.");
            using (var db = AdminChannel.Connect())
            {
                db.SaveMissionSwitch(new MissionSwitch { Season = season, Mission = mission, Off = off, Start = start, End = end, ChangedAt = DateTime.UtcNow, ChangedBy = by.Name.Length > 64 ? by.Name.Substring(0, 64) : by.Name });
                MissionSwitches.Read(db, manager.GameData.Missions);
            }
            return Done(by, what + ": " + (off ? "off" : "open " + (start == null ? "" : "from " + start.Value.ToString("yyyy-MM-dd HH:mm") + " ") + (end == null ? "" : "until " + end.Value.ToString("yyyy-MM-dd HH:mm") + " ") + "UTC"));
        }

        internal static JToken Clear(RealmManager manager, int season, int mission, AdminChannel.Asker by)
        {
            Refuse();
            string what;
            Find(manager, season, mission, out what);
            using (var db = AdminChannel.Connect())
            {
                if (!db.RemoveMissionSwitch(season, mission)) throw new ArgumentException("Nothing was set for it.");
                MissionSwitches.Read(db, manager.GameData.Missions);
            }
            return Done(by, what + ": back to the game's own rule");
        }

        private static void Refuse()
        {
            if (!MissionSwitches.Usable) throw new ArgumentException("This is a test build on the shared table: /mission table mission_switches_x first.");
        }

        internal static JToken OfPlayer(RealmManager manager, string name)
        {
            using (var db = AdminChannel.Connect())
            {
                int accId = db.AccountIdByName(name);
                if (accId == 0) throw new ArgumentException("There is no player of that name.");
                var rows = db.ReadMissions(accId).ToDictionary(r => MissionText.Key(r.Season, r.Mission));
                var now = MissionClock.Now;
                return new JObject
                {
                    ["account"] = accId, ["name"] = db.AccountNameById(accId), ["online"] = manager.Clients.ContainsKey(accId),
                    ["missions"] = new JArray(manager.GameData.Missions.Seasons.SelectMany(tree => tree.Missions.Select(m =>
                    {
                        MissionRow r;
                        if (!rows.TryGetValue(MissionText.Key(m.Season, m.Id), out r)) r = new MissionRow();
                        var o = Describe(m);
                        bool waiting = r.ClaimedAt != null && (!m.Repeatable || r.ClaimedAt.Value.AddHours(m.IntervalHours) > now);
                        o["season"] = m.Season;
                        o["tree"] = tree.Tree;
                        o["live"] = MissionClock.Live(tree, m);
                        o["progress"] = new JArray(m.Conds.Select((c, i) => Math.Min(r.Progress[i], c.Amount)));
                        o["complete"] = !waiting && m.Conds.Count > 0 && m.Conds.Select((c, i) => r.Progress[i] >= c.Amount).All(done => done);
                        o["claimedAt"] = r.ClaimedAt;
                        o["claims"] = r.Claims;
                        o["waiting"] = waiting;
                        o["opensAt"] = waiting && m.Repeatable ? r.ClaimedAt.Value.AddHours(m.IntervalHours) : (DateTime?)null;
                        return o;
                    })))
                };
            }
        }

        internal static JToken SetForPlayer(RealmManager manager, int accId, int season, int mission, bool complete, bool offline, AdminChannel.Asker by)
        {
            string what;
            var def = Find(manager, season, mission, out what);
            if (def == null) throw new ArgumentException("Name one mission.");
            if (manager.GameData.Missions.Season(season) == null || complete && def.Conds.Count == 0) throw new ArgumentException("This mission cannot be completed.");
            string name;
            using (var db = AdminChannel.Connect())
            {
                name = db.AccountNameById(accId);
                if (name == null) throw new ArgumentException("There is no such account.");
                if (!manager.Clients.ContainsKey(accId))
                {
                    if (!offline) return new JObject { ["here"] = false };
                    db.SetMission(accId, season, mission, complete ? def.Conds.Select(c => c.Amount).ToArray() : new int[0]);
                    return Told(by, what, name, accId, complete);
                }
            }
            var written = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            manager.Logic.AddPromptAction(t =>
            {
                try
                {
                    networking.Client client;
                    var player = manager.Clients.TryGetValue(accId, out client) ? client.Player : null;
                    string why = player == null || player.Owner == null ? "They are between two worlds, or just left. Try again in a few seconds."
                        : player.SetMission(def, complete, error => written.TrySetResult(error == null ? null : "The database failed (" + error.GetType().Name + "); look at the player again before you repeat it."));
                    if (why != null) written.TrySetResult(why);
                }
                catch (Exception e) { written.TrySetException(e); }
            });
            if (!written.Task.Wait(PlayerWaitMs)) throw new ArgumentException("The world server has not answered in time; look at the player again before you repeat it.");
            if (written.Task.Result != null) throw new ArgumentException(written.Task.Result);
            return Told(by, what, name, accId, complete);
        }

        private static JToken Told(AdminChannel.Asker by, string what, string name, int accId, bool complete)
        {
            var done = Done(by, what + (complete ? ", completed for " : ", reset for ") + name + " (account " + accId + ")");
            done["here"] = true;
            return done;
        }

        private static JObject Done(AdminChannel.Asker by, string what)
        {
            log.InfoFormat("{0} (account {1}) on the website: {2}", by.Name, by.AccountId, what);
            return new JObject { ["done"] = what };
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
