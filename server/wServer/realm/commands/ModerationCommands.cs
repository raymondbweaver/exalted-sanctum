using db;
using wServer.networking;
using wServer.realm.entities;
using System.Linq;

namespace wServer.realm.commands
{
    internal static class RankRule
    {
        public static bool TryParse(string text, out int rank)
        {
            return int.TryParse(text, out rank) && (rank == 0 || rank == 6 || rank == 7);
        }
    }

    internal class RankCommand : Command
    {
        public RankCommand() : base("rank", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var data = (args ?? "").Trim().Split(' ');
            if (data.Length != 2)
            {
                player.SendError("Usage: /rank <player name> <rank 0, 6 or 7>");
                return false;
            }

            var recipient = player.Manager.FindPlayer(data[0]);
            if (recipient != null)
            {
                int rank;
                if (!RankRule.TryParse(data[1], out rank))
                {
                    player.SendError("Invalid Rank! Use 0, 6 or 7.");
                    return false;
                }
                var acc = recipient.Client.Account;
                player.DatabaseStep(db => db.SetRank(acc.Name, rank), (rows, error) =>
                {
                    if (error != null) { player.SendError("The rank could not be set: the database failed."); return; }
                    acc.Rank = rank;
                    recipient.UpdateCount++;
                    recipient.SendInfo("Your rank is now " + rank + ".");
                    player.SendInfo("Success!");
                });
                return true;
            }
            player.SendError("Unable to find player: " + data[0]);
            return false;
        }
    }

    internal class OfflineRankCommand : Command
    {
        public OfflineRankCommand() : base("offrank", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var data = (args ?? "").Trim().Split(' ');
            if (data.Length != 2)
            {
                player.SendError("Usage: /offrank <player name> <rank 0, 6 or 7>");
                return false;
            }

            string name = data[0];
            if (name != "")
            {
                int rank;
                if (!RankRule.TryParse(data[1], out rank))
                {
                    player.SendError("Invalid Rank! Use 0, 6 or 7.");
                    return false;
                }
                player.DatabaseStep(db => db.SetRank(name, rank), (rows, error) =>
                {
                    if (error != null) { player.SendError("The rank could not be set: the database failed."); return; }
                    if (rows <= 0) { player.SendError("Unable to find account: " + name); return; }
                    player.SendInfo("Success!");
                    foreach (Client i in player.Manager.Clients.Values)
                        if (i.Account.Name.EqualsIgnoreCase(name))
                        {
                            i.Account.Rank = rank;
                            if (i.Player != null) i.Player.SendInfo("Your rank is now " + rank + ".");
                        }
                });
                return true;
            }
            player.SendError("Invalid name!");
            return false;
        }
    }

    internal class KickCommand : ConsoleCommand
    {
        public KickCommand() : base("kick", 6)
        {
        }
        public override string Usage { get { return "<player>"; } }
        public override string About { get { return "Ends a player's connection; they may come back"; } }

        protected override bool OpenBelowRank(Player player) { return true; }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            return HasPermission(player) ? base.Process(player, time, args) : BazaarKick.Kick(player, args);
        }

