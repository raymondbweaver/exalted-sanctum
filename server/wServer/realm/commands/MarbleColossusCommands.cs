using System.Linq;
using System.Text;
using wServer.logic.behaviors;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class DefenderCommand : Command
    {
        public DefenderCommand() : base("defender", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            CastleCommand.Go(player, player.Manager.AddWorld(new MarbleColossusRoom(true)));
            return true;
        }
    }

    internal class ColossusCommand : Command
    {
        public ColossusCommand() : base("colossus", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            CastleCommand.Go(player, player.Manager.AddWorld(new MarbleColossusRoom(false)));
            return true;
        }
    }

    internal class ColossusInfoCommand : Command
    {
        public ColossusInfoCommand() : base("colossusinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var room = Marble.RoomOf(player.Owner);
            var w = player.Owner;
            var b = new StringBuilder("COLOSSUS");
            Enemy boss = room?.Boss as Enemy;
            b.AppendFormat(" phase={0} hp={1}/{2} at={3:0.00},{4:0.00} centre={5},{6} pillars={7} cores={8} rocks={9} coloured={10} dead={11} sealed={12}",
                room != null ? MarbleColossusFight.PhaseName(room.Phase) : "none", boss != null ? boss.HP : 0, boss != null ? boss.MaxHP : 0,
                boss != null ? boss.X : 0, boss != null ? boss.Y : 0, room != null ? room.Cx : 0, room != null ? room.Cy : 0,
                Count(w, id => id == Marble.Pillar), Count(w, id => id.StartsWith("LH Marble Core")),
                Count(w, id => id.StartsWith("LH Colossus Rock ") && int.Parse(id.Substring(17)) <= 9),
                Count(w, id => id.StartsWith("LH Colossus Rock ") && int.Parse(id.Substring(17)) >= 10), room != null && room.Dead, room != null ? room.Sealed : 0);
            player.SendInfo(b.ToString());
            return true;
        }

        private static int Count(World w, System.Func<string, bool> match)
        {
            return w.Enemies.Values.Count(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId != null && match(e.ObjectDesc.ObjectId));
        }
    }
}
#endif
// Last modified by raymond at 7:11 PM EST December 10th, 2026
