using ExaltedSanctum.Authentication;

namespace db
{
    public partial class Database
    {
        public bool ChangePassword(string username, string currentPassword, string newPassword)
        {
            if (string.IsNullOrEmpty(username) || username.Length > 21 || !PasswordHash.Acceptable(newPassword)) return false;
            using (var transaction = con.BeginTransaction())
            using (var cmd = CreateQuery())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = "SELECT id,password FROM accounts WHERE uuid=@username AND banned=FALSE AND guest=FALSE AND rank BETWEEN 0 AND 7 ORDER BY id LIMIT 1 FOR UPDATE";
                cmd.Parameters.AddWithValue("@username", username);
                int id;
                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read() || !PasswordHash.Verify(reader.GetString("password"), currentPassword)) return false;
                    id = reader.GetInt32("id");
                }
                cmd.CommandText = "UPDATE accounts SET password=@hash WHERE id=@id";
                cmd.Parameters.AddWithValue("@hash", PasswordHash.Create(newPassword));
                cmd.Parameters.AddWithValue("@id", id);
                if (cmd.ExecuteNonQuery() != 1) return false;
                cmd.CommandText = "DELETE FROM platform_credentials WHERE account_id=@id";
                cmd.ExecuteNonQuery();
                transaction.Commit();
                return true;
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
