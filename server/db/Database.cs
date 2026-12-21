using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using log4net;
using MySqlConnector;
using System.Data;
using System.Threading.Tasks;

namespace db
{
    public partial class Database : IDisposable
    {
        private static ILog log = LogManager.GetLogger(typeof(Database));
        public bool disposed = false;

        private static readonly string[] names =
        {
            "Darq", "Deyst", "Drac", "Drol",
            "Eango", "Eashy", "Eati", "Eendi", "Ehoni",
            "Gharr", "Iatho", "Iawa", "Idrae", "Iri", "Issz", "Itani",
            "Laen", "Lauk", "Lorz",
            "Oalei", "Odaru", "Oeti", "Orothi", "Oshyu",
            "Queq", "Radph", "Rayr", "Ril", "Rilr", "Risrr",
            "Saylt", "Scheev", "Sek", "Serl", "Seus",
            "Tal", "Tiar", "Uoro", "Urake", "Utanu",
            "Vorck", "Vorv", "Yangu", "Yimi", "Zhiar"
        };

        public static int NewAccountFame = 0;
        public const int NewAccountGold = 40;
        public static bool NewAccountClassesUnlocked = false;

        public readonly MySqlConnection con;

        public Database(string connStr)
        {
            con = new MySqlConnection(Pooled(connStr));
            try
            {
                con.Open();
                LimitLockWaits(LockWaitSeconds);
            }
            catch
            {
                con.Dispose();
                throw;
            }
        }

        public const int MaxPoolSize = 30;

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> pooled =
            new System.Collections.Concurrent.ConcurrentDictionary<string, string>();

        public static string Pooled(string connStr)
        {
            return pooled.GetOrAdd(connStr, s =>
            {
                var b = new MySqlConnectionStringBuilder(s);
                if (!b.Pooling || b.MaximumPoolSize > MaxPoolSize)
                {
                    b.Pooling = true;
                    b.MaximumPoolSize = MaxPoolSize;
                }
                if (b.MinimumPoolSize > b.MaximumPoolSize) b.MinimumPoolSize = 0;
                b.IgnoreCommandTransaction = true;
                return b.ConnectionString;
            });
        }

        public const int LockWaitSeconds = 10;

        public void LimitLockWaits(int seconds)
        {
            using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = "SET SESSION lock_wait_timeout=" + seconds + ", innodb_lock_wait_timeout=" + seconds + ";";
                cmd.ExecuteNonQuery();
            }
        }

        public void CheckConnection()
        {
            if (!con.Ping())
            {
                con.Open();
                LimitLockWaits(LockWaitSeconds);
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try { con.Dispose(); }
            catch (Exception e) { log.Warn("closing a database connection failed: " + e.Message); }
        }

        public string UppercaseFirst(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return string.Empty;
            }
            return char.ToUpper(s[0]) + s.Substring(1);
        }

        public MySqlCommand CreateQuery()
        {
            return con.CreateCommand();
        }

        public MySqlTransaction BeginTransaction()
        {
            return con.BeginTransaction();
        }

        public static int DateTimeToUnixTimestamp(DateTime dateTime)
        {
            return (int)(dateTime - new DateTime(1970, 1, 1).ToLocalTime()).TotalSeconds;
        }

