#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace ExaltedSanctum.Protocol
{
    public sealed class ContentSync
    {
        public enum Outcome
        {
            None,
            Ready,
            Offline,
            Refused,
            Failed
        }

        private const int Lanes = 4, Tries = 3, CatalogTimeoutMs = 4000, FileTimeoutMs = 15000;
        public const int MaxCatalog = 2 << 20;
        public static readonly TimeSpan KeepUnused = TimeSpan.FromDays(14);

        private readonly string baseUrl, files, active;
        private long total, got;
        private int downloaded;
        private string lastError = "";

        public ContentSync(string baseUrl, string folder)
        {
            this.baseUrl = baseUrl;
            files = Path.Combine(folder, "files");
            active = Path.Combine(folder, "server-" + ContentCatalog.HashOf(Encoding.UTF8.GetBytes(baseUrl.ToLowerInvariant())).Substring(0, 16) + ".json");
        }

        public ContentCatalog Catalog { get; private set; }
        public string Revision { get { return Catalog != null ? Catalog.Revision : ""; } }
        public int Downloaded { get { return Volatile.Read(ref downloaded); } }
        public string Error { get { return lastError; } }
        public float Progress { get { long t = Interlocked.Read(ref total); return t <= 0 ? -1f : Math.Min(1f, (float)Interlocked.Read(ref got) / t); } }

        public string PathOf(ContentFile f) { return Path.Combine(files, f.Sha256); }

        public Outcome Core()
        {
            ContentCatalog wanted;
            bool answered = FetchCatalog(out wanted);
            if (!answered) { UseLast(); return Outcome.Offline; }
            if (wanted.Empty)
            {
                try { if (File.Exists(active)) { File.Delete(active); Prune(); } } catch (Exception e) when (Disk(e)) { }
                return Outcome.None;
            }
            string wrong = wanted.Wrong(), lacks = wrong == null ? wanted.Lacks() : null;
            if (wrong != null || lacks != null)
            {
                lastError = wrong != null ? "the server's content list is not used: " + wrong : "the server's content needs " + lacks + ", which this version of the game does not have";
                return Outcome.Refused;
            }
            if (!Fetch(wanted, true)) { UseLast(); return Outcome.Failed; }
            Catalog = wanted;
            try { Activate(wanted); Prune(); }
            catch (Exception e) when (Disk(e)) { lastError = "the content list could not be kept: " + e.Message; }
            return Outcome.Ready;
        }

        public bool Media() { return Catalog == null || Fetch(Catalog, false); }

        public bool Holds(ContentFile f)
        {
            try
            {
                var info = new FileInfo(PathOf(f));
                if (!info.Exists || info.Length != f.Size) return false;
                using (var s = info.OpenRead()) return ContentCatalog.HashOf(s) == f.Sha256;
            }
            catch (Exception e) when (Disk(e)) { return false; }
        }

        private static bool Disk(Exception e) { return e is IOException || e is UnauthorizedAccessException; }

        private void UseLast()
        {
            try
            {
                if (!File.Exists(active)) return;
                var last = ContentCatalog.FromJson(File.ReadAllBytes(active));
                if (last.Wrong() != null || last.Lacks() != null) return;
                foreach (var f in last.Files) if (f.Core && !Holds(f)) return;
                Catalog = last;
            }
            catch (Exception) { Catalog = null; }
        }

        private void Activate(ContentCatalog c)
        {
            var json = c.ToJson();
            if (File.Exists(active) && Same(File.ReadAllBytes(active), json)) return;
            string tmp = active + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp";
            File.WriteAllBytes(tmp, json);
            Replace(tmp, active);
        }

        private static bool Same(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private static void Replace(string tmp, string path)
        {
            try { if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path); }
            catch (Exception e) when (Disk(e)) { try { File.Delete(tmp); } catch (Exception x) when (Disk(x)) { } throw; }
        }

        public static string Ask(string baseUrl)
        {
            try
            {
                using (var s = new MemoryStream())
                {
                    Get(baseUrl + ContentCatalog.Route, CatalogTimeoutMs, MaxCatalog, (b, n) => s.Write(b, 0, n));
                    var c = ContentCatalog.FromJson(s.ToArray());
                    return c.Empty ? "" : c.Revision;
                }
            }
            catch (Exception) { return null; }
        }

        private bool FetchCatalog(out ContentCatalog catalog)
        {
            catalog = null;
            for (int t = 0; t < Tries; t++)
            {
                if (t > 0) Thread.Sleep(400 * t);
                try
                {
                    using (var s = new MemoryStream())
                    {
                        Get(baseUrl + ContentCatalog.Route, CatalogTimeoutMs, MaxCatalog, (b, n) => s.Write(b, 0, n));
                        catalog = ContentCatalog.FromJson(s.ToArray());
                        return true;
                    }
                }
                catch (WebException e)
                {
                    lastError = e.Message;
                    var r = e.Response as HttpWebResponse;
                    if (r != null && r.StatusCode == HttpStatusCode.NotFound) { catalog = new ContentCatalog(); return true; }
                    if (e.Status == WebExceptionStatus.Timeout) return false;
                }
                catch (Exception e) { lastError = e.Message; }
            }
            return false;
        }

        private static void Get(string url, int timeoutMs, long limit, Action<byte[], int> take)
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Timeout = request.ReadWriteTimeout = timeoutMs;
            if (request.ServicePoint.ConnectionLimit < Lanes) request.ServicePoint.ConnectionLimit = Lanes;
            request.AllowAutoRedirect = false;
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var stream = response.GetResponseStream())
            {
                if (response.StatusCode != HttpStatusCode.OK) throw new IOException("the server answered " + (int)response.StatusCode);
                var buffer = new byte[65536];
                long sum = 0;
                int n;
                while ((n = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if ((sum += n) > limit) throw new IOException("it is longer than it says");
                    take(buffer, n);
                }
            }
        }

        private bool Fetch(ContentCatalog c, bool core)
        {
            var missing = new Queue<ContentFile>();
            var hashes = new HashSet<string>();
            long bytes = 0;
            foreach (var f in c.Files)
                if (f.Core == core && hashes.Add(f.Sha256) && !Holds(f)) { missing.Enqueue(f); bytes += f.Size; }
            Interlocked.Exchange(ref got, 0);
            Interlocked.Exchange(ref total, bytes);
            if (missing.Count == 0) return true;
            try { Directory.CreateDirectory(files); }
            catch (Exception e) when (Disk(e)) { lastError = e.Message; return false; }
            int failed = 0;
            var lanes = new Thread[Math.Min(Lanes, missing.Count)];
            for (int i = 0; i < lanes.Length; i++)
            {
                lanes[i] = new Thread(() =>
                {
                    while (true)
                    {
                        ContentFile f;
                        lock (missing) { if (missing.Count == 0) return; f = missing.Dequeue(); }
                        if (FetchFile(f)) Interlocked.Increment(ref downloaded); else Interlocked.Increment(ref failed);
                    }
                }) { IsBackground = true, Name = "Plugin content" };
                lanes[i].Start();
            }
            foreach (var l in lanes) l.Join();
            return failed == 0;
        }

        private bool FetchFile(ContentFile f)
        {
            for (int t = 0; t < Tries; t++)
            {
                if (t > 0) Thread.Sleep(500 * t);
                string tmp = PathOf(f) + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp";
                long had = 0;
                try
                {
                    using (var s = new FileStream(tmp, FileMode.CreateNew))
                        Get(baseUrl + ContentCatalog.FileRoute + f.Sha256, FileTimeoutMs, f.Size, (b, n) => { s.Write(b, 0, n); had += n; Interlocked.Add(ref got, n); });
                    string wrong = f.Wrong(File.ReadAllBytes(tmp));
                    if (wrong != null) throw new IOException(wrong);
                    string path = PathOf(f);
                    if (File.Exists(path)) File.Delete(path);
                    File.Move(tmp, path);
                    return true;
                }
                catch (Exception e)
                {
                    lastError = f.Path + ": " + e.Message;
                    Interlocked.Add(ref got, -had);
                    try { File.Delete(tmp); } catch (Exception x) when (Disk(x)) { }
                    if (Holds(f)) return true;
                }
            }
            return false;
        }

        private void Prune()
        {
            if (!Directory.Exists(files)) return;
            var named = new HashSet<string>();
            foreach (var list in Directory.GetFiles(Path.GetDirectoryName(files), "server-*.json"))
            {
                try { foreach (var f in ContentCatalog.FromJson(File.ReadAllBytes(list)).Files) named.Add(f.Sha256); }
                catch (Exception) { return; }
            }
            foreach (var path in Directory.GetFiles(files))
                if (!named.Contains(Path.GetFileName(path)) && File.GetLastWriteTimeUtc(path) < DateTime.UtcNow - KeepUnused)
                    try { File.Delete(path); } catch (Exception e) when (Disk(e)) { }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
