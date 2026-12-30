using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Xml.Linq;

namespace ExaltedSanctum.Protocol
{
    public sealed class CharacterInfo
    {
        public int Id;
        public int ObjectType;
        public int Level;
        public bool Dead;
        public int DeathFame, DeathTime;
        public int LastSeen;
        public bool Seasonal;
        public int BloodRitual;
        public string Killer = "";
        public int Fame;
        public int Tex1, Tex2, Skin = -1;
        public int[] Equipment = new int[0];
        public int MaxHp, MaxMp, Att, Def, Spd, Dex, Vit, Wis;
        public int PetId, PetSkin;
    }

    public sealed class ServerInfo
    {
        public string Name, Dns;
        public int Usage;
    }

    public sealed class GuildMemberInfo
    {
        public string Name;
        public int Rank, Fame;
        public int ObjectType, Tex1, Tex2, Skin = -1;
        public bool Online;
        public DateTime LastLogin = DateTime.MinValue;
    }

    public sealed class GuildInfo
    {
        public string Name;
        public int CurrentFame, TotalFame;
        public List<GuildMemberInfo> Members = new List<GuildMemberInfo>();
    }

    public sealed class FriendInfo
    {
        public string Name = "", Server = "", Note = "";
        public int AccountId;
        public bool Online;
        public DateTime LastLogin = DateTime.MinValue;
        public int ObjectType, Level;
    }

    public sealed class CharStatsInfo
    {
        public long Created;
        public int FameOnDeath;
        public List<CharBonusRow> Bonuses = new List<CharBonusRow>();
        public List<CharStatRow> Stats = new List<CharStatRow>();
        public List<CharStatRow> Dungeons = new List<CharStatRow>();
        public int Value(string id) { foreach (var s in Stats) if (s.Id == id) return s.Value; return 0; }
    }

    public sealed class CharBonusRow { public string Group, Category, Name, Description; public int Fame, Value, Needed = 1; public bool Earned = true; }

    public sealed class CharStatRow { public string Id, Name, Dungeon = "", Portal = ""; public int Value; }

    public sealed class ClassHistoryInfo { public int ObjectType, BestLevel, BestFame; }
    public sealed class NewsInfo { public string Icon, Title, Text, Link; public int Date; }

    public sealed class AccountInfo
    {
        public int Fame, TotalFame;
        public List<ClassHistoryInfo> ClassHistory = new List<ClassHistoryInfo>();
        public Dictionary<string, string> ClassAvailability = new Dictionary<string, string>(StringComparer.Ordinal);
        public List<NewsInfo> News = new List<NewsInfo>();
        public int AccountId;
        public string Name;
        public bool Admin;
        public int Rank;
        public bool Staff;
        public bool NameChosen;
        public int Credits;
        public int TutorialStage;
        public List<int> OwnedSkins = new List<int>();
        public int MaxChars;
        public int NextCharId, ActiveCharacterId;
        public string RunningSeason = "";
        public int FreeCharacterSlots(int currentCharId = 0)
        {
            var alive = new HashSet<int>();
            foreach (var character in Characters) if (!character.Dead && character.Id > 0) alive.Add(character.Id);
            if (currentCharId <= 0) currentCharId = ActiveCharacterId;
            if (currentCharId > 0) alive.Add(currentCharId);
            return Math.Max(0, MaxChars - alive.Count);
        }
        public List<CharacterInfo> Characters = new List<CharacterInfo>();
        public List<ServerInfo> Servers = new List<ServerInfo>();
    }

    public sealed class FameBonusInfo { public string Id, Description; public int Amount; }

    public sealed class LegendInfo
    {
        public int AccountId, CharId, Rank, ObjectType, Level, Tex1, Tex2, Skin, TotalFame, DeathTime;
        public string Name, Killer;
        public int[] Equipment = new int[0];
    }

    public sealed class FameDetails
    {
        public int BaseFame, TotalFame;
        public bool SnapshotMissing;
        public List<FameBonusInfo> Bonuses = new List<FameBonusInfo>();
    }

