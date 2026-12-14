using System.Globalization;
using System.Linq;
using System.Text;
using wServer.logic.behaviors;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class InfernalCommand : Command
    {
        public InfernalCommand() : base("infernal", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int seed;
            var abyss = int.TryParse((args ?? "").Trim(), out seed) ? new InfernalAbyss(seed) : new InfernalAbyss();
            CastleCommand.Go(player, player.Manager.AddWorld(abyss));
            return true;
        }
    }

    internal class InfernalInfoCommand : Command
    {
        public InfernalInfoCommand() : base("infernalinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var abyss = player.Owner as InfernalAbyss;
            if (abyss == null || abyss.Layout == null)
            {
                player.SendError("Not in the Infernal Abyss of Demons.");
                return false;
            }
            var s = abyss.Layout;
            var b = new StringBuilder("INFERNAL");
            b.AppendFormat(" rooms={0} corridors={1} way={2} forts={3} crowds={4}", s.Rooms, s.Corridors, s.WayRooms, s.Forts, string.Join("/", s.BranchDepths));
            b.AppendFormat(" spawn={0},{1} boss={2},{3} bossbox={4} hardened={5}", s.SpawnX, s.SpawnY, s.BossX, s.BossY,
                s.BossBox == null ? "none" : string.Join(",", s.BossBox), abyss.Hardened ? 1 : 0);
            var m = abyss.Enemies.Values.FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == MalphasFight.Name);
            var f = m == null ? null : MalphasFight.Of(m);
            string arg = (args ?? "").Trim();
            if (f != null && (arg == "A" || arg == "B" || arg == "AB")) f.Forced = arg == "AB" ? (char)0 : arg[0];
            b.AppendFormat(" malphas={0}", m == null ? "none" : (f == null ? "?" : f.Phase + (f.Phase == MalphasFight.Phase.Two ||
                f.Phase == MalphasFight.Phase.Three ? f.Variant.ToString() : "")) + "," +
                (m.MaxHP > 0 ? (100.0 * m.HP / m.MaxHP).ToString("0.0", CultureInfo.InvariantCulture) : "?") + "," +
                (m.HasConditionEffect(ConditionEffects.Invulnerable) ? 1 : 0) + "," + (m.HasConditionEffect(ConditionEffects.Armored) ? 1 : 0) +
                "," + m.Size + "," + m.X.ToString("0.0", CultureInfo.InvariantCulture) + "," + m.Y.ToString("0.0", CultureInfo.InvariantCulture));
            if (s.BossX > 0) b.AppendFormat(" ground={0}", abyss.Ground(s.BossX + 12, s.BossY) ?? "?");
            foreach (var kind in new[] { "Infernal Malphas Protector", "Infernal Far Malphas Protector" })
                b.AppendFormat(" {0}={1}", kind.StartsWith("Infernal Far") ? "far" : "near", string.Join("/", abyss.Enemies.Values
                    .Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == kind)
                    .Select(e => System.Math.Sqrt((e.X - s.BossX - 0.5) * (e.X - s.BossX - 0.5) + (e.Y - s.BossY - 0.5) * (e.Y - s.BossY - 0.5)).ToString("0.0", CultureInfo.InvariantCulture))));
            var alive = abyss.Alive();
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
