using System;
using System.Collections.Generic;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using FailurePacket = wServer.networking.svrPackets.FailurePacket;

namespace wServer.networking
{
    internal interface IPacketHandler
    {
        PacketID ID { get; }
        void Handle(Client client, ClientPacket packet);
    }

    internal abstract class PacketHandlerBase<T> : IPacketHandler where T : ClientPacket
    {
        public abstract PacketID ID { get; }

        public void Handle(Client client, ClientPacket packet)
        {
            HandlePacket(client, (T) packet);
        }

        protected abstract void HandlePacket(Client client, T packet);

        protected void SendFailure(Client cli, string text, int type = 0)
        {
            cli.LastFailure = text;
            cli.SendPacket(new FailurePacket {Message = text, ErrorId = type});
        }

        protected static string ClassName(Client cli, int objectType)
        {
            string id;
            return cli.Manager.GameData.ObjectTypeToId.TryGetValue((ushort)objectType, out id) ? id : "0x" + objectType.ToString("x4");
        }
    }

    internal static class PacketHandlers
    {
        public static Dictionary<PacketID, IPacketHandler> Handlers = new Dictionary<PacketID, IPacketHandler>();

        static PacketHandlers()
        {
            foreach (Type i in typeof (Packet).Assembly.GetTypes())
                if (typeof (IPacketHandler).IsAssignableFrom(i) &&
                    !i.IsAbstract && !i.IsInterface)
                {
                    var pkt = (IPacketHandler) Activator.CreateInstance(i);
                    Handlers.Add(pkt.ID, pkt);
                }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