    public sealed class AccountApi
    {
        private readonly string baseUrl;
        private readonly PlatformSession session;
        private readonly System.Net.Security.RemoteCertificateValidationCallback validator;
        public int TimeoutMs = 10000;
        public int MinBytesPerSecond = 50000;
        public const int MaxTimeoutMs = 600000;
        public Action<long, long> Progress;

        public static int TimeoutFor(int baseMs, long bodyBytes, int minBytesPerSecond)
        {
            long scaled = minBytesPerSecond > 0 ? bodyBytes * 1000L / minBytesPerSecond : 0;
            return (int)Math.Min(MaxTimeoutMs, Math.Max(baseMs, scaled));
        }

        public AccountApi(string host, int port)
        {
            var where = ServerAddress.Of(host);
            baseUrl = where.Secure ? "https://" + where.Host + ":" + where.HttpsPort : "http://" + where.Host + ":" + port;
        }

        public AccountApi(string host, int port, PlatformSession session) : this(host, port) { this.session = session; }

        public AccountApi(string host, int port, bool secure, System.Net.Security.RemoteCertificateValidationCallback validator, PlatformSession session)
        {
            baseUrl = (secure ? "https://" : "http://") + host + ":" + port;
            this.validator = validator;
            this.session = session;
        }

        public string Post(string path, IDictionary<string, string> form)
        {
            if (session != null) form = form.Where(kv => kv.Key != "password").ToDictionary(kv => kv.Key, kv => kv.Value);
            var body = Encoding.UTF8.GetBytes(string.Join("&", form.Select(kv => Uri.EscapeDataString(kv.Key) + "=" + Uri.EscapeDataString(kv.Value ?? ""))));
            if (HttpHook.Send != null) return HookedPost(path, body);
            var req = (HttpWebRequest)WebRequest.Create(baseUrl + path);
            if (validator != null) req.ServerCertificateValidationCallback = validator;
            req.Method = "POST";
            if (session != null) req.Headers[HttpRequestHeader.Authorization] = "Bearer " + session.AccessToken;
            req.ContentType = "application/x-www-form-urlencoded";
            req.ContentLength = body.Length;
            int timeout = TimeoutFor(TimeoutMs, body.Length, MinBytesPerSecond);
            req.Timeout = req.ReadWriteTimeout = timeout;
            long sent = 0;
            try
            {
                if (Progress != null) req.AllowWriteStreamBuffering = false;
                using (var s = req.GetRequestStream())
                {
                    for (int at = 0; at < body.Length; at += 32768)
                    {
                        int n = Math.Min(32768, body.Length - at);
                        s.Write(body, at, n);
                        sent += n;
                        if (Progress != null) Progress(sent, body.Length);
                    }
                }
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var rdr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    return rdr.ReadToEnd();
            }
            catch (WebException ex) when (ex.Status == WebExceptionStatus.Timeout)
            {
                throw new IOException(sent < body.Length
                    ? "The upload stalled after " + sent / 1024 + " of " + body.Length / 1024 + " KB (no progress for " + timeout / 1000 + " s). Check the connection and save again."
                    : "The server did not answer within " + timeout / 1000 + " s after the upload (" + body.Length / 1024 + " KB). The map may or may not have been saved; open the list to see.", ex);
            }
        }

        private string HookedPost(string path, byte[] body)
        {
            int timeout = TimeoutFor(TimeoutMs, body.Length, MinBytesPerSecond);
            var reply = HttpHook.Send(new HttpCall
            {
                Method = "POST", Url = baseUrl + path, ContentType = "application/x-www-form-urlencoded", Body = body, TimeoutMs = timeout,
                Bearer = session != null ? session.AccessToken : null
            });
            if (reply.Status == 200)
            {
                if (Progress != null) Progress(body.Length, body.Length);
                if (reply.Body == null) return "";
                using (var rdr = new StreamReader(new MemoryStream(reply.Body), Encoding.UTF8)) return rdr.ReadToEnd();
            }
            if (reply.TimedOut)
                throw new IOException("The server did not answer within " + timeout / 1000 + " s (" + body.Length / 1024 + " KB sent or being sent). If this was a map save, open the list to see whether it was saved.");
            throw new IOException(reply.Status == 0 ? "The account service at " + baseUrl + " did not answer (" + (reply.Error ?? "no reply") + ")."
                : "The account service answered " + reply.Status + " for " + path + ".");
        }

