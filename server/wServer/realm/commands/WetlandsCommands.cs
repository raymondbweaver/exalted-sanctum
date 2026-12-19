using System.Globalization;
using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class WetlandsCommand : Command
    {
        public WetlandsCommand() : base("wetlands", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string a = (args ?? "").Trim();
            int seed;
            var world = a == "capture" ? new SulfurousWetlands(SulfurousWetlandsPrefabs.CaptureSeed)
                : int.TryParse(a, out seed) ? new SulfurousWetlands(seed) : new SulfurousWetlands();
            CastleCommand.Go(player, player.Manager.AddWorld(world));
            return true;
        }
    }

    internal class WetlandsInfoCommand : Command
    {
        public WetlandsInfoCommand() : base("wetlandsinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner as SulfurousWetlands;
            if (w == null || w.Layout == null)
            {
                player.SendError("Not in a Sulfurous Wetlands.");
                return false;
            }
            var s = w.Layout;
            string arg = (args ?? "").Trim();
            if (arg == "wake") w.Wake();
            var c = CultureInfo.InvariantCulture;
            var b = new StringBuilder("WETLANDS");
            b.AppendFormat(c, " seed={0} capture={1} rooms={2} bridges={3} way={4} enemies={5}", w.Seed, s.Capture ? 1 : 0, s.Rooms, s.Bridges, s.WayRooms, s.Enemies);
            b.AppendFormat(c, " spawn={0:0.00},{1:0.00} boss={2:0.0},{3:0.0} ent={4:0.0},{5:0.0} fruit={6:0.0},{7:0.0} bossbox={8}", s.SpawnX, s.SpawnY,
                s.BossX, s.BossY, s.TreasureX, s.TreasureY, s.FruitX, s.FruitY, string.Join(",", s.BossBox));
            var acid = w.AcidNearSpawn();
            b.AppendFormat(c, " acid={0}", acid == null ? "none" : acid[0] + "," + acid[1]);
            b.AppendFormat(c, " bossdead={0} fruitdead={1} pointer={2} entawake={3} entdead={4} portals={5}", w.BossDead ? 1 : 0, w.FruitDead ? 1 : 0,
                w.PointerUp ? 1 : 0, w.EntAwake ? 1 : 0, w.EntDead ? 1 : 0, w.Portals);
            b.AppendFormat(c, " deadfruit={0}", w.DeadFruit == null ? "none" : w.DeadFruit.X.ToString("0.0", c) + "," + w.DeadFruit.Y.ToString("0.0", c));
            b.AppendFormat(c, " entinvincible={0}", w.Ent != null && w.Ent.Owner == w && w.Ent.HasConditionEffect(ConditionEffects.Invincible) ? 1 : 0);
            b.AppendFormat(c, " waymid={0}", string.Join(";", s.Way.Select(i => (s.RoomBoxes[i][0] + s.RoomBoxes[i][2]) / 2 + "," + (s.RoomBoxes[i][1] + s.RoomBoxes[i][3]) / 2)));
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
// Last modified by raymond at 3:31 PM EST December 19th, 2026
