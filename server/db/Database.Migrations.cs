using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using MySqlConnector;

namespace db
{
    public class MigrationException : Exception
    {
        public MigrationException(string message, Exception inner = null) : base(message, inner) { }
    }

    public partial class Database
    {
        private static readonly string[] ByHandBefore2192 =
        {
            "0001-base.sql", "0002-schema-fixes-for-existing-db.sql", "0003-engine-and-indexes.sql", "0004-unique-account-uuid.sql",
            "0005-quick-slots.sql", "0006-column-defaults.sql", "0007-death-level.sql", "0008-backpack-slots.sql", "0009-death-bonuses.sql",
            "0010-blood-ritual.sql", "0011-owned-skins.sql", "0012-gifts.sql", "0013-exaltations.sql", "0014-forge.sql", "0015-pets.sql",
            "0016-gift-spoils.sql", "0017-pet-yard.sql", "0018-owned-dyes.sql", "0019-dust.sql", "0020-daily-quests.sql",
            "0021-pet-favorite.sql", "0022-pet-saddlebag.sql", "0023-login-calendar.sql", "0024-dye-presets.sql", "0025-wardrobe-tabs.sql",
            "0026-entrances.sql", "0027-arcane-style.sql", "0028-owned-emotes.sql", "0029-unlocked-beacons.sql", "0036-accelerators.sql",
            "0038-friends.sql", "0040-exalt-type-ids.sql",
        };

        public const string RecordedBuild = "pre-2192";

        public static bool MigrateAtStart(string connStr, bool schemaAhead, string build)
        {
            try
            {
                Migrate(connStr, Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "migrations"), schemaAhead, build);
                return true;
            }
            catch (MigrationException ex) { log.FatalFormat("The server does not start: {0}", ex.Message); }
            catch (Exception ex) { log.Fatal("The server does not start: the schema version could not be read or applied", ex); }
            return false;
        }

        public static int Migrate(string connStr, string folder, bool schemaAhead, string build)
        {
            if (!Directory.Exists(folder)) throw new MigrationException("no migrations folder at " + folder + " (build-server.ps1 copies server/db/migrations there)");
            var files = Directory.GetFiles(folder, "*.sql").Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToList();
            build = string.IsNullOrEmpty(build) ? "?" : build.Length > 16 ? build.Substring(0, 16) : build;
            var b = new MySqlConnectionStringBuilder(connStr)
            {
                AllowUserVariables = true,
                IgnoreCommandTransaction = true,
                Pooling = false,
            };
            using (var con = new MySqlConnection(b.ConnectionString))
            {
                try { con.Open(); }
                catch (Exception ex) { throw new MigrationException("could not open the database to read its schema version: " + ex.Message, ex); }
                Func<string, object> scalar = sql => { using (var cmd = new MySqlCommand(sql, con)) return cmd.ExecuteScalar(); };
                Action<string> exec = sql => { using (var cmd = new MySqlCommand(sql, con)) cmd.ExecuteNonQuery(); };

                if (Convert.ToInt32(scalar("SELECT IFNULL(GET_LOCK(CONCAT('schema_version.', DATABASE()), 120), 0);")) != 1)
                    throw new MigrationException("another server held the schema_version lock for 120 s");
                try
                {
                    exec("SET SESSION lock_wait_timeout=3, innodb_lock_wait_timeout=3;");
                    bool hadTable = Convert.ToInt32(scalar("SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='schema_version';")) > 0;
                    bool hasAccounts = Convert.ToInt32(scalar("SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='accounts';")) > 0;
                    if (!hadTable)
                        exec("CREATE TABLE IF NOT EXISTS schema_version (name VARCHAR(128) NOT NULL, applied_at DATETIME NOT NULL, " +
                             "build VARCHAR(16) NOT NULL DEFAULT '', PRIMARY KEY (name)) ENGINE=InnoDB DEFAULT CHARSET=utf8;");

                    var applied = new HashSet<string>(StringComparer.Ordinal);
                    using (var cmd = new MySqlCommand("SELECT name FROM schema_version;", con))
                    using (var rdr = cmd.ExecuteReader())
                        while (rdr.Read()) applied.Add(rdr.GetString(0));
                    foreach (var name in applied.Where(n => !files.Contains(n)).OrderBy(n => n, StringComparer.Ordinal))
                    {
                        if (!schemaAhead)
                            throw new MigrationException("database schema " + name + " is newer than this build (schemaAhead:true in the cfg starts it anyway)");
                        log.WarnFormat("Schema: database schema {0} is newer than this build; starting anyway (schemaAhead:true)", name);
                    }

                    if (!hadTable && hasAccounts)
                    {
                        foreach (var name in ByHandBefore2192.Where(files.Contains))
                        {
                            using (var cmd = new MySqlCommand("INSERT IGNORE INTO schema_version (name, applied_at, build) VALUES (@n, UTC_TIMESTAMP(), @b);", con))
                            {
                                cmd.Parameters.AddWithValue("@n", name);
                                cmd.Parameters.AddWithValue("@b", RecordedBuild);
                                cmd.ExecuteNonQuery();
                            }
                            applied.Add(name);
                        }
                        log.InfoFormat("Schema: schema_version created; {0} migrations applied by hand before #2192 recorded without running", ByHandBefore2192.Count(files.Contains));
                    }

                    int ran = 0;
                    foreach (var name in files.Where(n => !applied.Contains(n)))
                    {
                        ApplyMigration(con, name, File.ReadAllText(Path.Combine(folder, name)), build);
                        ran++;
                    }
                    if (ran > 0) log.InfoFormat("Schema: {0} migration(s) applied; the database is at {1}", ran, files.LastOrDefault());
                    return ran;
                }
                finally
                {
                    try { exec("DO RELEASE_LOCK(CONCAT('schema_version.', DATABASE()));"); } catch (Exception) { }
                }
            }
        }