        public string Register(string guid, string newName, string newPassword, string email)
        {
            var xml = Post("/account/register", new Dictionary<string, string>
            {
                { "guid", guid }, { "newGUID", newName }, { "newPassword", newPassword }, { "email", email }
            });
            return ParseError(xml);
        }

        public string SetName(string guid, string password, string name)
        {
            var xml = Post("/account/setName", new Dictionary<string, string> { { "guid", guid }, { "password", password }, { "name", name } });
            return ParseError(xml);
        }

        public string PurchaseCharSlot(string guid, string password)
        {
            var xml = Post("/account/purchaseCharSlot", new Dictionary<string, string> { { "guid", guid }, { "password", password } });
            return ParseError(xml);
        }

        public string DeleteCharacter(string guid, int charId)
        {
            return ParseError(Post("/char/delete", new Dictionary<string, string> { { "guid", guid }, { "charId", charId.ToString(System.Globalization.CultureInfo.InvariantCulture) } }));
        }

        public static int NextSlotPrice(int maxChars) { return maxChars < 10 ? maxChars * 100 : 1000; }

        public AccountInfo ListCharacters(string guid, string password)
        {
            var xml = Post("/char/list", new Dictionary<string, string> { { "guid", guid }, { "password", password } });
            RequireSuccess(xml);
            return ParseChars(xml);
        }

        public FameDetails GetFame(int accountId, int charId)
        {
            var xml = Post("/char/fame", new Dictionary<string, string> { { "accountId", accountId.ToString() }, { "charId", charId.ToString() } });
            RequireSuccess(xml);
            var root = XDocument.Parse(xml).Root;
            var d = new FameDetails { BaseFame = ElemInt(root, "BaseFame"), TotalFame = ElemInt(root, "TotalFame"), SnapshotMissing = string.Equals((string)root.Element("SnapshotMissing"), "true", StringComparison.OrdinalIgnoreCase) };
            foreach (var b in root.Elements("Bonus"))
            {
                int amount; int.TryParse((string)b, out amount);
                d.Bonuses.Add(new FameBonusInfo { Id = (string)b.Attribute("id") ?? "", Description = (string)b.Attribute("desc") ?? "", Amount = amount });
            }
            return d;
        }

        public CharStatsInfo GetCharStats(string guid, string password, int charId)
        {
            var xml = Post("/char/stats", new Dictionary<string, string> { { "guid", guid }, { "password", password }, { "charId", charId.ToString() } });
            RequireSuccess(xml);
            var root = XDocument.Parse(xml).Root;
            long created; long.TryParse((string)root.Attribute("created"), out created);
            var info = new CharStatsInfo { Created = created };
            int onDeath; int.TryParse((string)root.Attribute("fameOnDeath"), out onDeath); info.FameOnDeath = onDeath;
            foreach (var e in root.Elements())
            {
                int value; int.TryParse(e.Value, out value);
                if (e.Name == "Bonus")
                {
                    int have, need;
                    int.TryParse((string)e.Attribute("value"), out have);
                    if (!int.TryParse((string)e.Attribute("needed"), out need) || need <= 0) need = 1;
                    info.Bonuses.Add(new CharBonusRow { Group = (string)e.Attribute("group") ?? "", Category = (string)e.Attribute("category") ?? "", Name = (string)e.Attribute("name") ?? "", Description = (string)e.Attribute("desc") ?? "", Fame = value,
                        Earned = (string)e.Attribute("earned") != "0", Value = have, Needed = need });
                    continue;
                }
                var row = new CharStatRow { Id = (string)e.Attribute("id") ?? "", Name = (string)e.Attribute("name") ?? "", Value = value,
                    Dungeon = (string)e.Attribute("dungeon") ?? (string)e.Attribute("name") ?? "", Portal = (string)e.Attribute("portal") ?? "" };
                if (e.Name == "Stat") info.Stats.Add(row);
                else if (e.Name == "Dungeon") info.Dungeons.Add(row);
            }
            return info;
        }

