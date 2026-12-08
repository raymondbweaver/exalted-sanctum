using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class SecludedThicketCommand : Command
    {
        public SecludedThicketCommand() : base("thicket", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string at = (args ?? "").Trim().ToLowerInvariant();
            if (at != "" && at != "tez" && at != "dorado" && at != "xolotl")
            {
                player.SendError("Usage: /thicket [tez|dorado|xolotl]");
                return false;
            }
            CastleCommand.Go(player, player.Manager.AddWorld(new SecludedThicket(at)));
            return true;
        }
    }

    internal class XolotlArenaCommand : Command
    {
        public XolotlArenaCommand() : base("xolotlarena", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            CastleCommand.Go(player, player.Manager.AddWorld(new XolotlArena()));
            return true;
        }
    }

    internal class SecludedThicketInfoCommand : Command
    {
        public SecludedThicketInfoCommand() : base("thicketinfo", 7) { }

        private static readonly string[] Bosses = { "Tezcacoatl the Great Basilisk", "El Dorado", "Xolotl the Lightning God" };

        private static readonly string[] Cast =
        {
            "Adult Basilisk", "Adult Basilisk 2", "Adult Basilisk 3", "Adult Basilisk 4", "Adult Basilisk 5", "Adult Basilisk 6",
            "Bird Tribesman", "Insect Tribesman", "Demon Tribesman", "El Dorado Spirit", "Jungle Flame", "Bird Mask", "Insect Mask", "Demon Mask",
            "Lightning Totem", "Lightning Totem Rubble", "Lightning Strike", "Storm Generator", "Dialogue Controller"
        };

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner;
            var thicket = w as SecludedThicket;
            var arena = w as XolotlArena;
            if (thicket == null && arena == null)
            {
                player.SendError("Not in a Secluded Thicket or a Jungle Arena.");
                return false;
            }
            var b = new StringBuilder(thicket != null ? "THICKET" : "XARENA");
            foreach (var name in Bosses)
            {
                var boss = w.Enemies.Values.FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == name);
                if (boss == null) continue;
                b.AppendFormat(" {0}={1:0.0},{2:0.0}:{3}/{4}:{5}", name.Split(' ')[0].ToLowerInvariant(), boss.X, boss.Y, boss.HP, boss.MaxHP,
                    boss.CurrentState == null ? "-" : boss.CurrentState.Name);
            }
            if (thicket != null)
                b.AppendFormat(" dead={0}{1}{2} tezdoor={6} south={3} north={4} corridor={5}", thicket.TezDead ? "T" : "-", thicket.DoradoDead ? "D" : "-",
                    thicket.XolotlDead ? "X" : "-", thicket.SouthDoorShut ? "shut" : "open", thicket.NorthDoorOpen ? "open" : "shut",
                    thicket.CorridorShut ? "shut" : "open", thicket.TezDoorOpen ? "open" : "shut");
            else
                b.AppendFormat(" dead={0}", arena.XolotlDead ? "X" : "-");
            var room = (IXolotlRoom)w;
            b.AppendFormat(" water={0}", XolotlWater(w, room.XolotlCentre));
            int targets = w.Enemies.Values.Count(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith("Lightning Target"));
            if (targets > 0) b.AppendFormat(" targets={0}", targets);
            foreach (var name in Cast)
            {
                var all = w.Enemies.Values.Cast<Entity>().Concat(w.StaticObjects.Values.Cast<Entity>()).Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == name).ToList();
                if (all.Count == 0) continue;
                b.AppendFormat(" {0}={1}", name.Replace(" ", ""), all.Count);
                if (all.Count == 1)
                    b.AppendFormat("@{0:0.0},{1:0.0}:{2}", all[0].X, all[0].Y, all[0].CurrentState == null ? "-" : all[0].CurrentState.Name);
            }
            var portal = w.StaticObjects.Values.Concat<Entity>(w.Enemies.Values).FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == "Realm Portal");
            if (portal != null) b.AppendFormat(" portal={0:0.0},{1:0.0}", portal.X, portal.Y);
            player.SendInfo(b.ToString());
            return true;
        }

        private static int XolotlWater(World w, Position centre)
        {
            ushort water;
            if (!w.Manager.GameData.IdToTileType.TryGetValue("ST Evil Water", out water)) return -1;
            int n = 0, cx = (int)centre.X, cy = (int)centre.Y;
            for (int x = cx - 20; x <= cx + 20; x++)
                for (int y = cy - 20; y <= cy + 20; y++)
                    if (x >= 0 && y >= 0 && x < w.Map.Width && y < w.Map.Height && w.Map[x, y].TileId == water) n++;
            return n;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
