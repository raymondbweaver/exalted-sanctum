using System.Collections.Generic;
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

    internal class KickCommand : Command
    {
        public KickCommand() : base("kick", 6)
        {
        }

        protected override bool OpenBelowRank(Player player) { return true; }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!HasPermission(player)) return BazaarKick.Kick(player, args);
            int maxRank = MaxTargetRank(player);
            Client i = player.Manager.Clients.Values.FirstOrDefault(_ => _.Account.Name.EqualsIgnoreCase(args) && _.Account.Rank <= maxRank);
            if (i != null)
            {
                i.Disconnect("kicked by " + player.Name);
                player.SendInfo("Player disconnected!");
                return true;
            }
            player.SendError(string.Format("Unable to find player: {0}", args));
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

        public static bool Refused(Player player, StaffTarget r, string name)
        {
            if (r.Several) { player.SendError("More than one account is named " + name + "; nothing was changed."); return true; }
            if (r.Id == 0) { player.SendError("Unable to find player: " + name); return true; }
            return false;
        }
    }

    internal class BanCommand : Command
    {
        public BanCommand() : base("ban", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string name = args;
            
            if (name != "")
            {
                int maxRank = MaxTargetRank(player);
                player.DatabaseStep(db => StaffTarget.Set(db, name, "banned", 1, maxRank), (r, error) =>
                {
                    if (error != null) { player.SendError("The ban failed: the database failed."); return; }
                    if (StaffTarget.Refused(player, r, name)) return;
                    if (r.Changed)
                    {
                        player.SendInfo("User was successfully banned");
                        foreach (Client i in player.Manager.Clients.Values)
                        {
                            if (i.Account.AccountId == r.Id)
                                i.Disconnect("banned by " + player.Name);
                        }
                        return;
                    }
                    player.SendInfo("You can't ban him/her, he/she's cool!");
                });
                return true;
            }
            return false;
        }
    }
    
    internal class UnbanCommand : Command
    {
        public UnbanCommand() : base("unban", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string name = args;
            
            if (name != "")
            {
                player.DatabaseStep(db => StaffTarget.Set(db, name, "banned", 0, 7), (r, error) =>
                {
                    if (error != null) player.SendError("The unban failed: the database failed.");
                    else if (!StaffTarget.Refused(player, r, name) && r.Changed) player.SendInfo("User was successfully unbanned");
                });
                return true;
            }
            return false;
        }
    }

    internal class MuteCommand : Command
    {
        public MuteCommand() : base("mute", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string name = args;

            if (name != "")
            {
                var users = player.Owner.Players.Values.ToList();
                int maxRank = MaxTargetRank(player);
                player.DatabaseStep(db =>
                {
                    var r = StaffTarget.Set(db, name, "muted", 1, maxRank);
                    bool muted = r.Changed;
                    return new KeyValuePair<StaffTarget, List<KeyValuePair<Player, Account>>>(r, !muted ? null :
                        users.Where(u => u.AccountId == r.Id).Select(u => new KeyValuePair<Player, Account>(u, db.GetAccount(u.AccountId))).ToList());
                }, (result, error) =>
                {
                    if (error != null) { player.SendError("The mute failed: the database failed."); return; }
                    if (StaffTarget.Refused(player, result.Key, name)) return;
                    if (!result.Key.Changed) { player.SendInfo("You can't mute him/her, he/she's cool!"); return; }
                    foreach (var pair in result.Value)
                    {
                        pair.Key.Client.Account.Muted = pair.Value.Muted;
                        pair.Key.UpdateCount++;
                    }
                    player.SendInfo("User was successfully muted");
                });
                return true;
            }
            return false;
        }
    }

    internal class UnmuteCommand : Command
    {
        public UnmuteCommand() : base("unmute", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string name = args;

            if (name != "")
            {
                var users = player.Owner.Players.Values.ToList();
                player.DatabaseStep(db =>
                {
                    var r = StaffTarget.Set(db, name, "muted", 0, 7);
                    bool unmuted = r.Changed;
                    return new KeyValuePair<StaffTarget, List<KeyValuePair<Player, Account>>>(r, !unmuted ? null :
                        users.Where(u => u.AccountId == r.Id).Select(u => new KeyValuePair<Player, Account>(u, db.GetAccount(u.AccountId))).ToList());
                }, (result, error) =>
                {
                    if (error != null) { player.SendError("The unmute failed: the database failed."); return; }
                    if (StaffTarget.Refused(player, result.Key, name) || !result.Key.Changed) return;
                    player.SendInfo("User was successfully unmuted");
                    foreach (var pair in result.Value)
                    {
                        pair.Key.Client.Account.Muted = pair.Value.Muted;
                        pair.Key.UpdateCount++;
                    }
                });
                return true;
            }
            return false;
        }
    }
}
// Last modified by raymond at 11:49 AM EST December 30th, 2026
