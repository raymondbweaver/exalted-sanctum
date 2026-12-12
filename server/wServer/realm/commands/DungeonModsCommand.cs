using db;
using System;
using System.Linq;
using wServer.realm.entities;

namespace wServer.realm.commands
{
    internal class DungeonModsCommand : Command
    {
        public DungeonModsCommand() : base("dungeonmods", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string a = (args ?? "").Trim();
            if (a.Length == 0)
            {
                var here = player.Owner == null ? DungeonModifiers.None : player.Owner.Modifiers;
                var next = player.Manager.PeekNextDungeonModifiers(player.AccountId);
                player.SendInfo("dungeonmods: here " + Describe(here) + "; waiting for your next dungeon " + Describe(next));
                return true;
            }
            if (a.Equals("clear", StringComparison.OrdinalIgnoreCase))
            {
                player.Manager.SetNextDungeonModifiers(player.AccountId, null);
                player.SendInfo("dungeonmods: your next dungeon gets none");
                return true;
            }
            var mods = DungeonModifiers.Parse(a, player.Manager.GameData);
            var unbuilt = mods.Text.Split('|')[0].Split(';').Where(n => n.Length > 0 && !mods.Built.Contains(n)).ToArray();
            player.Manager.SetNextDungeonModifiers(player.AccountId, mods);
            player.SendInfo("dungeonmods: the next dungeon you open gets " + mods.Text + " (built: " +
                (mods.Any ? string.Join(", ", mods.Built) : "none") + ")" +
                (unbuilt.Length > 0 ? "; sent but not built: " + string.Join(", ", unbuilt) : ""));
            return true;
        }

        private static string Describe(DungeonModifiers m)
        {
            return (m.Text.Length == 0 ? "none" : m.Text) + " (built: " + (m.Any ? string.Join(", ", m.Built) : "none") + ")";
        }
    }
}
// Last modified by raymond at 1:40 AM EST December 12th, 2026
