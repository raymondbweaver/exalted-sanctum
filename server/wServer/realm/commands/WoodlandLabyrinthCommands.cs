using System.Collections.Generic;
using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class WoodlandCommand : Command
    {
        public WoodlandCommand() : base("woodland", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int seed;
            var maze = int.TryParse((args ?? "").Trim(), out seed) ? new WoodlandLabyrinth(seed) : new WoodlandLabyrinth();
            CastleCommand.Go(player, player.Manager.AddWorld(maze));
            return true;
        }
    }

    internal class WoodlandInfoCommand : Command
    {
        public WoodlandInfoCommand() : base("woodlandinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var maze = player.Owner as WoodlandLabyrinth;
            if (maze == null || maze.Layout == null)
            {
                player.SendError("Not in a Woodland Labyrinth.");
                return false;
            }
            var s = maze.Layout;
            var b = new StringBuilder("WOODLAND");
            b.AppendFormat(" seed={0} rooms={1} passages={2} pieces={3} way={4} spawn={5},{6} boss={7},{8} bossentry={9} treasure={10},{11} treasurefrom={12}",
                maze.Seed, s.Rooms, s.Passages, s.Pieces, s.Route, s.SpawnX, s.SpawnY, s.BossX, s.BossY, s.BossEntry, s.TreasureX, s.TreasureY, s.TreasureParent);
            var alive = new SortedDictionary<string, int>();
            foreach (var e in maze.Enemies.Values)
            {
                if (e.ObjectDesc == null) continue;
                int n;
                alive.TryGetValue(e.ObjectDesc.ObjectId, out n);
                alive[e.ObjectDesc.ObjectId] = n + 1;
            }
            b.AppendFormat(" alive={0} ({1})", alive.Values.Sum(), string.Join(", ", alive.Select(kv => kv.Value + " " + kv.Key)));
            player.SendInfo(b.ToString());
            if ((args ?? "").Trim() == "rooms")
                for (int i = 0; i < s.RoomNames.Count; i += 10)
                    player.SendInfo("ROOMS " + string.Join(" ", Enumerable.Range(i, System.Math.Min(10, s.RoomNames.Count - i))
                        .Select(k => s.RoomNames[k] + "@" + s.RoomSpots[k][0] + "," + s.RoomSpots[k][1])));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
