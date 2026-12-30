using System.Globalization;
using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class FungalCommand : Command
    {
        public FungalCommand() : base("fungal", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int seed;
            var cavern = int.TryParse((args ?? "").Trim(), out seed) ? new FungalCavern(seed) : new FungalCavern();
            CastleCommand.Go(player, player.Manager.AddWorld(cavern));
            return true;
        }
    }

    internal class FungalInfoCommand : Command
    {
        public FungalInfoCommand() : base("fungalinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var cavern = player.Owner as FungalCavern;
            if (cavern == null || cavern.Layout == null)
            {
                player.SendError("Not in a Fungal Cavern.");
                return false;
            }
            var s = cavern.Layout;
            string[] arg = (args ?? "").Trim().Split(' ');
            int n;
            if (arg[0] == "charge" && arg.Length > 1 && int.TryParse(arg[1], out n)) cavern.AddCharge(n);
            if (arg[0] == "drill") cavern.StartDrill();
            var boss = cavern.Enemies.Values.FirstOrDefault(e => e.ObjectDesc?.ObjectId == FungalCavernMapGenerator.Boss);
            if (arg[0] == "kill" && arg.Length > 1 && int.TryParse(arg[1], out n) && boss != null)
                player.SendInfo("FUNGALKILL " + wServer.logic.behaviors.MotherFight.Strike(boss, player, time, n));
            var c = CultureInfo.InvariantCulture;
            var b = new StringBuilder("FUNGAL");
            b.AppendFormat(c, " rooms={0} halls={1} way={2} wayout={3} branches={4}", s.Rooms, s.Halls, s.WayRooms, s.WayOut, string.Join("/", s.BranchDepths));
            b.AppendFormat(c, " spawn={0},{1} dwarf={2},{3} boss={4},{5} bossbox={6} drillbox={7}", (int)s.SpawnX, (int)s.SpawnY, s.DwarfX, s.DwarfY,
                s.BossX, s.BossY, s.BossBox == null ? "none" : string.Join(",", s.BossBox), s.DrillBox == null ? "none" : string.Join(",", s.DrillBox));
            b.AppendFormat(c, " crystals={0} broken={1} charge={2} drillwalls={3} wallsleft={4} plug={5}", s.Crystals, cavern.Broken, cavern.Charge,
                s.DrillWalls.Count, cavern.WallsLeft, s.DrillWalls.Count == 0 ? "none" :
                s.DrillWalls.Min(w => w[0]) + "," + s.DrillWalls.Max(w => w[0]) + "," + (s.DrillWalls.Min(w => w[1]) + s.DrillWalls.Max(w => w[1])) / 2);
            b.AppendFormat(c, " drill={0} drillx={1:0.00} ambush={2}", cavern.DrillDone ? "done" : cavern.DrillStarted ? "on" : "off", cavern.DrillX, cavern.AmbushGroups);
            b.AppendFormat(c, " drilldir={0},{1} drillpiece={2} deadends={3}", s.DrillDX, s.DrillDY, s.DrillPiece, s.DeadEnds);
            var crystal = cavern.FirstCrystal();
            b.AppendFormat(c, " crystal={0} centre={1:0.0},{2:0.0} sealx={3} sealed={4} goop={5} cavernportal={6}", crystal == null ? "none" : (int)crystal.X + "," + (int)crystal.Y,
                cavern.BossCentreX, cavern.BossCentreY, cavern.SealX, cavern.BossSealed ? 1 : 0, cavern.GoopTiles, cavern.CavernPortal ? 1 : 0);
            var mother = boss;
            b.AppendFormat(c, " mother={0}", mother == null ? "none" : wServer.logic.behaviors.FungalDrill.PhaseOf(mother) + "," +
                (mother.MaxHP > 0 ? (100.0 * mother.HP / mother.MaxHP).ToString("0.0", c) : "?") + "," +
                (mother.HasConditionEffect(ConditionEffects.Invulnerable) ? 1 : 0) + "," + wServer.logic.behaviors.MotherFight.Living(mother));
            b.AppendFormat(c, " weak={0}", mother == null ? 0 : wServer.logic.behaviors.MotherFight.Weakpoints(mother));
            var alive = cavern.Alive();
            b.AppendFormat(c, " alive={0} ({1})", alive.Values.Sum(), string.Join(", ", alive.Select(kv => kv.Value + " " + kv.Key)));
            player.SendInfo(b.ToString());
            if (arg[0] == "rooms")
                for (int i = 0; i < s.RoomNames.Count; i += 10)
                    player.SendInfo("ROOMS " + string.Join(" ", Enumerable.Range(i, System.Math.Min(10, s.RoomNames.Count - i))
                        .Select(k => s.RoomNames[k] + "@" + s.RoomSpots[k][0] + "," + s.RoomSpots[k][1])));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 3:22 AM EST December 30th, 2026
