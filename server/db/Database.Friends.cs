#region

using System;
using System.Collections.Generic;
using System.Security;
using System.Text;
using MySqlConnector;

#endregion

namespace db
{
    partial class Database
    {
        public const int MaxFriends = 100;
        public const int MaxSentFriendRequests = 50;
        public const string FriendNotFound = "Player not found.";
        public const string FriendUnnamed = "Only named players can be added as friends.";

        public int FriendAccountId(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return 0;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT id FROM accounts WHERE name=@name AND namechosen=1 LIMIT 1;";
                cmd.Parameters.AddWithValue("@name", name.Trim());
                var v = cmd.ExecuteScalar();
                return v == null || v == DBNull.Value ? 0 : Convert.ToInt32(v);
            }
        }

        public bool AreFriends(int accId, int otherId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT 1 FROM friends WHERE accId=@a AND friendId=@b LIMIT 1;";
                cmd.Parameters.AddWithValue("@a", accId);
                cmd.Parameters.AddWithValue("@b", otherId);
                return cmd.ExecuteScalar() != null;
            }
        }

        private int CountRows(string sql, int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = sql;
                cmd.Parameters.AddWithValue("@a", accId);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private int FriendCount(int accId) { return CountRows("SELECT COUNT(*) FROM friends WHERE accId=@a;", accId); }

        private void Exec(string sql, int a, int b)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = sql;
                cmd.Parameters.AddWithValue("@a", a);
                cmd.Parameters.AddWithValue("@b", b);
                cmd.ExecuteNonQuery();
            }
        }

        private void MakeFriends(int a, int b)
        {
            Exec("INSERT IGNORE INTO friends (accId, friendId) VALUES (@a, @b), (@b, @a);", a, b);
            Exec("DELETE FROM friendRequests WHERE (accId=@a AND targetId=@b) OR (accId=@b AND targetId=@a);", a, b);
        }

        public string RequestFriend(Account acc, string targetName)
        {
            if (!acc.NameChosen) return "Choose a name first.";
            int target = FriendAccountId(targetName);
            if (target == 0) return FriendUnnamed;
            if (GetIgnoreds(acc.AccountId).Contains(target)) return FriendNotFound;
            if (target == acc.AccountId) return "You cannot add yourself.";
            if (AreFriends(acc.AccountId, target)) return "Already friends.";
            if (FriendCount(acc.AccountId) >= MaxFriends) return "You have reached the maximum number of friends.";
            if (GetIgnoreds(target).Contains(acc.AccountId)) return null;
            if (HasRequest(target, acc.AccountId))
            {
                if (FriendCount(target) >= MaxFriends) return null;
                MakeFriends(acc.AccountId, target);
                return null;
            }
            if (CountRows("SELECT COUNT(*) FROM friendRequests WHERE accId=@a;", acc.AccountId) >= MaxSentFriendRequests) return "Too many invitations waiting.";
            Exec("INSERT IGNORE INTO friendRequests (accId, targetId) VALUES (@a, @b);", acc.AccountId, target);
            return null;
        }

        private bool HasRequest(int from, int to)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT 1 FROM friendRequests WHERE accId=@a AND targetId=@b LIMIT 1;";
                cmd.Parameters.AddWithValue("@a", from);
                cmd.Parameters.AddWithValue("@b", to);
                return cmd.ExecuteScalar() != null;
            }
        }

        public string AcceptFriend(Account acc, string targetName)
        {
            int from = FriendAccountId(targetName);
            if (from == 0 || !HasRequest(from, acc.AccountId)) return "No invitation from that player.";
            if (FriendCount(acc.AccountId) >= MaxFriends) return "You have reached the maximum number of friends.";
            if (FriendCount(from) >= MaxFriends) return targetName + " has reached the maximum number of friends.";
            MakeFriends(acc.AccountId, from);
            return null;
        }

        public string RejectFriend(Account acc, string targetName)
        {
            int from = FriendAccountId(targetName);
            if (from != 0) Exec("DELETE FROM friendRequests WHERE accId=@b AND targetId=@a;", acc.AccountId, from);
            return null;
        }

        public string BlockFriendRequest(Account acc, string targetName)
        {
            int from = FriendAccountId(targetName);
            if (from == 0) return FriendNotFound;
            if (from == acc.AccountId) return null;
            Exec("DELETE FROM friendRequests WHERE accId=@b AND targetId=@a;", acc.AccountId, from);
            if (!GetIgnoreds(acc.AccountId).Contains(from)) AddIgnore(acc.AccountId, from);
            return null;
        }

        public string RemoveFriend(Account acc, string targetName)
        {
            int other = FriendAccountId(targetName);
            if (other == 0) return FriendNotFound;
            Exec("DELETE FROM friends WHERE (accId=@a AND friendId=@b) OR (accId=@b AND friendId=@a);", acc.AccountId, other);
            return null;
        }

        public const int MaxFriendNote = 100;

        public string SetFriendNote(Account acc, string targetName, string note)
        {
            int other = FriendAccountId(targetName);
            if (other == 0 || !AreFriends(acc.AccountId, other)) return FriendNotFound;
            note = CleanFriendNote(note);
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE friends SET note=@n WHERE accId=@a AND friendId=@b;";
                cmd.Parameters.AddWithValue("@n", note);
                cmd.Parameters.AddWithValue("@a", acc.AccountId);
                cmd.Parameters.AddWithValue("@b", other);
                cmd.ExecuteNonQuery();
            }
            return null;
        }

        public static string CleanFriendNote(string note)
        {
            var sb = new StringBuilder();
            foreach (char c in note ?? "")
                if (c != '\\' && c != '<' && c != '>' && !char.IsControl(c)) sb.Append(c);
            string s = sb.ToString().Trim();
            if (s.Length <= MaxFriendNote) return s;
            return s.Substring(0, char.IsHighSurrogate(s[MaxFriendNote - 1]) ? MaxFriendNote - 1 : MaxFriendNote);
        }

        public const string FriendServerName = "Local";

        public string HttpFriendList(int accId)
        {
            var xml = new StringBuilder("<Friends>");
            var notes = new StringBuilder();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText =
                    "SELECT a.id, a.name, a.accountInUse, a.lastSeen, f.note, " +
                    "(SELECT CONCAT_WS(',', c.charType, c.level, c.exp, c.fame) FROM characters c WHERE c.accId=a.id AND (c.charId=a.activeCharacterId OR c.dead=0) " +
                    " ORDER BY (c.charId=a.activeCharacterId) DESC, c.lastSeen DESC LIMIT 1) AS look " +
                    "FROM friends f JOIN accounts a ON a.id=f.friendId WHERE f.accId=@a ORDER BY a.name LIMIT " + MaxFriends + ";";
                cmd.Parameters.AddWithValue("@a", accId);
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read())
                    {
                        bool online = !rdr.IsDBNull(rdr.GetOrdinal("accountInUse")) && rdr.GetInt32("accountInUse") == 1;
                        xml.Append("<Account><Name>").Append(SecurityElement.Escape(rdr.GetString("name"))).Append("</Name>")
                           .Append("<AccountId>").Append(rdr.GetInt32("id")).Append("</AccountId>");
                        if (online) xml.Append("<Online>").Append(FriendServerName).Append("</Online>");
                        int seen = rdr.GetOrdinal("lastSeen");
                        DateTime last;
                        try { last = rdr.IsDBNull(seen) ? DateTime.MinValue : rdr.GetDateTime(seen); }
                        catch (InvalidCastException) { last = DateTime.MinValue; }
                        if (last > DateTime.MinValue)
                            xml.Append("<LastLogin>").Append(last.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture)).Append("</LastLogin>");
                        AppendCharacter(xml, rdr);
                        xml.Append("</Account>");
                        string note = rdr.IsDBNull(rdr.GetOrdinal("note")) ? "" : rdr.GetString("note");
                        if (note.Length > 0)
                            notes.Append("<Note id=\"").Append(SecurityElement.Escape(rdr.GetString("name"))).Append("\">")
                                 .Append(SecurityElement.Escape(note)).Append("</Note>");
                    }
            }
            if (notes.Length > 0) xml.Append("<Notes>").Append(notes).Append("</Notes>");
            return xml.Append("</Friends>").ToString();
        }

        public string HttpFriendRequests(int accId)
        {
            var xml = new StringBuilder("<Requests>");
            using (var cmd = CreateQuery())
            {
                cmd.CommandText =
                    "SELECT a.id, a.name, " +
                    "(SELECT CONCAT_WS(',', c.charType, c.level, c.exp, c.fame) FROM characters c WHERE c.accId=a.id AND c.dead=0 ORDER BY c.lastSeen DESC LIMIT 1) AS look " +
                    "FROM friendRequests r JOIN accounts a ON a.id=r.accId WHERE r.targetId=@a ORDER BY r.sent LIMIT " + MaxFriends + ";";
                cmd.Parameters.AddWithValue("@a", accId);
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read())
                    {
                        xml.Append("<Account><Name>").Append(SecurityElement.Escape(rdr.GetString("name"))).Append("</Name>")
                           .Append("<AccountId>").Append(rdr.GetInt32("id")).Append("</AccountId>");
                        AppendCharacter(xml, rdr);
                        xml.Append("</Account>");
                    }
            }
            return xml.Append("</Requests>").ToString();
        }

        private static void AppendCharacter(StringBuilder xml, MySqlDataReader rdr)
        {
            int ord = rdr.GetOrdinal("look");
            if (rdr.IsDBNull(ord)) return;
            var parts = rdr.GetString(ord).Split(',');
            if (parts.Length < 4) return;
            xml.Append("<Character><ObjectType>").Append(parts[0]).Append("</ObjectType><Level>").Append(parts[1]).Append("</Level><Exp>")
               .Append(parts[2]).Append("</Exp><CurrentFame>").Append(parts[3]).Append("</CurrentFame></Character>");
        }
    }
}
// Last modified by raymond at 7:59 PM EST December 14th, 2026
