using db;
namespace wServer.networking.svrPackets
{
    public class PlaySoundPacket : ServerPacket
    {
        public int OwnerId { get; set; }
        public byte SoundId { get; set; }

        public override PacketID ID
        {
            get { return PacketID.PlaySound; }
        }

        public override Packet CreateInstance()
        {
            return new PlaySoundPacket();
        }

        protected override void Read(NReader rdr)
        {
            OwnerId = rdr.ReadInt32();
            SoundId = rdr.ReadByte();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(OwnerId);
            wtr.Write(SoundId);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
