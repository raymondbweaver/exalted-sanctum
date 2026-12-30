using System.Globalization;
using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class MountainTempleCommand : Command
    {
        public MountainTempleCommand() : base("mountaintemple", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string a = (args ?? "").Trim();
            int seed;
            var world = a == "capture" ? new MountainTemple(MountainTemplePrefabs.CaptureSeed)
                : int.TryParse(a, out seed) ? new MountainTemple(seed) : new MountainTemple();
            CastleCommand.Go(player, player.Manager.AddWorld(world));
            return true;
        }
    }

    internal class MountainTempleInfoCommand : Command
    {
        public MountainTempleInfoCommand() : base("mountaintempleinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner as MountainTemple;
            if (w == null || w.Layout == null)
            {
                player.SendError("Not in a Mountain Temple.");
                return false;
            }
            var s = w.Layout;
            string arg = (args ?? "").Trim();
            if (arg == "seal") w.Seal();
            var c = CultureInfo.InvariantCulture;
            var b = new StringBuilder("TEMPLE");
            b.AppendFormat(c, " seed={0} capture={1} rooms={2} links={3} way={4} crew={5}", w.Seed, s.Capture ? 1 : 0, s.Rooms, s.Links, s.WayRooms, s.Enemies);
            b.AppendFormat(c, " spawn={0:0.00},{1:0.00} boss={2:0.0},{3:0.0} chest={4:0.0},{5:0.0} finish={6},{7}", s.SpawnX, s.SpawnY, s.BossX, s.BossY,
                s.ChestX, s.ChestY, s.FinishX, s.FinishY);
            b.AppendFormat(c, " sealed={0} dead={1} treasure={2} study={3} lit={4}/{5} revealers={6}", w.Sealed ? 1 : 0, w.DaichiDead ? 1 : 0, w.TreasureOpen ? 1 : 0,
                w.StudyOpen ? 1 : 0, w.Lit, w.Lanterns, w.Revealers);
            b.AppendFormat(c, " chestinvincible={0}", w.Chest != null && w.Chest.Owner == w && w.Chest.HasConditionEffect(ConditionEffects.Invincible) ? 1 : 0);
            object phase;
            b.AppendFormat(c, " phase={0} daichihp={1}", w.Daichi != null && w.Daichi.StateStorage.TryGetValue(wServer.logic.behaviors.DaichiFight.PhaseKey, out phase) ? phase.ToString().Replace(' ', '_') : "none",
                w.Daichi is Enemy d ? d.HP + "/" + d.MaxHP : "");
            b.AppendFormat(c, " lanterns={0}", string.Join(";", s.Lanterns.Select(l => string.Format(c, "{0:0.0},{1:0.0}", l[0], l[1]))));
            b.AppendFormat(c, " waymid={0};{1},{2};{1},{3};{1},{4}", string.Join(";", s.Way.Take(s.Way.Count - 1).Select(i => (s.RoomBoxes[i][0] + s.RoomBoxes[i][2]) / 2 + "," + (s.RoomBoxes[i][1] + s.RoomBoxes[i][3]) / 2)),
                s.FinishX + 13, s.FinishY + 46, s.FinishY + 29, s.FinishY + 12);
            var alive = w.Alive();
            b.AppendFormat(c, " alive={0} ({1})", alive.Values.Sum(), string.Join(", ", alive.Select(kv => kv.Value + " " + kv.Key)));
            player.SendInfo(b.ToString());
            if (arg == "rooms")
                for (int i = 0; i < s.RoomNames.Count; i += 5)
                    player.SendInfo("ROOMS " + string.Join(" | ", Enumerable.Range(i, System.Math.Min(5, s.RoomNames.Count - i))
                        .Select(k => s.RoomNames[k] + "@" + string.Join(",", s.RoomBoxes[k]))));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 3:22 AM EST December 30th, 2026
