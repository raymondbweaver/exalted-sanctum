using System.Globalization;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.realm.commands
{
    internal class InnerWorkingsCommand : Command
    {
        public InnerWorkingsCommand() : base("innerworkings", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = new InnerWorkings();
            bool teleporter = false;
            foreach (var word in (args ?? "").Split(new[] { ' ', ',' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                if (word == "teleporter") teleporter = true;
            }
            var added = (InnerWorkings)player.Manager.AddWorld(w);
            if (teleporter) added.TeleporterNow();
            CastleCommand.Go(player, added);
            return true;
        }
    }

    internal class InnerWorkingsInfoCommand : Command
    {
        public InnerWorkingsInfoCommand() : base("innerworkingsinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner as InnerWorkings;
            if (w == null)
            {
                player.SendError("Not in The Inner Workings.");
                return false;
            }
            player.SendInfo("INNERWORKINGS speed=" + w.Speed.ToString(CultureInfo.InvariantCulture) + " craig=" + w.CraigLinesSaid + " teleporter=" + w.HasTeleporter + " " + w.PanelText() + " " + w.RunText());
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