        public Dictionary<int, int[]> GetExaltationLevels(string guid, string password, Dictionary<int, int[]> completions = null)
        {
            var xml = Post("/char/exaltations", new Dictionary<string, string> { { "guid", guid }, { "password", password } });
            RequireSuccess(xml);
            var levels = new Dictionary<int, int[]>();
            foreach (var e in XDocument.Parse(xml).Root.Elements("Class"))
            {
                int type;
                if (!int.TryParse((string)e.Attribute("type"), out type)) continue;
                var l = new int[Exaltation.StatCount];
                var parts = e.Value.Split(',');
                for (int i = 0; i < l.Length && i < parts.Length; i++) int.TryParse(parts[i], out l[i]);
                levels[type] = l;
                if (completions == null) continue;
                var c = new int[Exaltation.StatCount];
                var counts = ((string)e.Attribute("completions") ?? "").Split(',');
                for (int i = 0; i < c.Length && i < counts.Length; i++) int.TryParse(counts[i], out c[i]);
                completions[type] = c;
            }
            return levels;
        }

        public List<LegendInfo> GetLegends(string timespan, int accountId = 0, int charId = 0)
        {
            var form = new Dictionary<string, string> { { "timespan", timespan } };
            if (accountId > 0) { form.Add("accountId", accountId.ToString()); form.Add("charId", charId.ToString()); }
            return ParseLegends(Post("/fame/list", form));
        }

        public static List<LegendInfo> ParseLegends(string xml)
        {
            RequireSuccess(xml);
            var root = XDocument.Parse(xml).Root;
            if (root.Name != "FameList") throw new InvalidDataException("Invalid Legends response.");
            var result = new List<LegendInfo>(); int rank = 0;
            foreach (var row in root.Elements())
            {
                if (row.Name != "FameListElem" && row.Name != "MyFameListElem") continue;
                var equipment = ((string)row.Element("Equipment") ?? "").Split(',').Where(v => v.Trim().Length > 0).Select(v => { int item; return int.TryParse(v.Trim(), out item) ? item : -1; }).ToArray();
                result.Add(new LegendInfo { AccountId = AttrInt(row, "accountId"), CharId = AttrInt(row, "charId"), Rank = row.Name == "FameListElem" ? ++rank : -1,
                    Name = (string)row.Element("Name") ?? "Unknown", ObjectType = ElemInt(row,"ObjectType"), Level = ElemInt(row,"Level"), Tex1 = ElemInt(row,"Tex1"), Tex2 = ElemInt(row,"Tex2"), Skin = row.Element("Skin") == null ? -1 : ElemInt(row,"Skin"),
                    Equipment = equipment, TotalFame = ElemInt(row,"TotalFame"), DeathTime = ElemInt(row,"DeathTime"), Killer = (string)row.Element("Killer") ?? "Unknown" });
            }
            return result;
        }

        public string GetGuildBoard(string guid, string password)
        {
            var text = Post("/guild/getBoard", new Dictionary<string, string> { { "guid", guid }, { "password", password } });
            ThrowOnError(text);
            return text;
        }

        public string SetGuildBoard(string guid, string password, string board)
        {
            var text = Post("/guild/setBoard", new Dictionary<string, string> { { "guid", guid }, { "password", password }, { "board", board } });
            ThrowOnError(text);
            return text;
        }

        public GuildInfo ListGuildMembers(string guid, string password, int num, int offset)
        {
            var xml = Post("/guild/listMembers", new Dictionary<string, string> { { "guid", guid }, { "password", password }, { "num", num.ToString() }, { "offset", offset.ToString() } });
            ThrowOnError(xml);
            return ParseGuild(xml);
        }

        public static GuildInfo ParseGuild(string xml)
        {
            var root = XDocument.Parse(xml).Root;
            var g = new GuildInfo { Name = (string)root.Attribute("name") ?? "", CurrentFame = ElemInt(root, "CurrentFame"), TotalFame = ElemInt(root, "TotalFame") };
            foreach (var m in root.Elements("Member"))
                g.Members.Add(new GuildMemberInfo { Name = (string)m.Element("Name") ?? "", Rank = ElemInt(m, "Rank"), Fame = ElemInt(m, "Fame"),
                    ObjectType = ElemInt(m, "ObjectType"), Tex1 = ElemInt(m, "Tex1"), Tex2 = ElemInt(m, "Tex2"), Skin = m.Element("Skin") != null ? ElemInt(m, "Skin") : -1,
                    Online = m.Element("Online") != null, LastLogin = LastLoginOf(m) });
            return g;
        }

