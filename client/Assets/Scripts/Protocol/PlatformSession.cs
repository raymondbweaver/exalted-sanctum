using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace ExaltedSanctum.Protocol
{
    public sealed class AuthenticationRequiredException : InvalidOperationException
    {
        public AuthenticationRequiredException() : base("Login expired or credentials invalid. Please log in again.") { }
    }
    public sealed class ClientUpdateRequiredException : InvalidOperationException
    {
        public ClientUpdateRequiredException(string message) : base(string.IsNullOrEmpty(message)
            ? "This client is out of date. You need to use the launcher to update (exaltedsanctum.com)." : message) { }
    }
    public sealed class PlatformSession
    {
        [DataContract] private sealed class LoginBody
        {
            [DataMember(Name = "username")] public string Username;
            [DataMember(Name = "password")] public string Password;
        }
        [DataContract] private sealed class TicketBody
        {
            [DataMember(Name = "protocolVersion")] public string Protocol = HelloPacket.BuildVersion;
            [DataMember(Name = "gameId")] public int GameId;
            [DataMember(Name = "ticket", EmitDefaultValue = false)] public string Ticket;
        }
        [DataContract] private sealed class RefreshBody
        {
            [DataMember(Name = "refreshToken")] public string Token;
        }
        [DataContract] private sealed class Tokens
        {
            [DataMember(Name = "accessToken")] public string Access { get; set; }
            [DataMember(Name = "refreshToken")] public string Refresh { get; set; }
            [DataMember(Name = "accessExpires")] public string Expires { get; set; }
        }
        [DataContract] private sealed class TicketReply
        {
            [DataMember(Name = "ticket")] public string Ticket { get; set; }
        }
        [DataContract] private sealed class ContentReply
        {
            [DataMember(Name = "revision")] public string Revision { get; set; }
        }
        [DataContract] private sealed class Identity
        {
            [DataMember(Name = "username")] public string Username { get; set; }
            [DataMember(Name = "name")] public string Name { get; set; }
        }
        [DataContract] private sealed class ErrorReply
        {
            [DataMember(Name = "code")] public string Code { get; set; }
            [DataMember(Name = "message")] public string Message { get; set; }
        }

        private readonly string baseUrl;
        private readonly System.Net.Security.RemoteCertificateValidationCallback validator;
        private readonly object gate = new object();
        private Tokens tokens;
        public string Username { get; private set; }
        public string ForwardedFor;
        public bool Secure { get { return baseUrl.StartsWith("https:"); } }

        public PlatformSession(string host, int port = 8090)
        {
            var where = ServerAddress.Of(host);
            if (where.Secure)
            {
                baseUrl = "https://" + where.Host + ":" + where.HttpsPort;
                PrepareTls();
                return;
            }
            var address = PrivateNetwork.Resolve(where.Host);
            if (address == null)
                throw new InvalidOperationException("The platform service currently supports local testing only.");
            baseUrl = new UriBuilder("http", address.ToString(), port).Uri.ToString().TrimEnd('/');
        }

        public PlatformSession(string host, int port, bool secure, System.Net.Security.RemoteCertificateValidationCallback validator)
        {
            baseUrl = (secure ? "https://" : "http://") + host + ":" + port;
            this.validator = validator;
            if (secure) PrepareTls();
        }

        private static void PrepareTls()
        {
#if !NETCOREAPP
            if ((ServicePointManager.SecurityProtocol & SecurityProtocolType.Tls12) == 0)
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
#endif
        }

        private T Request<T>(string path, object body, string bearer = null)
        {
            if (HttpHook.Send != null) return HookedRequest<T>(path, body, bearer);
            var request = (HttpWebRequest)WebRequest.Create(baseUrl + path);
            if (validator != null) request.ServerCertificateValidationCallback = validator;
            request.Method = body == null ? "GET" : "POST";
            request.Timeout = request.ReadWriteTimeout = 10000;
            if (bearer != null) request.Headers[HttpRequestHeader.Authorization] = "Bearer " + bearer;
            if (ForwardedFor != null) request.Headers["X-Forwarded-For"] = ForwardedFor;
            if (body != null)
            {
                request.ContentType = "application/json";
                using (var buffer = new MemoryStream())
                {
                    new DataContractJsonSerializer(body.GetType()).WriteObject(buffer, body);
                    var bytes = buffer.ToArray();
                    request.ContentLength = bytes.Length;
                    using (var stream = request.GetRequestStream()) stream.Write(bytes, 0, bytes.Length);
                }
            }
            try
            {
                using (var response = (HttpWebResponse)request.GetResponse())
                {
                    if (response.StatusCode == HttpStatusCode.NoContent) return default(T);
                    using (var stream = response.GetResponseStream())
                        return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(stream);
                }
            }
            catch (WebException error)
            {
                var response = error.Response as HttpWebResponse;
                var code = response == null ? 0 : (int)response.StatusCode;
                string message = null, reason = null;
                if (response != null && code == 400)
                {
                    try
                    {
                        using (var stream = response.GetResponseStream())
                        {
                            var reply = (ErrorReply)new DataContractJsonSerializer(typeof(ErrorReply)).ReadObject(stream);
                            message = reply.Message; reason = reply.Code;
                        }
                    }
                    catch { }
                }
                if (response != null) response.Dispose();
                bool certificate = error.Status == WebExceptionStatus.TrustFailure || error.Status == WebExceptionStatus.SecureChannelFailure || CertificateFailure(error);
                throw Failure(code, reason, message, certificate ? error.Status.ToString() : null);
            }
        }

        private Exception Failure(int code, string reason, string message, string certificate)
        {
            if (code == 401) return new AuthenticationRequiredException();
            if (reason == "client_update_required") return new ClientUpdateRequiredException(message);
            if (certificate != null)
                return new InvalidOperationException("The server's certificate could not be verified (" + certificate + "). Check the server name, or that the server has a valid certificate.");
            return new InvalidOperationException(code == 400 && !string.IsNullOrEmpty(message) ? message.Substring(0, Math.Min(220, message.Length))
                : code == 403 && Secure ? "The server refused the request (403)."
                : code == 403 ? "The server wants HTTPS; start the game with the server's public name (-host name)."
                : code == 429 ? "Too many account requests. Please try again shortly."
                : Secure ? "The account service at " + baseUrl + " did not answer. Please check the server name and your connection."
                : "The local account service is unavailable. Please check that it is running.");
        }

        private T HookedRequest<T>(string path, object body, string bearer)
        {
            var call = new HttpCall { Method = body == null ? "GET" : "POST", Url = baseUrl + path, Bearer = bearer, TimeoutMs = 10000 };
            if (body != null)
            {
                call.ContentType = "application/json";
                using (var buffer = new MemoryStream())
                {
                    new DataContractJsonSerializer(body.GetType()).WriteObject(buffer, body);
                    call.Body = buffer.ToArray();
                }
            }
            var reply = HttpHook.Send(call);
            if (reply.Status >= 200 && reply.Status < 300)
            {
                if (reply.Status == (int)HttpStatusCode.NoContent || reply.Body == null || reply.Body.Length == 0) return default(T);
                using (var stream = new MemoryStream(reply.Body)) return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(stream);
            }
            string message = null, reason = null;
            if (reply.Status == 400 && reply.Body != null && reply.Body.Length > 0)
            {
                try
                {
                    using (var stream = new MemoryStream(reply.Body))
                    {
                        var error = (ErrorReply)new DataContractJsonSerializer(typeof(ErrorReply)).ReadObject(stream);
                        message = error.Message; reason = error.Code;
                    }
                }
                catch { }
            }
            throw Failure(reply.Status, reason, message, null);
        }

        private static bool CertificateFailure(Exception error)
        {
            for (var inner = error.InnerException; inner != null; inner = inner.InnerException)
                if (inner is System.Security.Authentication.AuthenticationException) return true;
            return false;
        }

        internal T AccountRequest<T>(string path, object body, bool authenticated)
        {
            lock (gate) return Request<T>(path, body, authenticated ? AccessToken : null);
        }

        public void Login(string username, string password)
        {
            lock (gate)
            {
                tokens = Request<Tokens>("/api/v1/auth/login", new LoginBody { Username = username, Password = password });
                Username = Request<Identity>("/api/v1/auth/me", null, tokens.Access).Username;
            }
        }

        public void Resume(string refreshToken)
        {
            lock (gate)
            {
                tokens = Request<Tokens>("/api/v1/auth/refresh", new RefreshBody { Token = refreshToken });
                Username = Request<Identity>("/api/v1/auth/me", null, tokens.Access).Username;
            }
        }

        public string RefreshToken { get { lock (gate) return tokens == null ? null : tokens.Refresh; } }

        public string DisplayName()
        {
            Identity me;
            lock (gate) me = Request<Identity>("/api/v1/auth/me", null, AccessToken);
            return string.IsNullOrEmpty(me.Name) ? me.Username : me.Name;
        }

        public string BaseUrl { get { return baseUrl; } }

        public T Get<T>(string path)
        {
            lock (gate) return Request<T>(path, null);
        }

        public void RedeemLaunch(string ticket)
        {
            lock (gate)
            {
                tokens = Request<Tokens>("/api/v1/tickets/redeem-launch", new TicketBody { Ticket = ticket });
                Username = Request<Identity>("/api/v1/auth/me", null, tokens.Access).Username;
            }
        }

        public string AccessToken
        {
            get
            {
                lock (gate)
                {
                    if (tokens == null) throw new InvalidOperationException("Please log in first.");
                    if (DateTime.Parse(tokens.Expires, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToUniversalTime() <= DateTime.UtcNow.AddSeconds(30))
                        tokens = Request<Tokens>("/api/v1/auth/refresh", new RefreshBody { Token = tokens.Refresh });
                    return tokens.Access;
                }
            }
        }

        public string CreateLaunchTicket()
        {
            lock (gate) return Request<TicketReply>("/api/v1/tickets/launch", new TicketBody(), AccessToken).Ticket;
        }

        public void Logout()
        {
            lock (gate)
            {
                try { if (tokens != null) Request<Tokens>("/api/v1/auth/logout", new RefreshBody(), AccessToken); }
                catch (AuthenticationRequiredException) { }
                finally { tokens = null; Username = null; }
            }
        }

        private string serverContent;
        private string ServerContent()
        {
            if (serverContent != null) return serverContent;
            try { serverContent = Request<ContentReply>("/api/v1/content", null).Revision ?? ""; }
            catch (InvalidOperationException) { return ""; }
            return serverContent;
        }

        public HelloPacket WorldHello(int gameId)
        {
            lock (gate)
            {
                var ticket = Request<TicketReply>("/api/v1/tickets/world", new TicketBody { GameId = gameId }, AccessToken).Ticket;
                return new HelloPacket { GameId = gameId, Guid = Username, Password = "", Secret = ticket, ContentRevision = HelloPacket.DefaultContent ?? ServerContent() };
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
