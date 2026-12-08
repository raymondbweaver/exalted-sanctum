using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class LostHallsCommand : Command
    {
        public LostHallsCommand() : base("losthalls", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int seed;
            var halls = int.TryParse((args ?? "").Trim(), out seed) ? new LostHalls(seed) : new LostHalls();
            CastleCommand.Go(player, player.Manager.AddWorld(halls));
            return true;
        }
    }

    internal class LostHallsInfoCommand : Command
    {
        public LostHallsInfoCommand() : base("losthallsinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var halls = player.Owner as LostHalls;
            if (halls == null || halls.Layout == null)
            {
                player.SendError("Not in the Lost Halls.");
                return false;
            }
            var s = halls.Layout;
            var b = new StringBuilder("LOSTHALLS");
            b.AppendFormat(" grid={0}x{1} rooms={2} hallways={3} splits={4} loop={5} branches={6}", s.GridW, s.GridH, s.Rooms.Count, s.Hallways,
                s.Splits, s.Loop ? 1 : 0, string.Join("/", s.Branches.Select(c => c.Count)));
            b.AppendFormat(" spawn={0},{1} pillars={2} closed={3}", s.SpawnX, s.SpawnY,
                string.Join(";", s.SpawnPillars.Select(p => p[0] + "," + p[1] + "," + (char)p[2])), new string(s.SpawnWalls.Keys.OrderBy(k => k).ToArray()));
            b.AppendFormat(" titan={0},{1} cult={2},{3} cultopen={4} flames={5} flamepots={6} woke={7}", s.TitanX, s.TitanY, s.CultX, s.CultY,
                halls.CultOpen ? 1 : 0, halls.Flames, string.Join(";", s.FlamePots.Select(p => p[0] + "," + p[1] + "," + p[2])), halls.ThirdFlameAt >= 0 ? 1 : 0);
            b.AppendFormat(" defender={0},{1} colossus={2},{3} facing={4} bossdoor={5}", s.DefenderX, s.DefenderY, s.ColossusX, s.ColossusY,
                s.BossFacing, s.BossDoor.Count);
            b.AppendFormat(" alive={0} ({1})", halls.Enemies.Count, string.Join(", ", halls.Alive().Select(kv => kv.Value + " " + kv.Key)));
            player.SendInfo(b.ToString());
            if ((args ?? "").Trim() == "rooms")
                for (int i = 0; i < s.Rooms.Count; i += 8)
                    player.SendInfo("ROOMS " + string.Join(" ", s.Rooms.Skip(i).Take(8).Select(r => r.Kind + "@" + r.MidX + "," + r.MidY + ":" + (r.Group ?? "-"))));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