        private static void ApplyMigration(MySqlConnection con, string name, string text, string build)
        {
            var known = ReadSchemaObjects(con);
            var rx = new SchemaRx();
            string current = null;
            try
            {
                using (var cmd = new MySqlCommand("SET autocommit=0;", con)) cmd.ExecuteNonQuery();
                foreach (var stmt in SplitStatements(text))
                {
                    if (AlreadyThere(stmt, known, rx)) continue;
                    current = stmt;
                    for (int attempt = 1; ; attempt++)
                    {
                        try
                        {
                            using (var cmd = new MySqlCommand(stmt, con)) { cmd.CommandTimeout = 0; cmd.ExecuteNonQuery(); }
                            break;
                        }
                        catch (MySqlException ex) when (ex.Number == 1205 && attempt < 3)
                        {
                            log.WarnFormat("Schema: {0} waited too long for a lock ({1}); trying once more", name, ex.Message);
                        }
                    }
                }
                current = null;
                using (var cmd = new MySqlCommand("INSERT INTO schema_version (name, applied_at, build) VALUES (@n, UTC_TIMESTAMP(), @b);", con))
                {
                    cmd.Parameters.AddWithValue("@n", name);
                    cmd.Parameters.AddWithValue("@b", build);
                    cmd.ExecuteNonQuery();
                }
                using (var cmd = new MySqlCommand("COMMIT; SET autocommit=1;", con)) cmd.ExecuteNonQuery();
                log.InfoFormat("Schema: applied {0}", name);
            }
            catch (Exception ex)
            {
                try { using (var cmd = new MySqlCommand("ROLLBACK; SET autocommit=1;", con)) cmd.ExecuteNonQuery(); } catch (Exception) { }
                var what = current == null ? "its schema_version row" : "the statement " + Shorten(current);
                throw new MigrationException("migration " + name + " failed at " + what + ": " + ex.Message, ex);
            }
        }

        private static string Shorten(string stmt)
        {
            var one = Regex.Replace(StripComments(stmt), @"\s+", " ", RegexOptions.None, TimeSpan.FromSeconds(1)).Trim();
            return one.Length > 200 ? one.Substring(0, 200) + "..." : one;
        }

