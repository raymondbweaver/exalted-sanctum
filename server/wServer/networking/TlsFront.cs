using System;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Threading;
using log4net;
using ExaltedSanctum.Transport;
using wServer.realm;

namespace wServer.networking
{
    internal static class TlsFront
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(TlsFront));
        private const int PeekTimeoutMs = 5000;
        private const int PumpBuffer = 0x4000;

        private static ServerCertificate certificate;
        private static bool requireTls;
        private static TcpListener pairs;
        private static readonly object pairLock = new object();

        private static int handshakeMs = 10000, maxHandshakes = 64, maxPerAddress = 8;
        private static int inProgress;
        private static readonly System.Collections.Generic.Dictionary<IPAddress, int> perAddress = new System.Collections.Generic.Dictionary<IPAddress, int>();
        private static readonly object permitLock = new object();

        public static int HandshakesInProgress { get { lock (permitLock) return inProgress; } }

        public static bool Enabled { get { return certificate != null; } }

        public static void Configure(db.SimpleSettings settings)
        {
            NetworkHandler.HelloTimeoutMs = Math.Max(1000, settings.GetValue<int>("helloTimeoutMs", "15000"));
            TransportLimits.Configure(settings);
            requireTls = settings.GetValue<bool>("requireTls", "false");
            if (!settings.GetValue<bool>("tls", "false"))
            {
                if (requireTls) throw new InvalidOperationException("wServer.cfg says requireTls:true but tls:false: nobody could connect; turn tls on or requireTls off");
                log.Info("TLS off (wServer.cfg tls:false): the game port takes plain connections from loopback and the home network only");
                return;
            }
            handshakeMs = Math.Max(1000, settings.GetValue<int>("tlsHandshakeMs", "10000"));
            maxHandshakes = Math.Max(1, settings.GetValue<int>("maxHandshakes", "64"));
            maxPerAddress = Math.Max(1, settings.GetValue<int>("maxHandshakesPerAddress", "8"));
            var loaded = ServerCertificate.Load(Environment.CurrentDirectory, settings.GetValue<string>("certificate", ""),
                settings.GetValue<string>("certificateKey", ""), settings.GetValue<string>("certificatePassword", ""));
            if (loaded == null) throw new InvalidOperationException("wServer.cfg says tls:true but names no certificate");
            if (!loaded.Certificate.HasPrivateKey) throw new InvalidOperationException("the certificate " + loaded.Source + " has no private key");
            pairs = new TcpListener(IPAddress.Loopback, 0);
            pairs.Start();
            certificate = loaded;
            log.InfoFormat("TLS on the game port with {0}; plain connections {1}; a handshake gets {2} ms, {3} at once, {4} per address", loaded.Describe(),
                requireTls ? "refused (requireTls:true)" : "allowed from loopback and the home network only", handshakeMs, maxHandshakes, maxPerAddress);
        }

        public static void Accept(RealmManager manager, Socket skt)
        {
            if (!Enabled)
            {
                var address = AddressOf(skt);
                if (address == null || !ExaltedSanctum.Protocol.PrivateNetwork.IsPrivate(address))
                {
                    LogRefused("Refused plain connection from " + RemoteOf(skt) + ": not a home-network address, and TLS is off");
                    try { skt.Close(); } catch (Exception) { }
                    return;
                }
                Server.Start(manager, skt, null);
                return;
            }
            var peek = new Peek { Manager = manager, Socket = skt, Remote = RemoteOf(skt), Address = AddressOf(skt) };
            try
            {
                skt.UseOnlyOverlappedIO = true;
                peek.Timer = new Timer(_ => peek.TimedOut(), null, PeekTimeoutMs, Timeout.Infinite);
                skt.BeginReceive(peek.Buffer, 0, 1, SocketFlags.Peek, PeekDone, peek);
            }
            catch (Exception ex) { peek.Drop("peek could not start: " + ex.GetType().Name); }
        }

        private static string RemoteOf(Socket skt)
        {
            try { return skt.RemoteEndPoint?.ToString() ?? "?"; } catch (Exception) { return "?"; }
        }

        private static IPAddress AddressOf(Socket skt)
        {
            try { return (skt.RemoteEndPoint as IPEndPoint)?.Address; } catch (Exception) { return null; }
        }

        private static string TakePermit(IPAddress address)
        {
            lock (permitLock)
            {
                if (inProgress >= maxHandshakes) return inProgress + " handshakes in progress (maxHandshakes " + maxHandshakes + ")";
                int mine = 0;
                if (address != null) perAddress.TryGetValue(address, out mine);
                if (mine >= maxPerAddress) return mine + " handshakes in progress from this address (maxHandshakesPerAddress " + maxPerAddress + ")";
                inProgress++;
                if (address != null) perAddress[address] = mine + 1;
                return null;
            }
        }

        private static void GivePermitBack(IPAddress address)
        {
            lock (permitLock)
            {
                inProgress--;
                int mine;
                if (address != null && perAddress.TryGetValue(address, out mine))
                {
                    if (mine <= 1) perAddress.Remove(address);
                    else perAddress[address] = mine - 1;
                }
            }
        }

        private static readonly object refusedLock = new object();
        private static long refusedLogAt = long.MinValue / 2;
        private static int refusedQuiet;

        private static void LogRefused(string line)
        {
            lock (refusedLock)
            {
                long now = LogicTicker.ServerMs;
                if (now - refusedLogAt < 1000) { refusedQuiet++; return; }
                log.Warn(line + (refusedQuiet > 0 ? " (and " + refusedQuiet + " more refused since the last such line)" : ""));
                refusedLogAt = now;
                refusedQuiet = 0;
            }
        }

        private sealed class Peek
        {
            public RealmManager Manager;
            public Socket Socket;
            public string Remote;
            public IPAddress Address;
            public readonly byte[] Buffer = new byte[1];
            public Timer Timer;
            private int done, permit;

            public bool TakePermit()
            {
                var why = TlsFront.TakePermit(Address);
                if (why != null) { LogRefused("Refused TLS handshake from " + Remote + ": " + why); return false; }
                Volatile.Write(ref permit, 1);
                return true;
            }

            public void ReleasePermit()
            {
                if (Interlocked.Exchange(ref permit, 0) == 1) GivePermitBack(Address);
            }

            public bool Claim() { return Interlocked.Exchange(ref done, 1) == 0; }

            public void TimedOut()
            {
                if (!Claim()) return;
                log.InfoFormat("Dropped {0}: nothing received in {1} ms", Remote, PeekTimeoutMs);
                Close();
            }

            public void Drop(string why)
            {
                if (Claim()) { log.Warn("Dropped " + Remote + ": " + why); Close(); }
            }

            public void Close()
            {
                try { Timer?.Dispose(); } catch (Exception) { }
                try { Socket.Close(); } catch (Exception) { }
            }
        }

        private static void PeekDone(IAsyncResult ar)
        {
            var peek = (Peek)ar.AsyncState;
            int got;
            try { got = peek.Socket.EndReceive(ar); }
            catch (Exception ex)
            {
                if (peek.Claim()) { log.DebugFormat("{0} went away before its first byte ({1})", peek.Remote, ex.GetType().Name); peek.Close(); }
                return;
            }
            if (!peek.Claim()) return;
            peek.Timer.Dispose();
            if (got <= 0) { log.DebugFormat("{0} hung up before its first byte", peek.Remote); peek.Close(); return; }
            if (peek.Buffer[0] == 0x16)
            {
                if (!peek.TakePermit()) { peek.Close(); return; }
                Handshake(peek);
                return;
            }
            IPAddress address = peek.Address;
            bool plainOk = !requireTls && address != null && ExaltedSanctum.Protocol.PrivateNetwork.IsPrivate(address);
            if (!plainOk)
            {
                LogRefused("Refused plain connection from " + peek.Remote + ": " + (requireTls ? "requireTls is on" : "not a home-network address, TLS required"));
                peek.Close();
                return;
            }
            Server.Start(peek.Manager, peek.Socket, null);
        }

        private static void Handshake(Peek peek)
        {
            var ssl = new SslStream(new NetworkStream(peek.Socket, true), false);
            var link = new Link { Peek = peek, Ssl = ssl };
            link.Deadline = new Timer(_ => link.HandshakeTimedOut(), null, handshakeMs, Timeout.Infinite);
            try
            {
                ssl.BeginAuthenticateAsServer(certificate.Certificate, false, SslProtocols.Tls12, false, HandshakeDone, link);
            }
            catch (Exception ex)
            {
                if (link.ClaimHandshake())
                {
                    log.WarnFormat("TLS handshake with {0} could not start: {1}", peek.Remote, ex.Message);
                    link.Close();
                }
            }
        }

        private sealed class Link
        {
            public Peek Peek;
            public SslStream Ssl;
            public Socket Inner;
            public NetworkStream Plain;
            public byte[] FromPlayer, ToPlayer;
            public Timer Deadline;
            private int ends, closed, handshakeOver;

            public bool ClaimHandshake()
            {
                if (Interlocked.Exchange(ref handshakeOver, 1) == 1) return false;
                try { Deadline?.Dispose(); } catch (Exception) { }
                return true;
            }

            public void HandshakeTimedOut()
            {
                if (!ClaimHandshake()) return;
                log.InfoFormat("TLS handshake with {0} timed out after {1} ms", Peek.Remote, handshakeMs);
                Close();
            }

            public void OneDirectionDone()
            {
                if (Interlocked.Increment(ref ends) >= 2) Close();
            }

            public void Close()
            {
                if (Interlocked.Exchange(ref closed, 1) == 1) return;
                Peek.ReleasePermit();
                try { Ssl.Dispose(); } catch (Exception) { }
                try { Plain?.Dispose(); } catch (Exception) { }
                try { Inner?.Close(); } catch (Exception) { }
            }
        }

        private static void HandshakeDone(IAsyncResult ar)
        {
            var link = (Link)ar.AsyncState;
            try { link.Ssl.EndAuthenticateAsServer(ar); }
            catch (Exception ex)
            {
                if (link.ClaimHandshake())
                {
                    log.InfoFormat("TLS handshake with {0} failed: {1}", link.Peek.Remote, ex.Message);
                    link.Close();
                }
                return;
            }
            if (!link.ClaimHandshake()) return;
            link.Peek.ReleasePermit();
            link.FromPlayer = new byte[PumpBuffer];
            link.ToPlayer = new byte[PumpBuffer];
            Socket playerEnd;
            try { MakePair(out link.Inner, out playerEnd); }
            catch (Exception ex)
            {
                log.Error("Could not make the loopback pair for " + link.Peek.Remote, ex);
                link.Close();
                return;
            }
            link.Plain = new NetworkStream(link.Inner, true);
            Server.Start(link.Peek.Manager, playerEnd, link.Peek.Remote);
            Pump(link, link.Ssl, link.Plain, link.FromPlayer, true);
            Pump(link, link.Plain, link.Ssl, link.ToPlayer, false);
        }

        private static void MakePair(out Socket ours, out Socket theirs)
        {
            lock (pairLock)
            {
                ours = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                ours.Connect((IPEndPoint)pairs.LocalEndpoint);
                theirs = pairs.AcceptSocket();
                theirs.NoDelay = true;
            }
        }

        private static void Pump(Link link, Stream from, Stream to, byte[] buffer, bool fromPlayer)
        {
            try
            {
                from.BeginRead(buffer, 0, buffer.Length, ar =>
                {
                    int n;
                    try { n = from.EndRead(ar); }
                    catch (Exception) { n = 0; }
                    if (n <= 0) { EndOf(link, fromPlayer); return; }
                    try
                    {
                        to.BeginWrite(buffer, 0, n, war =>
                        {
                            try { to.EndWrite(war); }
                            catch (Exception) { EndOf(link, fromPlayer); return; }
                            Pump(link, from, to, buffer, fromPlayer);
                        }, null);
                    }
                    catch (Exception) { EndOf(link, fromPlayer); }
                }, null);
            }
            catch (Exception) { EndOf(link, fromPlayer); }
        }

        private static void EndOf(Link link, bool fromPlayer)
        {
            try
            {
                if (fromPlayer) link.Inner.Shutdown(SocketShutdown.Send);
                else
                {
                    try { link.Ssl.ShutdownAsync().Wait(2000); } catch (Exception) { }
                    link.Peek.Socket.Shutdown(SocketShutdown.Send);
                }
            }
            catch (Exception) { }
            link.OneDirectionDone();
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
