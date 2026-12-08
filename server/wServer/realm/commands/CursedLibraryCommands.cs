using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class CursedLibraryCommand : Command
    {
        public CursedLibraryCommand() : base("library", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int seed;
            var library = int.TryParse((args ?? "").Trim(), out seed) ? new CursedLibrary(seed) : new CursedLibrary();
            CastleCommand.Go(player, player.Manager.AddWorld(library));
            return true;
        }
    }

    internal class CursedLibraryInfoCommand : Command
    {
        public CursedLibraryInfoCommand() : base("libraryinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var library = player.Owner as CursedLibrary;
            if (library == null || library.Layout == null)
            {
                player.SendError("Not in a Cursed Library.");
                return false;
            }
            var s = library.Layout;
            var b = new StringBuilder("LIBRARY");
            b.AppendFormat(" rooms={0} hallways={1} spawn={2},{3} boss={4},{5} bossdist={6} mazedist={7} deadends={8} switchdeadends={9}",
                s.Rooms, s.Hallways, s.SpawnX, s.SpawnY, s.BossX, s.BossY, s.BossDistance, s.MazeDistance, s.DeadEnds, s.SwitchDeadEnds);
            b.AppendFormat(" secret={0},{1} eye={2},{3} switches={4}", s.SecretX, s.SecretY, s.EyeX, s.EyeY,
                string.Join(";", s.SwitchSpots.Select(p => p[0] + "," + p[1])));
            b.AppendFormat(" pressed={0}/{1} avalon={2} opened={3} shut={4} revealers={5} phantom={6} talk={7}",
                library.Pressed, library.Plates, library.AvalonDead ? "dead" : "alive", library.Opened, library.SecretShut, library.Revealers,
                library.PhantomDead ? "dead" : "alive", library.EyeState);
            player.SendInfo(b.ToString());
            if ((args ?? "").Trim() == "rooms")
                foreach (var r in s.RoomList)
                    player.SendInfo(string.Format("ROOM {0} {1} at {2},{3} {4}x{5} distance {6} degree {7} middle {8},{9}",
                        r.Kind, r.Prefab, r.X, r.Y, r.W, r.H, r.Distance, r.Degree, r.CentreX, r.CentreY));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
