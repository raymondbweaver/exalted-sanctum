using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace db
{
    public partial class Database
    {
        private static string TokenHash(string token)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(token))).Replace("-", "").ToLowerInvariant();
        }

        private static bool ValidToken(string token)
        {
            return token != null && token.Length == 64 && token.All(Uri.IsHexDigit);
        }

        public string RegistrationEmail(string input)
        {
            var email = (input ?? "").Trim().ToLowerInvariant();
            if (email.Length == 0) return "";
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT 1 FROM accounts WHERE emailKey=@email AND verified=TRUE AND guest=FALSE LIMIT 1";
                cmd.Parameters.AddWithValue("@email", email);
                return cmd.ExecuteScalar() == null ? email : "";
            }
        }

        public Account VerifyPlatformAccess(string token, string username, bool details = true)
        {
            if (!ValidToken(token) || string.IsNullOrEmpty(username)) return null;
            int id;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT a.id FROM platform_sessions s JOIN platform_session_families f ON f.id=s.family_id JOIN accounts a ON a.id=f.account_id " +
                    "WHERE s.access_hash=@hash AND a.uuid=@username AND s.consumed=FALSE AND s.access_expires>UTC_TIMESTAMP(6) AND f.revoked=FALSE " +
                    "AND a.banned=FALSE AND a.guest=FALSE AND a.rank BETWEEN 0 AND 7 AND BINARY f.credential_stamp=BINARY SHA2(a.password,256)";
                cmd.Parameters.AddWithValue("@hash", TokenHash(token));
                cmd.Parameters.AddWithValue("@username", username);
                var result = cmd.ExecuteScalar();
                if (result == null) return null;
                id = Convert.ToInt32(result);
            }
            return details ? GetAccount(id) : GetAccountRow(id);
        }

        public Account ConsumeWorldTicket(string token, string username, string protocol, int world)
        {
            string reason;
            return ConsumeWorldTicket(token, username, protocol, world, out reason);
        }

        public Account ConsumeWorldTicket(string token, string username, string protocol, int world, out string reason)
        {
            reason = null;
            if (!ValidToken(token)) { reason = "malformed ticket"; return null; }
            if (string.IsNullOrEmpty(username)) { reason = "no account name"; return null; }
            var acc = ConsumeWorldTicketCore(token, username, protocol, world);
            if (acc == null) reason = WhyTicketRefused(token, username, protocol, world);
            return acc;
        }

        private string WhyTicketRefused(string token, string username, string protocol, int world)
        {
            try
            {
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "SELECT t.purpose, t.consumed, t.expires_at>UTC_TIMESTAMP(6), t.world_id, t.protocol_version, a.id, a.uuid=@username, " +
                        "s.consumed, s.access_expires>UTC_TIMESTAMP(6), f.revoked, a.banned, a.guest, a.rank, BINARY f.credential_stamp=BINARY SHA2(a.password,256) " +
                        "FROM platform_admission_tickets t LEFT JOIN platform_sessions s ON s.id=t.session_id " +
                        "LEFT JOIN platform_session_families f ON f.id=s.family_id LEFT JOIN accounts a ON a.id=f.account_id WHERE t.token_hash=@hash";
                    cmd.Parameters.AddWithValue("@hash", TokenHash(token));
                    cmd.Parameters.AddWithValue("@username", username);
                    using (var rdr = cmd.ExecuteReader())
                    {
                        if (!rdr.Read()) return "unknown ticket";
                        if (rdr.GetString(0) != "world") return "a " + rdr.GetString(0) + " ticket, not a world ticket";
                        if (rdr.GetBoolean(1)) return "ticket already used (replay)";
                        if (!rdr.GetBoolean(2)) return "ticket expired";
                        if (rdr.GetInt32(3) != world) return "ticket is for world " + rdr.GetInt32(3) + ", Hello asked for " + world;
                        if (rdr.GetString(4) != protocol) return "ticket is for client version '" + rdr.GetString(4) + "'";
                        if (rdr.IsDBNull(5)) return "ticket's session or account no longer exists";
                        if (!rdr.GetBoolean(6)) return "ticket belongs to acc " + rdr.GetInt32(5) + ", Hello named another account";
                        if (rdr.GetBoolean(7)) return "platform session already refreshed or ended";
                        if (!rdr.GetBoolean(8)) return "platform session expired";
                        if (rdr.GetBoolean(9)) return "platform session revoked (logged out)";
                        if (rdr.GetBoolean(10)) return "account banned";
                        if (rdr.GetBoolean(11)) return "guest account";
                        if (rdr.GetInt32(12) < 0 || rdr.GetInt32(12) > 7) return "account rank " + rdr.GetInt32(12) + " not allowed";
                        if (!rdr.GetBoolean(13)) return "password changed since this session logged in";
                        return "ticket taken by another connection at the same moment (replay)";
                    }
                }
            }
            catch (Exception ex) { return "refused (could not check why: " + ex.GetType().Name + ")"; }
        }

        private Account ConsumeWorldTicketCore(string token, string username, string protocol, int world)
        {
            int id;
            using (var transaction = con.BeginTransaction())
            {
                using (var cmd = CreateQuery())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = "SELECT a.id FROM platform_admission_tickets t JOIN platform_sessions s ON s.id=t.session_id " +
                        "JOIN platform_session_families f ON f.id=s.family_id JOIN accounts a ON a.id=f.account_id " +
                        "WHERE t.token_hash=@hash AND t.purpose='world' AND t.protocol_version=@protocol AND t.world_id=@world " +
                        "AND a.uuid=@username AND t.consumed=FALSE AND t.expires_at>UTC_TIMESTAMP(6) " +
                        "AND s.consumed=FALSE AND s.access_expires>UTC_TIMESTAMP(6) AND f.revoked=FALSE " +
                        "AND a.banned=FALSE AND a.guest=FALSE AND a.rank BETWEEN 0 AND 7 AND BINARY f.credential_stamp=BINARY SHA2(a.password,256) FOR UPDATE";
                    cmd.Parameters.AddWithValue("@hash", TokenHash(token));
                    cmd.Parameters.AddWithValue("@username", username);
                    cmd.Parameters.AddWithValue("@protocol", protocol);
                    cmd.Parameters.AddWithValue("@world", world);
                    var result = cmd.ExecuteScalar();
                    if (result == null) return null;
                    id = Convert.ToInt32(result);
                    cmd.CommandText = "UPDATE platform_admission_tickets SET consumed=TRUE WHERE token_hash=@hash AND consumed=FALSE";
                    if (cmd.ExecuteNonQuery() != 1) return null;
                }
                transaction.Commit();
            }
            return GetAccount(id);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
