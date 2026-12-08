using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class TheTavernCommand : Command
    {
        public TheTavernCommand() : base("tavern", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var words = (args ?? "").Split(new[] { ' ', ',' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 1 && words[0] == "skip")
            {
                var here = player.Owner as TheTavern;
                if (here == null)
                {
                    player.SendError("Not in a Tavern.");
                    return false;
                }
                here.SkipBrawls();
                player.SendInfo("The brawls are over.");
                return true;
            }
            var bad = words.FirstOrDefault(w => TheTavern.BrawlNamed(w) == null);
            if (bad != null)
            {
                player.SendError("No brawl called " + bad + ": snake, pirate, skeleton, demon, sprite, robot.");
                return false;
            }
            CastleCommand.Go(player, player.Manager.AddWorld(new TheTavern(words)));
            return true;
        }
    }

    internal class TheTavernInfoCommand : Command
    {
        public TheTavernInfoCommand() : base("taverninfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var tavern = player.Owner as TheTavern;
            if (tavern == null)
            {
                player.SendError("Not in a Tavern.");
                return false;
            }
            var b = new StringBuilder("TAVERN");
            b.AppendFormat(" stage={0} order={1} brawl={2}", tavern.Stage, string.Join(",", tavern.Order.Select(o => o.Name)), tavern.BrawlIndex + 1);
            var boss = tavern.Enemies.Values.FirstOrDefault(e => e.ObjectDesc.ObjectId == "Tavern Barkeep Boss");
            if (boss != null)
                b.AppendFormat(" boss={0}/{1}@{2:0.0},{3:0.0}:{4}", boss.HP, boss.MaxHP, boss.X, boss.Y, boss.CurrentState == null ? "-" : boss.CurrentState.Name);
            b.AppendFormat(" door={0}", tavern.StaticObjects.Values.Count(s => s.ObjectDesc != null && s.ObjectDesc.ObjectId.StartsWith("Tavern Door Wall")));
            var portal = tavern.StaticObjects.Values.Concat<Entity>(tavern.Enemies.Values).FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == "Realm Portal");
            if (portal != null) b.AppendFormat(" portal={0:0.0},{1:0.0}", portal.X, portal.Y);
            foreach (var g in tavern.Enemies.Values.Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith("Tavern") && !e.ObjectDesc.ObjectId.EndsWith("Idle")
                && e.ObjectDesc.ObjectId != "Tavern Barkeep Boss" && e.ObjectDesc.ObjectId != "Tavern Controller").GroupBy(e => e.ObjectDesc.ObjectId).OrderBy(g => g.Key))
            {
                b.AppendFormat(" {0}={1}", g.Key.Substring("Tavern ".Length).Replace(" ", ""), g.Count());
                if (g.Count() == 1)
                {
                    var e = g.First();
                    b.AppendFormat("@{0:0.0},{1:0.0}:{2}", e.X, e.Y, e.CurrentState == null ? "-" : e.CurrentState.Name);
                }
            }
            b.AppendFormat(" idle={0}", tavern.Enemies.Values.Count(e => e.ObjectDesc.ObjectId.EndsWith("Idle")));
            b.AppendFormat(" me={0:0.0},{1:0.0} clock={2}", player.X, player.Y, tavern.Clock);
            player.SendInfo(b.ToString());
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
