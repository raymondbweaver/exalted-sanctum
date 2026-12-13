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
            if (a.StartsWith("drop ", StringComparison.OrdinalIgnoreCase)) return Drop(player, a.Substring(5).Trim());
            if (a.StartsWith("rolls ", StringComparison.OrdinalIgnoreCase)) return Rolls(player, a.Substring(6).Trim());
            var mods = DungeonModifiers.Parse(a, player.Manager.GameData);
            var unbuilt = mods.Text.Split('|')[0].Split(';').Where(n => n.Length > 0 && !mods.Built.Contains(n)).ToArray();
            player.Manager.SetNextDungeonModifiers(player.AccountId, mods);
            player.SendInfo("dungeonmods: the next dungeon you open gets " + mods.Text + " (built: " +
                (mods.Any ? string.Join(", ", mods.Built) : "none") + ")" +
                (unbuilt.Length > 0 ? "; sent but not built: " + string.Join(", ", unbuilt) : ""));
            return true;
        }

        private static bool PortalNamed(Player player, string name, out ushort type)
        {
            var data = player.Manager.GameData;
            if (data.IdToObjectType.TryGetValue(name, out type) && data.Portals.ContainsKey(type)) return true;
            player.SendError("dungeonmods: no portal named '" + name + "'");
            return false;
        }

        private static bool Drop(Player player, string name)
        {
            ushort type;
            if (!PortalNamed(player, name, out type)) return false;
            var portal = Entity.Resolve(player.Manager, type) as Portal;
            if (portal == null || player.Owner == null) return false;
            portal.Move(player.X, player.Y);
            logic.behaviors.SpawnOnDeath.OpenDropped(portal);
            player.Owner.EnterWorld(portal);
            player.SendInfo("dungeonmods: " + name + " dropped with " + Describe(portal.Modifiers));
            return true;
        }

        private static bool Rolls(Player player, string args)
        {
            int n = 1000, sp = args.LastIndexOf(' ');
            if (sp > 0 && int.TryParse(args.Substring(sp + 1), out n)) args = args.Substring(0, sp).Trim();
            else n = 1000;
            n = Math.Max(1, Math.Min(n, 5000));
            ushort type;
            if (!PortalNamed(player, args, out type)) return false;
            var data = player.Manager.GameData;
            string dungeon = data.Portals[type].DungeonName;
            var grades = new System.Collections.Generic.SortedDictionary<string, int>();
            var kinds = new System.Collections.Generic.SortedDictionary<string, int>();
            int bad = 0;
            string firstBad = null;
            for (int i = 0; i < n; i++)
            {
                string text = data.ModRolls.Rolls(dungeon) ? data.ModRolls.Roll(dungeon, logic.Behavior.Random.NextDouble) : "";
                string g = text.Length == 0 ? "none" : text.Substring(text.IndexOf('|') + 1);
                grades[g] = (grades.TryGetValue(g, out int c) ? c : 0) + 1;
                if (text.Length == 0) continue;
                foreach (var id in text.Substring(0, text.IndexOf('|')).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var m = data.ModRolls.Find(id);
                    string k = g + ":" + (m == null ? "?" : m.Kind);
                    kinds[k] = (kinds.TryGetValue(k, out int kc) ? kc : 0) + 1;
                }
                var broken = data.ModRolls.Breaks(dungeon, text);
                if (broken.Count > 0) { bad++; if (firstBad == null) firstBad = text + ": " + string.Join("; ", broken); }
            }
            player.SendInfo("dungeonmods rolls " + dungeon + " " + n + ": " + string.Join(" ", grades.Select(kv => kv.Key + "=" + kv.Value)) +
                " | " + string.Join(" ", kinds.Select(kv => kv.Key + "=" + kv.Value)) + " | broken=" + bad + (firstBad != null ? " first " + firstBad : ""));
            return true;
        }

        private static string Describe(DungeonModifiers m)
        {
            return (m.Text.Length == 0 ? "none" : m.Text) + " (built: " + (m.Any ? string.Join(", ", m.Built) : "none") + ")" +
                (m.Effects != null ? " [effects: " + m.Effects.Describe() + (m.Effects.Unapplied.Count > 0 ? "; not applied: " + string.Join(", ", m.Effects.Unapplied) : "") + "]" : "");
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
