using db;
namespace wServer.networking.svrPackets
{
    public class EmoteShowPacket : ServerPacket
    {
        public const int PresetCells = 64;

        public int ObjectId { get; set; }
        public int Type { get; set; }

        public override PacketID ID
        {
            get { return PacketID.EmoteShow; }
        }

        public override Packet CreateInstance()
        {
            return new EmoteShowPacket();
        }

        protected override void Read(NReader rdr)
        {
            ObjectId = rdr.ReadInt32();
            Type = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(ObjectId);
            wtr.Write(Type);
        }
    }
}

namespace wServer.networking.cliPackets
{
    public class EmoteRequestPacket : ClientPacket
    {
        public const byte Say = 0, Save = 1, Buy = 2;

        public byte Kind { get; set; }
        public int Type { get; set; }
        public int Active { get; set; }
        public int Victory { get; set; }
        public int[] Presets { get; set; }

        public override PacketID ID
        {
            get { return PacketID.EmoteRequest; }
        }

        public override Packet CreateInstance()
        {
            return new EmoteRequestPacket();
        }

        protected override void Read(NReader rdr)
        {
            Kind = rdr.ReadByte();
            Type = rdr.ReadInt32();
            if (Kind != Save) return;
            Active = rdr.ReadByte();
            Victory = rdr.ReadInt32();
            Presets = new int[svrPackets.EmoteShowPacket.PresetCells];
            for (int i = 0; i < Presets.Length; i++) Presets[i] = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Kind);
            wtr.Write(Type);
            if (Kind != Save) return;
            wtr.Write((byte)Active);
            wtr.Write(Victory);
            for (int i = 0; i < svrPackets.EmoteShowPacket.PresetCells; i++) wtr.Write(Presets != null && i < Presets.Length ? Presets[i] : 0);
        }
    }
}

namespace wServer.networking.handlers
{
    internal class EmoteRequestPacketHandler : PacketHandlerBase<cliPackets.EmoteRequestPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.EmoteRequest; }
        }

        protected override void HandlePacket(Client client, cliPackets.EmoteRequestPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player != null && player.Owner != null) player.EmoteRequest(packet);
            });
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
