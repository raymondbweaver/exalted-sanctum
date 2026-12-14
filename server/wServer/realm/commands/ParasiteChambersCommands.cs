using System.Collections.Generic;
using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class ParasiteCommand : Command
    {
        public ParasiteCommand() : base("parasite", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var words = (args ?? "").Trim().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            int seed = 0;
            bool seeded = words.Length > 0 && int.TryParse(words[0], out seed);
            bool? treasure = null;
            foreach (var w in words)
                if (w == "treasure") treasure = true;
                else if (w == "none") treasure = false;
            var world = new ParasiteChambers(seeded ? seed : System.Guid.NewGuid().GetHashCode(), treasure);
            CastleCommand.Go(player, player.Manager.AddWorld(world));
            return true;
        }
    }

    internal class ParasiteInfoCommand : Command
    {
        public ParasiteInfoCommand() : base("parasiteinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var world = player.Owner as ParasiteChambers;
            if (world == null || world.Layout == null)
            {
                player.SendError("Not in the Parasite Chambers.");
                return false;
            }
            var s = world.Layout;
            var b = new StringBuilder("PARASITE");
            b.AppendFormat(" seed={0} rooms={1} halls={2} way={3} spawn={4},{5} boss={6},{7} bossentry={8} ends={9} from={10} treasures={11} treasure={12} chest={13},{14} barrels={15} blockades={16} barrel={17}",
                world.Seed, s.Rooms, s.Halls, string.Join("-", s.Way), s.SpawnX, s.SpawnY, s.BossX, s.BossY, s.BossEntry,
                string.Join("-", s.DeadEnds), string.Join("-", s.ChainFrom), s.Treasures,
                s.TreasureSpots.Count > 0 ? s.TreasureSpots[0][0] + "," + s.TreasureSpots[0][1] : "none", s.ChestX, s.ChestY, s.Barrels, s.Blockades,
                s.BarrelSpots.Count > 0 ? s.BarrelSpots[0][0] + "," + s.BarrelSpots[0][1] : "none");
            var alive = new SortedDictionary<string, int>();
            foreach (var e in world.Enemies.Values)
            {
                if (e.ObjectDesc == null || e.ObjectDesc.ObjectId == ParasiteChambersMapGenerator.Blockade) continue;
                int n;
                alive.TryGetValue(e.ObjectDesc.ObjectId, out n);
                alive[e.ObjectDesc.ObjectId] = n + 1;
            }
            var boss = world.Enemies.Values.FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == ParasiteChambersMapGenerator.Boss);
            var fight = boss == null ? null : logic.behaviors.NightmareColonyFight.Of(boss);
            b.AppendFormat(" colony={0}", boss == null ? "dead" : (fight == null ? "none" : fight.Phase.ToString()) + "," +
                (boss.MaxHP > 0 ? (100.0 * boss.HP / boss.MaxHP).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : "0") + "," +
                (boss.HasConditionEffect(ConditionEffects.Invulnerable) ? 1 : 0) + "," + (fight != null && fight.Support != null && fight.Support.Owner == world ? 1 : 0));
            var data = world.Manager.GameData;
            ushort maw, lit;
            int maws = 0, lights = 0;
            data.IdToObjectType.TryGetValue(logic.behaviors.Chambers.MawOpen, out maw);
            data.IdToTileType.TryGetValue(logic.behaviors.Chambers.LightTop, out lit);
            for (int y = 0; y < world.Map.Height; y++)
                for (int x = 0; x < world.Map.Width; x++)
                {
                    if (maw != 0 && world.Map[x, y].ObjType == maw) maws++;
                    if (lit != 0 && world.Map[x, y].TileId == lit) lights++;
                }
            b.AppendFormat(" maws={0} lit={1} colonies={2}", maws, lights, logic.behaviors.Chambers.ColoniesAlive(world));
            b.AppendFormat(" alive={0} ({1})", alive.Values.Sum(), string.Join(", ", alive.Select(kv => kv.Value + " " + kv.Key)));
            player.SendInfo(b.ToString());
            if ((args ?? "").Trim() == "rooms")
                for (int i = 0; i < s.RoomNames.Count; i += 8)
                    player.SendInfo("ROOMS " + string.Join(" ", Enumerable.Range(i, System.Math.Min(8, s.RoomNames.Count - i))
                        .Select(k => k + ":" + s.RoomNames[k] + ":" + s.RoomKinds[k] + "@" + s.RoomSpots[k][0] + "," + s.RoomSpots[k][1])));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 1:10 AM EST December 14th, 2026
