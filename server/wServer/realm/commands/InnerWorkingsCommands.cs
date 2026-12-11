using System.Globalization;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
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
            string calc = "";
            foreach (var word in (args ?? "").Split(' '))
                if (word.StartsWith("calc="))
                {
                    var p = word.Substring(5).Split(',');
                    long ca, cb;
                    InnerWorkings.Op cop;
                    int r;
                    calc = p.Length == 3 && long.TryParse(p[0], out ca) && long.TryParse(p[2], out cb) && System.Enum.TryParse(p[1], out cop)
                        ? " calc=" + (InnerWorkings.Compute(ca, cop, cb, out r) ?? r.ToString(CultureInfo.InvariantCulture)) : " calc=bad";
                }
            player.SendInfo("INNERWORKINGS speed=" + w.Speed.ToString(CultureInfo.InvariantCulture) + " craig=" + w.CraigLinesSaid + " teleporter=" + w.HasTeleporter + " " + w.PanelText() + " " + w.RunText() + " " + w.ChatterText() + calc);
            return true;
        }
    }
}
#endif
// Last modified by raymond at 7:11 PM EST December 10th, 2026
