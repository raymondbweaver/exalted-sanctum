using System.Globalization;
using System.Linq;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class KogboldCommand : Command
    {
        public KogboldCommand() : base("kogbold", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = System.Array.IndexOf((args ?? "").Split(' '), "advanced") >= 0 ? new AdvancedKogboldSteamworks() : new KogboldSteamworks();
            CastleCommand.Go(player, player.Manager.AddWorld(w));
            return true;
        }
    }

    internal class KogboldInfoCommand : Command
    {
        public KogboldInfoCommand() : base("kogboldinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner as KogboldSteamworks;
            if (w == null)
            {
                player.SendError("Not in Kogbold Steamworks.");
                return false;
            }
            string lunges = "";
            var m = w.Machine as Enemy;
            var c = w.Core as Enemy;
            string core = c == null ? "none" : c.Owner != w ? "gone" : c.HP + "/" + c.MaxHP + ":" + ((ulong)c.ConditionEffects).ToString(CultureInfo.InvariantCulture);
            player.SendInfo("KOGBOLD speed=" + w.Speed.ToString(CultureInfo.InvariantCulture)
                + " machine=" + (w.MachineDead ? "dead" : m != null ? m.HP + "/" + m.MaxHP : "none")
                + " gate=" + (w.GateOpen ? "open" : "shut")
                + " door=" + (w.DoorShut ? "shut" : "open") + " walkway=" + (w.WalkwayVented ? "vents" : "floor")
                + " stage=" + w.StageName + " segment=" + w.SegmentName + " laps=" + w.Laps + " stale=" + w.StaleHelpers + " draw=" + w.ProtocolList
                + " core=" + core + " name=" + (c != null && c.Name != null && c.Name.Length > 0 ? c.Name.Replace(' ', '_') : "-")
                + " gens=" + w.GeneratorsAlive + " shielded=" + w.GeneratorsShielded + " vents=" + w.VentTiles + " band=" + w.ActiveNear.ToString("0", CultureInfo.InvariantCulture)
                + " layout=" + w.Layout() + " fits=" + w.Fits() + " bare=" + w.BareSpawns()
                + (args != null && args.Contains("reach") ? " reach=" + w.Reach() : "") + lunges);
            return true;
        }
    }
}
#endif
// Last modified by raymond at 7:45 AM EST December 27th, 2026
