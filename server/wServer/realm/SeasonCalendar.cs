using System;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;

namespace wServer.realm
{
    internal static class SeasonCalendar
    {
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(SeasonCalendar));

        internal sealed class State
        {
            public int Id;
            public string Name = "";
            public DateTime End, PassEnd;
            public PassDef Pass;

            public PassDef Open { get { return Pass != null && Id != 0 && DateTime.UtcNow < PassEnd && DateTime.UtcNow < End ? Pass : null; } }

            public bool Same(State o) { return Id == o.Id && Name == o.Name && End == o.End && PassEnd == o.PassEnd && Pass == o.Pass; }
        }

        private static readonly State None = new State();
        private static volatile State now = None;

        internal static State Now { get { return now; } }

        internal static void Open(Database db, SeasonTable data)
        {
            int added = db.AddSeasons(data, DateTime.UtcNow);
            if (added > 0) log.InfoFormat("{0} season(s) of exalt_seasons.xml added to the calendar", added);
            Read(db, data);
        }

        internal static void Read(Database db, SeasonTable data)
        {
            var season = SeasonClock.Current(db);
            Set(season == null ? None : Make(season, data));
        }

        private static State Make(SeasonInfo season, SeasonTable data)
        {
            var state = new State { Id = season.Id, Name = season.Name, End = season.End };
            var def = data.ByName(season.Name);
            if (def == null) return state;
            var pass = def.Passes.FirstOrDefault(p => p.Id == season.Pass);
            var end = season.PassEnd ?? season.End;
            var utc = DateTime.UtcNow;
            if (pass != null && end <= utc)
            {
                pass = def.Passes.SkipWhile(p => p.Id != season.Pass).Skip(1).FirstOrDefault(p => p.End > utc);
                if (pass != null) end = pass.End;
            }
            state.Pass = pass;
            state.PassEnd = end < season.End ? end : season.End;
            return state;
        }

        private static void Set(State state)
        {
            var old = now;
            if (state.Same(old)) return;
            now = state;
            AcceleratorRules.RunningSeason = state.Id;
            log.InfoFormat("Season: {0}", state.Id == 0 ? "none runs" : state.Id + " " + state.Name + " until " + state.End.ToString("u") +
                (state.Pass == null ? ", no battle pass" : ", pass " + state.Pass.Name + " until " + state.PassEnd.ToString("u")));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
