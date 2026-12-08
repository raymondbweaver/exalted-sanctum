using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class MadLabCommand : Command
    {
        public MadLabCommand() : base("madlab", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int seed;
            var lab = int.TryParse((args ?? "").Trim(), out seed) ? new MadLab(seed) : new MadLab();
            CastleCommand.Go(player, player.Manager.AddWorld(lab));
            return true;
        }
    }

    internal class MadLabInfoCommand : Command
    {
        public MadLabInfoCommand() : base("madlabinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var lab = player.Owner as MadLab;
            if (lab == null || lab.Layout == null)
            {
                player.SendError("Not in a Mad Lab.");
                return false;
            }
            var s = lab.Layout;
            var b = new StringBuilder("MADLAB");
            b.AppendFormat(" rooms={0} hallways={1} spawn={2},{3} boss={4},{5} creation={6},{7} shutrooms={8}",
                s.Rooms, s.Hallways, s.SpawnX, s.SpawnY, s.BossX, s.BossY, s.CreationX, s.CreationY, s.ClosedRooms);
            b.AppendFormat(" secret={0} breakables={1}", string.Join(";", s.SecretWalls.Select(p => p[0] + "," + p[1])),
                string.Join(";", s.BreakableSpots.Select(p => p[0] + "," + p[1])));
            b.AppendFormat(" coils={0}/{1} terrible={2} revealers={3} door={4} shut={5} hc={6}", lab.CoilsLeft, s.Coils,
                lab.DrTerribleDead ? "dead" : "alive", lab.Revealers, lab.DoorOpen ? "open" : "closed", lab.SecretShut,
                lab.CreationDead ? "dead" : "alive");
            player.SendInfo(b.ToString());
            if ((args ?? "").Trim() == "coils")
            {
                var coils = lab.Coils().Select(c => (int) c.X + "," + (int) c.Y).ToList();
                for (int i = 0; i < coils.Count; i += 20)
                    player.SendInfo("COILS " + string.Join(";", coils.Skip(i).Take(20)));
            }
            return true;
        }
    }

}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
