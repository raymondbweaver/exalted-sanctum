using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using log4net;
using db;

namespace server
{
    public abstract class RequestHandler
    {
        protected static readonly ILog log = LogManager.GetLogger(typeof(RequestHandler));
        
        private static readonly Dictionary<string, Type> handlers = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);

        private static string RoutePath(string path)
        {
            path = path.TrimEnd('/');
            return path.Length == 0 ? "/" : path;
        }

        internal static void LoadHandlers()
        {
            var handlerTypes = from t in Assembly.GetExecutingAssembly().GetTypes()
                               where t.IsSubclassOf(typeof(RequestHandler))
                               where t.IsClass
                               select t;

            foreach (var t in handlerTypes)
            {
                var attributes = t.GetCustomAttributes(typeof(HttpUrlRequestAttribute), true);
                foreach (var attr in attributes)
                {
                    if (!(attr is HttpUrlRequestAttribute))
                    {
                        log.Warn($"Not supported handler found: {t.Name}");
                        continue;
                    }
                    handlers.Add(RoutePath((attr as HttpUrlRequestAttribute).Uri), t);
                    if (log.IsDebugEnabled) log.Debug($"Handler registered: {t.Name} - URL: {(attr as HttpUrlRequestAttribute).Uri}");
                }
            }
            log.Info(handlers.Count + " request handlers registered.");
        }

        public static Type GetHandlerType(HttpListenerRequest request)
        {
            return handlers.TryGetValue(RoutePath(Uri.UnescapeDataString(request.Url.AbsolutePath)), out var type) ? type : null;
        }

        public static RequestHandler GetHandler(HttpListenerContext context)
        {
            var handlerType = GetHandlerType(context.Request);
            if (handlerType == null) return null;
            var handler = (RequestHandler)Activator.CreateInstance(handlerType);
            handler.Init(context);
            return handler;
        }

        protected HttpListenerContext ListenerContext { get; private set; }
        protected NameValueCollection NameValueCollection { get; private set; }

        protected string GUID => NameValueCollection["guid"];
        protected string PASS => NameValueCollection["password"];

        protected Account ResolveAccount(Database database)
        {
            return ResolveAccount(database, true);
        }

        protected Account ResolveAccountRow(Database database)
        {
            return ResolveAccount(database, false);
        }

