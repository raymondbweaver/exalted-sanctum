using System;
using System.Linq;

namespace wServer.realm.commands
{
    internal class DungeonEventCommand : ConsoleCommand
    {
        public DungeonEventCommand() : base("dungeonevent", 7) { }
        public override string Usage { get { return "<dungeon> = <MOD;MOD> <minutes> | clear [dungeon]"; } }
        public override string About { get { return "Runs a dungeon event, lists the running ones, or ends them"; } }

        protected override bool Run(CommandCaller by, RealmTime time, string args)
        {
            string a = (args ?? "").Trim();
            if (a.Length == 0)
            {
                var running = DungeonEventBoard.Running();
                long now = DungeonEventBoard.Now;
                by.SendInfo("dungeonevent: " + (running.Count == 0 ? "none running" :
                    string.Join("; ", running.Select(e => e.Dungeon + " = " + e.Mods + " for " + Math.Max(0, (e.End - now + 59) / 60) + " min"))));
                return true;
            }
            if (a.StartsWith("clear", StringComparison.OrdinalIgnoreCase))
            {
                string which = a.Substring(5).Trim();
                int n = DungeonEventBoard.Stop(which.Length == 0 ? null : which);
                DungeonEventBoard.Broadcast(by.Manager);
                by.SendInfo("dungeonevent: ended " + n);
                return true;
            }
            int eq = a.IndexOf('=');
            string rest = eq < 0 ? "" : a.Substring(eq + 1).Trim();
            int sp = rest.LastIndexOf(' ');
            int minutes;
            if (eq <= 0 || sp <= 0 || !int.TryParse(rest.Substring(sp + 1), out minutes) || minutes <= 0)
            {
                by.SendError("dungeonevent: <dungeon> = <MOD;MOD> <minutes>, e.g. Davy Jones' Locker = FOOUNDTREASURE 120");
                return false;
            }
            string named = a.Substring(0, eq).Trim(), mods = ExaltedSanctum.Protocol.DungeonEvents.Normalise(rest.Substring(0, sp));
            string dungeon = by.Manager.GameData.Portals.Values.Select(p => p.DungeonName)
                .FirstOrDefault(d => string.Equals(d, named, StringComparison.OrdinalIgnoreCase));
            if (dungeon == null) { by.SendError("dungeonevent: no portal opens a dungeon named '" + named + "'"); return false; }
            var unknown = mods.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Where(m => by.Manager.GameData.ModRolls.Find(m) == null).ToArray();
            if (mods.Length == 0 || unknown.Length > 0)
            {
                by.SendError("dungeonevent: not one of Exalt's modifiers: " + (unknown.Length > 0 ? string.Join(", ", unknown) : "(none given)"));
                return false;
            }
            DungeonEventBoard.Start(dungeon, mods, DungeonEventBoard.Now + minutes * 60L);
            DungeonEventBoard.Broadcast(by.Manager);
            by.SendInfo("dungeonevent: " + dungeon + " = " + mods + " for " + minutes + " min");
            return true;
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
