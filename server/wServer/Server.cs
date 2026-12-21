using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using log4net;
using wServer.networking;
using wServer.realm;

namespace wServer
{
    internal class Server
    {
        private static readonly ILog log = LogManager.GetLogger(typeof (Server));

        public Server(RealmManager manager, int port, bool webSocket = false)
        {
            this.port = port;
            this.webSocket = webSocket;
            Socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            Manager = manager;
        }

        readonly int port;
        private volatile bool closed;
        readonly bool webSocket;

        public Socket Socket { get; private set; }
        public RealmManager Manager { get; private set; }

        public void Start()
        {
            log.Info(webSocket ? "Starting the WebSocket listener on port " + port + "..." : "Starting server...");
            Socket.Bind(new IPEndPoint(IPAddress.Any, port));
            Socket.Listen(0xff);
            Socket.BeginAccept(Listen, null);
        }

        public bool TryStart()
        {
            try
            {
                Socket.Bind(new IPEndPoint(IPAddress.Any, port));
                Socket.Listen(0xff);
                Socket.BeginAccept(Listen, null);
                return true;
            }
            catch (SocketException) { Socket.Close(); return false; }
        }

        public void StopListening()
        {
            closed = true;
            Socket.Close();
        }

        private void Listen(IAsyncResult ar)
        {
            if (!Socket.IsBound) return;
            Socket cliSkt;
            try
            {
                cliSkt = Socket.EndAccept(ar);
                Socket.BeginAccept(Listen, null);
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (SocketException) when (closed)
            {
                return;
            }
            if (cliSkt != null)
                TlsFront.Accept(Manager, cliSkt, webSocket);
        }

        internal static void Start(RealmManager manager, Socket skt, string remoteAddress, System.IO.Stream ssl = null, string how = null)
        {
            var address = TransportLimits.AddressOf(skt);
            if (!TransportLimits.TakeAddress(address))
            {
                log.WarnFormat("Refused connection from {0}: {1} connections from this address already (connectionsPerAddress)", remoteAddress ?? address?.ToString() ?? "?", TransportLimits.ConnectionsPerAddress);
                try { ssl?.Dispose(); } catch (Exception) { }
                try { skt.Close(); } catch (Exception) { }
                return;
            }
            var client = new Client(manager, skt, remoteAddress, ssl) { CountedAddress = address };
            log.InfoFormat("Accepted conn {0} from {1}{2}", client.ConnId, client.RemoteAddress, how != null ? " (" + how + ")" : remoteAddress != null ? " (TLS)" : "");
            client.BeginProcess();
        }

        public void Stop()
        {
            log.Info("Stoping server...");
            foreach (Client i in Manager.Clients.Values.ToArray())
                i.Disconnect("server stopping");
            closed = true;
            Socket.Close();
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
