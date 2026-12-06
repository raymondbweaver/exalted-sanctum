using System;
using System.Xml.Linq;
using db;
using MySql.Data.MySqlClient;

namespace server.fame
{
    [HttpUrlRequest("/fame/list")]
    internal class list : RequestHandler
    {
        protected override void HandleRequest()
        {
            string span = NameValueCollection["timespan"];
            if (span != "week" && span != "month" && span != "all") { WriteError("Invalid fame list."); return; }
            int accountId = 0, charId = 0;
            if ((NameValueCollection["accountId"] != null && (!int.TryParse(NameValueCollection["accountId"], out accountId) || accountId <= 0)) ||
                (NameValueCollection["charId"] != null && (!int.TryParse(NameValueCollection["charId"], out charId) || charId < 0)))
            { WriteError("Invalid character reference."); return; }
            string period = span == "all" ? "TRUE" : "time >= DATE_SUB(UTC_TIMESTAMP(), INTERVAL 1 " + (span == "week" ? "WEEK" : "MONTH") + ")";
            var root = new XElement("FameList", new XAttribute("timespan", span));
            using (var database = new Database(Program.Settings.GetValue("conn")))
            {
                Read(database, root, "FameListElem", "SELECT * FROM death WHERE " + period + " ORDER BY totalFame DESC,time DESC,accId,chrId LIMIT 10", 0, 0);
                if (accountId > 0)
                    Read(database, root, "MyFameListElem", "SELECT * FROM death WHERE " + period + " AND accId=@id" + (charId > 0 ? " AND chrId=@char" : "") + " ORDER BY totalFame DESC,time DESC,accId,chrId LIMIT 1", accountId, charId);
            }
            Write(root.ToString());
        }

        private static bool HasLevel(MySqlDataReader reader)
        {
            for (int i = 0; i < reader.FieldCount; i++) if (reader.GetName(i) == "level") return true;
            return false;
        }

        private static void Read(Database database, XElement root, string element, string query, int accountId, int charId)
        {
            using (var command = database.CreateQuery())
            {
                command.CommandText = query;
                command.Parameters.AddWithValue("@id", accountId); command.Parameters.AddWithValue("@char", charId);
                using (var reader = command.ExecuteReader())
                    while (reader.Read())
                    {
                        int id = reader.GetInt32("accId"), character = reader.GetInt32("chrId");
                        if (element == "MyFameListElem" && System.Linq.Enumerable.Any(root.Elements("FameListElem"), e => (int)e.Attribute("accountId") == id && (int)e.Attribute("charId") == character)) continue;
                        root.Add(new XElement(element, new XAttribute("accountId", id), new XAttribute("charId", character),
                            new XElement("Name", reader.GetString("name")), new XElement("ObjectType", reader.GetInt32("charType")), new XElement("Level", HasLevel(reader) ? reader.GetInt32("level") : 0),
                            new XElement("Tex1", reader.GetInt32("tex1")), new XElement("Tex2", reader.GetInt32("tex2")), new XElement("Skin", reader.GetInt32("skin")),
                            new XElement("Equipment", reader.GetString("items")), new XElement("TotalFame", reader.GetInt32("totalFame")),
                            new XElement("DeathTime", Database.DateTimeToUnixTimestamp(reader.GetDateTime("time"))), new XElement("Killer", reader.GetString("killer"))));
                    }
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
