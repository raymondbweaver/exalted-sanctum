using db;
using MySql.Data.MySqlClient;

namespace server.@char
{
    [HttpUrlRequest("/char/delete")]
    internal class delete : RequestHandler
    {
        protected override void HandleRequest()
        {
            if (ListenerContext.Request.HttpMethod != "POST") { ListenerContext.Response.StatusCode = 405; WriteError("Use POST to delete a character."); return; }
            int charId;
            if (!int.TryParse(NameValueCollection["charId"], out charId) || charId <= 0) { WriteError("Invalid character."); return; }
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                var account = ResolveAccount(db);
                if (account == null) { WriteError("Please sign in again."); return; }
                if (!CheckAccount(account, db, false)) return;
                using (var transaction = db.con.BeginTransaction())
                using (var command = db.CreateQuery())
                {
                    command.Transaction = transaction;
                    command.CommandText = "SELECT IF(accountInUse=0,0,COALESCE(activeCharacterId,-1)) FROM accounts WHERE id=@id FOR UPDATE";
                    command.Parameters.AddWithValue("@id", account.AccountId);
                    int active = System.Convert.ToInt32(command.ExecuteScalar());
                    if (active == -1 || active == charId) { WriteError("Switch to another character before deleting this one."); return; }
                    command.CommandText = "DELETE FROM characters WHERE accId=@id AND charId=@charId AND dead=FALSE";
                    command.Parameters.AddWithValue("@charId", charId);
                    if (command.ExecuteNonQuery() != 1) { WriteError("Character not found. Refresh your character list."); return; }
                    command.CommandText = "INSERT INTO character_deletions(account_id,character_id,deleted_at) VALUES(@id,@charId,UTC_TIMESTAMP(6))";
                    command.ExecuteNonQuery();
                    transaction.Commit();
                    Write("<Success />");
                }
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
