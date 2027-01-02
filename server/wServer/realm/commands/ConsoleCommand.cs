using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using db;
using log4net;
using wServer.realm.entities;

namespace wServer.realm.commands
{
    internal abstract class CommandCaller
    {
        public abstract RealmManager Manager { get; }
        public abstract string Name { get; }
        public abstract int AccountId { get; }
        public abstract int Rank { get; }
        public abstract int MaxTargetRank { get; }
        public abstract World World { get; }
        public abstract string Source { get; }
        public abstract void SendInfo(string text);
        public abstract void SendError(string text);
        public abstract void SendHelp(string text);
        public abstract void DatabaseStep<T>(Func<Database, T> work, Action<T, Exception> apply);
    }

    internal sealed class PlayerCaller : CommandCaller
    {
        private readonly Player player;
        public PlayerCaller(Player player) { this.player = player; }
        public override RealmManager Manager { get { return player.Manager; } }
        public override string Name { get { return player.Name; } }
        public override int AccountId { get { return player.AccountId; } }
        public override int Rank { get { return player.Client.Account.Rank; } }
        public override int MaxTargetRank { get { return Command.MaxTargetRank(player); } }
        public override World World { get { return player.Owner; } }
        public override string Source { get { return "game"; } }
        public override void SendInfo(string text) { player.SendInfo(text); }
        public override void SendError(string text) { player.SendError(text); }
        public override void SendHelp(string text) { player.SendHelp(text); }
        public override void DatabaseStep<T>(Func<Database, T> work, Action<T, Exception> apply) { player.DatabaseStep(work, apply); }
    }

    internal sealed class SiteCaller : CommandCaller
    {
        private const int StaffRank = 6, MostLines = 400;
        private static readonly ILog log = LogManager.GetLogger(typeof(SiteCaller));

        private readonly RealmManager manager;
        private readonly string name;
        private readonly int accountId, rank;
        private readonly List<string> lines = new List<string>();
        private readonly TaskCompletionSource<bool> done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        private int steps;
        private bool returned;

        public SiteCaller(RealmManager manager, string name, int accountId, int rank) { this.manager = manager; this.name = name; this.accountId = accountId; this.rank = rank; }

        public override RealmManager Manager { get { return manager; } }
        public override string Name { get { return name; } }
        public override int AccountId { get { return accountId; } }
        public override int Rank { get { return rank; } }
        public override int MaxTargetRank { get { return StaffRank - 1; } }
        public override World World { get { return null; } }
        public override string Source { get { return "site"; } }

        public override void SendInfo(string text) { Say(text); }
        public override void SendError(string text) { Failed = true; Say(text); }
        public override void SendHelp(string text) { Failed = true; Say(text); }

        public bool Failed { get; private set; }
        public Task Done { get { return done.Task; } }

        private void Say(string text)
        {
            lock (lines)
                foreach (var line in (text ?? "").Split('\n'))
                    if (line.Trim().Length > 0 && lines.Count < MostLines) lines.Add(line.TrimEnd());
        }

        public string[] Lines { get { lock (lines) return lines.ToArray(); } }

        public void Returned() { returned = true; Finish(); }

        private void Finish() { if (returned && steps == 0) done.TrySetResult(true); }

        public override void DatabaseStep<T>(Func<Database, T> work, Action<T, Exception> apply)
        {
            steps++;
            Task.Run(() =>
            {
                T result = default(T);
                Exception error = null;
                try { using (var db = new Database(Program.Settings.GetValue("conn"))) result = work(db); }
                catch (Exception ex) { error = ex; log.Warn("Database work of a command from the website failed", ex); }
                manager.Logic.AddPromptAction(t =>
                {
                    try { apply(result, error); }
                    catch (Exception ex) { SendError("It failed on the world server: " + ex.GetType().Name + "."); log.Error("A command from the website failed after its database work", ex); }
                    finally { steps--; Finish(); }
                });
            });
        }
    }

    internal abstract class ConsoleCommand : Command
    {
        protected ConsoleCommand(string name, int permLevel) : base(name, permLevel) { }

        public abstract string Usage { get; }
        public abstract string About { get; }

        public virtual string Confirmation(string args) { return null; }

        public virtual bool OneServer { get { return false; } }

        protected abstract bool Run(CommandCaller by, RealmTime time, string args);

        protected override bool Process(Player player, RealmTime time, string args) { return Run(new PlayerCaller(player), time, args); }

        public void RunFor(SiteCaller by, RealmTime time, string args)
        {
            if (by.Rank < PermissionLevel) { by.SendError("You are not an admin"); return; }
            Run(by, time, args);
        }
    }

    internal static class ModerationHistory
    {
        public static void Add(Database db, int accountId, string action, CommandCaller by)
        {
            using (var cmd = db.CreateQuery())
            {
                cmd.CommandText = "INSERT INTO moderation (at, account_id, action, reason, by_id, by_name, source) SELECT UTC_TIMESTAMP(6), @id, @action, '', @byId, @byName, @source FROM DUAL " +
                    "WHERE NOT EXISTS (SELECT 1 FROM moderation m WHERE m.account_id=@id AND m.action=@action AND m.by_id=@byId AND m.at>UTC_TIMESTAMP(6) - INTERVAL 10 SECOND)";
                cmd.Parameters.AddWithValue("@id", accountId);
                cmd.Parameters.AddWithValue("@action", action);
                cmd.Parameters.AddWithValue("@byId", by.AccountId);
                cmd.Parameters.AddWithValue("@byName", by.Name);
                cmd.Parameters.AddWithValue("@source", by.Source);
                cmd.ExecuteNonQuery();
            }
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
