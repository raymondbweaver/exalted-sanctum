using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using db;
using ExaltedSanctum.Protocol;
using wServer.realm.entities;

namespace wServer.realm
{
    internal static class MissionSwitches
    {
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(MissionSwitches));
        internal const int WholeTree = 0;

        internal sealed class State
        {
            public readonly Dictionary<long, MissionSwitch> Rows = new Dictionary<long, MissionSwitch>();
            public string Set = "";
            public string Live = "";
        }

        private static volatile State now = new State();
        private static readonly object reading = new object();

        internal static State Now { get { return now; } }

        internal static bool Usable
        {
            get
            {
                return true;
            }
        }

        internal static void Read(Database db, MissionTable data) { lock (reading) ReadNow(db, data); }

        private static void ReadNow(Database db, MissionTable data)
        {
            var state = new State();
            var text = new StringBuilder();
            if (Usable)
                foreach (var row in db.ReadMissionSwitches())
                {
                    state.Rows[MissionText.Key(row.Season, row.Mission)] = row;
                    text.Append(row.Season).Append(',').Append(row.Mission).Append(row.Off ? " off " : " on ").Append(row.Start?.ToString("s")).Append(" to ").Append(row.End?.ToString("s")).Append("; ");
                }
            state.Set = text.ToString();
            state.Live = string.Join(",", data.Seasons.SelectMany(s => s.Missions.Where(m => MissionClock.Live(s, m, state)).Select(m => s.Id + ":" + m.Id)));
            var old = now;
            if (state.Set == old.Set && state.Live == old.Live) return;
            now = state;
            if (state.Set != old.Set) log.InfoFormat("Missions: {0}", state.Set.Length == 0 ? "nothing is set over the data" : state.Set);
        }

        internal static MissionSwitch Of(State state, int season, int mission)
        {
            MissionSwitch row;
            return state.Rows.TryGetValue(MissionText.Key(season, mission), out row) ? row : null;
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
