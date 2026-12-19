using System;
using System.Linq;
using wServer.logic;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.realm.entities;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class HallChatCommand : Command
    {
        public HallChatCommand() : base("hallchat", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int n = 0;
            foreach (var e in player.Owner.Enemies.Values.ToList())
            {
                Tuple<State, Loot> def;
                if (!player.Manager.Behaviors.Definitions.TryGetValue(e.ObjectType, out def)) continue;
                var chatter = def.Item1.Behaviors.OfType<HallChatter>().FirstOrDefault();
                if (chatter == null) continue;
                HallChatter.Say(e, chatter.Lines[0]);
                n++;
            }
            player.SendInfo("Hall NPCs spoke: " + n);
            return true;
        }
    }
}
#endif
// Last modified by raymond at 3:31 PM EST December 19th, 2026
