using db;
namespace wServer.networking.cliPackets
{
    public class FriendOptionsPacket : ClientPacket
    {
        public bool TradeFriendsOnly { get; set; }
        public bool WhisperFriendsOnly { get; set; }

        public override PacketID ID
        {
            get { return PacketID.FriendOptions; }
        }

        public override Packet CreateInstance()
        {
            return new FriendOptionsPacket();
        }

        protected override void Read(NReader rdr)
        {
            TradeFriendsOnly = rdr.ReadBoolean();
            WhisperFriendsOnly = rdr.ReadBoolean();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(TradeFriendsOnly);
            wtr.Write(WhisperFriendsOnly);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
