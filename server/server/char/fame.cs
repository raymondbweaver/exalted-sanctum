using System;
using System.Collections.Specialized;
using System.IO;
using System.Net;
using System.Web;
using db;
using Char = db.Char;
using MySqlConnector;

namespace server.@char
{
    [HttpUrlRequest("/char/fame")]
    internal class fame : RequestHandler
    {
        protected override void HandleRequest()
        {
            int accountId, charId;
            if (!int.TryParse(NameValueCollection["accountId"], out accountId) || accountId <= 0 || !int.TryParse(NameValueCollection["charId"], out charId) || charId <= 0)
            { WriteError("Invalid character reference."); return; }
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                Account acc = db.GetAccount(accountId);
                if (acc == null) { WriteError("Account not found."); return; }
                Char chr = db.LoadCharacter(acc, charId);
                if (chr != null && !chr.Dead) { WriteError("Death record not found."); return; }

                int time, creditedTotal, baseFame;
                string killer, savedBonuses;
                using (var cmd = db.CreateQuery())
                {
                    cmd.CommandText = @"SELECT time, killer, totalFame, fame, bonuses FROM death WHERE accId=@accId AND chrId=@charId;";
                    cmd.Parameters.AddWithValue("@accId", accountId);
                    cmd.Parameters.AddWithValue("@charId", charId);
                    
                    using (MySqlDataReader rdr = cmd.ExecuteReader())
                    {
                        if (!rdr.Read()) { WriteError("Death record not found."); return; }
                        creditedTotal = rdr.GetInt32("totalFame"); baseFame = rdr.GetInt32("fame");
                        time = Database.DateTimeToUnixTimestamp(rdr.GetDateTime("time"));
                        killer = rdr.GetString("killer");
                        savedBonuses = rdr.IsDBNull(rdr.GetOrdinal("bonuses")) ? null : rdr.GetString("bonuses");
                        rdr.Close();
                    }
                }

                if (chr == null)
                {
                    Write(new System.Xml.Linq.XElement("Fame", new System.Xml.Linq.XElement("BaseFame",baseFame), new System.Xml.Linq.XElement("TotalFame",creditedTotal), new System.Xml.Linq.XElement("SnapshotMissing",true)).ToString());
                    return;
                }
                var earned = FameStats.DecodeBonuses(savedBonuses);
                if (earned == null)
                {
                    earned = new System.Collections.Generic.List<FameStats.Earned>();
                    if (creditedTotal != baseFame)
                        earned.Add(new FameStats.Earned { Name = "Bonuses", Description = "Earned under the rules of the time; the list was not saved.", Fame = creditedTotal - baseFame });
                }
                using (var wtr = new StreamWriter(Output))
                    wtr.Write(chr.FameStats.Serialize(Program.GameData, acc, chr, time, killer, creditedTotal, earned));
            }
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