        protected override bool Run(CommandCaller by, RealmTime time, string args)
        {
            int maxRank = by.MaxTargetRank;
            Client i = by.Manager.Clients.Values.FirstOrDefault(_ => _.Account.Name.EqualsIgnoreCase(args) && _.Account.Rank <= maxRank);
            if (i != null)
            {
                int id = i.Account.AccountId;
                i.Disconnect("kicked by " + by.Name);
                by.SendInfo("Player disconnected!");
                by.DatabaseStep(db => { ModerationHistory.Add(db, id, "kick", by); return true; }, (written, error) => { });
                return true;
            }
            by.SendError(string.Format("Unable to find player: {0}", args));
            return false;
        }
    }

    internal class KillPlayerCommand : Command
    {
        public KillPlayerCommand() : base("killPlayer", 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var i = player.Manager.Clients.Values.FirstOrDefault(_ => _.Account.Name.EqualsIgnoreCase(args));
            if (i != null)
            {
                i.Player.HP = 0;
                i.Player.Death("Moderator");
                player.SendInfo("Player killed!");
                return true;
            }
            player.SendError(string.Format("Unable to find player: {0}", args));
            return false;
        }
    }

    internal class StaffTarget
    {
        public int Id;
        public bool Several;
        public bool Changed;

        public static StaffTarget Set(Database db, string name, string column, int value, int maxRank)
        {
            var r = new StaffTarget();
            using (var cmd = db.CreateQuery())
            {
                cmd.CommandText = "SELECT id FROM accounts WHERE name=@name LIMIT 2";
                cmd.Parameters.AddWithValue("@name", name);
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read())
                    {
                        if (r.Id != 0) { r.Several = true; return r; }
                        r.Id = rdr.GetInt32(0);
                    }
            }
            if (r.Id == 0) return r;
            using (var cmd = db.CreateQuery())
            {
                if (column == "banned") cmd.CommandText = "UPDATE accounts SET banned=@value WHERE id=@id AND rank<=@maxRank";
                else if (column == "muted") cmd.CommandText = "UPDATE accounts SET muted=@value WHERE id=@id AND rank<=@maxRank";
                else throw new System.ArgumentException("not a column a moderator sets: " + column, nameof(column));
                cmd.Parameters.AddWithValue("@value", value);
                cmd.Parameters.AddWithValue("@id", r.Id);
                cmd.Parameters.AddWithValue("@maxRank", maxRank);
                r.Changed = cmd.ExecuteNonQuery() > 0;
            }
            return r;
        }

        public static bool Refused(CommandCaller by, StaffTarget r, string name)
        {
            if (r.Several) { by.SendError("More than one account is named " + name + "; nothing was changed."); return true; }
            if (r.Id == 0) { by.SendError("Unable to find player: " + name); return true; }
            return false;
        }
    }

    internal abstract class AccountFlagCommand : ConsoleCommand
    {
        private readonly string column;
        private readonly int value;

        protected AccountFlagCommand(string name, int permLevel, string column, int value) : base(name, permLevel) { this.column = column; this.value = value; }

        public override string Usage { get { return "<player>"; } }
        protected virtual int Reach(CommandCaller by) { return by.MaxTargetRank; }
        protected abstract string Failure { get; }
        protected abstract string Success { get; }
        protected abstract string OutOfReach { get; }
        protected abstract void Apply(Client client, CommandCaller by);

        protected override bool Run(CommandCaller by, RealmTime time, string args)
        {
            string name = args;
            if (name == "") return false;
            int maxRank = Reach(by);
            by.DatabaseStep(db =>
            {
                var r = StaffTarget.Set(db, name, column, value, maxRank);
                if (r.Changed) ModerationHistory.Add(db, r.Id, CommandName, by);
                return r;
            }, (r, error) =>
            {
                if (error != null) { by.SendError(Failure); return; }
                if (StaffTarget.Refused(by, r, name)) return;
                if (!r.Changed)
                {
                    if (by.World == null) by.SendError(name + " is staff or an admin: nothing was changed.");
                    else if (OutOfReach != null) by.SendInfo(OutOfReach);
                    return;
                }
                by.SendInfo(Success);
                foreach (Client i in by.Manager.Clients.Values)
                    if (i.Account.AccountId == r.Id) Apply(i, by);
            });
            return true;
        }
    }

    internal class BanCommand : AccountFlagCommand
    {
        public BanCommand() : base("ban", 6, "banned", 1) { }
        public override string About { get { return "Ends the account's sign-ins and connection and refuses new ones"; } }
        public override string Confirmation(string args) { return args.Trim().Length == 0 ? null : args.Trim(); }
        protected override string Failure { get { return "The ban failed: the database failed."; } }
        protected override string Success { get { return "User was successfully banned"; } }
        protected override string OutOfReach { get { return "You can't ban him/her, he/she's cool!"; } }
        protected override void Apply(Client client, CommandCaller by) { client.Disconnect("banned by " + by.Name); }
    }

    internal class UnbanCommand : AccountFlagCommand
    {
        public UnbanCommand() : base("unban", 6, "banned", 0) { }
        public override string About { get { return "Lets the account sign in again"; } }
        protected override int Reach(CommandCaller by) { return by.World == null ? by.MaxTargetRank : 7; }
        protected override string Failure { get { return "The unban failed: the database failed."; } }
        protected override string Success { get { return "User was successfully unbanned"; } }
        protected override string OutOfReach { get { return null; } }
        protected override void Apply(Client client, CommandCaller by) { }
    }

    internal class MuteCommand : AccountFlagCommand
    {
        public MuteCommand() : base("mute", 6, "muted", 1) { }
        public override string About { get { return "Nobody hears the account's chat any more"; } }
        protected override string Failure { get { return "The mute failed: the database failed."; } }
        protected override string Success { get { return "User was successfully muted"; } }
        protected override string OutOfReach { get { return "You can't mute him/her, he/she's cool!"; } }
        protected override void Apply(Client client, CommandCaller by) { Set(client, true); }

        internal static void Set(Client client, bool muted)
        {
            client.Account.Muted = muted;
            if (client.Player != null) client.Player.UpdateCount++;
        }
    }

    internal class UnmuteCommand : AccountFlagCommand
    {
        public UnmuteCommand() : base("unmute", 6, "muted", 0) { }
        public override string About { get { return "The account's chat is heard again"; } }
        protected override int Reach(CommandCaller by) { return by.World == null ? by.MaxTargetRank : 7; }
        protected override string Failure { get { return "The unmute failed: the database failed."; } }
        protected override string Success { get { return "User was successfully unmuted"; } }
        protected override string OutOfReach { get { return null; } }
        protected override void Apply(Client client, CommandCaller by) { MuteCommand.Set(client, false); }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
