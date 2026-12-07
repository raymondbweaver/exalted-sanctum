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

        public Server(RealmManager manager, int port)
        {
            this.port = port;
            Socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            Manager = manager;
        }

        readonly int port;

        public Socket Socket { get; private set; }
        public RealmManager Manager { get; private set; }

        public void Start()
        {
            log.Info("Starting server...");
            Socket.Bind(new IPEndPoint(IPAddress.Any, port));
            Socket.Listen(0xff);
            Socket.BeginAccept(Listen, null);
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
            if (cliSkt != null)
                TlsFront.Accept(Manager, cliSkt);
        }

        internal static void Start(RealmManager manager, Socket skt, string remoteAddress, System.Net.Security.SslStream ssl = null)
        {
            var client = new Client(manager, skt, remoteAddress, ssl);
            log.InfoFormat("Accepted conn {0} from {1}{2}", client.ConnId, client.RemoteAddress, remoteAddress != null ? " (TLS)" : "");
            client.BeginProcess();
        }

        public void Stop()
        {
            log.Info("Stoping server...");
            foreach (Client i in Manager.Clients.Values.ToArray())
                i.Disconnect("server stopping");
            Socket.Close();
        }
    }
}
// Last modified by raymond at 6:56 AM EST December 7th, 2026
