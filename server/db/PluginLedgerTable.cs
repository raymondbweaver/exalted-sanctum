using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using log4net;
using MySqlConnector;
using Newtonsoft.Json;

namespace db
{
    public sealed class PluginLedgerTable : IPluginLedger
    {
        private static readonly ILog log = LogManager.GetLogger(typeof (PluginLedgerTable));
        private const int LockSeconds = 30;
        private readonly string connection, file;

        public PluginLedgerTable(string connection, string file)
        {
            this.connection = connection;
            this.file = file;
        }

        public void Update(Func<PluginLedgerBook, bool> extend)
        {
            PluginLedgerBook book;
            try
            {
                using (var con = new MySqlConnection(new MySqlConnectionStringBuilder(connection) { Pooling = false }.ConnectionString))
                {
                    con.Open();
                    if (Convert.ToInt32(Scalar(con, "SELECT IFNULL(GET_LOCK(CONCAT('pluginids.', DATABASE()), " + LockSeconds + "), 0);")) != 1)
                        throw new PluginLedgerException("another server held the table pluginids for " + LockSeconds + " s");
                    book = ReadAll(con);
                    string problem = book.Problem();
                    if (problem != null) throw new PluginLedgerException("the table pluginids: " + problem);
                    var before = book.Rows.ToDictionary(Key, Text);
                    Import(book);
                    extend(book);
                    Write(con, book.Rows.Where(r => { string was; return !before.TryGetValue(Key(r), out was) || was != Text(r); }).ToList());
                }
            }
            catch (Exception e) when (e is MySqlException || e is InvalidOperationException || e is TimeoutException)
            {
                throw new PluginLedgerException("the table pluginids could not be read or written: " + e.Message, e);
            }
            Copy(book);
        }

        private static string Key(PluginLedgerRow r) { return r.Kind + "|" + r.Type; }
        private static string Text(PluginLedgerRow r) { return JsonConvert.SerializeObject(r); }

        private static object Scalar(MySqlConnection con, string sql) { using (var cmd = new MySqlCommand(sql, con)) return cmd.ExecuteScalar(); }

        private static PluginLedgerBook ReadAll(MySqlConnection con)
        {
            var book = new PluginLedgerBook();
            using (var cmd = new MySqlCommand("SELECT kind, plugin, name, type, class, item, slotType, quickStack, displayName FROM pluginids ORDER BY kind, type;", con))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    book.Rows.Add(new PluginLedgerRow
                    {
                        Kind = r.GetString(0), Plugin = r.GetString(1), Name = r.GetString(2), Type = r.GetInt32(3), Class = r.GetString(4),
                        Item = r.GetInt32(5) != 0, SlotType = r.GetInt32(6), QuickStack = r.GetInt32(7), DisplayName = r.GetString(8)
                    });
            return book;
        }

        private static void Write(MySqlConnection con, List<PluginLedgerRow> rows)
        {
            if (rows.Count == 0) return;
            using (var tx = con.BeginTransaction())
            {
                foreach (var row in rows)
                    using (var cmd = new MySqlCommand("INSERT INTO pluginids (kind, type, plugin, name, class, item, slotType, quickStack, displayName) " +
                        "VALUES (@k, @t, @p, @n, @c, @i, @s, @q, @d) ON DUPLICATE KEY UPDATE class=@c, slotType=@s, quickStack=@q, displayName=@d;", con, tx))
                    {
                        cmd.Parameters.AddWithValue("@k", row.Kind);
                        cmd.Parameters.AddWithValue("@t", row.Type);
                        cmd.Parameters.AddWithValue("@p", row.Plugin);
                        cmd.Parameters.AddWithValue("@n", row.Name);
                        cmd.Parameters.AddWithValue("@c", row.Class ?? "");
                        cmd.Parameters.AddWithValue("@i", row.Item ? 1 : 0);
                        cmd.Parameters.AddWithValue("@s", row.SlotType);
                        cmd.Parameters.AddWithValue("@q", row.QuickStack);
                        cmd.Parameters.AddWithValue("@d", row.DisplayName ?? "");
                        cmd.ExecuteNonQuery();
                    }
                tx.Commit();
            }
        }

        private void Import(PluginLedgerBook book)
        {
            if (!File.Exists(file)) return;
            PluginLedgerBook old = null;
            string problem;
            try
            {
                old = JsonConvert.DeserializeObject<PluginLedgerBook>(File.ReadAllText(file));
                problem = old == null ? "it is empty" : old.Problem();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is JsonException) { problem = e.Message; }
            if (problem != null || old == null)
            {
                if (book.Rows.Count == 0) throw new PluginLedgerException(file + " cannot be imported: " + problem);
                log.WarnFormat("{0} is not a readable copy of the table pluginids ({1}); the table counts", file, problem);
                return;
            }
            var names = new HashSet<string>(book.Rows.Select(r => r.Kind + "|" + r.Name), StringComparer.OrdinalIgnoreCase);
            var numbers = new HashSet<string>(book.Rows.Select(Key));
            var taken = book.Rows.ToDictionary(Key, r => r.Name);
            int added = 0;
            foreach (var row in old.Rows)
            {
                string name;
                if (names.Contains(row.Kind + "|" + row.Name))
                {
                    if (!taken.TryGetValue(Key(row), out name) || !string.Equals(name, row.Name, StringComparison.OrdinalIgnoreCase))
                        log.WarnFormat("{0} gives {1} the number 0x{2:x4}, the table pluginids another one; the table counts", file, row.Name, row.Type);
                    continue;
                }
                if (!numbers.Add(Key(row)))
                {
                    log.WarnFormat("{0} gives {1} the number 0x{2:x4}, which the table pluginids gives another name; it gets a new one", file, row.Name, row.Type);
                    continue;
                }
                book.Rows.Add(row);
                added++;
            }
            if (added == 0) return;
            book.Problem();
            log.InfoFormat("{0} of the {1} numbers in {2} were not in the table pluginids and are now", added, old.Rows.Count, file);
        }

        private void Copy(PluginLedgerBook book)
        {
            if (!Directory.Exists(Path.GetDirectoryName(file)) || (book.Rows.Count == 0 && !File.Exists(file))) return;
            string text = JsonConvert.SerializeObject(book, Formatting.Indented), temp = file + "." + Environment.ProcessId + ".tmp";
            try
            {
                if (File.Exists(file) && File.ReadAllText(file) == text) return;
                File.WriteAllText(temp, text);
                File.Move(temp, file, true);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { log.Warn("The copy of the table pluginids, " + file + ", could not be written: " + e.Message); }
        }
    }
}
// Last modified by raymond at 11:49 AM EST December 30th, 2026
