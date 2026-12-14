using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class TheMachineCommand : Command
    {
        public TheMachineCommand() : base("machine", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = new TheMachine();
            foreach (var word in (args ?? "").Split(new[] { ' ', ',' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                if (word.StartsWith("quarter=")) w.ForcedQuarter = word.Substring(8).ToUpperInvariant();
                else w.ForcedGroups.Enqueue(word);
            }
            CastleCommand.Go(player, player.Manager.AddWorld(w));
            return true;
        }
    }

    internal class TheMachineInfoCommand : Command
    {
        public TheMachineInfoCommand() : base("machineinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner as TheMachine;
            if (w == null)
            {
                player.SendError("Not in The Machine.");
                return false;
            }
            var b = new StringBuilder("MACHINE");
            b.AppendFormat(" stage={0} group={1} quarter={2} {3}", w.Fight, w.Group == "" ? "-" : w.Group, w.Quarter == "" ? "-" : w.Quarter, w.FloorCounts());
            string name;
            var all = w.Enemies.Values.Concat<Entity>(w.StaticObjects.Values).ToList();
            System.Func<Entity, string> idOf = e => e.ObjectDesc != null ? e.ObjectDesc.ObjectId
                : player.Manager.GameData.ObjectTypeToId.TryGetValue(e.ObjectType, out name) ? name : "";
            foreach (var id in new[] { "Null" }.Concat(TheMachine.ServerSpots.Keys))
            {
                var one = all.FirstOrDefault(e => idOf(e) == id) as Enemy;
                if (one == null) continue;
                b.AppendFormat(" {0}=1@{1:0.0},{2:0.0}:{3}:{4}/{5}:{6}", id, one.X, one.Y, one.CurrentState == null ? "-" : one.CurrentState.Name,
                    one.HP, one.MaxHP, one.HasConditionEffect(ConditionEffects.Invincible) ? "invc" : one.HasConditionEffect(ConditionEffects.Invulnerable) ? "inv"
                    : one.HasConditionEffect(ConditionEffects.Armored) ? "arm" : "open");
            }
            foreach (var id in new[] { "Firewall", "Firewall North Spawner", "Firewall South Spawner", "Dimensional Rift", "Rift Spawn", "Disconnector",
                "Realm Portal", "TM InnerWorkings Access Point", "The Inner Workings Portal" })
            {
                var some = all.Where(e => idOf(e) == id).ToList();
                if (some.Count == 0) continue;
                b.AppendFormat(" {0}={1}", id.Replace(" ", ""), some.Count);
                if (id.StartsWith("Firewall ")) b.AppendFormat(":{0}", some[0].Size);
                if (id.EndsWith("Portal") || id.StartsWith("TM ")) b.AppendFormat("@{0:0.0},{1:0.0}", some[0].X, some[0].Y);
            }
            player.SendInfo(b.ToString());
            return true;
        }
    }
}
#endif
// Last modified by raymond at 1:10 AM EST December 14th, 2026
