using db;
namespace wServer.networking.cliPackets
{
    public class ActivePetUpdateRequestPacket : ClientPacket
    {
        public const byte Follow = 1, Unfollow = 2, Release = 3, Favorite = 4;

        public byte CommandType { get; set; }
        public int InstanceId { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ActivePetUpdateRequest; }
        }

        public override Packet CreateInstance()
        {
            return new ActivePetUpdateRequestPacket();
        }

        protected override void Read(NReader rdr)
        {
            CommandType = rdr.ReadByte();
            InstanceId = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(CommandType);
            wtr.Write(InstanceId);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