        public static List<string> SplitStatements(string text)
        {
            var result = new List<string>();
            var delimiter = ";";
            var sb = new StringBuilder();
            text = text.Replace("\r\n", "\n");
            int i = 0;
            bool lineStart = true;
            while (i < text.Length)
            {
                if (lineStart)
                {
                    int eol = text.IndexOf('\n', i); if (eol < 0) eol = text.Length;
                    var line = text.Substring(i, eol - i).Trim();
                    if (line.StartsWith("DELIMITER ", StringComparison.OrdinalIgnoreCase) && StripComments(sb.ToString()).Trim().Length == 0)
                    {
                        delimiter = line.Substring(10).Trim();
                        sb.Clear();
                        i = eol + 1;
                        continue;
                    }
                }
                char c = text[i];
                lineStart = c == '\n';
                if (c == '\'' || c == '"' || c == '`')
                {
                    int end = i + 1;
                    while (end < text.Length && text[end] != c) { if (text[end] == '\\' && c != '`') end++; end++; }
                    sb.Append(text, i, Math.Min(end + 1, text.Length) - i);
                    i = end + 1;
                    continue;
                }
                if ((c == '-' && i + 2 < text.Length && text[i + 1] == '-' && char.IsWhiteSpace(text[i + 2])) || c == '#')
                {
                    int eol = text.IndexOf('\n', i); if (eol < 0) eol = text.Length;
                    sb.Append(text, i, eol - i);
                    i = eol;
                    continue;
                }
                if (c == '/' && i + 1 < text.Length && text[i + 1] == '*')
                {
                    int end = text.IndexOf("*/", i + 2, StringComparison.Ordinal); end = end < 0 ? text.Length : end + 2;
                    sb.Append(text, i, end - i);
                    i = end;
                    continue;
                }
                if (string.CompareOrdinal(text, i, delimiter, 0, delimiter.Length) == 0)
                {
                    Add(result, sb.ToString());
                    sb.Clear();
                    i += delimiter.Length;
                    continue;
                }
                sb.Append(c);
                i++;
            }
            Add(result, sb.ToString());
            return result;
        }

        private static void Add(List<string> result, string stmt)
        {
            if (StripComments(stmt).Trim().Length > 0) result.Add(stmt.Trim());
        }

        private static string StripComments(string stmt)
        {
            return string.Join("\n", stmt.Replace("\r\n", "\n").Split('\n').Where(l => !l.TrimStart().StartsWith("--") && !l.TrimStart().StartsWith("#")));
        }

        private sealed class SchemaRx
        {
            internal readonly Regex AddColumnRx = new Regex(@"^\s*ALTER\s+TABLE\s+`?(\w+)`?\s+ADD\s+COLUMN\s+(?:IF\s+NOT\s+EXISTS\s+)?`?(\w+)`?", RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);
            internal readonly Regex CreateTableRx = new Regex(@"^\s*CREATE\s+TABLE\s+(?:IF\s+NOT\s+EXISTS\s+)?`?(\w+)`?", RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);
            internal readonly Regex CreateIndexRx = new Regex(@"^\s*CREATE\s+INDEX\s+(?:IF\s+NOT\s+EXISTS\s+)?`?(\w+)`?\s+ON\s+`?(\w+)`?", RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);
            internal readonly Regex MoreClausesRx = new Regex(@",\s*(ADD|DROP|ALTER|MODIFY|CHANGE)\b", RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);
        }

        public const string NotLeftoverTable = @" AND TABLE_NAME NOT LIKE 'zz\_%' AND TABLE_NAME NOT LIKE '%\_backup\_%' AND TABLE_NAME NOT LIKE '%\_sbtax%'";

        private static HashSet<string> ReadSchemaObjects(MySqlConnection con)
        {
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var sql in new[]
            {
                "SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE()" + NotLeftoverTable + ";",
                "SELECT CONCAT(TABLE_NAME, '.', COLUMN_NAME) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE()" + NotLeftoverTable + ";",
                "SELECT CONCAT(TABLE_NAME, '#', INDEX_NAME) FROM information_schema.STATISTICS WHERE TABLE_SCHEMA=DATABASE()" + NotLeftoverTable + ";",
            })
                using (var cmd = new MySqlCommand(sql, con))
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read()) known.Add(rdr.GetString(0));
            return known;
        }

        private static bool AlreadyThere(string stmt, HashSet<string> known, SchemaRx rx)
        {
            var s = StripComments(stmt);
            var m = rx.AddColumnRx.Match(s);
            if (m.Success) return !rx.MoreClausesRx.IsMatch(s) && known.Contains(m.Groups[1].Value + "." + m.Groups[2].Value);
            m = rx.CreateIndexRx.Match(s);
            if (m.Success) return known.Contains(m.Groups[2].Value + "#" + m.Groups[1].Value);
            m = rx.CreateTableRx.Match(s);
            return m.Success && known.Contains(m.Groups[1].Value);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
