using System;
using System.Linq;
using wServer.realm.entities;

namespace wServer.realm.commands
{
    internal class FightCommand : Command
    {
        public FightCommand() : base("fight", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var boss = player.Owner.Enemies.Values.Where(e => e.Fight != null).OrderBy(e => player.Dist(e)).FirstOrDefault();
            if (boss == null)
            {
                player.SendError("No boss of a plugin is in this world.");
                return false;
            }
            string to = (args ?? "").Trim();
            if (to.Length > 0 && !boss.Fight.Go(to, time))
            {
                player.SendError("Its phases are " + string.Join(", ", boss.Fight.PhaseNames));
                return false;
            }
            player.SendInfo("fight: " + boss.Fight.Describe());
            return true;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