        public List<FriendInfo> GetFriends(string guid, string password)
        {
            return ParseFriends(Post("/friends/getList", new Dictionary<string, string> { { "guid", guid }, { "password", password } }));
        }

        public List<FriendInfo> GetFriendRequests(string guid, string password)
        {
            return ParseFriends(Post("/friends/getRequests", new Dictionary<string, string> { { "guid", guid }, { "password", password } }));
        }

        public string FriendAction(string guid, string password, string action, string targetName)
        {
            return ParseError(Post("/friends/" + action, new Dictionary<string, string> { { "guid", guid }, { "password", password }, { "targetName", targetName } }));
        }

        public string SetFriendNote(string guid, string password, string targetName, string note)
        {
            return ParseError(Post("/friends/setNote", new Dictionary<string, string> { { "guid", guid }, { "password", password }, { "targetName", targetName }, { "noteContent", note } }));
        }

        public static List<FriendInfo> ParseFriends(string xml)
        {
            ThrowOnError(xml);
            var list = new List<FriendInfo>();
            var root = XDocument.Parse(xml).Root;
            var notes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var notesEl = root.Element("Notes");
            if (notesEl != null)
                foreach (var n in notesEl.Elements("Note"))
                {
                    string id = (string)n.Attribute("id");
                    if (id != null) notes[id] = n.Value;
                }
            foreach (var a in root.Elements("Account"))
            {
                var online = a.Element("Online");
                var character = a.Element("Character");
                var f = new FriendInfo { Name = (string)a.Element("Name") ?? "", AccountId = ElemInt(a, "AccountId"), Online = online != null,
                    Server = online != null ? online.Value : "" };
                if (character != null) { f.ObjectType = ElemInt(character, "ObjectType"); f.Level = ElemInt(character, "Level"); }
                f.LastLogin = LastLoginOf(a);
                string note;
                if (notes.TryGetValue(f.Name, out note)) f.Note = note;
                list.Add(f);
            }
            return list;
        }

        static DateTime LastLoginOf(XElement e)
        {
            string last = (string)e.Element("LastLogin");
            DateTime when;
            if (last != null && last.Length >= 19 && DateTime.TryParseExact(last.Substring(0, 19), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out when))
                return when;
            return DateTime.MinValue;
        }

        private static void RequireSuccess(string xml)
        {
            var error = ParseError(xml);
            if (error != null) throw new InvalidOperationException(error);
        }

        private static void ThrowOnError(string reply)
        {
            if (reply != null && reply.TrimStart().StartsWith("<Error>")) throw new InvalidOperationException(ParseError(reply));
        }

        public static string ParseError(string xml)
        {
            if (string.IsNullOrWhiteSpace(xml)) return "Empty reply from the server";
            var t = xml.TrimStart();
            if (t.StartsWith("<Success")) return null;
            if (t.StartsWith("<Error>"))
            {
                var inner = t.Substring(7);
                var end = inner.IndexOf("</Error>", StringComparison.Ordinal);
                if (end >= 0) inner = inner.Substring(0, end);
                var line = inner.Split('\n')[0].Trim();
                return line.Length > 0 ? line : "Server error";
            }
            return null;
        }

