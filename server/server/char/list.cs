using System;
using System.Collections.Generic;
using db;
using Char = db.Char;
using MySqlConnector;

namespace server.@char
{
    [HttpUrlRequest("/char/list")]
    internal class list : RequestHandler
    {
        private List<ClassAvailabilityItem> GetClassAvailability(Account acc, Database db)
        {
            var classes = new string[19]
            {
                "Rogue",
                "Assassin",
                "Huntress",
                "Mystic",
                "Trickster",
                "Sorcerer",
                "Ninja",
                "Archer",
                "Wizard",
                "Priest",
                "Necromancer",
                "Warrior",
                "Knight",
                "Paladin",
                "Samurai",
                "Bard",
                "Summoner",
                "Kensei",
                "Druid"
            };

            var ret = new List<ClassAvailabilityItem>();
            var unrestricted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<ClassStats> history;
            {
                MySqlCommand cmd = db.CreateQuery();
                cmd.CommandText = "SELECT class, available FROM unlockedclasses WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                    while (rdr.Read())
                    {
                        string cls = rdr.GetString("class"), available = rdr.GetString("available");
                        ret.Add(new ClassAvailabilityItem { Class = cls, Restricted = available });
                        if (seen.Add(cls) && available == "unrestricted") unrestricted.Add(cls);
                    }
                if (ret.Count == 0 && acc.AccountId > 0)
                {
                    using (var insert = db.CreateQuery())
                    {
                        var values = new List<string>();
                        for (int i = 0; i < classes.Length; i++)
                        {
                            values.Add("(@accId, @class" + i + ", @available" + i + ")");
                            insert.Parameters.AddWithValue("@class" + i, classes[i]);
                            insert.Parameters.AddWithValue("@available" + i, classes[i] == "Wizard" || Database.NewAccountClassesUnlocked ? "unrestricted" : "restricted");
                        }
                        insert.CommandText = "INSERT INTO unlockedclasses(accId, class, available) VALUES " + string.Join(", ", values) + ";";
                        insert.Parameters.AddWithValue("@accId", acc.AccountId);
                        insert.ExecuteNonQuery();
                    }
                    foreach (string s in classes)
                    {
                        bool open = s == "Wizard" || Database.NewAccountClassesUnlocked;
                        ret.Add(new ClassAvailabilityItem { Class = s, Restricted = open ? "unrestricted" : "restricted" });
                        if (open) unrestricted.Add(s);
                    }
                }
                history = acc.Stats?.ClassStates ?? db.ReadClassStates(acc);
            }
            if (acc.AccountId == 0) unrestricted.Add("Wizard");
            ret.RemoveAll(c => Array.IndexOf(classes, c.Class) < 0);
            foreach (string s in classes)
                if (!ret.Exists(c => c.Class == s)) ret.Add(new ClassAvailabilityItem { Class = s });
            foreach (var item in ret)
            {
                ushort type;
                item.Restricted = Program.GameData.IdToObjectType.TryGetValue(item.Class, out type) && Database.IsClassAvailable(Program.GameData, type, unrestricted, history) ? "unrestricted" : "restricted";
            }
            return ret;
        }

        private List<ServerItem> GetServerList(bool isAdmin)
        {
            var ret = new List<ServerItem>();
            var num = Program.Settings.GetValue<int>("svrNum");
            for (int i = 0; i < num; i++)
            {
                string adr = Program.Settings.GetValue("svr" + i + "Adr");
                if (!isAdmin && Program.Settings.GetValue<bool>("svr" + i + "Admin", "false")) continue;
                ret.Add(new ServerItem
                {
                    Name = Program.Settings.GetValue("svr" + i + "Name"),
                    Lat = 52.23,
                    Long = 4.55,
                    DNS = adr,
                    Usage = 0,
                    AdminOnly = Program.Settings.GetValue<bool>("svr" + i + "Admin", isAdmin ? "true" : "false")
                });
            }
            return ret;
        }

        protected override void HandleRequest()
        {
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                Account acc = ResolveAccount(db);
                if (acc == null && !string.IsNullOrEmpty(ListenerContext.Request.Headers["Authorization"]))
                {
                    ListenerContext.Response.StatusCode = 401;
                    WriteError("Login expired. Please log in again.");
                    return;
                }

                var chrs = new Chars
                {
                    Characters = new List<Char>(),
                    NextCharId = 2,
                    MaxNumChars = 1,
                    Account = acc,
                    RunningSeason = SeasonClock.Current(db)?.Name,
                    Servers = acc == null ? new List<ServerItem>() : GetServerList(acc.Admin)
                };

                if (chrs.Account != null)
                {
                    if (!CheckAccount(acc)) return;

                    db.GetCharData(chrs.Account, chrs);
                    db.LoadCharacters(chrs.Account, chrs);
                }
                else
                {
                    chrs.Account = Database.CreateGuestAccount(GUID ?? "");
                }
                chrs.News = db.GetNews();

                chrs.ClassAvailabilityList = GetClassAvailability(chrs.Account, db);

                XmlResponse.Write(Output, chrs, chrs.GetType().Name, chrs.Namespaces);
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
