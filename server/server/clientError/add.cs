using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using db;

namespace server.clientError
{
    [HttpUrlRequest("/clientError/add")]
    internal class add : RequestHandler
    {
        internal const int TextChars = 1000;
        internal const int RetentionDays = 14;
        internal const int PerAddressPerMinute = 5;
        internal const long DayBytes = 100 * 1024;
        private const long FileBytes = 2 * 1024 * 1024;

        private static readonly object gate = new object();
        private static readonly Dictionary<string, Queue<DateTime>> recent = new Dictionary<string, Queue<DateTime>>();
        private static DateTime day;
        private static long dayBytes;
        private static Timer sweeper;
        private const string ErrorsFolder = "errors";
        private static string FilePath => Path.Combine(ErrorsFolder, "clientError");

        internal static void StartSweeps()
        {
            sweeper = new Timer(_ => { try { lock (gate) Sweep(DateTime.UtcNow); } catch (Exception) { } }, null, TimeSpan.Zero, TimeSpan.FromHours(1));
        }

        protected override void HandleRequest()
        {
            string caller = Caller;
            string line = Line(caller, NameValueCollection["text"]);
            string refused = null;
            lock (gate)
            {
                var now = DateTime.UtcNow;
                try { Sweep(now); } catch (IOException) { }
                if (now.Date != day) { day = now.Date; dayBytes = 0; }
                if (!AddressMayReport(caller, now)) refused = "Too many reports from this address";
                else if (dayBytes + Encoding.UTF8.GetByteCount(line) > DayBytes) refused = "The report limit for today is reached";
                else
                {
                    dayBytes += Encoding.UTF8.GetByteCount(line);
                    Append(line);
                }
            }
            if (refused != null)
            {
                ListenerContext.Response.StatusCode = 429;
                WriteError(refused);
                return;
            }
            Write("<Success/>");
        }

        internal static string Line(string caller, string text)
        {
            return DateTime.UtcNow.ToString("u") + " " + caller + " Sent Error : " + Clean(text, TextChars) + "\r\n";
        }

        private static void Sweep(DateTime now)
        {
            var cutoff = now.AddDays(-RetentionDays);
            string file = FilePath, old = file + ".old";
            if (File.Exists(old) && File.GetLastWriteTimeUtc(old) < cutoff) File.Delete(old);
            if (!File.Exists(file)) return;
            string first;
            using (var reader = new StreamReader(file)) first = reader.ReadLine();
            if (first == null || LineTime(first) >= cutoff) return;
            var kept = new List<string>();
            foreach (var l in File.ReadAllLines(file))
                if (LineTime(l) >= cutoff) kept.Add(l);
            string tmp = file + ".tmp";
            File.WriteAllLines(tmp, kept);
            File.Move(tmp, file, true);
        }

        private static DateTime LineTime(string line)
        {
            DateTime t;
            return line.Length >= 20 && DateTime.TryParseExact(line.Substring(0, 20), "u", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out t) ? t : DateTime.MinValue;
        }

        private static string Clean(string value, int max)
        {
            if (string.IsNullOrEmpty(value)) return "";
            bool cut = value.Length > max;
            var kept = new StringBuilder(Math.Min(value.Length, max) + 6);
            for (int i = 0; i < value.Length && kept.Length < max; i++)
                kept.Append(char.IsControl(value[i]) ? ' ' : value[i]);
            return cut ? kept.Append(" [cut]").ToString() : kept.ToString();
        }

        private static bool AddressMayReport(string caller, DateTime now)
        {
            if (recent.Count > 1000)
            {
                var gone = new List<string>();
                foreach (var kv in recent)
                    if (kv.Value.Count == 0 || now - kv.Value.Peek() > TimeSpan.FromMinutes(1)) gone.Add(kv.Key);
                foreach (var key in gone) recent.Remove(key);
            }
            Queue<DateTime> times;
            if (!recent.TryGetValue(caller, out times)) recent[caller] = times = new Queue<DateTime>();
            while (times.Count > 0 && now - times.Peek() > TimeSpan.FromMinutes(1)) times.Dequeue();
            if (times.Count >= PerAddressPerMinute) return false;
            times.Enqueue(now);
            return true;
        }

        private static void Append(string line)
        {
            Directory.CreateDirectory(ErrorsFolder);
            string file = FilePath;
            try
            {
                if (File.Exists(file) && new FileInfo(file).Length > FileBytes)
                {
                    File.Delete(file + ".old");
                    File.Move(file, file + ".old");
                }
            }
            catch (IOException) { }
            File.AppendAllText(file, line);
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
