using System.Linq;
using db;
using MySql.Data.MySqlClient;

namespace server.@char
{
    [HttpUrlRequest("/char/stats")]
    internal class stats : RequestHandler
    {
        protected override void HandleRequest()
        {
            int charId;
            if (!int.TryParse(NameValueCollection["charId"], out charId) || charId <= 0) { WriteError("Invalid character."); return; }
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                var account = ResolveAccount(db);
                if (account == null) { WriteError("Please sign in again."); return; }
                var chr = db.LoadCharacter(account, charId);
                if (chr == null) { WriteError("Character not found."); return; }
                long created = 0;
                using (var command = db.CreateQuery())
                {
                    command.CommandText = "SELECT UNIX_TIMESTAMP(createTime) FROM characters WHERE accId=@accId AND charId=@charId";
                    command.Parameters.AddWithValue("@accId", account.AccountId);
                    command.Parameters.AddWithValue("@charId", charId);
                    var value = command.ExecuteScalar();
                    if (value != null && value != System.DBNull.Value) created = System.Convert.ToInt64(value);
                }
                var s = chr.FameStats;
                var xml = new System.Text.StringBuilder("<CharStats created=\"" + created + "\">");
                foreach (var stat in Program.GameData.PlayerStats)
                    if (stat.DungeonId.Length == 0)
                        xml.Append("<Stat id=\"" + Esc(stat.Id) + "\" name=\"" + Esc(stat.DisplayName) + "\">" + s.Get(stat.Index) + "</Stat>");
                foreach (var stat in Program.GameData.PlayerStats.Where(d => d.DungeonId.Length > 0).OrderBy(d => d.DungeonId, System.StringComparer.OrdinalIgnoreCase))
                    xml.Append("<Dungeon id=\"" + Esc(stat.Id) + "\" name=\"" + Esc(stat.PortalName.Length > 0 ? stat.PortalName : stat.DungeonId) + "\" dungeon=\"" + Esc(stat.DungeonId)
                        + "\" portal=\"" + Esc(stat.Portal) + "\">" + s.Get(stat.Index) + "</Dungeon>");
                using (var best = db.CreateQuery())
                {
                    best.CommandText = "SELECT COALESCE(MAX(totalFame), 0) FROM death;";
                    s.RealmBestFame = System.Convert.ToInt32(best.ExecuteScalar());
                }
                int fameOnDeath = s.CalculateTotal(Program.GameData, chr, chr.CurrentFame);
                xml.Insert(xml.ToString().IndexOf('>'), " fameOnDeath=\"" + fameOnDeath + "\"");
                foreach (var b in s.AllBonuses(Program.GameData, chr, chr.CurrentFame))
                    xml.Append("<Bonus group=\"" + Esc(b.Group) + "\" category=\"" + Esc(b.Category) + "\" name=\"" + Esc(b.Name) + "\" desc=\"" + Esc(b.Description)
                        + "\" earned=\"" + (b.Earned ? "1" : "0") + "\" value=\"" + b.Value + "\" needed=\"" + b.Needed + "\">" + b.Fame + "</Bonus>");
                foreach (var b in s.Bonuses(Program.GameData, chr, chr.CurrentFame).Where(b => b.Group.Length == 0))
                    xml.Append("<Bonus group=\"\" category=\"\" name=\"" + Esc(b.Name) + "\" desc=\"" + Esc(b.Description) + "\" earned=\"1\" value=\"1\" needed=\"1\">" + b.Fame + "</Bonus>");
                Write(xml.Append("</CharStats>").ToString());
            }
        }

        static string Esc(string s) { return System.Security.SecurityElement.Escape(s); }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
