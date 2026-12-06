using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Web;
using System.Xml;
using System.Xml.Serialization;
using db;
using MySql.Data.MySqlClient;

namespace server.@char
{
    [HttpUrlRequest("/char/list")]
    internal class list : RequestHandler
    {
        private Lazy<List<ServerItem>> svrList;

        public list()
        {
            svrList = new Lazy<List<ServerItem>>(GetServerList, true);
        }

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

            if (acc == null)
            {
                return new List<ClassAvailabilityItem>
                {
                    new ClassAvailabilityItem {Class = "Rogue", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Assassin", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Huntress", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Mystic", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Trickster", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Sorcerer", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Ninja", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Archer", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Wizard", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Priest", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Necromancer", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Warrior", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Knight", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Paladin", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Samurai", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Bard", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Summoner", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Kensei", Restricted = "unrestricted"},
                    new ClassAvailabilityItem {Class = "Druid", Restricted = "unrestricted"},
                };
            }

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
                if (ret.Count == 0)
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
                history = db.ReadClassStates(acc);
            }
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

        public static bool Connected(string host, int port)
        {
            return true;
        }

        public static double CheckUsage(string host, int port)
        {
            return 0;
        }

        private static int WorldPort(int i)
        {
            string port;
            return Program.Settings.TryGetValue("svr" + i + "Port", out port) ? int.Parse(port) : 2050;
        }

        private List<ServerItem> GetServerList()
        {
            var ret = new List<ServerItem>();
            var num = Program.Settings.GetValue<int>("svrNum");
            for (int i = 0; i < num; i++)
            {
                if (Connected(Program.Settings.GetValue("svr" + i + "Adr"), WorldPort(i)))
                {
                    ret.Add(new ServerItem
                    {
                        Name = Program.Settings.GetValue("svr" + i + "Name"),
                        Lat = 52.23,
                        Long = 4.55,
                        DNS = Program.Settings.GetValue("svr" + i + "Adr", "127.0.0.1"),
                        Usage = CheckUsage(Program.Settings.GetValue("svr" + i + "Adr"), WorldPort(i)),
                        AdminOnly = Program.Settings.GetValue<bool>("svr" + i + "Admin", "false")
                    });
                }
            }
            return ret;
        }

        private List<ServerItem> GetServerList(bool isAdmin)
        {
            var ret = new List<ServerItem>();
            var num = Program.Settings.GetValue<int>("svrNum");
            for (int i = 0; i < num; i++)
            {
                if (Connected(Program.Settings.GetValue("svr" + i + "Adr"), WorldPort(i)))
                {
                    if (isAdmin)
                    {
                        ret.Add(new ServerItem
                        {
                            Name = Program.Settings.GetValue("svr" + i + "Name"),
                            Lat = 52.23,
                            Long = 4.55,
                            DNS = Program.Settings.GetValue("svr" + i + "Adr", "127.0.0.1"),
                            Usage = CheckUsage(Program.Settings.GetValue("svr" + i + "Adr"), WorldPort(i)),
                            AdminOnly = Program.Settings.GetValue<bool>("svr" + i + "Admin", "true")
                        });
                    }
                    if (!isAdmin && (Program.Settings.GetValue<bool>("svr" + i + "Admin") == false))
                    {
                        ret.Add(new ServerItem
                        {
                            Name = Program.Settings.GetValue("svr" + i + "Name"),
                            Lat = 52.23,
                            Long = 4.55,
                            DNS = Program.Settings.GetValue("svr" + i + "Adr", "127.0.0.1"),
                            Usage = CheckUsage(Program.Settings.GetValue("svr" + i + "Adr"), WorldPort(i)),
                            AdminOnly = Program.Settings.GetValue<bool>("svr" + i + "Admin", "false")
                        });
                    }
                }
            }
            return ret;
        }

        private List<ServerItem> NoServerList()
        {
            return new List<ServerItem>();
        }

        protected override void HandleRequest()
        {
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                Account acc = ResolveAccount(db);
                bool isGuest = acc == null;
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
                    Servers = isGuest ? NoServerList() : GetServerList(acc.Admin)
                };

                if (chrs.Account != null)
                {
                    if (!CheckAccount(acc, db, false)) return;

                    db.GetCharData(chrs.Account, chrs);
                    db.LoadCharacters(chrs.Account, chrs);
                    chrs.News = db.GetNews(Program.GameData, chrs.Account);

                }
                else
                {
                    chrs.Account = Database.CreateGuestAccount(GUID);
                    chrs.News = db.GetNews(Program.GameData, null);
                }

                chrs.ClassAvailabilityList = GetClassAvailability(chrs.Account, db);

                var ms = new MemoryStream();
                var serializer = new XmlSerializer(chrs.GetType(),
                    new XmlRootAttribute(chrs.GetType().Name) { Namespace = "" });

                    var xws = new XmlWriterSettings();
                    xws.OmitXmlDeclaration = true;
                    xws.Encoding = Encoding.UTF8;
                    XmlWriter xtw = XmlWriter.Create(Output, xws);
                    serializer.Serialize(xtw, chrs, chrs.Namespaces);
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
