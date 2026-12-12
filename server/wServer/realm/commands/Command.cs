using System;
using System.Collections.Generic;
using log4net;
using wServer.realm.entities;

namespace wServer.realm.commands
{
    public abstract class Command
    {
        private static readonly ILog log = LogManager.GetLogger(typeof (Command));

        public Command(string name, int permLevel = 0)
        {
            CommandName = name;
            PermissionLevel = permLevel;
        }

        public string CommandName { get; private set; }
        public int PermissionLevel { get; private set; }
        public virtual bool LogsText { get { return PermissionLevel > 0; } }

        protected abstract bool Process(Player player, RealmTime time, string args);

        private static int GetPermissionLevel(Player player)
        {
            return player.Client.Account.Rank;
        }

        public static int MaxTargetRank(Player player)
        {
            int rank = GetPermissionLevel(player);
            return rank >= 7 ? 7 : rank - 1;
        }

        public bool HasPermission(Player player)
        {
            if (GetPermissionLevel(player) < PermissionLevel)
                return false;
            return true;
        }

        protected virtual bool OpenBelowRank(Player player) { return false; }

        public bool Execute(Player player, RealmTime time, string args)
        {
            if (player.Paused && !(this is PauseCommand))
                return false;
            if (!HasPermission(player) && !OpenBelowRank(player))
            {
                player.SendInfo("You are not an admin");
                return false;
            }

            var opener = World.Opener;
            try
            {
                World.Opener = player;
                return Process(player, time, args);
            }
            catch (Exception ex)
            {
                log.Error("Error when executing the command.", ex);
                player.SendError("Error when executing the command.");
                return false;
            }
            finally { World.Opener = opener; }
        }
    }

    public class CommandManager
    {
        private static readonly ILog log = LogManager.GetLogger(typeof (CommandManager));

        private readonly Dictionary<string, Command> cmds;

        private RealmManager manager;

        public CommandManager(RealmManager manager)
        {
            this.manager = manager;
            cmds = new Dictionary<string, Command>(StringComparer.InvariantCultureIgnoreCase);
            Type t = typeof (Command);
            foreach (Type i in t.Assembly.GetTypes())
                if (t.IsAssignableFrom(i) && i != t && !i.IsAbstract)
                {
                    var instance = (Command) Activator.CreateInstance(i);
                    cmds.Add(instance.CommandName, instance);
                }
        }

        public IDictionary<string, Command> Commands
        {
            get { return cmds; }
        }

        private static string Printable(string s, int max)
        {
            var sb = new System.Text.StringBuilder(Math.Min(s.Length, max));
            foreach (char c in s)
            {
                if (sb.Length >= max) { sb.Append("..."); break; }
                sb.Append(char.IsControl(c) ? ' ' : c);
            }
            return sb.ToString();
        }

        public bool Execute(Player player, RealmTime time, string text)
        {
            if (player == null || player.Owner == null || player.Client == null || string.IsNullOrEmpty(text) || text[0] != '/')
                return false;
            int index = text.IndexOf(' ');
            string cmd = text.Substring(1, index == -1 ? text.Length - 1 : index - 1);
            string args = index == -1 ? "" : text.Substring(index + 1);

            Command command;
            if (!cmds.TryGetValue(cmd, out command))
            {
                player.SendError("Unrecognized command: " + Printable(cmd, 32));
                return false;
            }
            log.InfoFormat("[Command] <{0}> {1}", Printable(player.Name ?? "", 40), command.LogsText ? Printable(text, 300) : "/" + command.CommandName);
            return command.Execute(player, time, args);
        }
    }
}
// Last modified by raymond at 1:04 AM EST December 12th, 2026
