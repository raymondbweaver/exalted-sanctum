using System;

namespace wServer.realm.commands
{
    internal class DrainCommand : ConsoleCommand
    {
        public DrainCommand() : base("drain", 7) { }
        public override string Usage { get { return "[seconds] | cancel"; } }
        public override string About { get { return "Refuses new logins, tells everyone, saves and restarts when empty or at the deadline"; } }
        public override string Confirmation(string args) { return args.Trim().Equals("cancel", StringComparison.OrdinalIgnoreCase) ? null : CommandName; }
        public override bool OneServer { get { return true; } }

        protected override bool Run(CommandCaller by, RealmTime time, string args)
        {
            args = (args ?? "").Trim();
            if (args.Equals("cancel", StringComparison.OrdinalIgnoreCase))
            {
                by.SendInfo(by.Manager.Drain.Cancel(by.Name));
                return true;
            }
            int seconds = WorldDrain.DefaultSeconds;
            if (args.Length > 0 && (!int.TryParse(args, out seconds) || seconds < 1 || seconds > 3600))
            {
                by.SendHelp("Usage: /drain [seconds, 1 to 3600, default " + WorldDrain.DefaultSeconds + "] or /drain cancel");
                return false;
            }
            by.SendInfo(by.Manager.Drain.Start(seconds, by.Name));
            return true;
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
