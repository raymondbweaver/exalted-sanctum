using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class ToxicSewersCommand : Command
    {
        public ToxicSewersCommand() : base("sewers", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int seed;
            var sewers = int.TryParse((args ?? "").Trim(), out seed) ? new ToxicSewers(seed) : new ToxicSewers();
            CastleCommand.Go(player, player.Manager.AddWorld(sewers));
            return true;
        }
    }

    internal class ToxicSewersInfoCommand : Command
    {
        public ToxicSewersInfoCommand() : base("sewersinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var sewers = player.Owner as ToxicSewers;
            if (sewers == null || sewers.Layout == null)
            {
                player.SendError("Not in the Toxic Sewers.");
                return false;
            }
            var s = sewers.Layout;
            var b = new StringBuilder("SEWERS");
            b.AppendFormat(" seed={0} pieces={1} doorways={2} way={3} passages={4} spawn={5},{6} boss={7},{8} enemies={9}",
                sewers.Seed, s.Pieces, s.Doorways, s.RoutePieces, s.Passages, s.SpawnX, s.SpawnY, s.BossX, s.BossY, s.Objects.Count);
            b.AppendFormat(" treasure={0} goldenrat={1} gulpord={2}", s.HasTreasure ? s.TreasureX + "," + s.TreasureY : "none",
                s.HasGoldenRat ? (int)s.GoldenRatX + "," + (int)s.GoldenRatY : "none", sewers.GulpordDead ? "dead" : "alive");
            player.SendInfo(b.ToString());
            string a = (args ?? "").Trim();
            if (a == "rooms") player.SendInfo("ROOMS " + string.Join(" ", s.PieceSpots.Select(p => p[0] + "," + p[1])));
            if (a == "way") player.SendInfo("WAY " + string.Join(" ", s.RouteSpots.Select(p => p[0] + "," + p[1])));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
