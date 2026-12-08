using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class PuppetTheatreCommand : Command
    {
        public PuppetTheatreCommand() : base("theatre", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int seed;
            var theatre = int.TryParse((args ?? "").Trim(), out seed) ? new PuppetTheatre(seed) : new PuppetTheatre();
            CastleCommand.Go(player, player.Manager.AddWorld(theatre));
            return true;
        }
    }

    internal class PuppetTheatreInfoCommand : Command
    {
        public PuppetTheatreInfoCommand() : base("theatreinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var theatre = player.Owner as PuppetTheatre;
            if (theatre == null || theatre.Layout == null)
            {
                player.SendError("Not in a Puppet Master's Theatre.");
                return false;
            }
            var s = theatre.Layout;
            var b = new StringBuilder("THEATRE");
            b.AppendFormat(" seed={0} rooms={1} hallways={2} way={3} spawn={4},{5} boss={6},{7} breakables={8} puppets={9}",
                theatre.Seed, s.Rooms, s.Hallways, s.RouteRooms, s.SpawnX, s.SpawnY, s.BossX, s.BossY, s.Breakables, s.Enemies);
            b.AppendFormat(" treasures={0} oryx={1} master={2} oryxdead={3}", s.Treasures,
                string.Join(";", s.TreasureSpots.Select(p => p[0] + "," + p[1])), theatre.PuppetMasterDead ? "dead" : "alive", theatre.OryxPuppetsDead);
            player.SendInfo(b.ToString());
            if ((args ?? "").Trim() == "rooms")
                player.SendInfo("ROOMS " + string.Join(" ", s.RoomSpots.Select(p => p[0] + "," + p[1])));
            return true;
        }
    }

}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
