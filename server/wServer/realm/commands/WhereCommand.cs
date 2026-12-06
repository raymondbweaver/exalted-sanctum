using System;
using System.Linq;
using wServer.realm.entities;

namespace wServer.realm.commands
{
    internal class WhereCommand : Command
    {
        public WhereCommand() : base("where", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string name = (args ?? "").Trim();
            if (name.Length == 0)
            {
                player.SendError("Usage: /where <enemy id>");
                return false;
            }
            var found = player.Owner.Enemies.Values
                .Where(e => e.ObjectDesc?.ObjectId != null && e.ObjectDesc.ObjectId.Equals(name, StringComparison.OrdinalIgnoreCase))
                .OrderBy(e => e.Dist(player)).ToList();
            player.SendInfo(found.Count + " " + name + " in this world" + (found.Count > 0 ? ":" : ""));
            foreach (var e in found.Take(10))
                player.SendInfo("  at " + (int)e.X + ", " + (int)e.Y + " (" + e.HP + " HP)");
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
