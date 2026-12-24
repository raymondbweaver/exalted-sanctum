using System.Globalization;
using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class CrystalCommand : Command
    {
        public CrystalCommand() : base("crystal", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int seed;
            var cavern = int.TryParse((args ?? "").Trim(), out seed) ? new CrystalCavern(seed) : new CrystalCavern();
            CastleCommand.Go(player, player.Manager.AddWorld(cavern));
            return true;
        }
    }

    internal class CrystalInfoCommand : Command
    {
        public CrystalInfoCommand() : base("crystalinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var cavern = player.Owner as CrystalCavern;
            if (cavern == null)
            {
                player.SendError("Not in a Crystal Cavern.");
                return false;
            }
            string[] arg = (args ?? "").Trim().Split(' ');
            int n, gx = -1, gy = -1;
            if (arg[0] == "charge" && arg.Length > 1 && int.TryParse(arg[1], out n)) cavern.AddCharge(n);
            if (arg[0] == "drill") cavern.StartDrill();
            if (arg[0] == "close") cavern.StartClosing();
            if (arg[0] == "ground" && arg.Length > 2) { int.TryParse(arg[1], out gx); int.TryParse(arg[2], out gy); }
            var c = CultureInfo.InvariantCulture;
            var b = new StringBuilder("CRYSTAL");
            var l = cavern.Layout;
            b.AppendFormat(c, " seed={0} size={1},{2} rooms={3} way={4} portal={5:0.0},{6:0.0} dwarf={7:0.0},{8:0.0} boss={9:0.0},{10:0.0} wake={11:0}",
                cavern.Seed, cavern.Map.Width, cavern.Map.Height, l.Rooms, string.Join("/", l.Way), l.PortalX, l.PortalY, l.DwarfX, l.DwarfY,
                l.BossX, l.BossY, CrystalCavern.WakeReach);
            var crystal = cavern.FirstCrystal();
            b.AppendFormat(c, " crystals={0} needed={1} broken={2} charge={3} crystal={4}", l.Crystals, cavern.CrystalsNeeded,
                cavern.Broken, cavern.Charge, crystal == null ? "none" : crystal.X.ToString("0.0", c) + "," + crystal.Y.ToString("0.0", c));
            b.AppendFormat(c, " drillwalls={0} wallsleft={1} drill={2} drillx={3:0.00}", cavern.DrillWalls, cavern.WallsLeft,
                cavern.DrillDone ? "done" : cavern.DrillStarted ? "on" : "off", cavern.DrillX);
            b.AppendFormat(c, " path={0} closing={1} moved={2} sunk={3}/{4} bossdead={5} failed={6}", cavern.IslandReachable() ? 1 : 0, cavern.Closing ? 1 : 0,
                cavern.Moved ? 1 : 0, cavern.Sunk, l.Sink.Count, cavern.BossDead ? 1 : 0, cavern.Failed ? 1 : 0);
            int[] drillBox = l.RoomBoxes[l.RoomPieces.IndexOf("drill")];
            b.AppendFormat(c, " drillat={0},{1}", drillBox[0], drillBox[1]);
            if (gx >= 0 && gy >= 0 && gx < cavern.Map.Width && gy < cavern.Map.Height) b.AppendFormat(c, " ground={0}", cavern.GroundAt(gx, gy).Replace(' ', '_'));
            var alive = cavern.Alive();
            b.AppendFormat(c, " alive={0} ({1})", alive.Values.Sum(), string.Join(", ", alive.Select(kv => kv.Value + " " + kv.Key)));
            player.SendInfo(b.ToString());
            return true;
        }
    }
}
#endif
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
