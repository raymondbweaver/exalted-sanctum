using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using db;
using log4net;
using Newtonsoft.Json.Linq;
using wServer.networking;
using wServer.realm.commands;

namespace wServer.realm
{
    internal static class AdminConsole
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(AdminConsole));
        private const int MaxLine = 300;

        private static readonly string[] Allowed =
        {
            "announce", "ban", "closerealm", "drain", "dungeonevent", "find", "gift", "kick", "mute", "online", "openrealm", "promoted",
            "realms", "restart", "save", "unban", "unmute", "uptime"
        };

        private static ConsoleCommand Find(RealmManager manager, string name)
        {
            Command command;
            if (!Allowed.Contains(name, StringComparer.OrdinalIgnoreCase) || !manager.Commands.Commands.TryGetValue(name, out command)) return null;
            return command as ConsoleCommand;
        }

        public static JToken List(RealmManager manager)
        {
            return new JObject
            {
                ["draining"] = manager.Drain.Active,
                ["commands"] = new JArray(Allowed.Select(n => Find(manager, n)).Where(c => c != null)
                    .Select(c => new JObject { ["name"] = c.CommandName, ["usage"] = c.Usage, ["about"] = c.About, ["oneServer"] = c.OneServer }))
            };
        }

        private static JObject Said(bool ok, params string[] lines) { return new JObject { ["ok"] = ok, ["lines"] = new JArray(lines) }; }

        public static async Task<JToken> Give(RealmManager manager, JObject args, AdminChannel.Asker by)
        {
            string line = ((string)args["line"] ?? "").Trim();
            if (line.StartsWith("/", StringComparison.Ordinal)) line = line.Substring(1);
            if (line.Length == 0 || line.Length > MaxLine) return Said(false, "A command has 1 to " + MaxLine + " characters.");
            if (line.Any(char.IsControl)) return Said(false, "A command is one line.");
            int space = line.IndexOf(' ');
            string name = space < 0 ? line : line.Substring(0, space), rest = space < 0 ? "" : line.Substring(space + 1).Trim();
            var command = Find(manager, name);
            if (command == null) return Said(false, "/" + name + " is not one of the console's commands.");

            string giver = null;
            int rank = 0;
            await Task.Run(() =>
            {
                using (var db = new Database(Program.Settings.GetValue("conn")))
                using (var cmd = db.CreateQuery())
                {
                    cmd.CommandText = "SELECT name, rank FROM accounts WHERE id=@id AND banned=FALSE AND guest=FALSE";
                    cmd.Parameters.AddWithValue("@id", by.AccountId);
                    using (var row = cmd.ExecuteReader())
                        if (row.Read()) { giver = row.GetString(0); rank = row.GetInt32(1); }
                }
            });
            if (giver == null || rank < 7) return Said(false, "You are not an admin");

            string words = command.Confirmation(rest);
            if (words != null && !string.Equals(((string)args["confirm"] ?? "").Trim(), words, StringComparison.OrdinalIgnoreCase)) return new JObject { ["confirm"] = words };

            var caller = new SiteCaller(manager, giver, by.AccountId, rank);
            manager.Logic.AddPromptAction(t =>
            {
                log.InfoFormat("[Command] <{0}, website> /{1} {2}", CommandManager.Printable(giver, 40), command.CommandName, rest);
                try { command.RunFor(caller, t, rest); }
                catch (Exception ex) { log.Error("Error when executing the command.", ex); caller.SendError("Error when executing the command."); }
                caller.Returned();
            });
            await caller.Done;
            var said = caller.Lines;
            return Said(!caller.Failed, said.Length > 0 ? said : new[] { "Done." });
        }

        public static JToken Apply(RealmManager manager, JObject args, AdminChannel.Asker by)
        {
            int id = (int?)args["id"] ?? 0;
            string act = (string)args["act"] ?? "";
            Client client;
            bool here = manager.Clients.TryGetValue(id, out client) && client.Account != null;
            if (!here) return new JObject { ["here"] = false };
            switch (act)
            {
                case "ban": case "kick":
                    if (client.Account.Rank >= 6) throw new ArgumentException("Staff and admins are not kicked from the website.");
                    client.Disconnect((act == "ban" ? "banned by " : "kicked by ") + CommandManager.Printable(by.Name, 40) + " on the website");
                    break;
                case "mute": case "unmute":
                    client.Account.Muted = act == "mute";
                    if (client.Player != null) client.Player.UpdateCount++;
                    break;
                default: throw new ArgumentException("No such act: " + CommandManager.Printable(act, 20));
            }
            return new JObject { ["here"] = true };
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
