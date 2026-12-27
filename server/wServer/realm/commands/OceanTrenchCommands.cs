using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class TrenchCommand : Command
    {
        public TrenchCommand() : base("trench", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int seed;
            var trench = int.TryParse((args ?? "").Trim(), out seed) ? new OceanTrench(seed) : new OceanTrench();
            CastleCommand.Go(player, player.Manager.AddWorld(trench));
            return true;
        }
    }

    internal class TrenchInfoCommand : Command
    {
        public TrenchInfoCommand() : base("trenchinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var trench = player.Owner as OceanTrench;
            if (trench == null || trench.Layout == null)
            {
                player.SendError("Not in an Ocean Trench.");
                return false;
            }
            var s = trench.Layout;
            var b = new StringBuilder("TRENCH");
            b.AppendFormat(" rooms={0} hallways={1} route={2} side={3} spawn={4},{5} boss={6},{7} vents={8} barriers={9} enemies={10} ending={11} dying={12}",
                s.Rooms, s.Hallways, s.RouteRooms, s.SideRooms, s.SpawnX, s.SpawnY, s.BossX, s.BossY, trench.Vents, s.Barriers, s.Enemies,
                trench.Ending, OceanTrench.AlexandersLegacy(trench).ToString(System.Globalization.CultureInfo.InvariantCulture));
            var vent = trench.NearestVent(s.SpawnX + 0.5f, s.SpawnY + 0.5f);
            b.AppendFormat(" dry={0},{1} vent={2},{3}", s.DryX, s.DryY, vent == null ? -1 : (int) vent.X, vent == null ? -1 : (int) vent.Y);
            b.Append(" pieces=" + string.Join(";", s.Pieces));
            player.SendInfo(b.ToString());
            if ((args ?? "").Trim() == "rooms")
                player.SendInfo("ROOMS " + string.Join(";", s.RoomSpots.Select(p => p[0] + "," + p[1])));
            return true;
        }
    }

    internal class ThessalEndingCommand : Command
    {
        public ThessalEndingCommand() : base("thessalending", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var trench = player.Owner as OceanTrench;
            string a = (args ?? "").Trim().ToLowerInvariant();
            if (trench == null || (a != "dying" && a != "normal" && a != "random"))
            {
                player.SendError("Usage, in an Ocean Trench: /thessalending dying|normal|random");
                return false;
            }
            trench.Ending = a;
            player.SendInfo("Thessal's ending here: " + a);
            return true;
        }
    }

    internal class ThessalFirstCommand : Command
    {
        public ThessalFirstCommand() : base("thessalfirst", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var trench = player.Owner as OceanTrench;
            string a = (args ?? "").Trim().ToUpperInvariant().Replace(" ", "");
            bool ok = a == "RANDOM" || (a.Length >= 1 && a.Length <= 2 && a.All(c => c >= 'A' && c <= 'C') && (a.Length == 1 || a[0] != a[1]));
            if (trench == null || !ok)
            {
                player.SendError("Usage, in an Ocean Trench: /thessalfirst A|B|C [A|B|C] or random");
                return false;
            }
            trench.Order = a == "RANDOM" ? "" : a;
            player.SendInfo("Thessal's sub-phases here: " + (a == "RANDOM" ? "random" : a));
            return true;
        }
    }

    internal class ThessalStyleCommand : Command
    {
        public ThessalStyleCommand() : base("thessalstyle", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var trench = player.Owner as OceanTrench;
            string a = (args ?? "").Trim().ToLowerInvariant();
            if (trench == null || (a != "trident" && a != "bow" && a != "sing" && a != "random"))
            {
                player.SendError("Usage, in an Ocean Trench: /thessalstyle trident|bow|sing|random");
                return false;
            }
            trench.Style = a == "random" ? "" : a;
            player.SendInfo("Thessal's weapon here: " + a);
            return true;
        }
    }
}
#endif
// Last modified by raymond at 7:45 AM EST December 27th, 2026
