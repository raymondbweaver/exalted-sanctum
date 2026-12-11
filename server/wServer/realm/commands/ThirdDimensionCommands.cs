using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class ThirdDimCommand : Command
    {
        public ThirdDimCommand() : base("thirddim", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int seed;
            var world = int.TryParse((args ?? "").Trim(), out seed) ? new ThirdDimension(seed) : new ThirdDimension();
            CastleCommand.Go(player, player.Manager.AddWorld(world));
            return true;
        }
    }

    internal class ThirdDimInfoCommand : Command
    {
        public ThirdDimInfoCommand() : base("thirddiminfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var world = player.Owner as ThirdDimension;
            if (world == null || world.Layout == null)
            {
                player.SendError("Not in a Third Dimension.");
                return false;
            }
            var s = world.Layout;
            string a = (args ?? "").Trim();
            if (a == "close 1" || a == "close 2") world.CloseHall(a[6] - '0', time);
            else if (a == "open 1" || a == "open 2") world.OpenHall(a[5] - '0', time);
            else if (a == "warn 1" || a == "warn 2") world.WarnHall(a[5] - '0', time);
            else if (a.StartsWith("next ") && a.Length == 6 && a[5] >= '0' && a[5] <= '3') world.NextHeadAttack = a[5] - '0';
            else if (a == "diag") wServer.logic.behaviors.TdShadowHead.ForceDiagonal(world);
            else if (a.StartsWith("first ") && a.Substring(6).Split(' ').All(k => k == "decoy" || k == "cubytes" || k == "laser"))
                world.GoddessFirst = a.Substring(6);
            else if (a.StartsWith("slots ") && a.Substring(6).Split(',').All(k => k == "5" || k == "10" || k == "4"))
                world.DefenderSlots = a.Substring(6).Split(',').Select(int.Parse).ToArray();
            else if (a.StartsWith("lasers ") && a.Substring(7).Split(',').All(k => k == "0" || k == "1" || k == "2"))
                world.GoddessLasers = a.Substring(7).Split(',').Select(int.Parse).ToArray();
            else if (a.StartsWith("mimic ")) world.MimicForms = a.Substring(6).Split(',');
            else if (a == "ether") world.Ether((x, y) => true);
            else if (a == "ether off") world.EtherOff();
            var b = new StringBuilder("THIRDDIM");
            b.AppendFormat(" seed={0} blue={1} red={2} halls={3} spawn={4},{5} cronus={6},{7} boss1={8},{9} boss2={10},{11} mouth1={12},{13} mouth2={14},{15} gate1={16} gate2={17} closed={18}{19} down={20}{21} wayblue={22} wayred={23} warned={24}{25} gates={26}/{27}",
                world.Seed, s.BlueRooms, s.RedRooms, s.Halls, s.SpawnX, s.SpawnY, s.CronusX, s.CronusY, s.Boss1X, s.Boss1Y, s.Boss2X, s.Boss2Y,
                s.Mouth1X, s.Mouth1Y, s.Mouth2X, s.Mouth2Y, s.Gate1Y, s.Gate2Y, world.Hall1Closed ? 1 : 0, world.Hall2Closed ? 1 : 0,
                world.Boss1Down ? 1 : 0, world.Boss2Down ? 1 : 0, string.Join(">", s.WayBlue), string.Join(">", s.WayRed),
                world.Hall1Warned ? 1 : 0, world.Hall2Warned ? 1 : 0, world.GateStyle(1), world.GateStyle(2));
            var alive = world.Alive();
            string fights = wServer.logic.behaviors.TdStatus.Of(world);
            if (fights.Length > 0) b.Append(' ').Append(fights);
            b.AppendFormat(" alive={0} ({1})", alive.Values.Sum(), string.Join(", ", alive.Select(kv => kv.Value + " " + kv.Key)));
            player.SendInfo(b.ToString());
            if (a == "rooms")
                for (int i = 0; i < s.RoomNames.Count; i += 10)
                    player.SendInfo("ROOMS " + string.Join(" ", Enumerable.Range(i, System.Math.Min(10, s.RoomNames.Count - i))
                        .Select(k => s.RoomNames[k] + "@" + s.RoomSpots[k][0] + "," + s.RoomSpots[k][1])));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 7:11 PM EST December 10th, 2026
