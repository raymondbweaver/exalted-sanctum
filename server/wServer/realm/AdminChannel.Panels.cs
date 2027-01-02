using System;
using System.Linq;
using db;
using Newtonsoft.Json.Linq;
using wServer.realm.plugins;

namespace wServer.realm
{
    internal sealed partial class AdminChannel
    {
        private void AddPanels()
        {
            Add("seasons", false, (args, by) => SeasonAdmin.Read(manager));
            Add("seasons.start", false, (args, by) => SeasonAdmin.Start(manager, Whole(args, "days"), Text(args, "name", SeasonControl.MostName), by));
            Add("seasons.extend", false, (args, by) => SeasonAdmin.Extend(manager, Whole(args, "days"), by));
            Add("seasons.stop", false, (args, by) => SeasonAdmin.Stop(manager, by));
            Add("seasons.end", false, (args, by) => SeasonAdmin.EndFor(manager, Text(args, "name", 32), by));
            Add("missions", false, (args, by) => MissionAdmin.Read(manager));
            Add("missions.set", false, (args, by) => MissionAdmin.Set(manager, Whole(args, "season"), Whole(args, "mission"), (bool?)args["off"] ?? false, Time(args, "start"), Time(args, "end"), by));
            Add("missions.clear", false, (args, by) => MissionAdmin.Clear(manager, Whole(args, "season"), Whole(args, "mission"), by));
            Add("missions.player", false, (args, by) => MissionAdmin.OfPlayer(manager, Text(args, "name", 32)));
            Add("missions.player.set", false, (args, by) =>
                MissionAdmin.SetForPlayer(manager, Whole(args, "account"), Whole(args, "season"), Whole(args, "mission"), (bool?)args["complete"] ?? false, (bool?)args["offline"] ?? false, by));
            Add("calendar.read", false, (args, by) =>
            {
                using (var db = Connect())
                {
                    SeasonControl.Refresh(db, manager.GameData.Seasons);
                    MissionSwitches.Read(db, manager.GameData.Missions);
                }
                return new JObject();
            });
            Add("plugins", false, (args, by) => PluginAdmin.Read(manager));
        }

        internal static Database Connect() { return new Database(Program.Settings.GetValue<string>("conn")); }

        private static int Whole(JObject args, string name)
        {
            var v = args[name];
            int n = 0;
            if (v == null || v.Type != JTokenType.Integer || !int.TryParse(v.ToString(), out n)) throw new ArgumentException("\"" + name + "\" is not a whole number.");
            return n;
        }

        private static string Text(JObject args, string name, int most)
        {
            var v = args[name];
            string text = v != null && v.Type == JTokenType.String ? ((string)v).Trim() : "";
            if (text.Length == 0 || text.Length > most || text.Any(char.IsControl)) throw new ArgumentException("\"" + name + "\" needs 1 to " + most + " characters.");
            return text;
        }

        private static DateTime? Time(JObject args, string name)
        {
            var v = args[name];
            if (v == null || v.Type == JTokenType.Null) return null;
            if (v.Type != JTokenType.Date) throw new ArgumentException("\"" + name + "\" is not a time.");
            var utc = ((DateTime)v).ToUniversalTime();
            if (utc.Year < 2020 || utc.Year > 2100) throw new ArgumentException("\"" + name + "\" must be between 2020 and 2100.");
            return new DateTime(utc.Ticks - utc.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
