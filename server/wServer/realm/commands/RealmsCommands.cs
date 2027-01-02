using System.Linq;
using wServer.realm.worlds;

namespace wServer.realm.commands
{
    internal class OpenRealmCommand : ConsoleCommand
    {
        public OpenRealmCommand() : base("openrealm", 7) { }
        public override string Usage { get { return ""; } }
        public override string About { get { return "Opens one more Realm beside those the server keeps open"; } }
        public override bool OneServer { get { return true; } }

        protected override bool Run(CommandCaller by, RealmTime time, string args)
        {
            var realm = GameWorld.AutoName(1, true);
            by.Manager.Monitor.Open(realm);
            by.SendInfo("Opening the realm " + realm.Name + "; its portal comes to the Nexus when its map has loaded.");
            return true;
        }
    }

    internal class RealmsCommand : ConsoleCommand
    {
        public RealmsCommand() : base("realms", 7) { }
        public override string Usage { get { return ""; } }
        public override string About { get { return "The Realms that are open and their players"; } }

        protected override bool Run(CommandCaller by, RealmTime time, string args)
        {
            var monitor = by.Manager.Monitor;
            string[] names;
            names = monitor.OpenRealms().Select(w => w.Name + " (" + w.Id + ", " + w.Players.Count + " players)").ToArray();
            by.SendInfo(string.Format("{0} realms open, {1} kept open: {2}", names.Length, monitor.Wanted, string.Join(", ", names)));
            return true;
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
