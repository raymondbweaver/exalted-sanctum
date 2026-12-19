using System;
using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.realm.entities;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class LobotomikCommand : Command
    {
        public LobotomikCommand() : base("lobotomik", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            ushort type;
            if (player.Owner == null || !player.Manager.GameData.IdToObjectType.TryGetValue("SpecPen Doctor Lobotomik", out type)) return false;
            Entity boss = player.Owner.Enemies.Values.Where(e => e.ObjectType == type).OrderBy(e => e.Dist(player)).FirstOrDefault();
            if (boss == null)
            {
                player.SendError("No Doctor Lobotomik here.");
                return false;
            }
            string a = (args ?? "").Trim();
            if (a.Equals("next", StringComparison.OrdinalIgnoreCase))
            {
                if (!LobotomikFight.Skip(boss)) { player.SendError("No phase running."); return false; }
                player.SendInfo("Phase ended.");
                return true;
            }
            var order = new List<LbtPhase>();
            foreach (string s in a.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                LbtPhase p;
                if (!Enum.TryParse(s, true, out p)) { player.SendError("Unknown phase " + s); return false; }
                order.Add(p);
            }
            LobotomikFight.Order(boss, order);
            player.SendInfo("Next phases: " + string.Join(",", order));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 3:31 PM EST December 19th, 2026