        public string GetAcc(string uuid, string password)
        {
            string ret;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT email WHERE uuid=@uuid AND password=@pass LIMIT 1";
                cmd.Parameters.AddWithValue("@uuid", uuid);
                cmd.Parameters.AddWithValue("@pass", password);
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.HasRows)
                        ret = "";
                    else
                    {
                        rdr.Read();
                        ret = rdr.GetString("email");
                    }
                }
            }
            return ret;
        }

        public void InsertEmail(string uuid, string password, string hash)
        {
            if (string.IsNullOrEmpty(uuid) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(hash)) return;

            using (var cmd = CreateQuery())
            {
                cmd.CommandText = @"INSERT INTO emails(accId, name, email, accessKey)
VALUES(@accId, @name, @email, @accessKey) 
ON DUPLICATE KEY UPDATE 
accessKey = @accessKey;";
                cmd.Parameters.AddWithValue("@accId", GetAccInfo(uuid, 1));
                cmd.Parameters.AddWithValue("@name", uuid);
                cmd.Parameters.AddWithValue("@email", GetAccInfo(uuid, 3));
                cmd.Parameters.AddWithValue("@accessKey", hash);

                cmd.ExecuteNonQuery();
            }
            return;
        }

        public string GetAccInfo(string guid, int type)
        {
            string info = "";
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT id, name, email FROM accounts WHERE uuid=@uuid LIMIT 1";
                cmd.Parameters.AddWithValue("@uuid", guid);
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.HasRows)
                        info = "";
                    else
                    {
                        rdr.Read();
                        if (type == 1)
                            info = rdr.GetInt32("id").ToString();
                        if (type == 2)
                            info = rdr.GetString("name");
                        if (type == 3)
                            info = rdr.GetString("email");
                    }
                }
            }
            return info;
        }

        public bool IsUserInLegends(int AccountId)
        {
            bool ret = false;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT * FROM death WHERE (time >= DATE_SUB(NOW(), INTERVAL 1 WEEK)) ORDER BY totalFame DESC LIMIT 10;";
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                    while (rdr.Read())
                        if (rdr.GetInt32("accId") == AccountId) ret = true;
            }
            
            if (!ret)
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "SELECT * FROM death WHERE (time >= DATE_SUB(NOW(), INTERVAL 1 MONTH)) ORDER BY totalFame DESC LIMIT 10;";
                    using (MySqlDataReader rdr = cmd.ExecuteReader())
                        while (rdr.Read())
                            if (rdr.GetInt32("accId") == AccountId) ret = true;
                }
            
            if (!ret)
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "SELECT * FROM death WHERE TRUE ORDER BY totalFame DESC LIMIT 10;";
                    using (MySqlDataReader rdr = cmd.ExecuteReader())
                        while (rdr.Read())
                            if (rdr.GetInt32("accId") == AccountId) ret = true;
                }
            return ret;
        }

        public string GetUserEmail(string name)
        {
            string info = "";
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT email FROM accounts WHERE name=@name LIMIT 1";
                cmd.Parameters.AddWithValue("@name", name);
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.HasRows)
                        info = "";
                    else
                    {
                        rdr.Read();
                        info = rdr.GetString("email");
                    }
                }
            }
            return info;
        }

        public List<NewsItem> GetNews(XmlData dat, Account acc)
        {
            List<NewsItem> ret = new List<NewsItem>();
            var cmd = CreateQuery();
            cmd.CommandText = "SELECT icon, title, text, link, date FROM news ORDER BY date DESC LIMIT 7;";
            using (MySqlDataReader rdr = cmd.ExecuteReader())
            {
                while (rdr.Read())
                    ret.Add(new NewsItem
                    {
                        Icon = rdr.GetString("icon"),
                        Title = rdr.GetString("title"),
                        TagLine = rdr.GetString("text"),
                        Link = rdr.GetString("link"),
                        Date = DateTimeToUnixTimestamp(rdr.GetDateTime("date")),
                    });
            }
            ret.Sort((a, b) => -Comparer<int>.Default.Compare(a.Date, b.Date));
            return ret.Take(20).ToList();
        }

        public static Account CreateGuestAccount(string uuid)
        {
            return new Account
            {
                Name = names[(uint)uuid.GetHashCode() % names.Length],
                AccountId = 0,
                Admin = false,
                BeginnerPackageTimeLeft = 604800,
                Converted = false,
                Credits = 0,
                Keys = 0,
                Guild = new Guild
                {
                    Name = "",
                    Id = 0,
                    Rank = 0
                },
                NameChosen = false,
                NextCharSlotPrice = 100,
                VerifiedEmail = false,
                Stats = new Stats
                {
                    BestCharFame = 0,
                    ClassStates = new List<ClassStats>(),
                    Fame = 0,
                    TotalFame = 0
                },
                Vault = new VaultData
                {
                    Chests = new List<VaultChest>()
                }
            };
        }

        public Account Verify(string uuid, string password)
        {
            if (password == null || password == string.Empty || uuid == null || uuid == string.Empty || uuid.Length > 21) return null;

            Account ret = null;
            string storedHash = null;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText =
                    "SELECT id, password, name, rank, tag, namechosen, verified, guild, guildRank, guildFame, maxCharSlot, locked, ignored, guest, banned, muted, beginnerPackageTimeLeft, accountLevel, alxp, tutorialStage FROM accounts WHERE uuid=@uuid ORDER BY id LIMIT 1;";
                cmd.Parameters.AddWithValue("@uuid", uuid);

                using (MySqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.HasRows)
                        ret = null;
                    else
                    {
                        rdr.Read();
                        storedHash = rdr.GetString("password");
                        if (!ExaltedSanctum.Authentication.PasswordHash.Verify(storedHash, password)) return null;
                        ret = new Account
                        {
                            Name = rdr.GetString("name"),
                            AccountId = rdr.GetInt32("id"),
                            Admin = rdr.GetInt32("rank") >= 6,
                            Staff = rdr.GetInt32("rank") >= 6,
                            Rank = rdr.GetInt32("rank"),
                            AccountLevel = rdr.GetInt32("accountLevel"),
                            AccountXp = rdr.GetInt64("alxp"),
                            TutorialStage = rdr.GetInt32("tutorialStage"),
                            Tag = rdr.GetString("tag"),
                            Muted = rdr.GetBoolean("muted"),
                            BeginnerPackageTimeLeft = rdr.GetInt32("beginnerPackageTimeLeft"),
                            Converted = false,
                            Guild = new Guild
                            {
                                Id = rdr.GetInt32("guild"),
                                Rank = rdr.GetInt32("guildRank")
                            },
                            NameChosen = rdr.GetBoolean("namechosen"),
                            NextCharSlotPrice = (rdr.GetInt32("maxCharSlot") < 10) ? rdr.GetInt32("maxCharSlot") * 100 : 1000,
                            VerifiedEmail = rdr.GetBoolean("verified"),
                            _StarredAccounts = rdr.GetString("locked"),
                            _IgnoredAccounts = rdr.GetString("ignored"),
                            isGuest = rdr.GetBoolean("guest"),
                            isBanned = rdr.GetBoolean("banned")
                        };
                    }
                }
                if (ret != null)
                {
                    ReadStats(ret);
                    ReadOwnedSkins(ret);
                    ret.Guild.Name = GetGuildName(ret.Guild.Id);
                }
                else log.Info("A password sign-in had invalid credentials or named no account.");
            }
            return ret;
        }

        public Account Register(string uuid, string password, string email, bool isGuest)
        {
            using (var check = CreateQuery())
            {
                check.CommandText = "SELECT COUNT(id) FROM accounts WHERE uuid=@uuid;";
                check.Parameters.AddWithValue("@uuid", uuid);
                if ((int)(long)check.ExecuteScalar() > 0) return null;
            }
            string hash = ExaltedSanctum.Authentication.PasswordHash.Create(password);

            using (var tx = BeginTransaction())
            {
                try
                {
                    int accId;
                    using (var cmd = CreateQuery())
                    {
                        cmd.Transaction = tx;
                        cmd.CommandText =
                            "INSERT INTO accounts(uuid, password, name, email, guest, maxCharSlot, regTime) VALUES(@uuid, @password, @name, @email, @guest, 1, now());";
                        cmd.Parameters.AddWithValue("@uuid", uuid);
                        cmd.Parameters.AddWithValue("@password", hash);
                        cmd.Parameters.AddWithValue("@name", names[(uint)uuid.GetHashCode() % names.Length]);
                        cmd.Parameters.AddWithValue("@email", email);
                        cmd.Parameters.AddWithValue("@guest", isGuest);
                        if (cmd.ExecuteNonQuery() <= 0) { tx.Rollback(); return null; }
                        accId = (int)cmd.LastInsertedId;
                    }
                    using (var cmd = CreateQuery())
                    {
                        cmd.Transaction = tx;
                        cmd.CommandText =
                            "INSERT INTO stats(accId, fame, totalFame, credits, totalCredits, souls, totalSouls) VALUES(@accId, @fame, @fame, @gold, @gold, 0, 0);";
                        cmd.Parameters.AddWithValue("@accId", accId);
                        cmd.Parameters.AddWithValue("@fame", NewAccountFame);
                        cmd.Parameters.AddWithValue("@gold", NewAccountGold);
                        cmd.ExecuteNonQuery();
                    }
                    using (var cmd = CreateQuery())
                    {
                        cmd.Transaction = tx;
                        cmd.CommandText =
                            "INSERT INTO vaults(accId, items, itemDatas) VALUES(@accId, '65535, 65535, 65535, 65535, 65535, 65535, 65535, 65535', @datas);";
                        cmd.Parameters.AddWithValue("@accId", accId);
                        cmd.Parameters.AddWithValue("@datas", ItemDataList.GetJson(new ItemData[8]));
                        cmd.ExecuteNonQuery();
                    }
                    tx.Commit();
                }
                catch (MySqlException e) when (e.Number == 1062)
                {
                    tx.Rollback();
                    return null;
                }
                catch
                {
                    try { tx.Rollback(); } catch (Exception) { }
                    throw;
                }
            }

            return Verify(uuid, password);
        }

        public bool HasUuid(string uuid)
        {
            bool ret = false;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT COUNT(id) FROM accounts WHERE uuid=@uuid;";
                cmd.Parameters.AddWithValue("@uuid", uuid);
                ret = (int)(long)cmd.ExecuteScalar() > 0;
            }
            return ret;
        }

        public Account GetAccountByName(string name, XmlData data)
        {
            MySqlCommand cmd = CreateQuery();
            cmd.CommandText =
                "SELECT * FROM accounts WHERE name=@name;";
            cmd.Parameters.AddWithValue("@name", name);
            string accId = String.Empty;
            using (MySqlDataReader rdr = cmd.ExecuteReader())
            {
                if (!rdr.HasRows) return null;
                rdr.Read();
                accId = rdr.GetInt32("id").ToString();
            }
            return GetAccount(int.Parse(accId));
        }

        public Account GetAccount(int id)
        {
            Account ret = null;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText =
                    "SELECT id, name, rank, tag, namechosen, verified, guild, guildRank, maxCharSlot, guest, banned, locked, ignored, muted, beginnerPackageTimeLeft, accountLevel, alxp, tutorialStage FROM accounts WHERE id=@id;";
                cmd.Parameters.AddWithValue("@id", id);
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.HasRows)
                        ret = null;
                    else
                    {
                        rdr.Read();
                        ret = new Account
                        {
                            Name = rdr.GetString(UppercaseFirst("name")),
                            AccountId = rdr.GetInt32("id"),
                            Admin = rdr.GetInt32("rank") >= 6,
                            Staff = rdr.GetInt32("rank") >= 6,
                            Rank = rdr.GetInt32("rank"),
                            AccountLevel = rdr.GetInt32("accountLevel"),
                            AccountXp = rdr.GetInt64("alxp"),
                            TutorialStage = rdr.GetInt32("tutorialStage"),
                            Tag = rdr.GetString("tag"),
                            Muted = rdr.GetBoolean("muted"),
                            BeginnerPackageTimeLeft = rdr.GetInt32("beginnerPackageTimeLeft"),
                            Converted = false,
                            Guild = new Guild
                            {
                                Id = rdr.GetInt32("guild"),
                                Rank = rdr.GetInt32("guildRank")
                            },
                            NameChosen = rdr.GetBoolean("namechosen"),
                            NextCharSlotPrice = (rdr.GetInt32("maxCharSlot") < 10) ? rdr.GetInt32("maxCharSlot") * 100 : 1000,
                            VerifiedEmail = rdr.GetBoolean("verified"),
                            _StarredAccounts = rdr.GetString("locked"),
                            _IgnoredAccounts = rdr.GetString("ignored"),
                            isGuest = rdr.GetBoolean("guest"),
                            isBanned = rdr.GetBoolean("banned")
                        };
                    }
                }
                if (ret == null) return null;
                ReadStats(ret);
                ReadOwnedSkins(ret);
                ret.Guild.Name = GetGuildName(ret.Guild.Id);
            }
            return ret;
        }

        public Account GetAccount(string name)
        {
            Account ret = null;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText =
                    "SELECT id, name, rank, tag, namechosen, verified, guild, guildRank, maxCharSlot, guest, banned, locked, ignored, muted, beginnerPackageTimeLeft, accountLevel, alxp, tutorialStage FROM accounts WHERE name=@name;";
                cmd.Parameters.AddWithValue("@name", name);
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.HasRows)
                        ret = null;
                    else
                    {
                        rdr.Read();
                        ret = new Account
                        {
                            Name = rdr.GetString(UppercaseFirst("name")),
                            AccountId = rdr.GetInt32("id"),
                            Admin = rdr.GetInt32("rank") >= 6,
                            Staff = rdr.GetInt32("rank") >= 6,
                            Rank = rdr.GetInt32("rank"),
                            AccountLevel = rdr.GetInt32("accountLevel"),
                            AccountXp = rdr.GetInt64("alxp"),
                            TutorialStage = rdr.GetInt32("tutorialStage"),
                            Tag = rdr.GetString("tag"),
                            Muted = rdr.GetBoolean("muted"),
                            BeginnerPackageTimeLeft = rdr.GetInt32("beginnerPackageTimeLeft"),
                            Converted = false,
                            Guild = new Guild
                            {
                                Id = rdr.GetInt32("guild"),
                                Rank = rdr.GetInt32("guildRank")
                            },
                            NameChosen = rdr.GetBoolean("namechosen"),
                            NextCharSlotPrice = (rdr.GetInt32("maxCharSlot") < 10) ? rdr.GetInt32("maxCharSlot") * 100 : 1000,
                            VerifiedEmail = rdr.GetBoolean("verified"),
                            _StarredAccounts = rdr.GetString("locked"),
                            _IgnoredAccounts = rdr.GetString("ignored"),
                            isGuest = rdr.GetBoolean("guest"),
                            isBanned = rdr.GetBoolean("banned")
                        };
                    }
                }
                if (ret == null) return null;
                ReadStats(ret);
                ReadOwnedSkins(ret);
                ret.Guild.Name = GetGuildName(ret.Guild.Id);
            }
            return ret;
        }

        public static int CharSlotPrice(int slots)
        {
            return slots < 10 ? slots * 100 : 1000;
        }

        public int UpdateCredit(Account acc, int amount)
        {
            int ret = 0;
            if (amount > 0)
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "UPDATE stats SET totalCredits = totalCredits + @amount WHERE accId=@accId;";
                    cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                    cmd.Parameters.AddWithValue("@amount", amount);
                    cmd.ExecuteNonQuery();
                }
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = @"UPDATE stats SET credits = credits + (@amount) WHERE accId=@accId;
SELECT credits FROM stats WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                cmd.Parameters.AddWithValue("@amount", amount);
                ret = (int)cmd.ExecuteScalar();
            }
            return ret;
        }

        public int UpdateFame(Account acc, int amount)
        {
            int ret = 0;
            if (amount > 0)
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "UPDATE stats SET totalFame = totalFame + @amount WHERE accId=@accId;";
                    cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                    cmd.Parameters.AddWithValue("@amount", amount);
                    cmd.ExecuteNonQuery();
                }
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = @"UPDATE stats SET fame = fame + (@amount) WHERE accId=@accId;
SELECT fame FROM stats WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                cmd.Parameters.AddWithValue("@amount", amount);
                ret = (int)cmd.ExecuteScalar();
            }
            return ret;
        }

        public int TrySpend(Account acc, bool fame, int price)
        {
            string column = fame ? "fame" : "credits";
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE stats SET " + column + " = " + column + " - @price WHERE accId=@accId AND " + column + " >= @price;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                cmd.Parameters.AddWithValue("@price", price);
                if (cmd.ExecuteNonQuery() == 0) return -1;
            }
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT " + column + " FROM stats WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public int UpdateKeys(Account acc, int amount)
        {
            int ret = 0;
            if (amount > 0)
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "UPDATE stats SET totalSouls = totalSouls + @amount WHERE accId=@accId;";
                    cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                    cmd.Parameters.AddWithValue("@amount", amount);
                    cmd.ExecuteNonQuery();
                }
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = @"UPDATE stats SET souls = souls + (@amount) WHERE accId=@accId;
SELECT souls FROM stats WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                cmd.Parameters.AddWithValue("@amount", amount);
                ret = (int)cmd.ExecuteScalar();
            }
            return ret;
        }

        public int SetRank(string name, int rank)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET rank = @rank WHERE name=@name;";
                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@rank", rank);
                return cmd.ExecuteNonQuery();
            }
        }

        public void SetAccountLevel(int accId, int level)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET accountLevel = @level WHERE id=@id;";
                cmd.Parameters.AddWithValue("@id", accId);
                cmd.Parameters.AddWithValue("@level", level);
                cmd.ExecuteNonQuery();
            }
        }

        public void SetAccountXp(int accId, long alxp)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET alxp = @alxp WHERE id=@id;";
                cmd.Parameters.AddWithValue("@id", accId);
                cmd.Parameters.AddWithValue("@alxp", alxp);
                cmd.ExecuteNonQuery();
            }
        }

        public void RaiseTutorialStage(int accId, int stage)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET tutorialAt = IF(@stage >= 1, COALESCE(tutorialAt, UTC_TIMESTAMP()), tutorialAt), " +
                                  "kitchenAt = IF(@stage >= 2, COALESCE(kitchenAt, UTC_TIMESTAMP()), kitchenAt), " +
                                  "tutorialStage = GREATEST(tutorialStage, @stage) WHERE id=@id;";
                cmd.Parameters.AddWithValue("@id", accId);
                cmd.Parameters.AddWithValue("@stage", stage);
                cmd.ExecuteNonQuery();
            }
        }

        public void SetTutorialStage(int accId, int stage)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET tutorialAt = IF(@stage >= 1, COALESCE(tutorialAt, UTC_TIMESTAMP()), NULL), " +
                                  "kitchenAt = IF(@stage >= 2, COALESCE(kitchenAt, UTC_TIMESTAMP()), NULL), tutorialStage = @stage WHERE id=@id;";
                cmd.Parameters.AddWithValue("@id", accId);
                cmd.Parameters.AddWithValue("@stage", stage);
                cmd.ExecuteNonQuery();
            }
        }

        public string GetTutorialStage(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT tutorialStage, IFNULL(DATE_FORMAT(tutorialAt, '%Y-%m-%d %H:%i:%s'), '-') AS t, " +
                                  "IFNULL(DATE_FORMAT(kitchenAt, '%Y-%m-%d %H:%i:%s'), '-') AS k FROM accounts WHERE id=@id;";
                cmd.Parameters.AddWithValue("@id", accId);
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.Read()) return null;
                    return "Tutorial stage " + rdr.GetInt32("tutorialStage") + " (Tutorial " + rdr.GetString("t") + ", Kitchen " + rdr.GetString("k") + " UTC)";
                }
            }
        }

        public bool ClaimAccountLevel(int accId, int level)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET accountLevel = @level WHERE id=@id AND accountLevel = @level - 1;";
                cmd.Parameters.AddWithValue("@id", accId);
                cmd.Parameters.AddWithValue("@level", level);
                return cmd.ExecuteNonQuery() == 1;
            }
        }

        public int UpdateTag(Account acc, string tag)
        {
            int ret = 0;
            if (tag != "")
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "UPDATE accounts SET tag = @tag WHERE name=@name;";
                    cmd.Parameters.AddWithValue("@name", acc.Name);
                    cmd.Parameters.AddWithValue("@tag", tag);
                    cmd.ExecuteNonQuery();
                }
            return ret;
        }

        public void ReadOwnedSkins(Account acc)
        {
            try
            {
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "SELECT ownedSkins FROM accounts WHERE id=@accId;";
                    cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                    acc._OwnedSkins = (cmd.ExecuteScalar() as string) ?? "";
                }
            }
            catch (MySqlException) { acc._OwnedSkins = ""; }
        }

        public bool AddOwnedSkin(int accId, int skin)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT ownedSkins FROM accounts WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                var owned = new List<string>(((cmd.ExecuteScalar() as string) ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                if (owned.Contains(skin.ToString())) return false;
                owned.Add(skin.ToString());
                cmd.CommandText = "UPDATE accounts SET ownedSkins=@skins WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@skins", string.Join(",", owned));
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        public HashSet<int> ReadOwnedEntrances(int accId)
        {
            try
            {
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "SELECT ownedEntrances FROM accounts WHERE id=@accId;";
                    cmd.Parameters.AddWithValue("@accId", accId);
                    return ExaltedSanctum.Protocol.EntranceRules.ParseOwned(cmd.ExecuteScalar() as string);
                }
            }
            catch (MySqlException) { return new HashSet<int>(); }
        }

        public HashSet<int> AddOwnedEntrance(int accId, int type)
        {
            var owned = ReadOwnedEntrances(accId);
            if (!owned.Add(type)) return owned;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET ownedEntrances=@list WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@list", ExaltedSanctum.Protocol.EntranceRules.JoinOwned(owned));
                cmd.ExecuteNonQuery();
            }
            return owned;
        }

        public HashSet<int> ReadOwnedEmotes(int accId)
        {
            try
            {
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "SELECT ownedEmotes FROM accounts WHERE id=@accId;";
                    cmd.Parameters.AddWithValue("@accId", accId);
                    var owned = new HashSet<int>();
                    foreach (var part in ((cmd.ExecuteScalar() as string) ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    { int t; if (int.TryParse(part, out t)) owned.Add(t); }
                    return owned;
                }
            }
            catch (MySqlException) { return new HashSet<int>(); }
        }

        public HashSet<int> AddOwnedEmotes(int accId, IEnumerable<int> types)
        {
            var owned = ReadOwnedEmotes(accId);
            bool changed = false;
            foreach (int t in types) if (t > 0 && owned.Add(t)) changed = true;
            if (!changed) return owned;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET ownedEmotes=@emotes WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@emotes", string.Join(",", owned.OrderBy(t => t)));
                cmd.ExecuteNonQuery();
            }
            return owned;
        }

        public string ReadEmotePresets(int accId)
        {
            try
            {
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "SELECT emotePresets FROM accounts WHERE id=@accId;";
                    cmd.Parameters.AddWithValue("@accId", accId);
                    return (cmd.ExecuteScalar() as string) ?? "";
                }
            }
            catch (MySqlException) { return ""; }
        }

        public void WriteEmotePresets(int accId, string text)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET emotePresets=@presets WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@presets", text ?? "");
                cmd.ExecuteNonQuery();
            }
        }

        public void SetCharacterEntrance(int accId, int charId, int type)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE characters SET entrance=@type WHERE accId=@accId AND charId=@charId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@charId", charId);
                cmd.Parameters.AddWithValue("@type", type);
                cmd.ExecuteNonQuery();
            }
        }

        private static int Column(MySqlDataReader rdr, string name)
        {
            for (int i = 0; i < rdr.FieldCount; i++)
                if (rdr.GetName(i) == name) return rdr.IsDBNull(i) ? 0 : rdr.GetInt32(i);
            return 0;
        }

        public HashSet<int> ReadOwnedDyes(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT ownedDyes FROM accounts WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                return ExaltedSanctum.Protocol.DyeRules.ParseOwned(cmd.ExecuteScalar() as string);
            }
        }

        public HashSet<int> AddOwnedDyes(int accId, IEnumerable<int> types)
        {
            var owned = ReadOwnedDyes(accId);
            var want = types.Where(t => t > 0).ToList();
            bool changed = false;
            foreach (int t in want) if (owned.Add(t)) changed = true;
            if (!changed) return owned;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET ownedDyes=@dyes WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@dyes", string.Join(",", owned.OrderBy(t => t)));
                if (cmd.ExecuteNonQuery() == 0) throw new InvalidOperationException("accounts.ownedDyes: no row for account " + accId);
            }
            var after = ReadOwnedDyes(accId);
            if (!want.All(after.Contains)) throw new InvalidOperationException("accounts.ownedDyes of account " + accId + " lacks " + string.Join(",", want.Where(t => !after.Contains(t))) + " after the write");
            return after;
        }

        public sealed class WardrobeTabsRow
        {
            public string Theme = "";
            public int[] Choice;
            public HashSet<int> Owned = new HashSet<int>();
            public HashSet<int> Graves = new HashSet<int>();
            public HashSet<int> Favourites = new HashSet<int>();
            public int TitleA, TitleB;
        }

        public sealed class AccountPreloadRow
        {
            public HashSet<int> PetSkins, Emotes;
            public string EmotePresets, Accelerators;
            public WardrobeTabsRow WardrobeTabs;
        }

        public AccountPreloadRow ReadAccountPreload(int accId)
        {
            try
            {
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "SELECT ownedPetSkins, ownedEmotes, emotePresets, accelerators, graveTheme, ownedTitles, titleA, titleB, " +
                        "ownedGraves, favouriteTitles, graveChoice FROM accounts WHERE id=@accId;";
                    cmd.Parameters.AddWithValue("@accId", accId);
                    using (var rdr = cmd.ExecuteReader())
                    {
                        if (!rdr.Read()) return null;
                        Func<int, string> text = i => rdr.IsDBNull(i) ? "" : rdr.GetString(i);
                        var row = new AccountPreloadRow
                        {
                            PetSkins = IntSet(text(0)),
                            Emotes = IntSet(text(1)),
                            EmotePresets = text(2),
                            Accelerators = text(3),
                            WardrobeTabs = new WardrobeTabsRow
                            {
                                Theme = rdr.GetString(4),
                                Owned = ExaltedSanctum.Protocol.WardrobeTabRules.ParseOwned(rdr.GetString(5)),
                                TitleA = rdr.GetInt32(6),
                                TitleB = rdr.GetInt32(7),
                                Graves = ExaltedSanctum.Protocol.WardrobeTabRules.ParseOwned(rdr.GetString(8)),
                                Favourites = ExaltedSanctum.Protocol.WardrobeTabRules.ParseOwned(rdr.GetString(9)),
                            },
                        };
                        string choice = rdr.GetString(10);
                        if (choice.Length > 0) row.WardrobeTabs.Choice = ExaltedSanctum.Protocol.WardrobeTabRules.ParseChoice(choice);
                        return row;
                    }
                }
            }
            catch (Exception) { return null; }
        }

        private static HashSet<int> IntSet(string list)
        {
            var set = new HashSet<int>();
            foreach (var part in list.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            { int t; if (int.TryParse(part, out t)) set.Add(t); }
            return set;
        }

        public WardrobeTabsRow ReadWardrobeTabs(int accId)
        {
            var row = new WardrobeTabsRow();
            try
            {
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "SELECT graveTheme, ownedTitles, titleA, titleB, ownedGraves, favouriteTitles, graveChoice FROM accounts WHERE id=@accId;";
                    cmd.Parameters.AddWithValue("@accId", accId);
                    using (var rdr = cmd.ExecuteReader())
                        if (rdr.Read())
                        {
                            row.Theme = rdr.GetString(0);
                            row.Owned = ExaltedSanctum.Protocol.WardrobeTabRules.ParseOwned(rdr.GetString(1));
                            row.TitleA = rdr.GetInt32(2);
                            row.TitleB = rdr.GetInt32(3);
                            row.Graves = ExaltedSanctum.Protocol.WardrobeTabRules.ParseOwned(rdr.GetString(4));
                            row.Favourites = ExaltedSanctum.Protocol.WardrobeTabRules.ParseOwned(rdr.GetString(5));
                            string choice = rdr.GetString(6);
                            if (choice.Length > 0) row.Choice = ExaltedSanctum.Protocol.WardrobeTabRules.ParseChoice(choice);
                        }
                }
            }
            catch (MySqlException) { }
            return row;
        }

        public void SetGraveChoice(int accId, int[] choice)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET graveChoice=@choice, graveTheme='' WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@choice", ExaltedSanctum.Protocol.WardrobeTabRules.PackChoice(choice));
                cmd.ExecuteNonQuery();
            }
        }

        public void SetTitle(int accId, int titleA, int titleB)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET titleA=@a, titleB=@b WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@a", titleA);
                cmd.Parameters.AddWithValue("@b", titleB);
                cmd.ExecuteNonQuery();
            }
        }

        public int AddOwnedTitles(string name, IEnumerable<int> types)
        {
            int accId;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT id FROM accounts WHERE name=@name;";
                cmd.Parameters.AddWithValue("@name", name);
                var id = cmd.ExecuteScalar();
                if (id == null || id == DBNull.Value) return -1;
                accId = Convert.ToInt32(id);
            }
            var owned = ReadWardrobeTabs(accId).Owned;
            foreach (int t in types) if (t > 0) owned.Add(t);
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET ownedTitles=@titles WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@titles", ExaltedSanctum.Protocol.WardrobeTabRules.Pack(owned));
                cmd.ExecuteNonQuery();
            }
            return accId;
        }

        public HashSet<string> ReadUnlockedBeacons(int accId)
        {
            try
            {
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "SELECT unlockedBeacons FROM accounts WHERE id=@accId;";
                    cmd.Parameters.AddWithValue("@accId", accId);
                    var list = cmd.ExecuteScalar() as string ?? "";
                    return new HashSet<string>(list.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                }
            }
            catch (MySqlException) { return new HashSet<string>(); }
        }

        public HashSet<string> AddUnlockedBeacon(int accId, string beacon)
        {
            var unlocked = ReadUnlockedBeacons(accId);
            if (!unlocked.Add(beacon)) return unlocked;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET unlockedBeacons=@beacons WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@beacons", string.Join(",", unlocked.OrderBy(b => b, StringComparer.Ordinal)));
                cmd.ExecuteNonQuery();
            }
            return unlocked;
        }

        public void ClearUnlockedBeacons(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET unlockedBeacons='' WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.ExecuteNonQuery();
            }
        }

        public List<ExaltedSanctum.Protocol.DyeRules.Preset> ReadDyePresets(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT dyePresets FROM accounts WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                return ExaltedSanctum.Protocol.DyeRules.ParsePresets(cmd.ExecuteScalar() as string);
            }
        }

        public void WriteDyePresets(int accId, IEnumerable<ExaltedSanctum.Protocol.DyeRules.Preset> presets)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET dyePresets=@presets WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@presets", ExaltedSanctum.Protocol.DyeRules.FormatPresets(presets));
                cmd.ExecuteNonQuery();
            }
        }

        public void ReadStats(Account acc)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT fame, totalFame, credits, souls FROM stats WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                bool missing;
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                {
                    missing = !rdr.HasRows;
                    if (rdr.HasRows)
                    {
                        rdr.Read();
                        acc.Credits = rdr.GetInt32("credits");
                        acc.Stats = new Stats
                        {
                            Fame = rdr.GetInt32("fame"),
                            TotalFame = rdr.GetInt32("totalFame")
                        };
                        acc.Keys = rdr.GetInt32("souls");
                    }
                    else
                    {
                        acc.Credits = 0;
                        acc.Stats = new Stats
                        {
                            Fame = 0,
                            TotalFame = 0,
                            BestCharFame = 0,
                            ClassStates = new List<ClassStats>()
                        };
                        acc.Keys = 0;
                    }
                }
                if (missing && acc.AccountId > 0 && HealStats(acc.AccountId))
                {
                    acc.Credits = NewAccountGold;
                    acc.Stats.Fame = acc.Stats.TotalFame = NewAccountFame;
                }
                acc.Stats.ClassStates = ReadClassStates(acc);
                if (acc.Stats.ClassStates.Count > 0)
                    acc.Stats.BestCharFame = acc.Stats.ClassStates.Max(_ => _.BestFame);
                acc.Vault = ReadVault(acc);
            }
            return;
        }

        private bool HealStats(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT IGNORE INTO stats(accId, fame, totalFame, credits, totalCredits, souls, totalSouls) VALUES(@accId, @fame, @fame, @gold, @gold, 0, 0);";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@fame", NewAccountFame);
                cmd.Parameters.AddWithValue("@gold", NewAccountGold);
                if (cmd.ExecuteNonQuery() <= 0) return false;
            }
            log.WarnFormat("Account {0} had no stats row; the default row was written", accId);
            return true;
        }

        public List<ClassStats> ReadClassStates(Account acc)
        {
            var ret = new List<ClassStats>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT objType, bestLv, bestFame FROM classstats WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                        ret.Add(new ClassStats
                        {
                            ObjectType = rdr.GetInt32("objType"),
                            BestFame = rdr.GetInt32("bestFame"),
                            BestLevel = rdr.GetInt32("bestLv")
                        });
                }
            }
            return ret;
        }

        public VaultData ReadVault(Account acc)
        {
            var ret = new VaultData { Chests = new List<VaultChest>() };
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT chestId, items, itemDatas FROM vaults WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (rdr.HasRows)
                        while (rdr.Read())
                            ret.Chests.Add(new VaultChest
                            {
                                ChestId = rdr.GetInt32("chestId"),
                                _Items = rdr.GetString("items"),
                                _Datas = rdr.GetString("itemDatas")
                            });
                }
            }
            return ret;
        }

        public void SaveChest(Account acc, VaultChest chest)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE vaults SET items=@items, itemDatas=@itemDatas WHERE accId=@accId AND chestId=@chestId;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                cmd.Parameters.AddWithValue("@chestId", chest.ChestId);
                cmd.Parameters.AddWithValue("@items", chest._Items);
                cmd.Parameters.AddWithValue("@itemDatas", chest._Datas);
                cmd.ExecuteNonQuery();
            }
            return;
        }

        public const int PotionSlots = 256;
        private static bool potionTable;

        private void EnsurePotionTable()
        {
            if (potionTable) return;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "CREATE TABLE IF NOT EXISTS potion_storage (accId INT NOT NULL PRIMARY KEY, items MEDIUMTEXT NOT NULL, size INT NOT NULL DEFAULT 16) ENGINE=InnoDB DEFAULT CHARSET=utf8;";
                cmd.ExecuteNonQuery();
            }
            potionTable = true;
        }

        public ushort[] ReadPotions(Account acc, out int size)
        {
            EnsurePotionTable();
            size = 0;
            var items = Enumerable.Repeat((ushort)0xffff, PotionSlots).ToArray();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT items, size FROM potion_storage WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                using (var rdr = cmd.ExecuteReader())
                {
                    if (!rdr.Read()) return items;
                    size = rdr.GetInt32("size");
                    try
                    {
                        ushort[] saved = Utils.FromCommaSepString16(rdr.GetString("items"));
                        Array.Copy(saved, items, Math.Min(saved.Length, items.Length));
                    }
                    catch (Exception ex)
                    {
                        log.WarnFormat("potion storage of account {0} is unreadable ({1}); it reads as empty", acc.AccountId, ex.Message);
                    }
                }
            }
            return items;
        }

        public void SavePotions(Account acc, ushort[] items)
        {
            EnsurePotionTable();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO potion_storage(accId, items, size) VALUES(@accId, @items, @size) ON DUPLICATE KEY UPDATE items=@items, size=GREATEST(size, @size);";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                cmd.Parameters.AddWithValue("@items", Utils.GetCommaSepString(items));
                cmd.Parameters.AddWithValue("@size", items.Length);
                cmd.ExecuteNonQuery();
            }
        }

        public int UpgradePotionRack(Account acc, int price, int from, int to)
        {
            EnsurePotionTable();
            using (var tx = BeginTransaction())
            using (var cmd = CreateQuery())
            {
                cmd.Transaction = tx;
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                cmd.Parameters.AddWithValue("@items", Utils.GetCommaSepString(Enumerable.Repeat((ushort)0xffff, from).ToArray()));
                cmd.Parameters.AddWithValue("@from", from);
                cmd.Parameters.AddWithValue("@to", to);
                cmd.Parameters.AddWithValue("@price", price);
                return GrowAndSpend(tx, cmd, "INSERT IGNORE INTO potion_storage(accId, items, size) VALUES(@accId, @items, @from);",
                    "UPDATE potion_storage SET size=@to WHERE accId=@accId AND size=@from;");
            }
        }

        private static int GrowAndSpend(MySqlTransaction tx, MySqlCommand cmd, string ensureRow, string grow)
        {
            cmd.CommandText = ensureRow;
            cmd.ExecuteNonQuery();
            cmd.CommandText = grow;
            if (cmd.ExecuteNonQuery() == 0) { tx.Rollback(); return -2; }
            cmd.CommandText = "UPDATE stats SET credits = credits - @price WHERE accId=@accId AND credits >= @price;";
            if (cmd.ExecuteNonQuery() == 0) { tx.Rollback(); return -1; }
            cmd.CommandText = "SELECT credits FROM stats WHERE accId=@accId;";
            int left = Convert.ToInt32(cmd.ExecuteScalar());
            tx.Commit();
            return left;
        }

        private const string GiftTable = "CREATE TABLE IF NOT EXISTS gifts (id INT NOT NULL AUTO_INCREMENT PRIMARY KEY, accId INT NOT NULL, " +
            "itemType INT NOT NULL, itemData TEXT NOT NULL, given DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP, KEY accId (accId)) ENGINE=InnoDB DEFAULT CHARSET=utf8;";
        private const string Unexpired = "(expires IS NULL OR expires > NOW())";

        public class Gift
        {
            public int Id;
            public ushort Type;
            public string Data;
            public int SecondsLeft = -1;
        }

        public static event Action<int> GiftAdded;

        public List<Gift> ReadGifts(int accId, bool spoils = false)
        {
            var gifts = new List<Gift>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT id, itemType, itemData, IFNULL(TIMESTAMPDIFF(SECOND, NOW(), expires), -1) AS secondsLeft FROM gifts " +
                                  "WHERE accId=@accId AND spoils=@spoils AND " + Unexpired + " ORDER BY id;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@spoils", spoils ? 1 : 0);
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read())
                        gifts.Add(new Gift { Id = rdr.GetInt32("id"), Type = (ushort)rdr.GetInt32("itemType"), Data = rdr.GetString("itemData"),
                                             SecondsLeft = (int)rdr.GetInt64("secondsLeft") });
            }
            return gifts;
        }

        public int CountGifts(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM gifts WHERE accId=@accId AND spoils=0 AND " + Unexpired + ";";
                cmd.Parameters.AddWithValue("@accId", accId);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public int AddGift(int accId, ushort type, string data)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO gifts(accId, itemType, itemData) VALUES(@accId, @type, @data);";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@type", (int)type);
                cmd.Parameters.AddWithValue("@data", string.IsNullOrEmpty(data) ? "{}" : data);
                cmd.ExecuteNonQuery();
                int id = (int)cmd.LastInsertedId;
                GiftAdded?.Invoke(accId);
                return id;
            }
        }

        public bool ClaimHeldChest(int accId, int charId)
        {
            using (var tx = BeginTransaction())
            {
                string held;
                using (var cmd = CreateQuery())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = "SELECT heldChest FROM characters WHERE accId=@accId AND charId=@charId AND dead=0 FOR UPDATE;";
                    cmd.Parameters.AddWithValue("@accId", accId);
                    cmd.Parameters.AddWithValue("@charId", charId);
                    held = cmd.ExecuteScalar() as string;
                }
                ushort type;
                string data;
                if (!ParseHeldChest(held, out type, out data)) { tx.Rollback(); return false; }
                GiftHeldChest(tx, accId, charId, type, data);
                tx.Commit();
            }
            return true;
        }

        public void GiftHeldChest(int accId, int charId, ushort type, string data)
        {
            using (var tx = BeginTransaction())
            {
                GiftHeldChest(tx, accId, charId, type, data);
                tx.Commit();
            }
            GiftAdded?.Invoke(accId);
        }

        private void GiftHeldChest(MySqlTransaction tx, int accId, int charId, ushort type, string data)
        {
            using (var cmd = CreateQuery())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT INTO gifts(accId, itemType, itemData) VALUES(@accId, @type, @data); " +
                                  "UPDATE characters SET heldChest='' WHERE accId=@accId AND charId=@charId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@charId", charId);
                cmd.Parameters.AddWithValue("@type", (int)type);
                cmd.Parameters.AddWithValue("@data", string.IsNullOrEmpty(data) ? "{}" : data);
                cmd.ExecuteNonQuery();
            }
        }

        public static bool ParseHeldChest(string held, out ushort type, out string data)
        {
            type = 0;
            data = null;
            if (string.IsNullOrEmpty(held)) return false;
            int comma = held.IndexOf(',');
            if (!ushort.TryParse(comma < 0 ? held : held.Substring(0, comma), out type)) return false;
            data = comma < 0 ? "" : held.Substring(comma + 1);
            return true;
        }

        public int AddSpoils(int accId, ushort type, string data, int seconds)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO gifts(accId, itemType, itemData, spoils, expires) VALUES(@accId, @type, @data, 1, " +
                                  (seconds < 0 ? "NULL" : "DATE_ADD(NOW(), INTERVAL @seconds SECOND)") + ");";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@type", (int)type);
                cmd.Parameters.AddWithValue("@data", string.IsNullOrEmpty(data) ? "{}" : data);
                cmd.Parameters.AddWithValue("@seconds", seconds);
                cmd.ExecuteNonQuery();
                return (int)cmd.LastInsertedId;
            }
        }

        public bool DeleteGift(int accId, int id)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "DELETE FROM gifts WHERE id=@id AND accId=@accId AND " + Unexpired + ";";
                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.AddWithValue("@accId", accId);
                return cmd.ExecuteNonQuery() == 1;
            }
        }

        public int DeleteExpiredGifts(int accId = 0)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "DELETE FROM gifts WHERE expires IS NOT NULL AND expires <= NOW()" + (accId != 0 ? " AND accId=@accId;" : ";");
                cmd.Parameters.AddWithValue("@accId", accId);
                return cmd.ExecuteNonQuery();
            }
        }

        public int AccountIdByName(string name)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT id FROM accounts WHERE name=@name LIMIT 1;";
                cmd.Parameters.AddWithValue("@name", name);
                object id = cmd.ExecuteScalar();
                return id == null ? 0 : Convert.ToInt32(id);
            }
        }
        public int CountChests(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM vaults WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public VaultChest CreateChest(Account acc)
        {
            var id = 0;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText =
                       @"INSERT INTO vaults(accId, items, itemDatas) VALUES(@accId, '65535, 65535, 65535, 65535, 65535, 65535, 65535, 65535', @itemDatas);
SELECT MAX(chestId) FROM vaults WHERE accId = @accId;UPDATE accounts SET vaultCount=vaultCount+1 WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                cmd.Parameters.AddWithValue("@itemDatas", ItemDataList.GetJson(new ItemData[12]));
                id = (int)cmd.ExecuteScalar();
            }
            return new VaultChest
            {
                ChestId = id,
                _Items = "65535, 65535, 65535, 65535, 65535, 65535, 65535, 65535",
                _Datas = ItemDataList.GetJson(new ItemData[8])
            };
        }

        public void GetCharData(Account acc, Chars chrs)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT GREATEST((SELECT IFNULL(MAX(charId),0) FROM characters WHERE accId=@accId), (SELECT IFNULL(MAX(character_id),0) FROM character_deletions WHERE account_id=@accId), (SELECT IFNULL(MAX(chrId),0) FROM death WHERE accId=@accId)) + 1;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                chrs.NextCharId = (int)(long)cmd.ExecuteScalar();
            }

            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT maxCharSlot,IF(accountInUse=1,COALESCE(activeCharacterId,0),0) AS activeCharacter FROM accounts WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read()) { chrs.MaxNumChars = reader.GetInt32(0); chrs.ActiveCharacterId = reader.GetInt32(1); }
                }
                cmd.Dispose();
                return;
            }
        }

        public int GetNextCharID(Account acc)
        {
            var ret = 0;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT GREATEST((SELECT IFNULL(MAX(charId),0) FROM characters WHERE accId=@accId), (SELECT IFNULL(MAX(character_id),0) FROM character_deletions WHERE account_id=@accId), (SELECT IFNULL(MAX(chrId),0) FROM death WHERE accId=@accId)) + 1;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                ret = (int)(long)cmd.ExecuteScalar();
            }
            return ret;
        }

        public bool AddLock(int accId, int lockId)
        {
            var ret = false;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET locked=@newlocked WHERE id=@accId";
                var x = GetLockeds(accId);
                x.Add(lockId);
                cmd.Parameters.AddWithValue("@newlocked", Utils.GetCommaSepString(x.ToArray()));
                cmd.Parameters.AddWithValue("@accId", accId);
                if (cmd.ExecuteNonQuery() != 0)
                    ret = true;
            }
            return ret;
        }

        public bool RemoveLock(int accId, int lockId)
        {
            var ret = false;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET locked=@newlocked WHERE id=@accId";
                var x = GetLockeds(accId);
                x.Remove(lockId);
                cmd.Parameters.AddWithValue("@newlocked", Utils.GetCommaSepString(x.ToArray()));
                cmd.Parameters.AddWithValue("@accId", accId);
                if (cmd.ExecuteNonQuery() != 0)
                    ret = true;
            }
            return ret;
        }

        public bool AddIgnore(int accId, int ignoreId)
        {
            var ret = false;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET ignored=@newignored WHERE id=@accId";
                var x = GetIgnoreds(accId);
                x.Add(ignoreId);
                cmd.Parameters.AddWithValue("@newignored", Utils.GetCommaSepString(x.ToArray()));
                cmd.Parameters.AddWithValue("@accId", accId);
                if (cmd.ExecuteNonQuery() != 0)
                    ret = true;
            }
            return ret;
        }

        public bool RemoveIgnore(int accId, int ignoreId)
        {
            var ret = false;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET ignored=@newignored WHERE id=@accId";
                var x = GetIgnoreds(accId);
                x.Remove(ignoreId);
                cmd.Parameters.AddWithValue("@newignored", Utils.GetCommaSepString(x.ToArray()));
                cmd.Parameters.AddWithValue("@accId", accId);
                if (cmd.ExecuteNonQuery() != 0)
                    ret = true;
            }
            return ret;
        }

        public List<int> GetLockeds(int accId)
        {
            var ret = new List<int>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT locked FROM accounts WHERE id=@accId";
                cmd.Parameters.AddWithValue("@accid", accId);
                var result = cmd.ExecuteScalar().ToString();
                if (result != null && result != "") ret = result.Split(',').Select(int.Parse).ToList();
            }
            return ret;
        }

        public List<int> GetIgnoreds(int accId)
        {
            var ret = new List<int>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT ignored FROM accounts WHERE id=@accId";
                cmd.Parameters.AddWithValue("@accid", accId);
                var result = cmd.ExecuteScalar().ToString();
                if (result != null && result != "") ret = result.Split(',').Select(int.Parse).ToList();
            }
            return ret;
        }

        public void EnsureSchema()
        {
            LimitLockWaits(3);
            var columns = new Dictionary<string, string>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT TABLE_NAME, COLUMN_NAME, COLUMN_DEFAULT FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE()" + NotLeftoverTable + ";";
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read())
                        columns[rdr.GetString(0) + "." + rdr.GetString(1)] = rdr.IsDBNull(2) ? "NULL" : rdr.GetString(2);
            }
            var tables = new HashSet<string>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE();";
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read()) tables.Add(rdr.GetString(0));
            }
            var failed = new List<string>();
            Action<string, Action> step = (what, run) =>
            {
                for (int attempt = 1; ; attempt++)
                {
                    try { run(); return; }
                    catch (MySqlException ex)
                    {
                        bool lockWait = ex.Number == 1205 || ex.Number == 1213;
                        if (lockWait && attempt < 3) { log.WarnFormat("Schema: {0} waited too long for its lock ({1}); trying once more", what, ex.Message); continue; }
                        log.ErrorFormat("Schema: {0} failed ({1}); the other changes go on", what, ex.Message);
                        failed.Add(what);
                        return;
                    }
                }
            };
            using (var cmd = CreateQuery())
            {
                Action<string, string, string> addColumn = (table, column, definition) =>
                {
                    if (columns.ContainsKey(table + "." + column)) return;
                    step("add " + table + "." + column, () =>
                    {
                        cmd.CommandText = "ALTER TABLE " + table + " ADD COLUMN IF NOT EXISTS " + column + " " + definition + ";";
                        cmd.ExecuteNonQuery();
                    });
                };
                addColumn("characters", "quickSlots", "varchar(64) NOT NULL DEFAULT ''");
                addColumn("death", "level", "int(11) NOT NULL DEFAULT 0");
                addColumn("death", "bonuses", "text NULL");
                addColumn("characters", "backpackSlots", "int(11) NOT NULL DEFAULT 0");
                addColumn("accounts", "ownedSkins", "text NOT NULL DEFAULT ''");
                addColumn("accounts", "ownedDyes", "text NOT NULL DEFAULT ''");
                addColumn("accounts", "graveSet", "tinyint(1) NOT NULL DEFAULT 0");
                addColumn("accounts", "graveTheme", "varchar(64) NOT NULL DEFAULT ''");
                addColumn("accounts", "ownedTitles", "text NOT NULL DEFAULT ''");
                addColumn("accounts", "titleA", "int(11) NOT NULL DEFAULT 0");
                addColumn("accounts", "titleB", "int(11) NOT NULL DEFAULT 0");
                addColumn("accounts", "ownedEmotes", "text NOT NULL DEFAULT ''");
                addColumn("accounts", "unlockedBeacons", "text NOT NULL DEFAULT ''");
                addColumn("characters", "bloodRitual", "int(11) NOT NULL DEFAULT 0");
                addColumn("accounts", "ownedEntrances", "text NOT NULL DEFAULT ''");
                addColumn("characters", "entrance", "int(11) NOT NULL DEFAULT 0");
                addColumn("accounts", "dyePresets", "text NOT NULL DEFAULT ''");
                addColumn("characters", "arcaneStyle", "int(11) NOT NULL DEFAULT 0");
                Action<string, string> addTable = (table, create) =>
                {
                    if (tables.Contains(table)) return;
                    step("create " + table, () =>
                    {
                        cmd.CommandText = create;
                        cmd.ExecuteNonQuery();
                    });
                };
                Action<string, string> run = (what, sql) => step(what, () => { cmd.CommandText = sql; cmd.ExecuteNonQuery(); });
                Action<string, string, string> runIf = (what, probe, sql) => step(what, () =>
                {
                    cmd.CommandText = probe;
                    if (cmd.ExecuteScalar() == null) return;
                    cmd.CommandText = sql;
                    cmd.ExecuteNonQuery();
                });
                addTable("gifts", GiftTable);
                addColumn("gifts", "spoils", "TINYINT(1) NOT NULL DEFAULT 0");
                addColumn("gifts", "expires", "DATETIME NULL DEFAULT NULL");
                runIf("the Crystal of Fortune gifts", "SELECT 1 FROM gifts WHERE itemType=0xf1a0 LIMIT 1;", "UPDATE gifts SET itemType=0x2f04 WHERE itemType=0xf1a0;");
                runIf("the donor ranks 1 to 5 become 0", "SELECT 1 FROM accounts WHERE rank BETWEEN 1 AND 5 LIMIT 1;", "UPDATE accounts SET rank=0 WHERE rank BETWEEN 1 AND 5;");
                addTable("exaltations", ExaltationsTable);
                if (tables.Contains("forge")) forgeTable = true; else step("create forge", EnsureForgeTable);
                if (tables.Contains("potion_storage")) potionTable = true;
                addTable("pets", PetsTable);
                runIf("the Flying Carpet pets", "SELECT 1 FROM pets WHERE petType=0x6136 LIMIT 1;", "UPDATE pets SET petType=0xC616 WHERE petType=0x6136;");
                addColumn("characters", "activePet", "int(11) NOT NULL DEFAULT 0");
                addColumn("accounts", "ownedPetSkins", "text NOT NULL DEFAULT ''");
                addColumn("accounts", "petYardType", "int(11) NOT NULL DEFAULT 1");
                addColumn("accounts", "favoritePet", "int(11) NOT NULL DEFAULT 0");
                addColumn("pets", "invSlots", "int(11) NOT NULL DEFAULT 0");
                addColumn("pets", "items", "varchar(128) NOT NULL DEFAULT '-1,-1,-1,-1,-1,-1,-1,-1'");
                addColumn("pets", "itemDatas", "text NULL");
                addTable("dailyquests", DailyQuestsTable);
                addTable("logincalendar", LoginCalendarTable);
                foreach (var d in ColumnDefaults)
                {
                    string now;
                    if (columns.TryGetValue(d.Item1 + "." + d.Item2, out now) && now == d.Item3) continue;
                    run("default of " + d.Item1 + "." + d.Item2, "ALTER TABLE " + d.Item1 + " ALTER COLUMN " + d.Item2 + " SET DEFAULT " + d.Item3 + ";");
                }
            }
            LimitLockWaits(LockWaitSeconds);
            if (failed.Count > 0)
                log.ErrorFormat("The schema check left {0} change(s) undone, tried again at the next start: {1}. What uses them may fail until then.",
                    failed.Count, string.Join("; ", failed));
        }

        private static readonly Tuple<string, string, string>[] ColumnDefaults =
        {
            Tuple.Create("characters", "tex1", "0"), Tuple.Create("characters", "tex2", "0"), Tuple.Create("characters", "effect", "''"),
            Tuple.Create("characters", "permaSkin", "0"), Tuple.Create("characters", "xpboost", "0"), Tuple.Create("characters", "floors", "0"),
            Tuple.Create("characters", "fameStats", "''"), Tuple.Create("characters", "totalFame", "0"),
            Tuple.Create("accounts", "rank", "0"), Tuple.Create("accounts", "tag", "''"), Tuple.Create("accounts", "namechosen", "0"),
            Tuple.Create("accounts", "verified", "0"), Tuple.Create("accounts", "guild", "0"), Tuple.Create("accounts", "guildRank", "0"),
            Tuple.Create("accounts", "vaultCount", "0"), Tuple.Create("accounts", "starred", "''"), Tuple.Create("accounts", "ignored", "''"),
            Tuple.Create("accounts", "banned", "0"), Tuple.Create("accounts", "locked", "''"), Tuple.Create("accounts", "muted", "0"),
            Tuple.Create("accounts", "accountInUse", "0"),
            Tuple.Create("characters", "pet", "-1"),
        };

        private static int[] StatsOrNull(string value)
        {
            try
            {
                var stats = Utils.FromCommaSepString32(value);
                return stats.Length >= 8 ? stats : null;
            }
            catch (FormatException) { return null; }
            catch (OverflowException) { return null; }
        }

        public void LoadCharacters(Account acc, Chars chrs)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT c.*,d.totalFame AS deathFame,d.killer AS deathKiller,d.time AS deathDate FROM characters c LEFT JOIN death d ON d.accId=c.accId AND d.chrId=c.charId WHERE c.accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                {
                    int ritualCol = -1;
                    for (int i = 0; i < rdr.FieldCount; i++) if (rdr.GetName(i) == "bloodRitual") ritualCol = i;
                    while (rdr.Read())
                    {
                        int[] stats = StatsOrNull(rdr.GetString("stats"));
                        if (stats == null)
                        {
                            log.ErrorFormat("Character {0} of account {1} is left out of the character list: its stats \"{2}\" are not 8 numbers. Repair characters.stats.",
                                rdr.GetInt32("charId"), acc.AccountId, rdr.GetString("stats"));
                            continue;
                        }
                        chrs.Characters.Add(new Char
                        {
                            ObjectType = (short)rdr.GetInt32("charType"),
                            CharacterId = rdr.GetInt32("charId"),
                            Level = rdr.GetInt32("level"),
                            Exp = rdr.GetInt32("exp"),
                            CurrentFame = rdr.GetInt32("fame"),
                            BloodRitual = ritualCol >= 0 && !rdr.IsDBNull(ritualCol) ? rdr.GetInt32(ritualCol) : 0,
                            _Equipment = rdr.GetString("items"),
                            _EquipData = rdr.GetString("itemDatas"),
                            MaxHitPoints = stats[0],
                            HitPoints = rdr.GetInt32("hp"),
                            MaxMagicPoints = stats[1],
                            MagicPoints = rdr.GetInt32("mp"),
                            Attack = stats[2],
                            Defense = stats[3],
                            Speed = stats[4],
                            HpRegen = stats[5],
                            MpRegen = stats[6],
                            Dexterity = stats[7],
                            Tex1 = rdr.GetInt32("tex1"),
                            Tex2 = rdr.GetInt32("tex2"),
                            Effect = rdr.GetString("effect"),
                            Skin = rdr.GetInt32("skin"),
                            PermaSkin = rdr.GetInt32("permaSkin"),
                            XpBoost = rdr.GetInt32("xpboost"),
                            Dead = rdr.GetBoolean("dead"),
                            DeathFame = rdr.IsDBNull(rdr.GetOrdinal("deathFame")) ? 0 : rdr.GetInt32("deathFame"),
                            Killer = rdr.IsDBNull(rdr.GetOrdinal("deathKiller")) ? "Unknown" : rdr.GetString("deathKiller"),
                            DeathTime = rdr.IsDBNull(rdr.GetOrdinal("deathDate")) ? 0 : DateTimeToUnixTimestamp(rdr.GetDateTime("deathDate")),
                            PCStats = rdr.GetString("fameStats"),
                            Floors = rdr.GetInt32("floors"),
                            LastSeen = rdr.GetDateTime("lastSeen") > new DateTime(1970, 1, 2) ? DateTimeToUnixTimestamp(rdr.GetDateTime("lastSeen")) : 0
                        });
                    }
                }
            }
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT d.* FROM death d WHERE d.accId=@id AND NOT EXISTS (SELECT 1 FROM characters c WHERE c.accId=d.accId AND c.charId=d.chrId)";
                cmd.Parameters.AddWithValue("@id", acc.AccountId);
                using (var reader = cmd.ExecuteReader())
                    while (reader.Read())
                        chrs.Characters.Add(new Char { CharacterId = reader.GetInt32("chrId"), ObjectType = reader.GetInt32("charType"), Dead = true, Level = reader.GetInt32("level"),
                            CurrentFame = reader.GetInt32("fame"), DeathFame = reader.GetInt32("totalFame"), DeathTime = DateTimeToUnixTimestamp(reader.GetDateTime("time")),
                            Killer = reader.GetString("killer"), Tex1 = reader.GetInt32("tex1"), Tex2 = reader.GetInt32("tex2"), Skin = reader.GetInt32("skin"), _Equipment = reader.GetString("items") });
            }
            LoadFollowingPets(acc, chrs);
            return;
        }

        private void LoadFollowingPets(Account acc, Chars chrs)
        {
            try
            {
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "SELECT c.charId, p.id, p.skin FROM characters c JOIN pets p ON p.id=c.activePet AND p.accId=c.accId WHERE c.accId=@accId AND c.activePet<>0;";
                    cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                    using (var rdr = cmd.ExecuteReader())
                        while (rdr.Read())
                        {
                            int charId = rdr.GetInt32(0);
                            foreach (var c in chrs.Characters)
                                if (c.CharacterId == charId && !c.Dead) { c.PetId = rdr.GetInt32(1); c.PetSkin = rdr.GetInt32(2); }
                        }
                }
            }
            catch (MySqlException ex)
            {
                log.WarnFormat("following pets of account {0} not read ({1})", acc.AccountId, ex.Message);
            }
        }

        public bool IsClassAvailable(XmlData data, Account account, ushort type)
        {
            XElement cls;
            if (!data.ObjectTypeToElement.TryGetValue(type, out cls) || (string)cls.Element("Class") != "Player") return false;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT available FROM unlockedclasses WHERE accId=@id AND class=@class LIMIT 1";
                cmd.Parameters.AddWithValue("@id", account.AccountId);
                cmd.Parameters.AddWithValue("@class", (string)cls.Attribute("id"));
                if ((string)cmd.ExecuteScalar() == "unrestricted") return true;
            }
            return MeetsUnlockLevels(data, cls, ReadClassStates(account));
        }

        public static bool IsClassAvailable(XmlData data, ushort type, ICollection<string> unrestricted, List<ClassStats> history)
        {
            XElement cls;
            if (!data.ObjectTypeToElement.TryGetValue(type, out cls) || (string)cls.Element("Class") != "Player") return false;
            if (unrestricted.Contains((string)cls.Attribute("id"))) return true;
            return MeetsUnlockLevels(data, cls, history);
        }

        private static bool MeetsUnlockLevels(XmlData data, XElement cls, List<ClassStats> history)
        {
            foreach (var requirement in cls.Elements("UnlockLevel"))
            {
                ushort requiredType;
                if (!data.IdToObjectType.TryGetValue(requirement.Value, out requiredType)) return false;
                int level = (int?)requirement.Attribute("level") ?? int.MaxValue;
                if (!history.Any(state => state.ObjectType == requiredType && state.BestLevel >= level)) return false;
            }
            return true;
        }
        public static Char CreateCharacter(XmlData dat, ushort type, int chrId)
        {
            XElement cls = dat.ObjectTypeToElement[type];
            if (cls == null) return null;
            return new Char
            {
                ObjectType = type,
                CharacterId = chrId,
                Level = 1,
                Exp = 0,
                CurrentFame = 0,
                _Equipment = cls.Element("Equipment").Value,
                EquipData = new ItemData[12],
                MaxHitPoints = int.Parse(cls.Element("MaxHitPoints").Value),
                HitPoints = int.Parse(cls.Element("MaxHitPoints").Value),
                MaxMagicPoints = int.Parse(cls.Element("MaxMagicPoints").Value),
                MagicPoints = int.Parse(cls.Element("MaxMagicPoints").Value),
                Attack = int.Parse(cls.Element("Attack").Value),
                Defense = int.Parse(cls.Element("Defense").Value),
                Speed = int.Parse(cls.Element("Speed").Value),
                Dexterity = int.Parse(cls.Element("Dexterity").Value),
                HpRegen = int.Parse(cls.Element("HpRegen").Value),
                MpRegen = int.Parse(cls.Element("MpRegen").Value),
                Tex1 = 0,
                Tex2 = 0,
                Effect = "",
                Skin = -1,
                PermaSkin = 0,
                XpBoost = 0,
                Dead = false,
                PCStats = "",
                FameStats = new FameStats(),
                Floors = 0
            };
        }

        public Char LoadCharacter(Account acc, int charId)
        {
            Char ret;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT * FROM characters WHERE accId=@accId AND charId=@charId;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                cmd.Parameters.AddWithValue("@charId", charId);
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.HasRows)
                        ret = null;
                    else
                    {
                        rdr.Read();
                        int[] stats = Utils.FromCommaSepString32(rdr.GetString("stats"));
                        ret = new Char
                        {
                            ObjectType = (short)rdr.GetInt32("charType"),
                            CharacterId = rdr.GetInt32("charId"),
                            Level = rdr.GetInt32("level"),
                            Exp = rdr.GetInt32("exp"),
                            CurrentFame = rdr.GetInt32("fame"),
                            _Equipment = rdr.GetString("items"),
                            BackpackSlots = rdr.GetInt32("backpackSlots"),
                            BloodRitual = rdr.GetInt32("bloodRitual"),
                            Entrance = Column(rdr, "entrance"),
                            ArcaneStyle = rdr.GetInt32("arcaneStyle"),
                            LootDropTimer = rdr.GetInt32("lootDropTimer"),
                            LootTierTimer = rdr.GetInt32("lootTierTimer"),
                            _EquipData = rdr.GetString("itemDatas"),
                            MaxHitPoints = stats[0],
                            HitPoints = rdr.GetInt32("hp"),
                            MaxMagicPoints = stats[1],
                            MagicPoints = rdr.GetInt32("mp"),
                            Attack = stats[2],
                            Defense = stats[3],
                            Speed = stats[4],
                            HpRegen = stats[5],
                            MpRegen = stats[6],
                            Dexterity = stats[7],
                            Tex1 = rdr.GetInt32("tex1"),
                            Tex2 = rdr.GetInt32("tex2"),
                            Effect = rdr.GetString("effect"),
                            Skin = rdr.GetInt32("skin"),
                            PermaSkin = rdr.GetInt32("permaSkin"),
                            XpBoost = rdr.GetInt32("xpboost"),
                            Dead = rdr.GetBoolean("dead"),
                            PCStats = rdr.GetString("fameStats"),
                            QuickSlots = rdr.GetString("quickSlots"),
                        };
                        ret.FameStats = new FameStats();
                        if (!string.IsNullOrEmpty(ret.PCStats))
                            ret.FameStats.Read(
                                Zlib.Decompress(
                                    Convert.FromBase64String(ret.PCStats.Replace('-', '+').Replace('_', '/'))));
                    }
                }
            }
            return ret;
        }

        public void SaveCharacter(Account acc, Char chr)
        {
            using (var tx = BeginTransaction())
            {
                SaveCharacter(tx, acc, chr);
                try { tx.Commit(); }
                catch (Exception e) { throw new UncertainWriteException("the character save's COMMIT failed", e); }
            }
        }

        private void SaveCharacter(MySqlTransaction tx, Account acc, Char chr)
        {
            MySqlCommand cmd = CreateQuery();
            cmd.Transaction = tx;
            cmd.CommandText = @"UPDATE characters SET 
level=@level, 
exp=@exp, 
fame=@fame, 
items=@items, 
itemDatas=@itemDatas,
stats=@stats, 
hp=@hp, 
mp=@mp, 
tex1=@tex1, 
tex2=@tex2, 
effect=@effect,
skin=@skin,
permaSkin=@pskin,
xpboost=@xpboost,
quickSlots=@quickSlots,
backpackSlots=@backpackSlots,
bloodRitual=@bloodRitual,
arcaneStyle=@arcaneStyle,
heldChest=@heldChest,
lootDropTimer=@lootDropTimer,
lootTierTimer=@lootTierTimer,
fameStats=@fameStats
WHERE accId=@accId AND charId=@charId;";
            cmd.Parameters.AddWithValue("@accId", acc.AccountId);
            cmd.Parameters.AddWithValue("@charId", chr.CharacterId);

            cmd.Parameters.AddWithValue("@level", chr.Level);
            cmd.Parameters.AddWithValue("@exp", chr.Exp);
            cmd.Parameters.AddWithValue("@fame", chr.CurrentFame);
            cmd.Parameters.AddWithValue("@items", chr._Equipment);
            cmd.Parameters.AddWithValue("@itemDatas", chr._EquipData);
            cmd.Parameters.AddWithValue("@stats", Utils.GetCommaSepString(new[]
            {
                chr.MaxHitPoints,
                chr.MaxMagicPoints,
                chr.Attack,
                chr.Defense,
                chr.Speed,
                chr.HpRegen,
                chr.MpRegen,
                chr.Dexterity            }));
            cmd.Parameters.AddWithValue("@hp", chr.HitPoints);
            cmd.Parameters.AddWithValue("@mp", chr.MagicPoints);
            cmd.Parameters.AddWithValue("@tex1", chr.Tex1);
            cmd.Parameters.AddWithValue("@tex2", chr.Tex2);
            cmd.Parameters.AddWithValue("@effect", chr.Effect);
            cmd.Parameters.AddWithValue("@skin", chr.Skin);
            cmd.Parameters.AddWithValue("@pskin", chr.PermaSkin);
            cmd.Parameters.AddWithValue("@xpboost", chr.XpBoost);
            cmd.Parameters.AddWithValue("@quickSlots", chr.QuickSlots ?? "");
            cmd.Parameters.AddWithValue("@backpackSlots", chr.BackpackSlots);
            cmd.Parameters.AddWithValue("@bloodRitual", chr.BloodRitual);
            cmd.Parameters.AddWithValue("@arcaneStyle", chr.ArcaneStyle);
            cmd.Parameters.AddWithValue("@heldChest", chr.HeldChest ?? "");
            cmd.Parameters.AddWithValue("@lootDropTimer", chr.LootDropTimer);
            cmd.Parameters.AddWithValue("@lootTierTimer", chr.LootTierTimer);
            if (chr.FameStats.BeatBestLevel == 0 && chr.Level > 1)
            {
                using (var best = CreateQuery())
                {
                    best.Transaction = tx;
                    best.CommandText = "SELECT bestLv FROM classstats WHERE accId=@accId AND objType=@objType;";
                    best.Parameters.AddWithValue("@accId", acc.AccountId);
                    best.Parameters.AddWithValue("@objType", chr.ObjectType);
                    object old = best.ExecuteScalar();
                    if (old != null && old != DBNull.Value && Convert.ToInt32(old) > 0 && chr.Level > Convert.ToInt32(old))
                        chr.FameStats.BeatBestLevel = 1;
                }
            }
            chr.PCStats =
                Convert.ToBase64String(Zlib.Compress(chr.FameStats.Write()))
                    .Replace('+', '-')
                    .Replace('/', '_');
            cmd.Parameters.AddWithValue("@fameStats", chr.PCStats);
            cmd.ExecuteNonQuery();

            cmd = CreateQuery();
            cmd.Transaction = tx;
            cmd.CommandText = @"INSERT INTO classstats(accId, objType, bestLv, bestFame)
VALUES(@accId, @objType, @bestLv, @bestFame) 
ON DUPLICATE KEY UPDATE 
bestLv = GREATEST(bestLv, @bestLv), 
bestFame = GREATEST(bestFame, @bestFame);";
            cmd.Parameters.AddWithValue("@accId", acc.AccountId);
            cmd.Parameters.AddWithValue("@objType", chr.ObjectType);
            cmd.Parameters.AddWithValue("@bestLv", chr.Level);
            cmd.Parameters.AddWithValue("@bestFame", chr.CurrentFame);
            cmd.ExecuteNonQuery();
        }

        public void Death(XmlData dat, Account acc, Char chr, string killer)
        {
            using (var tx = BeginTransaction())
            {
                SaveCharacter(tx, acc, chr);
                Death(tx, dat, acc, chr, killer);
                try { tx.Commit(); }
                catch (Exception e) { throw new UncertainWriteException("the death's COMMIT failed", e); }
            }
        }

        private void Death(MySqlTransaction tx, XmlData dat, Account acc, Char chr, string killer)
        {
            using (var best = CreateQuery())
            {
                best.Transaction = tx;
                best.CommandText = "SELECT COALESCE(MAX(totalFame), 0) FROM death;";
                chr.FameStats.RealmBestFame = Convert.ToInt32(best.ExecuteScalar());
            }
            int finalFame = chr.FameStats.CalculateTotal(dat, chr, chr.CurrentFame);
            chr.PCStats =
                Convert.ToBase64String(Zlib.Compress(chr.FameStats.Write()))
                    .Replace('+', '-')
                    .Replace('/', '_');
            var cmd = CreateQuery();
            cmd.Transaction = tx;
            cmd.CommandText = @"UPDATE characters SET
dead=TRUE,
deathTime=NOW()
WHERE accId=@accId AND charId=@charId AND dead=FALSE;";
            cmd.Parameters.AddWithValue("@accId", acc.AccountId);
            cmd.Parameters.AddWithValue("@charId", chr.CharacterId);
            bool newlyDead = cmd.ExecuteNonQuery() > 0;

            if (newlyDead)
            {
                cmd = CreateQuery();
                cmd.Transaction = tx;
                cmd.CommandText = @"UPDATE stats SET
fame=fame+@amount,
totalFame=totalFame+@amount
WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                cmd.Parameters.AddWithValue("@amount", finalFame);
                cmd.ExecuteNonQuery();
            }

            cmd = CreateQuery();
            cmd.Transaction = tx;
            cmd.CommandText =
            @"INSERT INTO death(accId, chrId, name, charType, level, tex1, tex2, skin, items, fame, fameStats, totalFame, firstBorn, killer, bonuses) 
VALUES(@accId, @chrId, @name, @objType, @level, @tex1, @tex2, @skin, @items, @fame, @fameStats, @totalFame, @firstBorn, @killer, @bonuses)
ON DUPLICATE KEY UPDATE name=VALUES(name), charType=VALUES(charType), level=VALUES(level), tex1=VALUES(tex1), tex2=VALUES(tex2), skin=VALUES(skin), items=VALUES(items), fame=VALUES(fame), fameStats=VALUES(fameStats), totalFame=VALUES(totalFame), firstBorn=VALUES(firstBorn), killer=VALUES(killer), bonuses=VALUES(bonuses);";
            cmd.Parameters.AddWithValue("@accId", acc.AccountId);
            cmd.Parameters.AddWithValue("@chrId", chr.CharacterId);
            cmd.Parameters.AddWithValue("@name", acc.Name);
            cmd.Parameters.AddWithValue("@objType", chr.ObjectType);
            cmd.Parameters.AddWithValue("@level", chr.Level);
            cmd.Parameters.AddWithValue("@tex1", chr.Tex1);
            cmd.Parameters.AddWithValue("@tex2", chr.Tex2);
            cmd.Parameters.AddWithValue("@skin", chr.Skin);
            cmd.Parameters.AddWithValue("@items", chr._Equipment);
            cmd.Parameters.AddWithValue("@fame", chr.CurrentFame);
            cmd.Parameters.AddWithValue("@fameStats", chr.PCStats);
            cmd.Parameters.AddWithValue("@totalFame", finalFame);
            cmd.Parameters.AddWithValue("@firstBorn", false);
            cmd.Parameters.AddWithValue("@killer", killer);
            cmd.Parameters.AddWithValue("@bonuses", FameStats.EncodeBonuses(chr.FameStats.Bonuses(dat, chr, chr.CurrentFame)));
            cmd.ExecuteNonQuery();
        }

        public Offer GetOffer(int tradeId, Account acc)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT * FROM market WHERE id=@id";
                cmd.Parameters.AddWithValue("@id", tradeId);

                using (MySqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.HasRows)
                        return null;
                    else
                    {
                        rdr.Read();
                    }

                    return new Offer
                    {
                        Id = rdr.GetInt32("id"),
                        AccId = rdr.GetInt32("accId"),

                        Mine = acc != null ? rdr.GetInt32("accId") == acc.AccountId : false,
                        Status = rdr.GetInt32("status"),

                        _OfferItems = rdr.GetString("offerItems"),
                        _OfferData = rdr.GetString("offerData"),

                        _RequestItems = rdr.GetString("requestItems"),
                        _RequestData = rdr.GetString("requestData")
                    };
                }
            }
        }

        private void SaveItems(MySqlTransaction tx, Account acc, Char chr)
        {
            using (var cmd = CreateQuery())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "UPDATE characters SET items=@items, itemDatas=@itemDatas, heldChest=@heldChest WHERE accId=@accId AND charId=@charId;";
                cmd.Parameters.AddWithValue("@heldChest", chr.HeldChest ?? "");
                cmd.Parameters.AddWithValue("@items", chr._Equipment);
                cmd.Parameters.AddWithValue("@itemDatas", chr._EquipData);
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                cmd.Parameters.AddWithValue("@charId", chr.CharacterId);
                if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("character row not found");
            }
        }

        public void CreateOffer(Account acc, Char chr, Offer offer)
        {
            using (var tx = BeginTransaction())
            {
                try
                {
                    SaveItems(tx, acc, chr);
                    using (var cmd = CreateQuery())
                    {
                        cmd.Transaction = tx;
                        cmd.CommandText =
                        @"INSERT INTO market(accId, status, offerItems, offerData, requestItems, requestData)
VALUES(@accId, 0, @offerItems, @offerData, @requestItems, @requestData);";
                        cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                        cmd.Parameters.AddWithValue("@offerItems", offer._OfferItems);
                        cmd.Parameters.AddWithValue("@offerData", offer._OfferData);
                        cmd.Parameters.AddWithValue("@requestItems", offer._RequestItems);
                        cmd.Parameters.AddWithValue("@requestData", offer._RequestData);
                        cmd.ExecuteNonQuery();
                    }
                    tx.Commit();
                }
                catch { tx.Rollback(); throw; }
            }
        }

        public bool BuyOffer(int tradeId, Account buyer, Char chr, string paidData)
        {
            using (var tx = BeginTransaction())
            {
                try
                {
                    int changed;
                    using (var cmd = CreateQuery())
                    {
                        cmd.Transaction = tx;
                        cmd.CommandText = "UPDATE market SET status=2, requestData=@paid WHERE id=@id AND status=0 AND accId<>@buyer";
                        cmd.Parameters.AddWithValue("@paid", paidData);
                        cmd.Parameters.AddWithValue("@id", tradeId);
                        cmd.Parameters.AddWithValue("@buyer", buyer.AccountId);
                        changed = cmd.ExecuteNonQuery();
                    }
                    if (changed != 1) { tx.Rollback(); return false; }
                    SaveItems(tx, buyer, chr);
                    tx.Commit();
                    return true;
                }
                catch { tx.Rollback(); throw; }
            }
        }

        public bool CollectOffer(int tradeId, int status, Account owner, Char chr)
        {
            using (var tx = BeginTransaction())
            {
                try
                {
                    int changed;
                    using (var cmd = CreateQuery())
                    {
                        cmd.Transaction = tx;
                        cmd.CommandText = "DELETE FROM market WHERE id=@id AND status=@status AND accId=@owner";
                        cmd.Parameters.AddWithValue("@id", tradeId);
                        cmd.Parameters.AddWithValue("@status", status);
                        cmd.Parameters.AddWithValue("@owner", owner.AccountId);
                        changed = cmd.ExecuteNonQuery();
                    }
                    if (changed != 1) { tx.Rollback(); return false; }
                    SaveItems(tx, owner, chr);
                    tx.Commit();
                    return true;
                }
                catch { tx.Rollback(); throw; }
            }
        }

        public bool CancelOffer(int tradeId, int ownerId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE market SET status=1 WHERE id=@id AND status=0 AND accId=@owner";
                cmd.Parameters.AddWithValue("@id", tradeId);
                cmd.Parameters.AddWithValue("@owner", ownerId);
                return cmd.ExecuteNonQuery() == 1;
            }
        }

        public void UpdateLastSeen(int accId, int charId, string location)
        {
            string currentDate = DateTime.UtcNow.ToString("yyyy-MM-dd:HH-mm-ss");
            MySqlCommand cmd = CreateQuery();
            cmd.CommandText = "UPDATE accounts SET lastSeen=@lastSeen WHERE id=@accId;";
            cmd.Parameters.AddWithValue("@lastSeen", currentDate);
            cmd.Parameters.AddWithValue("@accId", accId);
            cmd.ExecuteScalar();

            cmd = CreateQuery();
            cmd.CommandText = "UPDATE characters SET lastSeen=@lastSeen, lastLocation=@location WHERE accId=@accId AND charId=@charId;";
            cmd.Parameters.AddWithValue("@lastSeen", currentDate);
            cmd.Parameters.AddWithValue("@location", location ?? String.Empty);
            cmd.Parameters.AddWithValue("@accId", accId);
            cmd.Parameters.AddWithValue("@charId", charId);
            cmd.ExecuteScalar();
        }

        public static string LockOwner;
        public const int LockTimeoutSeconds = 300;

        public bool CheckAccountInUse(Account acc, ref int? timeout)
        {
            MySqlCommand cmd = CreateQuery();
            cmd.CommandText = "SELECT accountInUse, TIMESTAMPDIFF(SECOND, lockHeartbeat, NOW()) FROM accounts WHERE id=@accId;";
            cmd.Parameters.AddWithValue("@accId", acc.AccountId);
            bool locked = false;
            using (MySqlDataReader rdr = cmd.ExecuteReader())
            {
                while (rdr.Read())
                {
                    locked = rdr.GetInt32(0) == 1;
                    if (!locked) continue;
                    if (!rdr.IsDBNull(1))
                    {
                        int left = LockTimeoutSeconds - rdr.GetInt32(1);
                        if (left > 0)
                        {
                            timeout = left;
                            return true;
                        }
                    }
                }
            }
            if (locked) ReleaseStaleLock(acc);
            return false;
        }

        void ReleaseStaleLock(Account acc)
        {
            MySqlCommand cmd = CreateQuery();
            cmd.CommandText = "UPDATE accounts SET accountInUse=0, activeCharacterId=NULL, lockOwner=NULL, lockHeartbeat=NULL WHERE id=@accId AND accountInUse=1 " +
                "AND (lockHeartbeat IS NULL OR lockHeartbeat < NOW() - INTERVAL @timeout SECOND);";
            cmd.Parameters.AddWithValue("@accId", acc.AccountId);
            cmd.Parameters.AddWithValue("@timeout", LockTimeoutSeconds);
            cmd.ExecuteNonQuery();
        }

        public bool LockAccount(Account acc)
        {
            if (acc == null) return false;
            string owner = LockOwner ?? "unknown";
            MySqlCommand cmd = CreateQuery();
            cmd.CommandText = "UPDATE accounts SET accountInUse=1, lockOwner=@owner, lockHeartbeat=NOW() WHERE id=@accId AND " +
                "(accountInUse=0 OR lockOwner=@owner OR lockHeartbeat IS NULL OR lockHeartbeat < NOW() - INTERVAL @timeout SECOND);";
            cmd.Parameters.AddWithValue("@owner", owner);
            cmd.Parameters.AddWithValue("@accId", acc.AccountId);
            cmd.Parameters.AddWithValue("@timeout", LockTimeoutSeconds);
            if (cmd.ExecuteNonQuery() > 0) return true;
            return HoldsLock(acc);
        }

        bool HoldsLock(Account acc)
        {
            MySqlCommand cmd = CreateQuery();
            cmd.CommandText = "SELECT 1 FROM accounts WHERE id=@accId AND accountInUse=1 AND lockOwner=@owner;";
            cmd.Parameters.AddWithValue("@accId", acc.AccountId);
            cmd.Parameters.AddWithValue("@owner", LockOwner ?? "unknown");
            return cmd.ExecuteScalar() != null;
        }

        public bool RenewAccountLock(Account acc)
        {
            if (acc == null) return false;
            MySqlCommand cmd = CreateQuery();
            cmd.CommandText = "UPDATE accounts SET lockHeartbeat=NOW() WHERE id=@accId AND accountInUse=1 AND lockOwner=@owner;";
            cmd.Parameters.AddWithValue("@accId", acc.AccountId);
            cmd.Parameters.AddWithValue("@owner", LockOwner ?? "unknown");
            if (cmd.ExecuteNonQuery() > 0 || HoldsLock(acc)) return true;
            return LockAccount(acc);
        }

        public void UnlockAccount(Account acc)
        {
            if (acc == null) return;
            MySqlCommand cmd = CreateQuery();
            cmd.CommandText = "UPDATE accounts SET accountInUse=0, activeCharacterId=NULL, lockOwner=NULL, lockHeartbeat=NULL WHERE id=@accId" +
                (LockOwner == null ? ";" : " AND (lockOwner IS NULL OR lockOwner=@owner);");
            cmd.Parameters.AddWithValue("@accId", acc.AccountId);
            if (LockOwner != null) cmd.Parameters.AddWithValue("@owner", LockOwner);
            cmd.ExecuteScalar();
        }
        public void UnlockAllAccounts()
        {
            MySqlCommand cmd = CreateQuery();
            cmd.CommandText = "UPDATE accounts SET accountInUse=0,activeCharacterId=NULL,lockOwner=NULL,lockHeartbeat=NULL WHERE accountInUse=1";
            cmd.ExecuteScalar();
        }
    }

    public class UncertainWriteException : Exception
    {
        public UncertainWriteException(string message, Exception inner) : base(message, inner) { }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