        private Account ResolveAccount(Database database, bool details)
        {
            var authorization = ListenerContext.Request.Headers["Authorization"];
            if (!string.IsNullOrEmpty(authorization))
            {
                auth = "bearer";
                if (!authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return null;
                return Remember(database.VerifyPlatformAccess(authorization.Substring(7), GUID, details));
            }
            return VerifyPassword(database, details);
        }

        protected Account VerifyPassword(Database database, bool details = true)
        {
            if (!PasswordGate()) return Remember(null);
            var acc = database.Verify(GUID, PASS, details);
            PasswordResult(acc != null);
            return Remember(acc);
        }

        private static readonly ExaltedSanctum.Platform.LoginThrottle throttle = new ExaltedSanctum.Platform.LoginThrottle();

        protected bool PasswordGate()
        {
            auth = "password";
            var remote = ListenerContext.Request.RemoteEndPoint;
            if (!Program.PasswordSignIn || Program.RequireHttps || Forwarded || remote == null || !IPAddress.IsLoopback(remote.Address))
            {
                auth = "password off for this caller";
                return false;
            }
            if (throttle.Wait(GUID ?? "") > TimeSpan.Zero)
            {
                auth = "password, wrong-password streak";
                return false;
            }
            return true;
        }

        protected void PasswordResult(bool right)
        {
            if (right) throttle.Success(GUID ?? "");
            else if (!string.IsNullOrEmpty(PASS)) throttle.Miss(GUID ?? "");
        }

        protected bool Forwarded { get; private set; }
        private string forwardedFor, forwardedProto;

        protected string Caller
        {
            get
            {
                if (Forwarded && forwardedFor != "?") return forwardedFor.Split(',')[0].Trim();
                var remote = ListenerContext.Request.RemoteEndPoint;
                return remote == null ? "?" : remote.Address.ToString();
            }
        }

        private bool PlainPassword => Program.RequireHttps && (PASS != null || NameValueCollection["newPassword"] != null) && !(Forwarded && forwardedProto == "https");

        private Account account;
        private string auth;
        protected Account Remember(Account acc)
        {
            if (acc != null) account = acc;
            else if (auth == null) auth = "password";
            return acc;
        }

        private RecordingStream output;
        protected Stream Output => output ?? (output = new RecordingStream(ListenerContext.Response.OutputStream));

        internal static string LogSafe(string s)
        {
            if (s == null) return "";
            const int Max = 200;
            var sb = new System.Text.StringBuilder(Math.Min(s.Length, Max) + 3);
            for (int i = 0; i < s.Length && i < Max; i++)
                sb.Append(char.IsControl(s[i]) || s[i] == '\u2028' || s[i] == '\u2029' ? '?' : s[i]);
            if (s.Length > Max) sb.Append("...");
            return sb.ToString();
        }

        private string Describe()
        {
            var s = ListenerContext.Request.HttpMethod + " " + LogSafe(ListenerContext.Request.Url.LocalPath) + " from " + ListenerContext.Request.RemoteEndPoint;
            if (Forwarded) s += " for " + forwardedFor + " via " + forwardedProto;
            if (account != null) s += " acc " + account.AccountId + " '" + account.Name + "'";
            else if (auth != null) s += " (" + auth + " sign-in refused)";
            return s;
        }

        private string Result()
        {
            int status = ListenerContext.Response.StatusCode;
            string body = (output?.Start ?? "").TrimStart('﻿', ' ', '\r', '\n');
            string result;
            if (body.StartsWith("<Error>"))
            {
                int end = body.IndexOf("</Error>", StringComparison.Ordinal);
                result = "error '" + (end > 0 ? body.Substring(7, end - 7) : body.Substring(7)) + "'";
            }
            else result = output == null ? "empty" : "ok";
            return status == 200 ? result : status + " " + result;
        }

        protected bool HasCredentials => GUID != null && PASS != null;

        protected virtual long BodyLimit => 8192;
        private bool TooLarge;

        private static string ReadBody(HttpListenerRequest request, long limit)
        {
            if (request.ContentLength64 > limit) return null;
            var kept = new MemoryStream((int)Math.Min(Math.Max(request.ContentLength64, 4096), 1 << 20));
            var buffer = new byte[16384];
            int n;
            while ((n = request.InputStream.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (kept.Length + n > limit) return null;
                kept.Write(buffer, 0, n);
            }
            kept.Position = 0;
            using (var reader = new StreamReader(kept)) return reader.ReadToEnd();
        }

        public void Init(HttpListenerContext context)
        {
            if (ListenerContext != null) throw new InvalidOperationException("RequestHandler already initialized.");
            ListenerContext = context;
            if (ListenerContext.Request.HttpMethod == "POST")
            {
                var body = ReadBody(context.Request, BodyLimit);
                if (body == null) TooLarge = true;
                else NameValueCollection = HttpUtility.ParseQueryString(body);
            }
            else
            {
                var currUrl = context.Request.RawUrl;
                var iqs = currUrl.IndexOf('?');
                if (iqs >= 0)
                {
                    NameValueCollection =
                        HttpUtility.ParseQueryString((iqs < currUrl.Length - 1)
                            ? currUrl.Substring(iqs + 1)
                            : String.Empty);
                }
            }
            if (NameValueCollection == null) NameValueCollection = new NameValueCollection();
            var proto = context.Request.Headers["X-Forwarded-Proto"];
            if (!string.IsNullOrEmpty(proto) && context.Request.RemoteEndPoint != null && IPAddress.IsLoopback(context.Request.RemoteEndPoint.Address))
            {
                Forwarded = true;
                forwardedProto = proto.ToLowerInvariant();
                forwardedFor = context.Request.Headers["X-Forwarded-For"] ?? "?";
            }
        }

        public bool CheckAccount(Account acc, Database db, bool checkAccInUse = true)
        {
            if (acc.isBanned)
            {
                using (StreamWriter wtr = new StreamWriter(Output))
                    wtr.WriteLine("<Error>Account under maintenance</Error>");
                ListenerContext.Response.Close();
                return false;
            }
            if (checkAccInUse)
            {
                int? timeout = 0;
                if (db.CheckAccountInUse(acc, ref timeout))
                {
                    if (timeout != null)
                        using (StreamWriter wtr = new StreamWriter(Output))
                            wtr.WriteLine("<Error>Account in use. (" + timeout + " seconds until timeout.)</Error>");
                    else
                        using (StreamWriter wtr = new StreamWriter(Output))
                            wtr.WriteLine("<Error>Account in use.</Error>");

                    ListenerContext.Response.Close();
                    return false;
                }
            }
            return true;
        }

        public void HandleASync()
        {
            if (ListenerContext == null) throw new InvalidOperationException("RequestHandler is not initialized.");
            var watch = System.Diagnostics.Stopwatch.StartNew();
            if (TooLarge)
            {
                log.WarnFormat("{0} -> 413, a body over {1} bytes", Describe(), BodyLimit);
                ListenerContext.Response.StatusCode = 413;
                WriteError("The request is too large");
                try { ListenerContext.Response.Close(); } catch (Exception) { }
                return;
            }
            if (PlainPassword)
            {
                log.WarnFormat("{0} -> 403, a password over plain HTTP with requireHttps on", Describe());
                ListenerContext.Response.StatusCode = 403;
                WriteError("HTTPS required");
                try { ListenerContext.Response.Close(); } catch (Exception) { }
                return;
            }
            Task.Factory.StartNew(HandleRequest).ContinueWith(task =>
            {
                string result;
                if (task.IsFaulted)
                {
                    var id = NewErrorRef();
                    var thrown = task.Exception?.InnerException;
                    if (global::db.Database.IsDuplicateKey(thrown))
                        log.Error("Unhandled duplicate-key error (MariaDB 1062) in " + Describe() + " (ref " + id + ")");
                    else
                        log.Error("Unhandled exception in " + Describe() + " (ref " + id + ")", thrown);
                    result = "internal error, ref " + id;
                    try { WriteError("Internal Error (ref " + id + ")"); }
                    catch (Exception ex) { result += ", and the error reply failed: " + ex.GetType().Name; }
                }
                else
                {
                    try { result = Result(); }
                    catch (Exception ex) { result = "finished (" + ex.GetType().Name + " reading the result)"; }
                }
                string who = null;
                try { if (!ListenerContext.Request.Url.LocalPath.StartsWith("/clientError")) who = Describe(); }
                catch (Exception ex) { who = "request (" + ex.GetType().Name + " describing it)"; }
                try { ListenerContext.Response.Close(); }
                catch (Exception ex) { result += ", close failed: " + ex.GetType().Name; }
                if (who != null)
                    log.InfoFormat("{0} -> {1} ({2} ms)", who, result, watch.ElapsedMilliseconds);
            });
        }

        internal static string NewErrorRef() { return Guid.NewGuid().ToString("N").Substring(0, 12); }

        private sealed class RecordingStream : Stream
        {
            private readonly Stream inner;
            private readonly byte[] start = new byte[200];
            private int kept;
            public RecordingStream(Stream inner) { this.inner = inner; }
            public string Start => Encoding.UTF8.GetString(start, 0, kept);

            public override void Write(byte[] buffer, int offset, int count)
            {
                if (kept < start.Length)
                {
                    int n = Math.Min(count, start.Length - kept);
                    Buffer.BlockCopy(buffer, offset, start, kept, n);
                    kept += n;
                }
                inner.Write(buffer, offset, count);
            }
            public override void Flush() { inner.Flush(); }
            protected override void Dispose(bool disposing) { if (disposing) inner.Dispose(); base.Dispose(disposing); }
            public override bool CanRead => false;
            public override bool CanSeek => false;
            public override bool CanWrite => true;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override int Read(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }
            public override long Seek(long offset, SeekOrigin origin) { throw new NotSupportedException(); }
            public override void SetLength(long value) { throw new NotSupportedException(); }
        }

        protected abstract void HandleRequest();

        protected void Write(string value)
        {
            var buffer = Encoding.UTF8.GetBytes(value);
            Output.Write(buffer, 0, buffer.Length);
        }

        protected void WriteError(string value)
        {
            var buffer = Encoding.UTF8.GetBytes($"<Error>{value}</Error>");
            Output.Write(buffer, 0, buffer.Length);
        }
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public class HttpUrlRequestAttribute : Attribute
    {
        public string Uri { get; }
        public bool RequiresAuth { get; }

        public HttpUrlRequestAttribute(string requestUrl, bool requiresAuth = false)
        {
            Uri = requestUrl;
            RequiresAuth = requiresAuth;
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