        public static AccountInfo ParseChars(string xml)
        {
            var root = XDocument.Parse(xml).Root;
            var info = new AccountInfo
            {
                MaxChars = AttrInt(root, "maxNumChars"),
                NextCharId = AttrInt(root, "nextCharId"),
                ActiveCharacterId = ElemInt(root, "ActiveCharacterId"),
                RunningSeason = (string)root.Element("RunningSeason") ?? ""
            };
            var acc = root.Element("Account");
            if (acc != null)
            {
                info.AccountId = ElemInt(acc, "AccountId");
                info.Name = (string)acc.Element("Name");
                info.Admin = acc.Element("Admin") != null;
                info.Rank = ElemInt(acc, "Rank");
                info.Staff = acc.Element("Staff") != null;
                info.NameChosen = acc.Element("NameChosen") != null;
                info.Credits = ElemInt(acc, "Credits");
                info.TutorialStage = ElemInt(acc, "TutorialStage");
                foreach (var part in ((string)acc.Element("OwnedSkins") ?? "").Split(','))
                { int v; if (int.TryParse(part.Trim(), out v)) info.OwnedSkins.Add(v); }
                var stats = acc.Element("Stats");
                if (stats != null)
                {
                    info.Fame = ElemInt(stats, "Fame"); info.TotalFame = ElemInt(stats, "TotalFame");
                    foreach (var state in stats.Elements("ClassStats"))
                        info.ClassHistory.Add(new ClassHistoryInfo { ObjectType = AttrInt(state, "objectType"), BestLevel = ElemInt(state, "BestLevel"), BestFame = ElemInt(state, "BestFame") });
                }
            }
            foreach (var c in root.Elements("Char"))
            {
                var eq = new List<int>();
                foreach (var part in ((string)c.Element("Equipment") ?? "").Split(','))
                { int v; eq.Add(int.TryParse(part.Trim(), out v) ? v : -1); }
                info.Characters.Add(new CharacterInfo
                {
                    Id = AttrInt(c, "id"),
                    ObjectType = ElemInt(c, "ObjectType"),
                    Level = ElemInt(c, "Level"),
                    LastSeen = ElemInt(c, "LastSeen"),
                    Dead = string.Equals((string)c.Element("Dead"), "true", StringComparison.OrdinalIgnoreCase),
                    Fame = ElemInt(c, "CurrentFame"), BloodRitual = ElemInt(c, "BloodRitualActive"),
                    DeathFame = ElemInt(c, "DeathFame"), DeathTime = ElemInt(c,"DeathTime"), Killer = (string)c.Element("Killer") ?? "",
                    Tex1 = ElemInt(c, "Tex1"), Tex2 = ElemInt(c, "Tex2"), Skin = c.Element("Skin") != null ? ElemInt(c, "Skin") : -1,
                    Equipment = eq.ToArray(),
                    MaxHp = ElemInt(c, "MaxHitPoints"), MaxMp = ElemInt(c, "MaxMagicPoints"),
                    Att = ElemInt(c, "Attack"), Def = ElemInt(c, "Defense"), Spd = ElemInt(c, "Speed"), Dex = ElemInt(c, "Dexterity"),
                    Vit = ElemInt(c, "HpRegen"), Wis = ElemInt(c, "MpRegen"),
                    Seasonal = string.Equals((string)c.Element("Seasonal"), "true", StringComparison.OrdinalIgnoreCase),
                    PetId = ElemInt(c, "PetId"), PetSkin = ElemInt(c, "PetSkin")
                });
            }
            var availability = root.Element("ClassAvailabilityList");
            if (availability != null)
                foreach (var item in availability.Elements("ClassAvailability"))
                {
                    var id = (string)item.Attribute("id");
                    if (!string.IsNullOrEmpty(id)) info.ClassAvailability[id] = item.Value;
                }
            var news = root.Element("News");
            if (news != null)
                foreach (var item in news.Elements("Item"))
                    info.News.Add(new NewsInfo { Icon = (string)item.Element("Icon") ?? "", Title = (string)item.Element("Title") ?? "", Text = (string)item.Element("TagLine") ?? "", Link = (string)item.Element("Link") ?? "", Date = ElemInt(item,"Date") });
            var servers = root.Element("Servers");
            if (servers != null)
                foreach (var s in servers.Elements("Server"))
                    info.Servers.Add(new ServerInfo { Name = (string)s.Element("Name"), Dns = (string)s.Element("DNS"), Usage = ElemInt(s, "Usage") });
            return info;
        }

        private static int AttrInt(XElement e, string name)
        {
            int v; var a = e.Attribute(name);
            return a != null && int.TryParse(a.Value, out v) ? v : 0;
        }

        private static int ElemInt(XElement e, string name)
        {
            int v; var c = e.Element(name);
            return c != null && int.TryParse(c.Value, out v) ? v : 0;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
