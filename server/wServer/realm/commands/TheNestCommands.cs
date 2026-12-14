using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class NestCommand : Command
    {
        public NestCommand() : base("nest", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int seed;
            var nest = int.TryParse((args ?? "").Trim(), out seed) ? new TheNest(seed) : new TheNest();
            CastleCommand.Go(player, player.Manager.AddWorld(nest));
            return true;
        }
    }

    internal class NestInfoCommand : Command
    {
        public NestInfoCommand() : base("nestinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var nest = player.Owner as TheNest;
            if (nest == null || nest.Layout == null)
            {
                player.SendError("Not in The Nest.");
                return false;
            }
            var s = nest.Layout;
            string arg = (args ?? "").Trim();
            if (arg == "lab") nest.OpenLab();
            if (arg == "seal") nest.BreakSeal(0);
            var b = new StringBuilder("NEST");
            b.AppendFormat(" rooms={0} halls={1} way={2} wayout={3} branches={4}", s.Rooms, s.Halls, s.WayRooms, s.WayOut, string.Join("/", s.BranchDepths));
            b.AppendFormat(" spawn={0},{1} boss={2},{3} bossbox={4} bridge={5}", s.SpawnX, s.SpawnY, s.BossX, s.BossY,
                s.BossBox == null ? "none" : string.Join(",", s.BossBox), s.Bridge.Count == 0 ? "none" : s.Bridge[s.Bridge.Count - 1][0] + "," + s.BridgeLane);
            b.AppendFormat(" keeper={0},{1} mouth={2} labseals={3} labopen={4} seals={5} flooded={6}", s.KeeperX, s.KeeperY,
                string.Join(";", s.LabMouth.Select(p => p[0] + "," + p[1])), s.LabSeals.Count, nest.LabOpen ? 1 : 0,
                string.Join(";", s.SealRows.Select(r => r[0][0] + "," + r[0][1])), nest.Flooded ? 1 : 0);
            b.AppendFormat(" hives={0} venom={1}", string.Join(";", s.Hives.Select(p => p[0] + "," + p[1])), nest.HurtingHoney());
            var kb = wServer.logic.behaviors.KingBeeFight.FindKing(nest) as Enemy;
            var fight = kb == null ? null : wServer.logic.behaviors.KingBeeFight.Of(kb);
            b.AppendFormat(" king={0}", kb == null ? "none" : (fight == null ? "?" : fight.Phase.ToString()) + "," +
                (kb.MaxHP > 0 ? (100.0 * kb.HP / kb.MaxHP).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : "?") + "," +
                (kb.HasConditionEffect(ConditionEffects.Invulnerable) ? 1 : 0) + "," + kb.Size);
            var alive = nest.Alive();
            b.AppendFormat(" alive={0} ({1})", alive.Values.Sum(), string.Join(", ", alive.Select(kv => kv.Value + " " + kv.Key)));
            player.SendInfo(b.ToString());
            if (arg == "rooms")
                for (int i = 0; i < s.RoomNames.Count; i += 10)
                    player.SendInfo("ROOMS " + string.Join(" ", Enumerable.Range(i, System.Math.Min(10, s.RoomNames.Count - i))
                        .Select(k => s.RoomNames[k] + "@" + s.RoomSpots[k][0] + "," + s.RoomSpots[k][1])));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 1:10 AM EST December 14th, 2026
