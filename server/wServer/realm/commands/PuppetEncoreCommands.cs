using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class PuppetEncoreCommand : Command
    {
        public PuppetEncoreCommand() : base("encore", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            CastleCommand.Go(player, player.Manager.AddWorld(new PuppetEncore()));
            return true;
        }
    }

    internal class PuppetEncoreInfoCommand : Command
    {
        public PuppetEncoreInfoCommand() : base("encoreinfo", 7) { }

        private static readonly string[] Cast =
        {
            "Encore Huntress Statue", "Encore Trickster Statue", "Confuse Puppet Statue", "Bleed Puppet Statue", "Encore Huntress",
            "Encore Trickster", "Confuse Puppet", "Bleed Puppet", "Puppet Clone", "Huntress Trap", "HomingFire"
        };

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var encore = player.Owner as PuppetEncore;
            if (encore == null)
            {
                player.SendError("Not in a Puppet Master's Encore.");
                return false;
            }
            var b = new StringBuilder("ENCORE");
            var boss = encore.Enemies.Values.FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == "Puppet Master v2");
            b.AppendFormat(" boss={0},{1} master={2}", PuppetEncore.BossX, PuppetEncore.BossY, encore.PuppetMasterDead ? "dead" : boss == null ? "none" : "alive");
            if (boss != null)
                b.AppendFormat(" hp={0}/{1} state={2}", boss.HP, boss.MaxHP, boss.CurrentState == null ? "-" : boss.CurrentState.Name);
            var portal = encore.StaticObjects.Values.Concat<Entity>(encore.Enemies.Values)
                .FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == "Realm Portal");
            if (portal != null) b.AppendFormat(" portal={0:0.0},{1:0.0}", portal.X, portal.Y);
            foreach (var name in Cast)
            {
                var all = encore.Enemies.Values.Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == name).ToList();
                if (all.Count == 0) continue;
                b.AppendFormat(" {0}={1}", name.Replace(" ", ""), all.Count);
                if (all.Count == 1 && !name.StartsWith("Huntress") && name != "HomingFire")
                    b.AppendFormat("@{0:0.0},{1:0.0}:{2}", all[0].X, all[0].Y, all[0].CurrentState == null ? "-" : all[0].CurrentState.Name);
            }
            player.SendInfo(b.ToString());
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
